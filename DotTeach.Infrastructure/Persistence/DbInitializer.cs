using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotTeach.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services, bool isDevelopment, CancellationToken ct = default)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        await db.Database.MigrateAsync(ct);

        await SeedAdminAsync(db, config, logger, isDevelopment, ct);
        await SeedCategoriesAsync(db, logger, ct);
        await SeedBadgesAsync(db, logger, ct);
    }

    private static async Task SeedAdminAsync(AppDbContext db, IConfiguration config, ILogger logger, bool isDevelopment, CancellationToken ct)
    {
        var email = (config["SeedAdmin:Email"] ?? "admin@dotteach.com").Trim().ToLowerInvariant();
        var password = config["SeedAdmin:Password"];

        if (await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email, ct))
            return;

        if (string.IsNullOrWhiteSpace(password))
        {
            if (!isDevelopment)
            {
                logger.LogWarning("SeedAdmin:Password is not configured; default admin was NOT created.");
                return;
            }
            password = "Admin@12345";
        }

        db.Admins.Add(new Admin
        {
            FullName = config["SeedAdmin:FullName"] ?? "System Admin",
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            UserRole = UserRole.Admin,
            Department = "Administration",
            AdminLevel = "Full"
        });
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Default admin created: {Email}", email);
    }

    private static readonly (string Name, string Slug, (string Name, string Slug)[] Children)[] CategorySeed =
    {
        ("Development", "development", new[]
        {
            ("Web Development", "web-development"),
            ("Mobile Development", "mobile-development"),
            ("Programming Languages", "programming-languages"),
            ("Game Development", "game-development")
        }),
        ("Data & AI", "data-ai", new[]
        {
            ("Data Science", "data-science"),
            ("Machine Learning", "machine-learning"),
            ("Databases", "databases")
        }),
        ("IT & Software", "it-software", new[]
        {
            ("Cybersecurity", "cybersecurity"),
            ("Networking", "networking"),
            ("Cloud & DevOps", "cloud-devops")
        }),
        ("Design", "design", new[]
        {
            ("UI/UX Design", "ui-ux-design"),
            ("Graphic Design", "graphic-design")
        }),
        ("Business", "business", new[]
        {
            ("Entrepreneurship", "entrepreneurship"),
            ("Project Management", "project-management"),
            ("Marketing", "marketing")
        }),
        ("Personal Development", "personal-development", new[]
        {
            ("Productivity", "productivity"),
            ("Communication Skills", "communication-skills")
        })
    };

    private static async Task SeedCategoriesAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var existing = await db.Categories.ToDictionaryAsync(c => c.Slug, ct);
        var added = 0;

        foreach (var (name, slug, children) in CategorySeed)
        {
            if (!existing.TryGetValue(slug, out var parent))
            {
                parent = new Category { CategoryName = name, Slug = slug };
                db.Categories.Add(parent);
                existing[slug] = parent;
                added++;
            }

            foreach (var (childName, childSlug) in children)
            {
                if (existing.ContainsKey(childSlug)) continue;

                var child = new Category { CategoryName = childName, Slug = childSlug, ParentCategory = parent };
                db.Categories.Add(child);
                existing[childSlug] = child;
                added++;
            }
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded {Count} categories", added);
        }
    }

    private static readonly (string Title, string Description, string Icon, string Criteria)[] BadgeSeed =
    {
        ("First Course Completed", "Completed your first course.", "/uploads/badges/first-course.png", "CompleteFirstCourse"),
        ("Course Collector", "Completed 5 courses.", "/uploads/badges/five-courses.png", "Complete5Courses"),
        ("Week Warrior", "Kept a 7-day learning streak.", "/uploads/badges/streak-7.png", "Streak7Days"),
        ("Unstoppable", "Kept a 30-day learning streak.", "/uploads/badges/streak-30.png", "Streak30Days"),
        ("XP Hunter", "Earned 1000 XP.", "/uploads/badges/xp-1000.png", "XP1000"),
        ("Quiz Master", "Passed your first quiz.", "/uploads/badges/quiz-passed.png", "PassFirstQuiz"),
        ("Perfectionist", "Scored 100% on a quiz.", "/uploads/badges/perfect-quiz.png", "PerfectQuizScore")
    };

    private static async Task SeedBadgesAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var existing = await db.Badges.Select(b => b.CriteriaType).ToListAsync(ct);
        var missing = BadgeSeed
            .Where(b => !existing.Contains(b.Criteria))
            .Select(b => new Badge
            {
                Title = b.Title,
                Description = b.Description,
                IconUrl = b.Icon,
                CriteriaType = b.Criteria
            })
            .ToList();

        if (missing.Count == 0) return;

        db.Badges.AddRange(missing);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded {Count} badges", missing.Count);
    }
}