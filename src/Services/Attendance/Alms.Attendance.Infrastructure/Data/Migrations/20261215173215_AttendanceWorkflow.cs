using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Alms.Attendance.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "AttendanceEntries",
                type: "datetimeoffset",
                nullable: false,
                // Backfills rows from the placeholder create-only API; new rows always get CreatedAt from the app.
                defaultValueSql: "SYSUTCDATETIME()");

            // Status is now an enum stored as text. Older rows were always "Pending"; normalise anything else.
            migrationBuilder.Sql(
                "UPDATE AttendanceEntries SET Status = 'Pending' WHERE Status NOT IN ('Pending', 'Approved', 'Rejected');");

            migrationBuilder.AddColumn<string>(
                name: "ReviewComment",
                table: "AttendanceEntries",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReviewedAt",
                table: "AttendanceEntries",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedBy",
                table: "AttendanceEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "AttendanceEntries",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceEntries_EmployeeId_ProjectCode_Date",
                table: "AttendanceEntries",
                columns: new[] { "EmployeeId", "ProjectCode", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceEntries_ProjectCode_Date",
                table: "AttendanceEntries",
                columns: new[] { "ProjectCode", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceEntries_Status",
                table: "AttendanceEntries",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceEntries_EmployeeId_ProjectCode_Date",
                table: "AttendanceEntries");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceEntries_ProjectCode_Date",
                table: "AttendanceEntries");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceEntries_Status",
                table: "AttendanceEntries");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "AttendanceEntries");

            migrationBuilder.DropColumn(
                name: "ReviewComment",
                table: "AttendanceEntries");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "AttendanceEntries");

            migrationBuilder.DropColumn(
                name: "ReviewedBy",
                table: "AttendanceEntries");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "AttendanceEntries");
        }
    }
}
