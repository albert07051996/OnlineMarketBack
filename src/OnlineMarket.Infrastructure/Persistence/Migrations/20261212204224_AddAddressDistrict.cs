using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineMarket.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAddressDistrict : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "District",
                table: "Addresses",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "District",
                table: "Addresses");
        }
    }
}
