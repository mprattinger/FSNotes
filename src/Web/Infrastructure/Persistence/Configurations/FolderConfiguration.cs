using FSNotes.Core.Common.Abstractions;
using FSNotes.Core.Features.Folders.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSNotes.Web.Infrastructure.Persistence.Configurations;

public class FolderConfiguration : IEntityTypeConfiguration<Folder>
{
    public void Configure(EntityTypeBuilder<Folder> builder)
    {
        builder.Property(f => f.Name).IsRequired().HasMaxLength(NameRules.MaxLength);

        //NO ACTION (checked at the end of the statement): a folder with children cannot be deleted,
        //but a whole subtree can be deleted in one statement.
        builder.HasOne<Folder>()
            .WithMany()
            .HasForeignKey(f => f.ParentId)
            .OnDelete(DeleteBehavior.NoAction);

        //Unique (user, parent, lower(name)) NULLS NOT DISTINCT is created in the migration with SQL,
        //EF cannot express an index on lower(name).
    }
}
