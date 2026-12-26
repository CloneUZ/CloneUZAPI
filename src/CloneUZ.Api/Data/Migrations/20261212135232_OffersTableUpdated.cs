using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CloneUZ.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class OffersTableUpdated : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AdditionalOffers_Tickets_TicketId",
                table: "AdditionalOffers");

            migrationBuilder.DropIndex(
                name: "IX_AdditionalOffers_TicketId",
                table: "AdditionalOffers");

            migrationBuilder.DropColumn(
                name: "TicketId",
                table: "AdditionalOffers");

            migrationBuilder.CreateTable(
                name: "AdditionalOffersTicket",
                columns: table => new
                {
                    AdditionalOffersId = table.Column<Guid>(type: "uuid", nullable: false),
                    TicketsId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdditionalOffersTicket", x => new { x.AdditionalOffersId, x.TicketsId });
                    table.ForeignKey(
                        name: "FK_AdditionalOffersTicket_AdditionalOffers_AdditionalOffersId",
                        column: x => x.AdditionalOffersId,
                        principalTable: "AdditionalOffers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AdditionalOffersTicket_Tickets_TicketsId",
                        column: x => x.TicketsId,
                        principalTable: "Tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdditionalOffersTicket_TicketsId",
                table: "AdditionalOffersTicket",
                column: "TicketsId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdditionalOffersTicket");

            migrationBuilder.AddColumn<Guid>(
                name: "TicketId",
                table: "AdditionalOffers",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_AdditionalOffers_TicketId",
                table: "AdditionalOffers",
                column: "TicketId");

            migrationBuilder.AddForeignKey(
                name: "FK_AdditionalOffers_Tickets_TicketId",
                table: "AdditionalOffers",
                column: "TicketId",
                principalTable: "Tickets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
