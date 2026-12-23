using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Core.DomainObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionIn.Authentication.Data.Mappings;

public sealed class RefreshTokenMapping : IEntityTypeConfiguration<RefreshToken>
{
    public const string HashIndex = "ix_refresh_tokens_hash";
    public const string FamilyIdIndex = "ix_refresh_tokens_family_id";
    public const string AccountIdIndex = "ix_refresh_tokens_account_id";

    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasColumnName("id");

        builder.Property(r => r.Hash)
            .HasColumnName("hash")
            .HasMaxLength(RefreshToken.HashLength)
            .IsFixedLength();

        builder.HasIndex(r => r.Hash)
            .IsUnique()
            .HasDatabaseName(HashIndex);

        builder.Property(r => r.AccountId)
            .HasConversion(
                a => a.Value,
                value => UserId.Create(value))
            .HasColumnName("account_id");

        builder.HasIndex(r => r.AccountId)
            .HasDatabaseName(AccountIdIndex);

        builder.Property(r => r.FamilyId)
            .HasColumnName("family_id");

        builder.HasIndex(r => r.FamilyId)
            .HasDatabaseName(FamilyIdIndex);

        builder.Property(r => r.ExpiresAt)
            .HasColumnName("expires_at");

        builder.Property(r => r.RevokedAt)
            .HasColumnName("revoked_at");

        builder.Ignore(r => r.DomainEvents);
    }
}


