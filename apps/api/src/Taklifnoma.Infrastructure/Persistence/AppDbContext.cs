using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;

namespace Taklifnoma.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    private const string Citext = "citext";
    private const string Jsonb = "jsonb";

    public DbSet<Invitation> Invitations => Set<Invitation>();

    public DbSet<InvitationVersion> InvitationVersions => Set<InvitationVersion>();

    public DbSet<InvitationGroup> InvitationGroups => Set<InvitationGroup>();

    public DbSet<Rsvp> Rsvps => Set<Rsvp>();

    public DbSet<Wish> Wishes => Set<Wish>();

    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();

    public DbSet<ReservedSlug> ReservedSlugs => Set<ReservedSlug>();

    public DbSet<SlugHistory> SlugHistory => Set<SlugHistory>();

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Every enum is stored as its name, so the database stays readable and reordering members is safe.
        configurationBuilder.Properties<Enum>()
            .HaveConversion<string>()
            .HaveMaxLength(32);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasPostgresExtension(Citext);

        ConfigureIdentity(builder);
        ConfigureInvitation(builder);
        ConfigureInvitationVersion(builder);
        ConfigureInvitationGroup(builder);
        ConfigureRsvp(builder);
        ConfigureWish(builder);
        ConfigureMediaAsset(builder);
        ConfigureReservedSlug(builder);
        ConfigureSlugHistory(builder);
        ConfigureAuditEvent(builder);
    }

    private static void ConfigureIdentity(ModelBuilder builder)
    {
        builder.Entity<AppUser>(b =>
        {
            b.ToTable("users");
            b.Property(u => u.DisplayName).HasMaxLength(AppUser.DisplayNameMaxLength);
            b.Property(u => u.Locale).HasMaxLength(16);
        });

        builder.Entity<IdentityRole<Guid>>().ToTable("roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");
    }

    private static void ConfigureInvitation(ModelBuilder builder)
    {
        builder.Entity<Invitation>(b =>
        {
            b.ToTable("invitations");
            b.HasKey(i => i.Id);
            b.Property(i => i.Slug).HasColumnType(Citext);
            b.Property(i => i.Title).HasMaxLength(200);
            b.Property(i => i.Kind).HasMaxLength(32);
            b.Property(i => i.DraftDoc).HasColumnType(Jsonb);

            // A slug is unique only among invitations that are not deleted, so a deleted slug can be reused.
            b.HasIndex(i => i.Slug).IsUnique().HasFilter("deleted_at IS NULL").HasDatabaseName("ux_invitations_slug");
            b.HasIndex(i => i.OwnerId);

            b.HasOne<AppUser>().WithMany().HasForeignKey(i => i.OwnerId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<InvitationVersion>().WithMany().HasForeignKey(i => i.PublishedVersionId).OnDelete(DeleteBehavior.SetNull);

            b.HasQueryFilter(i => i.DeletedAt == null);
        });
    }

    private static void ConfigureInvitationVersion(ModelBuilder builder)
    {
        builder.Entity<InvitationVersion>(b =>
        {
            b.ToTable("invitation_versions");
            b.HasKey(v => v.Id);
            b.Property(v => v.Doc).HasColumnType(Jsonb);

            b.HasIndex(v => new { v.InvitationId, v.CreatedAt }).IsDescending(false, true);

            b.HasOne<Invitation>().WithMany().HasForeignKey(v => v.InvitationId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<AppUser>().WithMany().HasForeignKey(v => v.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureInvitationGroup(ModelBuilder builder)
    {
        builder.Entity<InvitationGroup>(b =>
        {
            b.ToTable("invitation_groups");
            b.HasKey(g => g.Id);
            b.Property(g => g.Token).HasMaxLength(InvitationGroup.TokenLength).IsFixedLength();
            b.Property(g => g.Name).HasMaxLength(100);
            b.Property(g => g.PartIds).HasColumnType("text[]");
            b.Property(g => g.Greeting).HasColumnType(Jsonb);

            b.HasIndex(g => g.Token).IsUnique();
            b.HasIndex(g => g.InvitationId);

            b.HasOne<Invitation>().WithMany().HasForeignKey(g => g.InvitationId).OnDelete(DeleteBehavior.Cascade);

            b.HasQueryFilter(g => g.DeletedAt == null);
        });
    }

    private static void ConfigureRsvp(ModelBuilder builder)
    {
        builder.Entity<Rsvp>(b =>
        {
            b.ToTable("rsvps", t => t.HasCheckConstraint("ck_rsvps_party_size", "party_size BETWEEN 1 AND 20"));
            b.HasKey(r => r.Id);
            b.Property(r => r.Name).HasMaxLength(100);
            b.Property(r => r.Parts).HasColumnType(Jsonb);
            b.Property(r => r.Phone).HasMaxLength(20);
            b.Property(r => r.Note).HasMaxLength(1000);
            b.Property(r => r.IpHash).HasMaxLength(64);
            b.Property(r => r.EditTokenHash).HasMaxLength(64);

            b.HasIndex(r => new { r.InvitationId, r.CreatedAt });
            b.HasIndex(r => r.EditTokenHash);

            b.HasOne<Invitation>().WithMany().HasForeignKey(r => r.InvitationId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<InvitationGroup>().WithMany().HasForeignKey(r => r.GroupId).OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureWish(ModelBuilder builder)
    {
        builder.Entity<Wish>(b =>
        {
            b.ToTable("wishes");
            b.HasKey(w => w.Id);
            b.Property(w => w.Name).HasMaxLength(100);
            b.Property(w => w.Message).HasMaxLength(1000);
            b.Property(w => w.IpHash).HasMaxLength(64);

            b.HasIndex(w => new { w.InvitationId, w.Status });

            b.HasOne<Invitation>().WithMany().HasForeignKey(w => w.InvitationId).OnDelete(DeleteBehavior.Cascade);

            b.HasQueryFilter(w => w.DeletedAt == null);
        });
    }

    private static void ConfigureMediaAsset(ModelBuilder builder)
    {
        builder.Entity<MediaAsset>(b =>
        {
            b.ToTable("media_assets");
            b.HasKey(m => m.Id);
            b.Property(m => m.Mime).HasMaxLength(100);
            b.Property(m => m.Sha256).HasMaxLength(64).IsFixedLength();
            b.Property(m => m.StoragePath).HasMaxLength(400);
            b.Property(m => m.OriginalName).HasMaxLength(200);

            b.HasIndex(m => m.OwnerId);

            b.HasOne<AppUser>().WithMany().HasForeignKey(m => m.OwnerId).OnDelete(DeleteBehavior.Restrict);

            b.HasQueryFilter(m => m.DeletedAt == null);
        });
    }

    private static void ConfigureReservedSlug(ModelBuilder builder)
    {
        builder.Entity<ReservedSlug>(b =>
        {
            b.ToTable("reserved_slugs");
            b.HasKey(s => s.Slug);
            b.Property(s => s.Slug).HasColumnType(Citext);
            b.Property(s => s.Reason).HasMaxLength(200);

            b.HasData(ReservedSlugSeed.All.Select(slug => new ReservedSlug { Slug = slug, Reason = ReservedSlugSeed.Reason }));
        });
    }

    private static void ConfigureSlugHistory(ModelBuilder builder)
    {
        builder.Entity<SlugHistory>(b =>
        {
            b.ToTable("slug_history");
            b.HasKey(s => s.Id);
            b.Property(s => s.Slug).HasColumnType(Citext);

            b.HasIndex(s => s.Slug);
            b.HasIndex(s => s.InvitationId);

            b.HasOne<Invitation>().WithMany().HasForeignKey(s => s.InvitationId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureAuditEvent(ModelBuilder builder)
    {
        builder.Entity<AuditEvent>(b =>
        {
            b.ToTable("audit_events");
            b.HasKey(a => a.Id);
            b.Property(a => a.Action).HasMaxLength(100);
            b.Property(a => a.ResourceType).HasMaxLength(50);
            b.Property(a => a.ResourceId).HasMaxLength(100);
            b.Property(a => a.Outcome).HasMaxLength(20);
            b.Property(a => a.Ip).HasMaxLength(64);
            b.Property(a => a.UserAgent).HasMaxLength(300);
            b.Property(a => a.Data).HasColumnType(Jsonb);

            // No foreign key on ActorId: the audit trail must outlive the user it refers to.
            b.HasIndex(a => a.CreatedAt);
            b.HasIndex(a => a.ActorId);
        });
    }
}

/// <summary>Slugs that match application routes or system names and can never be claimed by a user.</summary>
internal static class ReservedSlugSeed
{
    public const string Reason = "Reserved for the system";

    public static readonly string[] All =
    [
        "admin", "api", "app", "www", "static", "media", "assets", "login", "logout", "signup", "register",
        "settings", "dashboard", "studio", "help", "support", "about", "privacy", "terms", "health", "status",
        "_nuxt", "favicon.ico", "robots.txt", "sitemap.xml",
    ];
}
