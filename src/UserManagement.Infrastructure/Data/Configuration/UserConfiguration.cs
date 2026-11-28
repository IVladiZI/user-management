using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UserManagement.Domain.Entities;
using UserManagement.Domain.Enums;

namespace UserManagement.Infrastructure.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.FirstName)
            .IsRequired();
        builder.Property(u => u.LastName)
            .IsRequired();
        builder.Property(u => u.SecondLastName)
            .IsRequired();

        // Mapear Email como columna simple
        builder.OwnsOne(u => u.Email, e =>
        {
            e.Property(em => em.Value).HasColumnName("Email");
        });

        // Mapear Document como columna simple
        builder.OwnsOne(u => u.Document, e =>
        {
            e.Property(em => em.NumberDocument).HasColumnName("NumberDocument");
        });
        builder.Property(u => u.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(UserStatus.Active)
            .IsRequired();

        builder.Property(u => u.CreatedAt)
            .IsRequired();

        builder.Property(u => u.UpdatedAt)
            .IsRequired(false);

        // Conserva aquí los mapeos actuales de:
        // FullName, Email, Document, BirthDate, etc.
    }
}