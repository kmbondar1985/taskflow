using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<AdGroup> AdGroups => Set<AdGroup>();
    public DbSet<UserAdGroup> UserAdGroups => Set<UserAdGroup>();
    public DbSet<Space> Spaces => Set<Space>();
    public DbSet<SpaceMember> SpaceMembers => Set<SpaceMember>();
    public DbSet<WorkflowStatus> WorkflowStatuses => Set<WorkflowStatus>();
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();
    public DbSet<WorkItemAssignee> WorkItemAssignees => Set<WorkItemAssignee>();
    public DbSet<WorkItemComment> WorkItemComments => Set<WorkItemComment>();
    public DbSet<WorkItemAttachment> WorkItemAttachments => Set<WorkItemAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Users & AD Groups
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(x => x.AdSid).IsUnique();
            e.HasIndex(x => x.Username).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.AdSid).HasMaxLength(128);
            e.Property(x => x.Username).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(255);
            e.Property(x => x.DisplayName).HasMaxLength(200);
        });

        modelBuilder.Entity<AdGroup>(e =>
        {
            e.HasIndex(x => x.AdSid).IsUnique();
            e.Property(x => x.AdSid).HasMaxLength(128);
            e.Property(x => x.Name).HasMaxLength(200);
        });

        modelBuilder.Entity<UserAdGroup>(e =>
        {
            e.HasKey(x => new { x.UserId, x.AdGroupId });
        });

        // Spaces & Members
        modelBuilder.Entity<Space>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SpaceMember>(e =>
        {
            e.ToTable(t => t.HasCheckConstraint(
                "ck_space_members_single_subject",
                "(user_id IS NOT NULL AND ad_group_id IS NULL) OR (user_id IS NULL AND ad_group_id IS NOT NULL)"
            ));
        });

        modelBuilder.Entity<WorkflowStatus>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Color).HasMaxLength(16);
        });

        // WorkItems (Wrike hierarchy)
        modelBuilder.Entity<WorkItem>(e =>
        {
            e.Property(x => x.Code).UseIdentityAlwaysColumn();
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => new { x.SpaceId, x.ParentId }).HasFilter("is_deleted = false");

            e.Property(x => x.Title).HasMaxLength(300);
            e.Property(x => x.CustomFieldsJson).HasColumnName("custom_fields").HasColumnType("jsonb");

            e.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Status)
                .WithMany()
                .HasForeignKey(x => x.StatusId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Author)
                .WithMany()
                .HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkItemAssignee>(e =>
        {
            e.HasKey(x => new { x.WorkItemId, x.UserId });
        });

        modelBuilder.Entity<WorkItemComment>(e =>
        {
            e.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkItemAttachment>(e =>
        {
            e.Property(x => x.OriginalFileName).HasMaxLength(255);
            e.Property(x => x.StoragePath).HasMaxLength(500);
            e.Property(x => x.ContentType).HasMaxLength(120);
            e.HasOne(x => x.UploadedBy).WithMany().HasForeignKey(x => x.UploadedById).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
