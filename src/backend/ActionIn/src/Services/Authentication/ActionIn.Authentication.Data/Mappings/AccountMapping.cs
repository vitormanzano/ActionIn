using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionIn.Authentication.Data.Mappings;

public class AccountMapping : IEntityTypeConfiguration<Account>
{
    public const string EmailIndex = "ix_accounts_email";
    public const string UsernameIndex = "ix_accounts_username";

    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id");

        builder.Property(a => a.Username)
            .HasConversion(
                u => u.Text,
                text => Username.Rehydrate(text))
            .HasColumnName("username")
            .HasMaxLength(Username.MaxLength);

        builder.HasIndex(a => a.Username)
            .IsUnique()
            .HasDatabaseName(UsernameIndex);

        builder.Property(a => a.Email)
            .HasConversion(
                e => e.Address,
                address => Email.Rehydrate(address))
            .HasColumnName("email")
            .HasMaxLength(Email.MaxLength);

        builder.HasIndex(a => a.Email)
            .IsUnique()
            .HasDatabaseName(EmailIndex);

        builder.Property(a => a.Password)
            .HasConversion(
                p => p.Hash,
                hash => Password.FromHash(hash))
            .HasColumnName("password")
            .HasMaxLength(Password.HashMaxLength);

        builder.Ignore(u => u.DomainEvents);
    }
}
