using Babelsubs.Application.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Babelsubs.Infrastucture.Db.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.ObjectId)
            .HasColumnName("object_id")
            .IsRequired();
     
        builder.Property(x => x.TenantId)
            .HasColumnName("tenant_id")
            .IsRequired();
        
        builder.Property(x => x.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(200);

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.TenantId,
            x.ObjectId
        }).IsUnique();
    }
}