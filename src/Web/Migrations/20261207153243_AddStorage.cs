using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace FSNotes.Web.Migrations;

/// <inheritdoc />
public partial class _20261207153243_AddStorage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

        migrationBuilder.CreateTable(
            name: "folders",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                user_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_folders", x => x.id);
                table.ForeignKey(
                    name: "fk_folders_folders_parent_id",
                    column: x => x.parent_id,
                    principalTable: "folders",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "image_contents",
            columns: table => new
            {
                storage_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                data = table.Column<byte[]>(type: "bytea", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_image_contents", x => x.storage_key);
            });

        migrationBuilder.CreateTable(
            name: "journal_entries",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                text = table.Column<string>(type: "text", nullable: false),
                user_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_journal_entries", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "notes",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                content = table.Column<string>(type: "text", nullable: false),
                folder_id = table.Column<Guid>(type: "uuid", nullable: true),
                search_vector = table.Column<NpgsqlTsVector>(type: "tsvector", nullable: true, computedColumnSql: "to_tsvector('simple', coalesce(title, '') || ' ' || coalesce(content, ''))", stored: true),
                user_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notes", x => x.id);
                table.ForeignKey(
                    name: "fk_notes_folders_folder_id",
                    column: x => x.folder_id,
                    principalTable: "folders",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "images",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                width = table.Column<int>(type: "integer", nullable: false),
                height = table.Column<int>(type: "integer", nullable: false),
                size_bytes = table.Column<int>(type: "integer", nullable: false),
                storage_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                note_id = table.Column<Guid>(type: "uuid", nullable: true),
                user_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_images", x => x.id);
                table.ForeignKey(
                    name: "fk_images_notes_note_id",
                    column: x => x.note_id,
                    principalTable: "notes",
                    principalColumn: "id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "ix_folders_parent_id",
            table: "folders",
            column: "parent_id");

        migrationBuilder.CreateIndex(
            name: "ix_folders_user_id",
            table: "folders",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_images_note_id",
            table: "images",
            column: "note_id");

        migrationBuilder.CreateIndex(
            name: "ix_images_storage_key",
            table: "images",
            column: "storage_key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_images_user_id",
            table: "images",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_journal_entries_user_id",
            table: "journal_entries",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_journal_entries_user_id_created_at",
            table: "journal_entries",
            columns: new[] { "user_id", "created_at" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "ix_notes_folder_id",
            table: "notes",
            column: "folder_id");

        migrationBuilder.CreateIndex(
            name: "ix_notes_search_vector",
            table: "notes",
            column: "search_vector")
            .Annotation("Npgsql:IndexMethod", "gin");

        migrationBuilder.CreateIndex(
            name: "ix_notes_title_trgm",
            table: "notes",
            column: "title")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "ix_notes_user_id",
            table: "notes",
            column: "user_id");

        // Names are unique per user and parent folder, case-insensitive. Root level (NULL parent)
        // counts as one folder, hence NULLS NOT DISTINCT (PostgreSQL 15+). Expression indexes
        // cannot be modelled in EF, so they live here only.
        migrationBuilder.Sql(
            "CREATE UNIQUE INDEX ix_folders_user_parent_name ON folders (user_id, parent_id, lower(name)) NULLS NOT DISTINCT;");
        migrationBuilder.Sql(
            "CREATE UNIQUE INDEX ix_notes_user_folder_title ON notes (user_id, folder_id, lower(title)) NULLS NOT DISTINCT;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP INDEX IF EXISTS ix_notes_user_folder_title;");
        migrationBuilder.Sql("DROP INDEX IF EXISTS ix_folders_user_parent_name;");

        migrationBuilder.DropTable(
            name: "image_contents");

        migrationBuilder.DropTable(
            name: "images");

        migrationBuilder.DropTable(
            name: "journal_entries");

        migrationBuilder.DropTable(
            name: "notes");

        migrationBuilder.DropTable(
            name: "folders");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
    }
}
