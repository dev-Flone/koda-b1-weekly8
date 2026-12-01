using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EWallet.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261201155351_AddIdempotencyKeysTable : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "IdempotencyKeys",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Key = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                WalletId = table.Column<long>(type: "bigint", nullable: false),
                Endpoint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                RequestHash = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ResponseStatusCode = table.Column<int>(type: "int", nullable: true),
                ResponseBody = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                WalletsId = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IdempotencyKeys", x => x.Id);
                table.ForeignKey(
                    name: "FK_IdempotencyKeys_Wallets_WalletsId",
                    column: x => x.WalletsId,
                    principalSchema: "dbo",
                    principalTable: "Wallets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TopUpRequests_ProviderReference",
            schema: "dbo",
            table: "TopUpRequests",
            column: "ProviderReference",
            unique: true,
            filter: "[ProviderReference] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_IdempotencyKeys_WalletId_Key_Endpoint",
            table: "IdempotencyKeys",
            columns: new[] { "WalletId", "Key", "Endpoint" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_IdempotencyKeys_WalletsId",
            table: "IdempotencyKeys",
            column: "WalletsId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "IdempotencyKeys");

        migrationBuilder.DropIndex(
            name: "IX_TopUpRequests_ProviderReference",
            schema: "dbo",
            table: "TopUpRequests");
    }
}
