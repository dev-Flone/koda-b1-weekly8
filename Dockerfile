# Build stage
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy project files
COPY ["src/EWallet.Domain/EWallet.Domain.csproj", "src/EWallet.Domain/"]
COPY ["src/EWallet.Application/EWallet.Application.csproj", "src/EWallet.Application/"]
COPY ["src/EWallet.Infrastructure/EWallet.Infrastructure.csproj", "src/EWallet.Infrastructure/"]
COPY ["src/EWallet.Api/EWallet.Api.csproj", "src/EWallet.Api/"]

# Restore dependencies
RUN dotnet restore "src/EWallet.Api/EWallet.Api.csproj"

# Copy source code
COPY . .

# Publish API
WORKDIR /src/src/EWallet.Api
RUN dotnet publish "EWallet.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "EWallet.Api.dll"]
