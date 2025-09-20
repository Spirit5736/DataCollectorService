using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DataCollectorService.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "klines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Interval = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    StartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OpenPrice = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    HighPrice = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    LowPrice = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    ClosePrice = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    Volume = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    Turnover = table.Column<decimal>(type: "numeric(18,8)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_klines", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_klines_Symbol_Interval_StartTime",
                table: "klines",
                columns: new[] { "Symbol", "Interval", "StartTime" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "klines");
        }
    }
}
