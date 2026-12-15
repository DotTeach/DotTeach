using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Infrastructure.Persistence;
using DotTeach.Infrastructure.Persistence.Repositories;
using DotTeach.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Tests;

public class AdminModerationServiceTests
{
    [Fact]
    public async Task SetBlockedAsync_BlocksAndUnblocksUserAndCreatesAuditLogs()
    {
        await using var context = CreateContext();
        var admin = new Admin { UserID = 1, FullName = "Admin", Email = "admin@example.com", UserRole = UserRole.Admin };
        var target = new Student { UserID = 2, FullName = "Target", Email = "target@example.com", UserRole = UserRole.Student };
        context.Admins.Add(admin);
        context.Students.Add(target);
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork(context);
        var service = new AdminModerationService(uow);

        var blockOutcome = await service.SetBlockedAsync(admin.UserID, target.UserID, true, "192.0.2.10");
        Assert.Equal(BlockUserOutcome.Success, blockOutcome);
        Assert.True(target.IsBlocked);

        var blockLog = Assert.Single(context.AuditLogs);
        Assert.Equal(admin.UserID, blockLog.UserID);
        Assert.Equal(target.UserID, blockLog.TargetEntityId);
        Assert.Equal("192.0.2.10", blockLog.IPAddress);

        var unblockOutcome = await service.SetBlockedAsync(admin.UserID, target.UserID, false, "198.51.100.20");
        Assert.Equal(BlockUserOutcome.Success, unblockOutcome);
        Assert.False(target.IsBlocked);

        Assert.Equal(2, context.AuditLogs.Count());
        Assert.Contains(context.AuditLogs, log => log.IPAddress == "198.51.100.20" && log.UserID == admin.UserID);
    }

    [Fact]
    public async Task SetBlockedAsync_RejectsSelfBlocking()
    {
        await using var context = CreateContext();
        using var uow = new UnitOfWork(context);
        var service = new AdminModerationService(uow);

        var outcome = await service.SetBlockedAsync(7, 7, true, "127.0.0.1");

        Assert.Equal(BlockUserOutcome.CannotBlockSelf, outcome);
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.SuperAdmin)]
    public async Task SetBlockedAsync_RejectsAdminTargets(UserRole role)
    {
        await using var context = CreateContext();
        var target = role == UserRole.Admin
            ? new Admin { UserID = 5, FullName = "Target", Email = "target@example.com", UserRole = role }
            : new Admin { UserID = 5, FullName = "Target", Email = "target@example.com", UserRole = role };
        context.Users.Add(target);
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork(context);
        var service = new AdminModerationService(uow);

        var outcome = await service.SetBlockedAsync(1, target.UserID, true, "127.0.0.1");

        Assert.Equal(BlockUserOutcome.CannotBlockAdmin, outcome);
        Assert.Empty(context.AuditLogs);
    }

    [Fact]
    public async Task SetBlockedAsync_RejectsMissingUser()
    {
        await using var context = CreateContext();
        using var uow = new UnitOfWork(context);
        var service = new AdminModerationService(uow);

        var outcome = await service.SetBlockedAsync(1, 999, true, "127.0.0.1");

        Assert.Equal(BlockUserOutcome.NotFound, outcome);
    }

    [Fact]
    public async Task GetAuditLogsAsync_ClampsPaginationAndFiltersByAdminId()
    {
        await using var context = CreateContext();
        var adminOne = new Admin { UserID = 1, FullName = "Admin One", Email = "one@example.com", UserRole = UserRole.Admin };
        var adminTwo = new Admin { UserID = 2, FullName = "Admin Two", Email = "two@example.com", UserRole = UserRole.Admin };
        context.Admins.AddRange(adminOne, adminTwo);
        context.AuditLogs.AddRange(
            new AuditLog { UserID = adminOne.UserID, Admin = adminOne, ActionDescription = "First", TargetEntityType = nameof(User), TargetEntityId = 10, IPAddress = "127.0.0.1", CreatedAt = DateTime.UtcNow.AddMinutes(-2) },
            new AuditLog { UserID = adminOne.UserID, Admin = adminOne, ActionDescription = "Second", TargetEntityType = nameof(User), TargetEntityId = 11, IPAddress = "127.0.0.2", CreatedAt = DateTime.UtcNow.AddMinutes(-1) },
            new AuditLog { UserID = adminTwo.UserID, Admin = adminTwo, ActionDescription = "Other", TargetEntityType = nameof(User), TargetEntityId = 12, IPAddress = "127.0.0.3", CreatedAt = DateTime.UtcNow });
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork(context);
        var service = new AdminModerationService(uow);

        var clampedMinimum = await service.GetAuditLogsAsync(0, 0, null);
        Assert.Equal(1, clampedMinimum.Page);
        Assert.Equal(1, clampedMinimum.PageSize);

        var clampedMaximum = await service.GetAuditLogsAsync(-5, 999, adminOne.UserID);
        Assert.Equal(1, clampedMaximum.Page);
        Assert.Equal(100, clampedMaximum.PageSize);
        Assert.Equal(2, clampedMaximum.TotalCount);
        Assert.All(clampedMaximum.Items, item => Assert.Equal(adminOne.UserID, item.AdminID));
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AdminModeration-{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }
}
