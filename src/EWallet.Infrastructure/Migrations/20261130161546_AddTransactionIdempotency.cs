using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EWallet.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261130161546_AddTransactionIdempotency : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "IdempotencyKey",
            schema: "dbo",
            table: "Transactions",
            type: "nvarchar(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "IdempotencyRequestHash",
            schema: "dbo",
            table: "Transactions",
            type: "nvarchar(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_IdempotencyKey",
            schema: "dbo",
            table: "Transactions",
            column: "IdempotencyKey",
            unique: true,
            filter: "[IdempotencyKey] IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Transactions_IdempotencyKey",
            schema: "dbo",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "IdempotencyKey",
            schema: "dbo",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "IdempotencyRequestHash",
            schema: "dbo",
            table: "Transactions");
    }
}
