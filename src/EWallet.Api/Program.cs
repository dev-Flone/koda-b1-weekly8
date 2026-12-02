using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using EWallet.Api.Handlers;
using EWallet.Api.Middlewares;
using EWallet.Application;
using EWallet.Application.Common;
using EWallet.Infrastructure;
using EWallet.Infrastructure.BackgroundServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddHttpClient("ResilienceSimulator", client =>
    {
        client.BaseAddress = new Uri("http://localhost:5224");
    })
    .AddStandardResilienceHandler(options =>
    {
        // Retry
        options.Retry.MaxRetryAttempts = 2;
        options.Retry.Delay = TimeSpan.FromMilliseconds(200);
        options.Retry.BackoffType = Polly.DelayBackoffType.Constant;
        options.Retry.UseJitter = false;

        // Circuit Breaker
        options.CircuitBreaker.FailureRatio = 0.5;
        options.CircuitBreaker.MinimumThroughput = 2;
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
        options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(5);

        // Timeout
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(5);
    });

builder.Logging.AddFilter(
    "Microsoft.EntityFrameworkCore",
    LogLevel.Information
);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()));

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// OpenApi
builder.Services.AddOpenApi();

// Dependency Injection
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<TopUpExpirationService>();

// JWT
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is missing.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],

        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],

        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(secretKey)),

        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("AuthPolicy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        var response = context.HttpContext.Response;

        response.StatusCode = StatusCodes.Status429TooManyRequests;
        response.ContentType = "application/json";

        await response.WriteAsJsonAsync(new
        {
            success = false,
            message = "Too many requests. Please try again later."
        }, cancellationToken);
    };
});

// Exception Handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

var resilienceAttempts = 0;

// Health Checks
app.MapGet("/health/live", () =>
{
    return Results.Ok(new
    {
        status = "Healthy",
        message = "API is running."
    });
});

app.MapGet("/health/ready", async (
    EWallet.Infrastructure.Persistence.AppDbContext dbContext,
    IConnectionMultiplexer redis
) =>
{
    try
    {
        var databaseHealthy = await dbContext.Database.CanConnectAsync();

        if (!databaseHealthy) return Results.Json(new { status = "Unhealthy", dependency = "Database" }, statusCode: StatusCodes.Status503ServiceUnavailable);

        await redis.GetDatabase().PingAsync();

        return Results.Ok(new
        {
            status = "Healthy",
            database = "Connected",
            redis = "Connected"
        });
    }
    catch
    {
        return Results.Json(
            new
            {
                status = "Unhealthy",
                message = "A required dependency is unavailable."
            },
            statusCode: StatusCodes.Status503ServiceUnavailable
        );
    }
});

// Database Migration and Seeding
await app.Services.MigrateDbAsync();

// HTTP Pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference(options => options.WithTitle("EWallet API"));
    app.MapGet("/", () => Results.Redirect("/scalar"));

    app.MapGet("/dev/redis-test", async (IConnectionMultiplexer redis) =>
    {
        var database = redis.GetDatabase();

        await database.StringSetAsync("ewallet:redis-test", "Redis Connected");

        var value = await database.StringGetAsync("ewallet:redis-test");

        return Results.Ok(new
        {
            success = true,
            message = value.ToString()
        });
    });

    app.MapGet("/dev/resilience", async Task<IResult> (string? scenario, CancellationToken ct) =>
        {
            if (scenario == "down")
            {
                app.Logger.LogWarning("Simulated service unavailable.");

                return Results.StatusCode(
                    StatusCodes.Status503ServiceUnavailable
                );
            }

            if (scenario == "transient")
            {
                var currentAttempt = Interlocked.Increment(
                    ref resilienceAttempts
                );

                app.Logger.LogInformation(
                    "Resilience attempt {Attempt}",
                    currentAttempt
                );

                if (currentAttempt <= 2)
                {
                    return Results.StatusCode(
                        StatusCodes.Status503ServiceUnavailable
                    );
                }
            }

            if (scenario == "slow")
            {
                app.Logger.LogWarning("Simulated slow response.");

                await Task.Delay(
                    TimeSpan.FromSeconds(10),
                    ct
                );
            }

            return Results.Ok(new
            {
                status = "Healthy",
                message = "Simulated service is available.",
                scenario = scenario ?? "success"
            });
        });

    app.MapGet("/dev/resilience-test", async (string? scenario, IHttpClientFactory httpClientFactory, CancellationToken ct) =>
        {
            var client = httpClientFactory.CreateClient("ResilienceSimulator");

            try
            {
                var response = await client.GetAsync(
                    $"/dev/resilience?scenario={scenario}",
                    ct
                );

                return Results.Json(new
                {
                    success = response.IsSuccessStatusCode,
                    statusCode = (int)response.StatusCode,
                    message = response.IsSuccessStatusCode
                        ? "Request succeeded."
                        : "Request failed after resilience handling."
                });
            }
            catch (Polly.Timeout.TimeoutRejectedException)
            {
                return Results.Json(
                    new { success = false, message = "Request timed out." },
                    statusCode: StatusCodes.Status504GatewayTimeout
                );
            }
            catch (Polly.CircuitBreaker.BrokenCircuitException)
            {
                return Results.Json(
                    new { success = false, message = "Circuit breaker is open." },
                    statusCode: StatusCodes.Status503ServiceUnavailable
                );
            }
        });
}

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseCors("ReactFrontend");

app.UseRateLimiter();

app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();