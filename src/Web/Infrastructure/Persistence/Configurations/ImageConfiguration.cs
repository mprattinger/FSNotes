using FSNotes.Core.Features.Images.Domain;
using FSNotes.Core.Features.Notes.Domain;
using FSNotes.Web.Features.Images.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSNotes.Web.Infrastructure.Persistence.Configurations;

public class ImageConfiguration : IEntityTypeConfiguration<Image>
{
    public void Configure(EntityTypeBuilder<Image> builder)
    {
        builder.Property(i => i.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(i => i.StorageKey).IsRequired().HasMaxLength(200);
        builder.HasIndex(i => i.StorageKey).IsUnique();

        builder.HasOne<Note>()
            .WithMany()
            .HasForeignKey(i => i.NoteId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class ImageContentConfiguration : IEntityTypeConfiguration<ImageContent>
{
    public void Configure(EntityTypeBuilder<ImageContent> builder)
    {
        builder.HasKey(c => c.StorageKey);
        builder.Property(c => c.StorageKey).HasMaxLength(200);
        builder.Property(c => c.Data).IsRequired();
    }
}
