using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EWallet.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261201165230_FixIdempotencyWalletForeignKey : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_IdempotencyKeys_Wallets_WalletsId",
            table: "IdempotencyKeys");

        migrationBuilder.DropIndex(
            name: "IX_IdempotencyKeys_WalletsId",
            table: "IdempotencyKeys");

        migrationBuilder.DropColumn(
            name: "WalletsId",
            table: "IdempotencyKeys");

        migrationBuilder.AddForeignKey(
            name: "FK_IdempotencyKeys_Wallets_WalletId",
            table: "IdempotencyKeys",
            column: "WalletId",
            principalSchema: "dbo",
            principalTable: "Wallets",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_IdempotencyKeys_Wallets_WalletId",
            table: "IdempotencyKeys");

        migrationBuilder.AddColumn<long>(
            name: "WalletsId",
            table: "IdempotencyKeys",
            type: "bigint",
            nullable: false,
            defaultValue: 0L);

        migrationBuilder.CreateIndex(
            name: "IX_IdempotencyKeys_WalletsId",
            table: "IdempotencyKeys",
            column: "WalletsId");

        migrationBuilder.AddForeignKey(
            name: "FK_IdempotencyKeys_Wallets_WalletsId",
            table: "IdempotencyKeys",
            column: "WalletsId",
            principalSchema: "dbo",
            principalTable: "Wallets",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
