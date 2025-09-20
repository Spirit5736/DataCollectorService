using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataCollectorService.Migrations
{
    /// <inheritdoc />
    public partial class SignalColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Strategy",
                table: "trades",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Strategy",
                table: "trades");
        }
    }
}
