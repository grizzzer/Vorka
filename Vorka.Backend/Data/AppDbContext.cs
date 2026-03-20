using Microsoft.EntityFrameworkCore;
using Vorka.Shared.Models;

namespace Vorka.Backend.Data;

/// <summary>
/// Основной контекст базы данных PostgreSQL
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<VorkaTask> Tasks => Set<VorkaTask>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    public DbSet<TaskAttachment> TaskAttachments => Set<TaskAttachment>();
    public DbSet<TimeTrack> TimeTracks => Set<TimeTrack>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<SyncOperation> SyncOperations => Set<SyncOperation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // === Company ===
        modelBuilder.Entity<Company>(e =>
        {
            e.HasKey(c => c.Id);
            e.HasIndex(c => c.Name);
            e.Property(c => c.Name).HasMaxLength(200).IsRequired();
        });

        // === User ===
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => new { u.CompanyId, u.Id });
            e.Property(u => u.Email).HasMaxLength(255).IsRequired();
            e.Property(u => u.FullName).HasMaxLength(200).IsRequired();
            e.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            e.Ignore(u => u.Age); // вычисляемое поле

            e.HasOne(u => u.Company)
                .WithMany(c => c.Users)
                .HasForeignKey(u => u.CompanyId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(u => u.Team)
                .WithMany(t => t.Members)
                .HasForeignKey(u => u.TeamId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // === Team ===
        modelBuilder.Entity<Team>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.CompanyId);
            e.Property(t => t.Name).HasMaxLength(200).IsRequired();

            e.HasOne(t => t.Company)
                .WithMany(c => c.Teams)
                .HasForeignKey(t => t.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(t => t.Leader)
                .WithMany()
                .HasForeignKey(t => t.LeaderId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // === Project ===
        modelBuilder.Entity<Project>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.CompanyId);
            e.Property(p => p.Name).HasMaxLength(300).IsRequired();
            e.Ignore(p => p.EstimatedTimeRemaining);

            e.HasOne(p => p.Company)
                .WithMany(c => c.Projects)
                .HasForeignKey(p => p.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(p => p.Manager)
                .WithMany()
                .HasForeignKey(p => p.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // === VorkaTask ===
        modelBuilder.Entity<VorkaTask>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => new { t.Status, t.Deadline });
            e.HasIndex(t => t.ProjectId);
            e.HasIndex(t => t.AssignedToId);
            e.Property(t => t.Title).HasMaxLength(500).IsRequired();

            e.HasOne(t => t.Project)
                .WithMany(p => p.Tasks)
                .HasForeignKey(t => t.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(t => t.AssignedTo)
                .WithMany(u => u.AssignedTasks)
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(t => t.Team)
                .WithMany(tm => tm.Tasks)
                .HasForeignKey(t => t.TeamId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(t => t.ParentTask)
                .WithMany(t => t.SubTasks)
                .HasForeignKey(t => t.ParentTaskId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // === TaskComment ===
        modelBuilder.Entity<TaskComment>(e =>
        {
            e.HasKey(c => c.Id);
            e.HasOne(c => c.Task).WithMany(t => t.Comments)
                .HasForeignKey(c => c.TaskId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Author).WithMany(u => u.Comments)
                .HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Cascade);
        });

        // === TaskAttachment ===
        modelBuilder.Entity<TaskAttachment>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.FileName).HasMaxLength(500);
            e.HasOne(a => a.Task).WithMany(t => t.Attachments)
                .HasForeignKey(a => a.TaskId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Comment).WithMany(c => c.Attachments)
                .HasForeignKey(a => a.CommentId).OnDelete(DeleteBehavior.Cascade);
        });

        // === TimeTrack ===
        modelBuilder.Entity<TimeTrack>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => new { t.UserId, t.StartTime });
            e.Ignore(t => t.DurationMinutes);

            e.HasOne(t => t.User).WithMany(u => u.TimeTracks)
                .HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.Task).WithMany(ta => ta.TimeTracks)
                .HasForeignKey(t => t.TaskId).OnDelete(DeleteBehavior.Cascade);
        });

        // === Notification ===
        modelBuilder.Entity<Notification>(e =>
        {
            e.HasKey(n => n.Id);
            e.HasIndex(n => new { n.UserId, n.IsRead });
            e.HasOne(n => n.User).WithMany()
                .HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // === Invitation ===
        modelBuilder.Entity<Invitation>(e =>
        {
            e.HasKey(i => i.Id);
            e.HasIndex(i => i.Token).IsUnique();
            e.HasOne(i => i.Company).WithMany()
                .HasForeignKey(i => i.CompanyId).OnDelete(DeleteBehavior.Cascade);
        });

        // === SyncOperation ===
        modelBuilder.Entity<SyncOperation>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => new { s.UserId, s.CreatedAt });
            e.HasIndex(s => s.DeviceId);
        });
    }
}
