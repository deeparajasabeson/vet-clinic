using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinic.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationsAndAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmailAttempts",
                table: "AppointmentRequests",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "EmailStatus",
                table: "AppointmentRequests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "NotConfigured");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastAttemptUtc",
                table: "AppointmentRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SmsAttempts",
                table: "AppointmentRequests",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "SmsStatus",
                table: "AppointmentRequests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "NotConfigured");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "AppointmentRequests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "New");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailAttempts",
                table: "AppointmentRequests");

            migrationBuilder.DropColumn(
                name: "EmailStatus",
                table: "AppointmentRequests");

            migrationBuilder.DropColumn(
                name: "LastAttemptUtc",
                table: "AppointmentRequests");

            migrationBuilder.DropColumn(
                name: "SmsAttempts",
                table: "AppointmentRequests");

            migrationBuilder.DropColumn(
                name: "SmsStatus",
                table: "AppointmentRequests");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "AppointmentRequests");
        }
    }
}
