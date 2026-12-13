using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shortify.DAL.Entities;

namespace Shortify.DAL.Configurations;

internal sealed class ShortLinkConfiguration : IEntityTypeConfiguration<ShortLink>
{
    public void Configure(EntityTypeBuilder<ShortLink> builder)
    {
        builder.ToTable("ShortLinks");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.OriginalUrl).IsRequired().HasMaxLength(2048);
        builder.Property(link => link.Title).HasMaxLength(150);

        // Base62 treats uppercase and lowercase letters as different codes.
        builder.Property(link => link.ShortCode).IsRequired().HasMaxLength(30)
            .IsUnicode(false).UseCollation("Latin1_General_100_BIN2");
        builder.HasIndex(link => link.ShortCode).IsUnique();
        builder.HasOne<IdentityUser>().WithMany().HasForeignKey(link => link.UserId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(link => new { link.UserId, link.CreatedAt, link.Id });

        builder.Property(link => link.IsCustomAlias).HasDefaultValue(false);
        builder.Property(link => link.IsActive).HasDefaultValue(true);
        builder.Property(link => link.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}
