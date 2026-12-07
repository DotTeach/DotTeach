using DotTeach.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Users (TPT Hierarchy)
    public DbSet<User> Users => Set<User>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Instructor> Instructors => Set<Instructor>();
    public DbSet<Admin> Admins => Set<Admin>();

    // Courses
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Lesson> Lessons => Set<Lesson>();

    // Commerce
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    // Learning
    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<LessonComment> LessonComments => Set<LessonComment>();

    // Gamification & Audit
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Users & TPT Inheritance
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.UserID);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasQueryFilter(u => !u.IsSoftDeleted);
        });

        modelBuilder.Entity<Student>().ToTable("Students");

        modelBuilder.Entity<Instructor>(entity =>
        {
            entity.ToTable("Instructors");
            entity.Property(i => i.InstructorSharePercentage).HasPrecision(5, 2);
        });

        modelBuilder.Entity<Admin>().ToTable("Admins");

        // 2. Categories & Courses
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.CategoryID);
            entity.HasIndex(c => c.Slug).IsUnique();

            entity.HasOne(c => c.ParentCategory)
                  .WithMany(c => c.SubCategories)
                  .HasForeignKey(c => c.ParentCategoryID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(c => c.CourseID);
            entity.Property(c => c.Price).HasPrecision(10, 2);

            entity.HasOne(c => c.Category)
                  .WithMany(cat => cat.Courses)
                  .HasForeignKey(c => c.CategoryID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Instructor)
                  .WithMany(i => i.Courses)
                  .HasForeignKey(c => c.InstructorID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Reviewer)
                  .WithMany(a => a.ReviewedCourses)
                  .HasForeignKey(c => c.ReviewedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Section>(entity =>
        {
            entity.HasKey(s => s.SectionID);

            entity.HasOne(s => s.Course)
                  .WithMany(c => c.Sections)
                  .HasForeignKey(s => s.CourseID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Lesson>(entity =>
        {
            entity.HasKey(l => l.LessonID);

            entity.HasOne(l => l.Section)
                  .WithMany(s => s.Lessons)
                  .HasForeignKey(l => l.SectionID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 3. Commerce
        modelBuilder.Entity<Coupon>(entity =>
        {
            entity.HasKey(c => c.CouponID);
            entity.HasIndex(c => c.Code).IsUnique();
            entity.Property(c => c.DiscountPercentage).HasPrecision(5, 2);
            entity.Property(c => c.DiscountAmount).HasPrecision(10, 2);

            entity.HasOne(c => c.Course)
                  .WithMany(course => course.Coupons)
                  .HasForeignKey(c => c.CourseID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.OrderID);
            entity.Property(o => o.TotalAmount).HasPrecision(10, 2);
            entity.Property(o => o.DiscountAmount).HasPrecision(10, 2);
            entity.Property(o => o.FinalAmount)
                  .HasPrecision(10, 2)
                  .HasComputedColumnSql("[TotalAmount] - [DiscountAmount]", stored: true);

            entity.HasOne(o => o.User)
                  .WithMany(u => u.Orders)
                  .HasForeignKey(o => o.UserID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Coupon)
                  .WithMany(c => c.Orders)
                  .HasForeignKey(o => o.CouponID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(oi => oi.OrderItemID);
            entity.Property(oi => oi.UnitPrice).HasPrecision(10, 2);
            entity.Property(oi => oi.InstructorShare).HasPrecision(10, 2);
            entity.Property(oi => oi.PlatformFee).HasPrecision(10, 2);

            entity.HasOne(oi => oi.Order)
                  .WithMany(o => o.OrderItems)
                  .HasForeignKey(oi => oi.OrderID)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(oi => oi.Course)
                  .WithMany(c => c.OrderItems)
                  .HasForeignKey(oi => oi.CourseID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Wishlist>(entity =>
        {
            entity.HasKey(w => new { w.UserID, w.CourseID });

            entity.HasOne(w => w.User)
                  .WithMany(u => u.Wishlists)
                  .HasForeignKey(w => w.UserID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(w => w.Course)
                  .WithMany(c => c.Wishlists)
                  .HasForeignKey(w => w.CourseID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.HasKey(e => e.EnrollmentID);
            entity.HasIndex(e => new { e.UserID, e.CourseID }).IsUnique();
            entity.HasIndex(e => e.OrderItemID).IsUnique();

            entity.HasOne(e => e.User)
                  .WithMany(u => u.Enrollments)
                  .HasForeignKey(e => e.UserID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Course)
                  .WithMany(c => c.Enrollments)
                  .HasForeignKey(e => e.CourseID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.OrderItem)
                  .WithOne(oi => oi.Enrollment)
                  .HasForeignKey<Enrollment>(e => e.OrderItemID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 4. Learning
        modelBuilder.Entity<LessonProgress>(entity =>
        {
            entity.HasKey(lp => new { lp.UserID, lp.LessonID });

            entity.HasOne(lp => lp.User)
                  .WithMany(u => u.LessonProgresses)
                  .HasForeignKey(lp => lp.UserID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(lp => lp.Lesson)
                  .WithMany(l => l.LessonProgresses)
                  .HasForeignKey(lp => lp.LessonID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Quiz>(entity =>
        {
            entity.HasKey(q => q.QuizID);
            entity.Property(q => q.PassingScore).HasPrecision(5, 2);

            entity.HasOne(q => q.Course)
                  .WithMany(c => c.Quizzes)
                  .HasForeignKey(q => q.CourseID)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(q => q.Section)
                  .WithMany(s => s.Quizzes)
                  .HasForeignKey(q => q.SectionID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.HasKey(q => q.QuestionID);

            entity.HasOne(q => q.Quiz)
                  .WithMany(qz => qz.Questions)
                  .HasForeignKey(q => q.QuizID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuizAttempt>(entity =>
        {
            entity.HasKey(qa => qa.AttemptID);
            entity.Property(qa => qa.Score).HasPrecision(5, 2);

            entity.HasOne(qa => qa.User)
                  .WithMany(u => u.QuizAttempts)
                  .HasForeignKey(qa => qa.UserID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(qa => qa.Quiz)
                  .WithMany(q => q.QuizAttempts)
                  .HasForeignKey(qa => qa.QuizID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LessonComment>(entity =>
        {
            entity.HasKey(lc => lc.CommentID);

            entity.HasOne(lc => lc.Lesson)
                  .WithMany(l => l.LessonComments)
                  .HasForeignKey(lc => lc.LessonID)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(lc => lc.User)
                  .WithMany(u => u.LessonComments)
                  .HasForeignKey(lc => lc.UserID)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(lc => lc.ParentComment)
                  .WithMany(lc => lc.Replies)
                  .HasForeignKey(lc => lc.ParentCommentID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 5. Gamification & Audit
        modelBuilder.Entity<Badge>(entity =>
        {
            entity.HasKey(b => b.BadgeID);
        });

        modelBuilder.Entity<UserBadge>(entity =>
        {
            entity.HasKey(ub => new { ub.UserID, ub.BadgeID });

            entity.HasOne(ub => ub.User)
                  .WithMany(u => u.UserBadges)
                  .HasForeignKey(ub => ub.UserID)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ub => ub.Badge)
                  .WithMany(b => b.UserBadges)
                  .HasForeignKey(ub => ub.BadgeID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs", tb => tb.HasTrigger("TR_AuditLogs_Immutable"));
            entity.HasKey(al => al.AuditLogID);

            entity.HasOne(al => al.Admin)
                  .WithMany(a => a.AuditLogs)
                  .HasForeignKey(al => al.UserID)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}