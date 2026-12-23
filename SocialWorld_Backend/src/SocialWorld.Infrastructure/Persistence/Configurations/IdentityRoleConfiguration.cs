using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Domain.Accounts;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class IdentityRoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> role)
    {
        role.Property(x => x.Name).HasMaxLength(256).IsRequired();
        role.Property(x => x.NormalizedName).HasMaxLength(256).IsRequired();
        role.HasIndex(x => x.NormalizedName).HasDatabaseName("RoleNameIndex")
            .IsUnique().HasFilter(null);
        role.ToTable("AspNetRoles", table =>
        {
            table.HasCheckConstraint("CK_AspNetRoles_Name", "LEN(LTRIM(RTRIM([Name]))) > 0");
            table.HasCheckConstraint("CK_AspNetRoles_NormalizedName", "LEN(LTRIM(RTRIM([NormalizedName]))) > 0");
        });
        role.HasData(
            Seed("8b5bf53c-55fb-4a02-a3b9-c8d0a1daebd1", SystemRoles.User, "socialworld-role-user-v1"),
            Seed("c4d7d2f2-6c82-48b6-bb4c-9a0c20f3f822", SystemRoles.Moderator, "socialworld-role-moderator-v1"),
            Seed("eab95e8d-f1d4-4705-9d65-caf46ed949c4", SystemRoles.Admin, "socialworld-role-admin-v1"));
    }

    private static IdentityRole<Guid> Seed(string id, string name, string stamp)
        => new() { Id = Guid.Parse(id), Name = name, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = stamp };
}
