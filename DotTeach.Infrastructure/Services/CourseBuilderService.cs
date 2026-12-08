using DotTeach.Application.DTOs.Courses;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class CourseBuilderService : ICourseBuilderService
{
    private readonly IUnitOfWork _unitOfWork;

    public CourseBuilderService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<CourseDto> CreateCourseAsync(int instructorId, CourseCreateDto request, CancellationToken ct = default)
    {
        await EnsureInstructorExistsAsync(instructorId, ct);
        await ValidateCourseInputAsync(request, ct);

        var now = DateTime.UtcNow;
        var course = new Course
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Price = request.Price,
            DifficultyLevel = request.DifficultyLevel,
            Language = request.Language.Trim(),
            ThumbnailUrl = request.ThumbnailUrl.Trim(),
            CategoryID = request.CategoryID,
            InstructorID = instructorId,
            Status = Domain.Enums.CourseStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _unitOfWork.Repository<Course>().AddAsync(course, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(course);
    }

    public async Task<CourseDto> UpdateCourseAsync(int instructorId, int courseId, CourseUpdateDto request, CancellationToken ct = default)
    {
        var course = await GetOwnedCourseAsync(instructorId, courseId, ct);
        await ValidateCourseInputAsync(request, ct);

        course.Title = request.Title.Trim();
        course.Description = request.Description.Trim();
        course.Price = request.Price;
        course.DifficultyLevel = request.DifficultyLevel;
        course.Language = request.Language.Trim();
        course.ThumbnailUrl = request.ThumbnailUrl.Trim();
        course.CategoryID = request.CategoryID;
        course.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Course>().Update(course);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(course);
    }

    public async Task DeleteCourseAsync(int instructorId, int courseId, CancellationToken ct = default)
    {
        var course = await GetOwnedCourseAsync(instructorId, courseId, ct);

        var hasOrderItems = await _unitOfWork.Repository<OrderItem>()
            .AnyAsync(item => item.CourseID == courseId, ct);
        var hasEnrollments = await _unitOfWork.Repository<Enrollment>()
            .AnyAsync(enrollment => enrollment.CourseID == courseId, ct);
        var hasCoupons = await _unitOfWork.Repository<Coupon>()
            .AnyAsync(coupon => coupon.CourseID == courseId, ct);
        if (hasOrderItems || hasEnrollments || hasCoupons)
            throw new ConflictException("Course cannot be deleted because it has purchases, enrollments, or coupons.");

        var lessonIds = await _unitOfWork.Repository<Lesson>()
            .Query()
            .Where(lesson => lesson.Section.CourseID == courseId)
            .Select(lesson => lesson.LessonID)
            .ToListAsync(ct);
        await RemoveLessonCommentsAsync(lessonIds, ct);

        var quizzes = await _unitOfWork.Repository<Quiz>()
            .FindAsync(quiz => quiz.CourseID == courseId, ct);
        _unitOfWork.Repository<Quiz>().RemoveRange(quizzes);
        _unitOfWork.Repository<Course>().Remove(course);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<SectionDto> AddSectionAsync(int instructorId, int courseId, SectionCreateDto request, CancellationToken ct = default)
    {
        await GetOwnedCourseAsync(instructorId, courseId, ct);
        ValidateSectionInput(request.Title, request.OrderIndex);

        var section = new Section
        {
            CourseID = courseId,
            Title = request.Title.Trim(),
            OrderIndex = request.OrderIndex
        };

        await _unitOfWork.Repository<Section>().AddAsync(section, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(section);
    }

    public async Task<SectionDto> UpdateSectionAsync(int instructorId, int sectionId, SectionUpdateDto request, CancellationToken ct = default)
    {
        var section = await _unitOfWork.Repository<Section>()
            .FirstOrDefaultAsync(item => item.SectionID == sectionId, ct);
        if (section is null)
            throw new NotFoundException(nameof(Section), sectionId);

        await GetOwnedCourseAsync(instructorId, section.CourseID, ct);
        ValidateSectionInput(request.Title, request.OrderIndex);

        section.Title = request.Title.Trim();
        section.OrderIndex = request.OrderIndex;
        _unitOfWork.Repository<Section>().Update(section);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(section);
    }

    public async Task DeleteSectionAsync(int instructorId, int sectionId, CancellationToken ct = default)
    {
        var section = await _unitOfWork.Repository<Section>()
            .FirstOrDefaultAsync(item => item.SectionID == sectionId, ct);
        if (section is null)
            throw new NotFoundException(nameof(Section), sectionId);

        await GetOwnedCourseAsync(instructorId, section.CourseID, ct);

        var hasQuizzes = await _unitOfWork.Repository<Quiz>()
            .AnyAsync(quiz => quiz.SectionID == sectionId, ct);
        if (hasQuizzes)
            throw new ConflictException("Section cannot be deleted while it contains quizzes.");

        var lessonIds = await _unitOfWork.Repository<Lesson>()
            .Query()
            .Where(lesson => lesson.SectionID == sectionId)
            .Select(lesson => lesson.LessonID)
            .ToListAsync(ct);
        await RemoveLessonCommentsAsync(lessonIds, ct);

        _unitOfWork.Repository<Section>().Remove(section);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<LessonDto> AddLessonAsync(int instructorId, int sectionId, LessonCreateDto request, CancellationToken ct = default)
    {
        var section = await GetOwnedSectionAsync(instructorId, sectionId, ct);
        ValidateLessonInput(request);

        var lesson = new Lesson
        {
            SectionID = section.SectionID,
            Title = request.Title.Trim(),
            VideoUrl = request.VideoUrl.Trim(),
            DurationInSeconds = request.DurationInSeconds,
            IsFreePreview = request.IsFreePreview,
            OrderIndex = request.OrderIndex
        };

        await _unitOfWork.Repository<Lesson>().AddAsync(lesson, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(lesson);
    }

    public async Task<LessonDto> UpdateLessonAsync(int instructorId, int lessonId, LessonUpdateDto request, CancellationToken ct = default)
    {
        var lesson = await _unitOfWork.Repository<Lesson>()
            .FirstOrDefaultAsync(item => item.LessonID == lessonId, ct);
        if (lesson is null)
            throw new NotFoundException(nameof(Lesson), lessonId);

        await GetOwnedSectionAsync(instructorId, lesson.SectionID, ct);
        ValidateLessonInput(request);

        lesson.Title = request.Title.Trim();
        lesson.VideoUrl = request.VideoUrl.Trim();
        lesson.DurationInSeconds = request.DurationInSeconds;
        lesson.IsFreePreview = request.IsFreePreview;
        lesson.OrderIndex = request.OrderIndex;
        _unitOfWork.Repository<Lesson>().Update(lesson);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(lesson);
    }

    public async Task DeleteLessonAsync(int instructorId, int lessonId, CancellationToken ct = default)
    {
        var lesson = await _unitOfWork.Repository<Lesson>()
            .FirstOrDefaultAsync(item => item.LessonID == lessonId, ct);
        if (lesson is null)
            throw new NotFoundException(nameof(Lesson), lessonId);

        await GetOwnedSectionAsync(instructorId, lesson.SectionID, ct);
        await RemoveLessonCommentsAsync(new[] { lessonId }, ct);
        _unitOfWork.Repository<Lesson>().Remove(lesson);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task RemoveLessonCommentsAsync(IReadOnlyCollection<int> lessonIds, CancellationToken ct)
    {
        if (lessonIds.Count == 0)
            return;

        var comments = await _unitOfWork.Repository<LessonComment>()
            .FindAsync(comment => lessonIds.Contains(comment.LessonID), ct);
        _unitOfWork.Repository<LessonComment>().RemoveRange(comments);
    }

    private async Task EnsureInstructorExistsAsync(int instructorId, CancellationToken ct)
    {
        var exists = await _unitOfWork.Repository<Instructor>()
            .AnyAsync(instructor => instructor.UserID == instructorId, ct);
        if (!exists)
            throw new NotFoundException(nameof(Instructor), instructorId);
    }

    private async Task<Course> GetOwnedCourseAsync(int instructorId, int courseId, CancellationToken ct)
    {
        var course = await _unitOfWork.Repository<Course>()
            .FirstOrDefaultAsync(item => item.CourseID == courseId, ct);
        if (course is null)
            throw new NotFoundException(nameof(Course), courseId);
        if (course.InstructorID != instructorId)
            throw new ForbiddenException("You do not own this course.");
        return course;
    }

    private async Task<Section> GetOwnedSectionAsync(int instructorId, int sectionId, CancellationToken ct)
    {
        var section = await _unitOfWork.Repository<Section>()
            .FirstOrDefaultAsync(item => item.SectionID == sectionId, ct);
        if (section is null)
            throw new NotFoundException(nameof(Section), sectionId);

        await GetOwnedCourseAsync(instructorId, section.CourseID, ct);
        return section;
    }

    private async Task ValidateCourseInputAsync(CourseCreateDto request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new BadRequestException("Course title is required.");
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BadRequestException("Course description is required.");
        if (request.Price < 0)
            throw new BadRequestException("Course price cannot be negative.");
        if (!Enum.IsDefined(request.DifficultyLevel))
            throw new BadRequestException("Course difficulty level is invalid.");
        if (string.IsNullOrWhiteSpace(request.Language))
            throw new BadRequestException("Course language is required.");

        var categoryExists = await _unitOfWork.Repository<Category>()
            .AnyAsync(category => category.CategoryID == request.CategoryID, ct);
        if (!categoryExists)
            throw new NotFoundException(nameof(Category), request.CategoryID);
    }

    private static void ValidateSectionInput(string title, short orderIndex)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new BadRequestException("Section title is required.");
        if (orderIndex <= 0)
            throw new BadRequestException("Section order index must be positive.");
    }

    private static void ValidateLessonInput(LessonCreateDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new BadRequestException("Lesson title is required.");
        if (string.IsNullOrWhiteSpace(request.VideoUrl))
            throw new BadRequestException("Lesson video URL is required.");
        if (request.DurationInSeconds <= 0)
            throw new BadRequestException("Lesson duration must be positive.");
        if (request.OrderIndex <= 0)
            throw new BadRequestException("Lesson order index must be positive.");
    }

    private static CourseDto ToDto(Course course) => new()
    {
        CourseID = course.CourseID,
        Title = course.Title,
        Description = course.Description,
        Price = course.Price,
        DifficultyLevel = course.DifficultyLevel,
        Language = course.Language,
        ThumbnailUrl = course.ThumbnailUrl,
        Status = course.Status,
        CategoryID = course.CategoryID,
        InstructorID = course.InstructorID,
        CreatedAt = course.CreatedAt,
        UpdatedAt = course.UpdatedAt
    };

    private static SectionDto ToDto(Section section) => new()
    {
        SectionID = section.SectionID,
        Title = section.Title,
        OrderIndex = section.OrderIndex,
        CourseID = section.CourseID
    };

    private static LessonDto ToDto(Lesson lesson) => new()
    {
        LessonID = lesson.LessonID,
        Title = lesson.Title,
        VideoUrl = lesson.VideoUrl,
        DurationInSeconds = lesson.DurationInSeconds,
        IsFreePreview = lesson.IsFreePreview,
        OrderIndex = lesson.OrderIndex,
        SectionID = lesson.SectionID
    };
}
