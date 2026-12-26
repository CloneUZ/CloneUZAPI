using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CloneUZ.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixSnapshotAfterMerge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Залишено лише FK, якщо він ще не існує в БД;
            // дублікати CreateTable для Routes/Stations/Trains/... прибрано.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}