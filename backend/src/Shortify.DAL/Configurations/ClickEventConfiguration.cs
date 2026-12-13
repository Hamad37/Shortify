using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shortify.DAL.Entities;

namespace Shortify.DAL.Configurations;

internal sealed class ClickEventConfiguration : IEntityTypeConfiguration<ClickEvent>
{
    public void Configure(EntityTypeBuilder<ClickEvent> builder)
    {
        builder.ToTable("ClickEvents");
        builder.HasKey(click => click.Id);
        builder.Property(click => click.ClickedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(click => click.ShortLink)
            .WithMany(link => link.ClickEvents)
            .HasForeignKey(click => click.ShortLinkId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(click => new { click.ShortLinkId, click.ClickedAt });
        builder.HasIndex(click => click.ClickedAt);
    }
}
