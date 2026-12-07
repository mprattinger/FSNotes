using FSNotes.Core.Common.Abstractions;
using FSNotes.Core.Features.Folders.Domain;
using FSNotes.Core.Features.Notes.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;

namespace FSNotes.Web.Infrastructure.Persistence.Configurations;

public class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public const string SearchVector = "SearchVector";

    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.Property(n => n.Title).IsRequired().HasMaxLength(NameRules.MaxLength);
        builder.Property(n => n.Content).IsRequired();

        builder.HasOne<Folder>()
            .WithMany()
            .HasForeignKey(n => n.FolderId)
            .OnDelete(DeleteBehavior.NoAction);

        //Full-text search: generated tsvector over title + content. 'simple' because notes mix German and English.
        builder.Property<NpgsqlTsVector>(SearchVector)
            .HasComputedColumnSql("to_tsvector('simple', coalesce(title, '') || ' ' || coalesce(content, ''))", stored: true);
        builder.HasIndex(SearchVector).HasMethod("gin");

        //Substring search on the title (ILIKE '%term%') uses a trigram index
        builder.HasIndex(n => n.Title)
            .HasDatabaseName("ix_notes_title_trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops");

        //Unique (user, folder, lower(title)) NULLS NOT DISTINCT is created in the migration with SQL.
    }
}
