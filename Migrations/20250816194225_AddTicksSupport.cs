using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataCollectorService.Migrations
{
    /// <inheritdoc />
    public partial class AddTicksSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ticks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ExecutionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    Size = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    Side = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    ExecId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsBlockTrade = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ticks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ticks_Symbol_ExecId",
                table: "ticks",
                columns: new[] { "Symbol", "ExecId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ticks_Symbol_ExecutionTime",
                table: "ticks",
                columns: new[] { "Symbol", "ExecutionTime" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ticks");
        }
    }
}
