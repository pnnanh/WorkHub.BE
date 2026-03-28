using AuditLog.Domain.Aggregates;
using FluentAssertions;
using SharedKernel.Domain.Enums;

namespace UnitTests.AuditLog;

public class AuditLogEntryTests
{
    [Fact(DisplayName = "AUDIT-P0-01 Audit log creation should require valid user id")]
    public void Create_ShouldFail_WhenUserIdIsEmpty()
    {
        var result = AuditLogEntry.Create(
            userId: Guid.Empty,
            userEmail: "admin@workhub.local",
            action: AuditAction.Create,
            entityType: "Task",
            entityId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("AuditLog.InvalidUserId");
    }

    [Fact(DisplayName = "AUDIT-P0-01 Audit log creation should require user email")]
    public void Create_ShouldFail_WhenUserEmailMissing()
    {
        var result = AuditLogEntry.Create(
            userId: Guid.NewGuid(),
            userEmail: string.Empty,
            action: AuditAction.Create,
            entityType: "Task",
            entityId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("AuditLog.UserEmailRequired");
    }

    [Fact(DisplayName = "AUDIT-P0-01 Audit log creation should require entity type")]
    public void Create_ShouldFail_WhenEntityTypeIsMissing()
    {
        var result = AuditLogEntry.Create(
            userId: Guid.NewGuid(),
            userEmail: "admin@workhub.local",
            action: AuditAction.Update,
            entityType: string.Empty,
            entityId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("AuditLog.EntityTypeRequired");
    }

    [Fact(DisplayName = "AUDIT-P0-01 Audit log creation should require valid entity id")]
    public void Create_ShouldFail_WhenEntityIdIsEmpty()
    {
        var result = AuditLogEntry.Create(
            userId: Guid.NewGuid(),
            userEmail: "admin@workhub.local",
            action: AuditAction.Update,
            entityType: "Task",
            entityId: Guid.Empty,
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("AuditLog.InvalidEntityId");
    }

    [Fact(DisplayName = "AUDIT-P0-01 Audit log creation should set timestamp")]
    public void Create_ShouldSucceed_WhenInputIsValid()
    {
        var result = AuditLogEntry.Create(
            userId: Guid.NewGuid(),
            userEmail: "admin@workhub.local",
            action: AuditAction.Update,
            entityType: "Organization",
            entityId: Guid.NewGuid(),
            oldValues: "{\"name\":\"Old\"}",
            newValues: "{\"name\":\"New\"}",
            utcNow: DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
}
