using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CloneUZ.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdditionOfferState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBought",
                table: "AdditionalOffers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBought",
                table: "AdditionalOffers");
        }
    }
}
