using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;
using FlowDesk.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowDesk.Infrastructure.Persistence;

/// <summary>Tables, constraints and indexes for templates and requests. See docs/erd.md.</summary>
internal static class WorkflowConfiguration
{
    public static void ConfigureWorkflow(this ModelBuilder builder)
    {
        builder.Entity<RequestType>(entity =>
        {
            entity.ToTable("RequestTypes");
            entity.Property(t => t.Id).ValueGeneratedNever();
            entity.Property(t => t.Name).HasMaxLength(RequestType.MaxNameLength);
            entity.HasIndex(t => t.Name).IsUnique();
            entity.Property(t => t.RowVersion).IsRowVersion();
            entity.Ignore(t => t.CurrentVersion);
            entity.HasMany(t => t.Versions).WithOne().HasForeignKey(v => v.RequestTypeId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkflowVersion>(entity =>
        {
            entity.ToTable("WorkflowVersions", table =>
            {
                table.HasCheckConstraint("CK_WorkflowVersions_DueHours", "[DueHours] > 0");
                table.HasCheckConstraint("CK_WorkflowVersions_FormSchemaJson", "ISJSON([FormSchemaJson]) = 1");
            });
            entity.Property(v => v.Id).ValueGeneratedNever();
            entity.HasIndex(v => new { v.RequestTypeId, v.Version }).IsUnique();
            entity.Ignore(v => v.Form);
            entity.Ignore(v => v.FirstStep);
            entity.HasMany(v => v.Steps).WithOne().HasForeignKey(s => s.VersionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkflowStep>(entity =>
        {
            entity.ToTable("WorkflowSteps", table =>
            {
                table.HasCheckConstraint("CK_WorkflowSteps_Sequence", "[Sequence] > 0");
                table.HasCheckConstraint("CK_WorkflowSteps_ApproverRole", IsOneOf<ApproverRole>("ApproverRole"));
            });
            entity.Property(s => s.Id).ValueGeneratedNever();
            entity.HasIndex(s => new { s.VersionId, s.Sequence }).IsUnique();
            StoreAsText(entity.Property(s => s.ApproverRole));
        });

        builder.Entity<Request>(entity =>
        {
            entity.ToTable("Requests", table =>
            {
                table.HasCheckConstraint("CK_Requests_Status", IsOneOf<RequestStatus>("Status"));
                table.HasCheckConstraint("CK_Requests_Priority", IsOneOf<Priority>("Priority"));
                table.HasCheckConstraint("CK_Requests_PayloadJson", "ISJSON([PayloadJson]) = 1");
            });
            entity.Property(r => r.Id).ValueGeneratedNever();
            entity.Property(r => r.Number).UseIdentityColumn(seed: 1001);
            entity.HasIndex(r => r.Number).IsUnique();
            StoreAsText(entity.Property(r => r.Status));
            StoreAsText(entity.Property(r => r.Priority));
            entity.Property(r => r.RowVersion).IsRowVersion();
            entity.Ignore(r => r.CurrentStep);
            entity.Ignore(r => r.Payload);

            entity.HasOne(r => r.Type).WithMany().HasForeignKey(r => r.TypeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Version).WithMany().HasForeignKey(r => r.VersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(r => r.RequesterId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(r => r.AssigneeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(r => r.Approvals).WithOne().HasForeignKey(a => a.RequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(r => r.Activities).WithOne().HasForeignKey(a => a.RequestId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => new { r.RequesterId, r.CreatedAt });
            entity.HasIndex(r => new { r.AssigneeId, r.Status });
            entity.HasIndex(r => new { r.Status, r.DueAt });
            entity.HasIndex(r => new { r.CreatedAt, r.Number }).IncludeProperties(r => new { r.Status, r.DueAt, r.TypeId });
            entity.HasIndex(r => r.CurrentStepSequence)
                .IncludeProperties(r => new { r.VersionId, r.RequesterId })
                .HasFilter("[CurrentStepSequence] IS NOT NULL");
        });

        builder.Entity<Approval>(entity =>
        {
            entity.ToTable("Approvals", table =>
            {
                table.HasCheckConstraint("CK_Approvals_Decision", IsOneOf<Decision>("Decision"));
                table.HasCheckConstraint("CK_Approvals_RejectionReason", "[Decision] <> 'Rejected' OR [Comment] IS NOT NULL");
            });
            entity.Property(a => a.Id).ValueGeneratedNever();
            entity.HasIndex(a => new { a.RequestId, a.StepId }).IsUnique();
            entity.HasIndex(a => new { a.ActorId, a.RequestId });
            StoreAsText(entity.Property(a => a.Decision));
            entity.Property(a => a.Comment).HasMaxLength(1000);
            entity.HasOne<WorkflowStep>().WithMany().HasForeignKey(a => a.StepId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(a => a.ActorId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Activity>(entity =>
        {
            entity.ToTable("Activities");
            entity.Property(a => a.Id).ValueGeneratedNever();
            entity.HasIndex(a => new { a.RequestId, a.Sequence }).IsUnique();
            StoreAsText(entity.Property(a => a.Action));
            StoreAsText(entity.Property(a => a.FromStatus));
            StoreAsText(entity.Property(a => a.ToStatus));
            entity.HasOne<AppUser>().WithMany().HasForeignKey(a => a.ActorId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.Property(n => n.Id).ValueGeneratedNever();
            entity.Property(n => n.Message).HasMaxLength(300);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Request>().WithMany().HasForeignKey(n => n.RequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(n => new { n.UserId, n.ReadAt });
        });
    }

    public static string IsOneOf<TEnum>(string column)
        where TEnum : struct, Enum =>
        $"[{column}] IN ({string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"))})";

    private static void StoreAsText<TProperty>(PropertyBuilder<TProperty> property) =>
        property.HasConversion<string>().HasMaxLength(50);
}
