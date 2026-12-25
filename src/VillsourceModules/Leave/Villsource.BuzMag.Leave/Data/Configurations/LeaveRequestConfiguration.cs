using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeaveRequests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.RequestNo)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.EmployeeRefId, x.Status, x.StartDate, x.EndDate });

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.EmployeeRefId).HasMaxLength(LeaveRules.MaxRefIdLength).IsRequired();
        builder.Property(x => x.RequestNo).HasMaxLength(LeaveRules.MaxRequestNoLength).IsRequired();
        builder.Property(x => x.Portion)
            .HasConversion(v => v.Key, v => LeaveDayPortion.FromKey(v))
            .HasMaxLength(LeaveRules.MaxEnumKeyLength)
            .IsRequired();
        builder.Property(x => x.UnitType)
            .HasConversion(v => v.Key, v => LeaveUnitType.FromKey(v))
            .HasMaxLength(LeaveRules.MaxEnumKeyLength)
            .IsRequired();
        builder.Property(x => x.Status)
            .HasConversion(v => v.Key, v => LeaveRequestStatus.FromKey(v))
            .HasMaxLength(LeaveRules.MaxEnumKeyLength)
            .IsRequired();
        builder.Property(x => x.RequestedHoursPerDay).HasPrecision(10, 4);
        builder.Property(x => x.TotalUnits).HasPrecision(10, 4);
        builder.Property(x => x.Reason).HasMaxLength(LeaveRules.MaxReasonLength);
        builder.Property(x => x.CurrentWorkflowInstanceId).HasMaxLength(LeaveRules.MaxWorkflowInstanceIdLength);
        builder.Property(x => x.ExternalWorkflowStatus).HasMaxLength(LeaveRules.MaxExternalWorkflowStatusLength);

        var attachmentComparer = new ValueComparer<List<string>>(
            (left, right) => ReferenceEquals(left, right) || (left != null && right != null && left.SequenceEqual(right, StringComparer.Ordinal)),
            value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, StringComparer.Ordinal.GetHashCode(item))),
            value => value.ToList());

        builder.Property(x => x.AttachmentRefs)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrWhiteSpace(v)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
            .Metadata.SetValueComparer(attachmentComparer);

        builder.HasMany(x => x.Days)
            .WithOne()
            .HasForeignKey(x => x.LeaveRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Days).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
