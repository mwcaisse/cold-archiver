using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ColdArchiver.Data.BackupManifest.Migrations;

/// <inheritdoc />
public partial class _20261220180116_InitialBackupManifest : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BackupArchives",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                FileName = table.Column<string>(type: "TEXT", nullable: false),
                Sha256Hash = table.Column<string>(type: "TEXT", nullable: false),
                SizeBytes = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BackupArchives", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BackupFileStates",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Path = table.Column<string>(type: "TEXT", nullable: false),
                SizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                Sha256Hash = table.Column<string>(type: "TEXT", nullable: false),
                LastModifiedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BackupFileStates", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BackupInfos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BackupNumber = table.Column<long>(type: "INTEGER", nullable: false),
                PreviousBackupNumber = table.Column<long>(type: "INTEGER", nullable: true),
                CreationDate = table.Column<string>(type: "TEXT", nullable: false),
                ManifestVersion = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BackupInfos", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BackupEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BackupArchiveId = table.Column<Guid>(type: "TEXT", nullable: true),
                Path = table.Column<string>(type: "TEXT", nullable: false),
                Type = table.Column<string>(type: "TEXT", nullable: false),
                SizeBytes = table.Column<long>(type: "INTEGER", nullable: true),
                Sha256Hash = table.Column<string>(type: "TEXT", nullable: true),
                LastModifiedAt = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BackupEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_BackupEntries_BackupArchives_BackupArchiveId",
                    column: x => x.BackupArchiveId,
                    principalTable: "BackupArchives",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_BackupEntries_BackupArchiveId",
            table: "BackupEntries",
            column: "BackupArchiveId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "BackupEntries");

        migrationBuilder.DropTable(
            name: "BackupFileStates");

        migrationBuilder.DropTable(
            name: "BackupInfos");

        migrationBuilder.DropTable(
            name: "BackupArchives");
    }
}
