using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;
using FlowDesk.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Persistence;

public sealed class FlowDeskDbContext(DbContextOptions<FlowDeskDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RequestType> RequestTypes => Set<RequestType>();

    public DbSet<Request> Requests => Set<Request>();

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);

        builder.Entity<UserApproverRole>(entity =>
        {
            entity.ToTable("UserApproverRoles", table => table.HasCheckConstraint(
                "CK_UserApproverRoles_ApproverRole", WorkflowConfiguration.IsOneOf<ApproverRole>("ApproverRole")));
            entity.HasKey(r => new { r.UserId, r.ApproverRole });
            entity.Property(r => r.ApproverRole).HasConversion<string>().HasMaxLength(50);
            entity.HasOne<AppUser>()
                .WithMany(u => u.ApproverRoles)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.ConfigureWorkflow();
    }
}
