using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CloneUZ.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class IndexedAndUpdatedTablsForTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdditionalOffersTicket");

            migrationBuilder.DropIndex(
                name: "IX_TrainRuns_TrainId",
                table: "TrainRuns");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_Id",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_UserId",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_RouteStations_RoutesId",
                table: "RouteStations");

            migrationBuilder.DropColumn(
                name: "SeatNumber",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "WagonNumber",
                table: "Tickets");

            migrationBuilder.AddColumn<List<int>>(
                name: "SeatNumbers",
                table: "Tickets",
                type: "integer[]",
                nullable: false);

            migrationBuilder.AddColumn<List<int>>(
                name: "WagonNumbers",
                table: "Tickets",
                type: "integer[]",
                nullable: false);

            migrationBuilder.AddColumn<List<string>>(
                name: "WagonsTypes",
                table: "Tickets",
                type: "text[]",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ChoosedBy",
                table: "AdditionalOffers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OriginOfferId",
                table: "AdditionalOffers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TicketId",
                table: "AdditionalOffers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<List<Guid>>(
                name: "TripIds",
                table: "AdditionalOffers",
                type: "uuid[]",
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "IX_TrainRuns_TrainId_RouteId",
                table: "TrainRuns",
                columns: new[] { "TrainId", "RouteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_UserId_Id",
                table: "Tickets",
                columns: new[] { "UserId", "Id" },
                filter: "\"Status\" = 'bought'");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_UserId_Status",
                table: "Tickets",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_RouteStations_RoutesId_StationCode",
                table: "RouteStations",
                columns: new[] { "RoutesId", "StationCode" });

            migrationBuilder.CreateIndex(
                name: "IX_AdditionalOffers_ChoosedBy_OriginOfferId",
                table: "AdditionalOffers",
                columns: new[] { "ChoosedBy", "OriginOfferId" });

            migrationBuilder.CreateIndex(
                name: "IX_AdditionalOffers_Id",
                table: "AdditionalOffers",
                column: "Id",
                filter: "\"ChoosedBy\" IS NULL AND \"OriginOfferId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AdditionalOffers_TicketId",
                table: "AdditionalOffers",
                column: "TicketId");

            migrationBuilder.AddForeignKey(
                name: "FK_AdditionalOffers_Tickets_TicketId",
                table: "AdditionalOffers",
                column: "TicketId",
                principalTable: "Tickets",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AdditionalOffers_Tickets_TicketId",
                table: "AdditionalOffers");

            migrationBuilder.DropIndex(
                name: "IX_TrainRuns_TrainId_RouteId",
                table: "TrainRuns");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_UserId_Id",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_UserId_Status",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_RouteStations_RoutesId_StationCode",
                table: "RouteStations");

            migrationBuilder.DropIndex(
                name: "IX_AdditionalOffers_ChoosedBy_OriginOfferId",
                table: "AdditionalOffers");

            migrationBuilder.DropIndex(
                name: "IX_AdditionalOffers_Id",
                table: "AdditionalOffers");

            migrationBuilder.DropIndex(
                name: "IX_AdditionalOffers_TicketId",
                table: "AdditionalOffers");

            migrationBuilder.DropColumn(
                name: "SeatNumbers",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "WagonNumbers",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "WagonsTypes",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "ChoosedBy",
                table: "AdditionalOffers");

            migrationBuilder.DropColumn(
                name: "OriginOfferId",
                table: "AdditionalOffers");

            migrationBuilder.DropColumn(
                name: "TicketId",
                table: "AdditionalOffers");

            migrationBuilder.DropColumn(
                name: "TripIds",
                table: "AdditionalOffers");

            migrationBuilder.AddColumn<int>(
                name: "SeatNumber",
                table: "Tickets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WagonNumber",
                table: "Tickets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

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
                name: "IX_TrainRuns_TrainId",
                table: "TrainRuns",
                column: "TrainId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Id",
                table: "Tickets",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_UserId",
                table: "Tickets",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteStations_RoutesId",
                table: "RouteStations",
                column: "RoutesId");

            migrationBuilder.CreateIndex(
                name: "IX_AdditionalOffersTicket_TicketsId",
                table: "AdditionalOffersTicket",
                column: "TicketsId");
        }
    }
}
