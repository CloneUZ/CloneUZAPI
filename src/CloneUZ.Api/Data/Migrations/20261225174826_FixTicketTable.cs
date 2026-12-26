using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CloneUZ.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixTicketTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tickets_UserId_Id",
                table: "Tickets");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_UserId_Id",
                table: "Tickets",
                columns: new[] { "UserId", "Id" },
                filter: "\"Status\" = 'bought'")
                .Annotation("Npgsql:IndexInclude", new[] { "From", "To", "Price", "EndedDate", "FullDuration" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tickets_UserId_Id",
                table: "Tickets");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_UserId_Id",
                table: "Tickets",
                columns: new[] { "UserId", "Id" },
                filter: "\"Status\" = 'bought'");
        }
    }
}
