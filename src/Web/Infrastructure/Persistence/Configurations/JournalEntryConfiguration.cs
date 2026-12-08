using FSNotes.Core.Features.Journal.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSNotes.Web.Infrastructure.Persistence.Configurations;

public class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.Property(e => e.Text).IsRequired();
        builder.HasIndex(e => new { e.UserId, e.CreatedAt }).IsDescending(false, true);
    }
}
