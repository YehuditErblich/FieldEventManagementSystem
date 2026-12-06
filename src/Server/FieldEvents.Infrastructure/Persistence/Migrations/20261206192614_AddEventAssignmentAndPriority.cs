using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FieldEvents.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEventAssignmentAndPriority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssignedTechnicianId",
                table: "Events",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "Events",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Normal");

            migrationBuilder.CreateIndex(
                name: "IX_Events_AssignedTechnicianId",
                table: "Events",
                column: "AssignedTechnicianId");

            migrationBuilder.AddForeignKey(
                name: "FK_Events_Users_AssignedTechnicianId",
                table: "Events",
                column: "AssignedTechnicianId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Events_Users_AssignedTechnicianId",
                table: "Events");

            migrationBuilder.DropIndex(
                name: "IX_Events_AssignedTechnicianId",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "AssignedTechnicianId",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Events");
        }
    }
}
