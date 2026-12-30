using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLabCyberRange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LabSandboxInstances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PracticeLabId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RuntimeMode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Hostname = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TargetIp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ContainerId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    StoppedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CommandCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabSandboxInstances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LabSandboxInstances_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LabSandboxInstances_PracticeLabs_PracticeLabId",
                        column: x => x.PracticeLabId,
                        principalTable: "PracticeLabs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LabSandboxCommands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SandboxInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommandText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    OutputText = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    ExitCode = table.Column<int>(type: "int", nullable: false),
                    ExecutedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabSandboxCommands", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LabSandboxCommands_LabSandboxInstances_SandboxInstanceId",
                        column: x => x.SandboxInstanceId,
                        principalTable: "LabSandboxInstances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LabSandboxCommands_Instance_ExecutedAtUtc",
                table: "LabSandboxCommands",
                columns: new[] { "SandboxInstanceId", "ExecutedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LabSandboxInstances_PracticeLabId",
                table: "LabSandboxInstances",
                column: "PracticeLabId");

            migrationBuilder.CreateIndex(
                name: "IX_LabSandboxInstances_User_Lab_Status",
                table: "LabSandboxInstances",
                columns: new[] { "UserId", "PracticeLabId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LabSandboxCommands");

            migrationBuilder.DropTable(
                name: "LabSandboxInstances");
        }
    }
}
