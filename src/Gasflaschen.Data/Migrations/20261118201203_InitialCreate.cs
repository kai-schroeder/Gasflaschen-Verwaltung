using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gasflaschen.Data.Migrations;

/// <inheritdoc />
public partial class _20261118201203_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Customers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false, collation: "NOCASE"),
                CustomerNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                ContactPerson = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                Phone = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Customers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "CylinderTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false, collation: "NOCASE")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CylinderTypes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Movements",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                CustomerId = table.Column<int>(type: "INTEGER", nullable: false),
                CylinderTypeId = table.Column<int>(type: "INTEGER", nullable: false),
                Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                Note = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                IsCancelled = table.Column<bool>(type: "INTEGER", nullable: false),
                CancelledAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                CancelReason = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Movements", x => x.Id);
                table.CheckConstraint("CK_Movement_Quantity", "\"Quantity\" > 0");
                table.ForeignKey(
                    name: "FK_Movements_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Movements_CylinderTypes_CylinderTypeId",
                    column: x => x.CylinderTypeId,
                    principalTable: "CylinderTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Customers_Name",
            table: "Customers",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CylinderTypes_Name",
            table: "CylinderTypes",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Movements_CustomerId_CylinderTypeId_Date",
            table: "Movements",
            columns: new[] { "CustomerId", "CylinderTypeId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_Movements_CylinderTypeId",
            table: "Movements",
            column: "CylinderTypeId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Movements");

        migrationBuilder.DropTable(
            name: "Customers");

        migrationBuilder.DropTable(
            name: "CylinderTypes");
    }
}
