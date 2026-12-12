using System.Text;
using DotTeach.Domain.Entities;
using DotTeach.Infrastructure.Persistence;
using DotTeach.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Tests;

public class LocalFileStorageServiceTests
{
    [Fact]
    public async Task SaveAsync_CreatesGuidFileUnderFolderAndReturnsRelativeUrl()
    {
        var webRoot = CreateTempDirectory();
        try
        {
            var service = new LocalFileStorageService(webRoot);
            await using var content = new MemoryStream(Encoding.UTF8.GetBytes("test content"));

            var relativeUrl = await service.SaveAsync(content, ".PNG", "courses");

            Assert.StartsWith("/uploads/courses/", relativeUrl);
            var fileName = Path.GetFileName(relativeUrl);
            Assert.True(Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _));
            Assert.EndsWith(".png", relativeUrl);

            var fullPath = Path.Combine(webRoot, "uploads", "courses", fileName);
            Assert.True(File.Exists(fullPath));
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteAsync_BlocksPathTraversalOutsideUploads()
    {
        var webRoot = CreateTempDirectory();
        try
        {
            var outsideFile = Path.Combine(webRoot, "appsettings.json");
            await File.WriteAllTextAsync(outsideFile, "must remain");
            var service = new LocalFileStorageService(webRoot);

            await service.DeleteAsync("/uploads/../../appsettings.json");

            Assert.True(File.Exists(outsideFile));
            Assert.Equal("must remain", await File.ReadAllTextAsync(outsideFile));
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }

    private static string CreateTempDirectory()
        => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "DotTeach.Tests-" + Guid.NewGuid().ToString("N"))).FullName;
}

public class AppDbContextTests
{
    [Fact]
    public async Task Users_GlobalQueryFilterExcludesSoftDeletedUnlessIgnored()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"QueryFilter-{Guid.NewGuid():N}")
            .Options;
        await using var context = new AppDbContext(options);

        context.Students.AddRange(
            new Student { UserID = 1, FullName = "Visible", Email = "visible@example.com" },
            new Student { UserID = 2, FullName = "Deleted", Email = "deleted@example.com", IsSoftDeleted = true });
        await context.SaveChangesAsync();

        var visibleUsers = await context.Users.ToListAsync();
        Assert.Single(visibleUsers);
        Assert.Equal("visible@example.com", Assert.Single(visibleUsers).Email);

        var allUsers = await context.Users.IgnoreQueryFilters().ToListAsync();
        Assert.Equal(2, allUsers.Count);
        Assert.Contains(allUsers, user => user.IsSoftDeleted);
    }
}
