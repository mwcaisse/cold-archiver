using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColdArchiver.Data.BackupCatalog.Migrations;

/// <inheritdoc />
public partial class _20261220230338_InitialBackupCatalog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Backups",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BackupNumber = table.Column<long>(type: "INTEGER", nullable: false),
                CreationDate = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Backups", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BackupFiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BackupId = table.Column<Guid>(type: "TEXT", nullable: false),
                S3Path = table.Column<string>(type: "TEXT", nullable: false),
                Type = table.Column<string>(type: "TEXT", nullable: false),
                SizeBytes = table.Column<long>(type: "INTEGER", nullable: true),
                Sha256Hash = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BackupFiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_BackupFiles_Backups_BackupId",
                    column: x => x.BackupId,
                    principalTable: "Backups",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_BackupFiles_BackupId",
            table: "BackupFiles",
            column: "BackupId");

        migrationBuilder.CreateIndex(
            name: "IX_Backups_BackupNumber",
            table: "Backups",
            column: "BackupNumber",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "BackupFiles");

        migrationBuilder.DropTable(
            name: "Backups");
    }
}
