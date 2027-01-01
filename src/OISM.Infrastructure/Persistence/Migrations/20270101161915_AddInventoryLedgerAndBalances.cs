using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OISM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryLedgerAndBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InventoryBalances",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkuId = table.Column<Guid>(type: "uuid", nullable: false),
                    OnHand = table.Column<decimal>(type: "numeric(18,3)", nullable: false, defaultValue: 0m),
                    Reserved = table.Column<decimal>(type: "numeric(18,3)", nullable: false, defaultValue: 0m),
                    Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryBalances", x => new { x.TenantId, x.BranchId, x.SkuId });
                    table.CheckConstraint("ck_balance_non_negative", "\"OnHand\" >= 0 AND \"Reserved\" >= 0 AND \"Reserved\" <= \"OnHand\"");
                    table.ForeignKey(
                        name: "FK_InventoryBalances_Branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalTable: "Branches",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryBalances_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryTransactions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkuId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    ReferenceType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryTransactions", x => x.Id);
                    table.CheckConstraint("CK_InventoryTransactions_BalanceAfter_NonNegative", "\"BalanceAfter\" >= 0");
                    table.CheckConstraint("CK_InventoryTransactions_Quantity_Positive", "\"Quantity\" > 0");
                    table.CheckConstraint("CK_InventoryTransactions_Reason", "\"Reason\" IN ('Purchase', 'Sale', 'Return', 'Transfer', 'Stocktake', 'Adjustment')");
                    table.CheckConstraint("CK_InventoryTransactions_Type", "\"Type\" IN ('IN', 'OUT')");
                    table.CheckConstraint("CK_InventoryTransactions_UnitCost_NonNegative", "\"UnitCost\" >= 0");
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_Branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalTable: "Branches",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryBalances_TenantId_SkuId",
                table: "InventoryBalances",
                columns: new[] { "TenantId", "SkuId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_TenantId_BranchId",
                table: "InventoryTransactions",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_TenantId_CreatedAt",
                table: "InventoryTransactions",
                columns: new[] { "TenantId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_TenantId_Reference",
                table: "InventoryTransactions",
                columns: new[] { "TenantId", "ReferenceType", "ReferenceId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_TenantId_SkuId_BranchId_Id_Desc",
                table: "InventoryTransactions",
                columns: new[] { "TenantId", "SkuId", "BranchId", "Id" },
                descending: new[] { false, false, false, true });
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION fn_prevent_inventory_transactions_mutation()
                RETURNS trigger AS $$
                BEGIN
                    RAISE EXCEPTION 'InventoryTransactions is strictly append-only. % operation is prohibited.', TG_OP
                        USING ERRCODE = '55000';
                END;
                $$ LANGUAGE plpgsql;

                CREATE TRIGGER trg_inventory_transactions_append_only
                BEFORE UPDATE OR DELETE ON "InventoryTransactions"
                FOR EACH ROW
                EXECUTE FUNCTION fn_prevent_inventory_transactions_mutation();

                CREATE TRIGGER trg_inventory_transactions_no_truncate
                BEFORE TRUNCATE ON "InventoryTransactions"
                FOR EACH STATEMENT
                EXECUTE FUNCTION fn_prevent_inventory_transactions_mutation();

                DO $$
                BEGIN
                    REVOKE UPDATE, DELETE, TRUNCATE ON TABLE "InventoryTransactions" FROM PUBLIC;
                    EXECUTE format('REVOKE UPDATE, DELETE, TRUNCATE ON TABLE "InventoryTransactions" FROM %I', current_user);
                END
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_inventory_transactions_no_truncate ON "InventoryTransactions";
                DROP TRIGGER IF EXISTS trg_inventory_transactions_append_only ON "InventoryTransactions";
                DROP FUNCTION IF EXISTS fn_prevent_inventory_transactions_mutation();
                """);
            migrationBuilder.DropTable(
                name: "InventoryBalances");

            migrationBuilder.DropTable(
                name: "InventoryTransactions");
        }
    }
}
