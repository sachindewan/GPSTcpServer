using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tcp.Server.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VehicleLastPositions_Vehicles_VehicleId1",
                table: "VehicleLastPositions");

            migrationBuilder.DropIndex(
                name: "IX_VehicleLastPositions_VehicleId1",
                table: "VehicleLastPositions");

            migrationBuilder.DropColumn(
                name: "VehicleId1",
                table: "VehicleLastPositions");

            migrationBuilder.AddForeignKey(
                name: "FK_VehicleLastPositions_Vehicles_VehicleId",
                table: "VehicleLastPositions",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VehicleLastPositions_Vehicles_VehicleId",
                table: "VehicleLastPositions");

            migrationBuilder.AddColumn<Guid>(
                name: "VehicleId1",
                table: "VehicleLastPositions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_VehicleLastPositions_VehicleId1",
                table: "VehicleLastPositions",
                column: "VehicleId1");

            migrationBuilder.AddForeignKey(
                name: "FK_VehicleLastPositions_Vehicles_VehicleId1",
                table: "VehicleLastPositions",
                column: "VehicleId1",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
