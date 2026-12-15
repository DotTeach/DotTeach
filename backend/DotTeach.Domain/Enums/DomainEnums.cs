namespace DotTeach.Domain.Enums;

public enum UserRole : byte
{
    Student = 1,
    Instructor = 2,
    Admin = 3,
    SuperAdmin = 4
}

public enum DifficultyLevel : byte
{
    Beginner = 1,
    Intermediate = 2,
    Advanced = 3
}

public enum CourseStatus : byte
{
    Draft = 1,
    Pending = 2,
    Approved = 3,
    Rejected = 4
}

public enum PaymentStatus : byte
{
    Pending = 1,
    Paid = 2,
    Failed = 3,
    Refunded = 4
}

public enum EnrollmentStatus : byte
{
    Active = 1,
    Revoked = 2,
    Completed = 3
}