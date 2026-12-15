using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Auth;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Infrastructure.Services;
using Moq;

namespace DotTeach.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task RegisterStudent_TrimsAndNormalizes_InitializesGamificationAndReturnsJwt()
    {
        var repository = new Mock<IGenericRepository<User>>();
        var unitOfWork = CreateUnitOfWork(repository);
        var jwt = new Mock<IJwtTokenGenerator>();
        jwt.Setup(x => x.GenerateToken(It.IsAny<User>())).Returns("student-jwt");
        repository.Setup(x => x.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        User? addedUser = null;
        repository.Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => addedUser = user)
            .Returns(Task.CompletedTask);

        var service = new AuthService(unitOfWork.Object, jwt.Object, new JwtSettings { ExpiryInMinutes = 30 });
        var response = await service.RegisterAsync(new RegisterRequestDto
        {
            FullName = "  Ahmed Ali  ",
            Email = "  Ahmed@Example.COM  ",
            Password = "Password123",
            Role = UserRole.Student
        });

        Assert.NotNull(addedUser);
        var student = Assert.IsType<Student>(addedUser);
        Assert.Equal("Ahmed Ali", student.FullName);
        Assert.Equal("ahmed@example.com", student.Email);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password123", student.PasswordHash));
        Assert.Equal(0, student.TotalXP);
        Assert.Equal((short)0, student.StreakCount);
        Assert.Equal("student-jwt", response.Token);
        Assert.Equal("Ahmed Ali", response.FullName);
        Assert.Equal("ahmed@example.com", response.Email);
    }

    [Fact]
    public async Task RegisterInstructor_SetsInstructorSharePercentageTo70()
    {
        var repository = new Mock<IGenericRepository<User>>();
        var unitOfWork = CreateUnitOfWork(repository);
        var jwt = new Mock<IJwtTokenGenerator>();
        repository.Setup(x => x.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repository.Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var service = new AuthService(unitOfWork.Object, jwt.Object, new JwtSettings());
        await service.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Instructor",
            Email = "instructor@example.com",
            Password = "Password123",
            Role = UserRole.Instructor
        });

        repository.Verify(x => x.AddAsync(It.Is<User>(u => u is Instructor && ((Instructor)u).InstructorSharePercentage == 70.00m), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.SuperAdmin)]
    public async Task RegisterAsync_RejectsAdminRoles(UserRole role)
    {
        var repository = new Mock<IGenericRepository<User>>();
        var unitOfWork = CreateUnitOfWork(repository);
        var service = new AuthService(unitOfWork.Object, Mock.Of<IJwtTokenGenerator>(), new JwtSettings());

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Not Allowed",
            Email = "blocked@example.com",
            Password = "Password123",
            Role = role
        }));
    }

    [Fact]
    public async Task RegisterAsync_RejectsDuplicateEmail()
    {
        var repository = new Mock<IGenericRepository<User>>();
        var unitOfWork = CreateUnitOfWork(repository);
        repository.Setup(x => x.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new AuthService(unitOfWork.Object, Mock.Of<IJwtTokenGenerator>(), new JwtSettings());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Duplicate",
            Email = "duplicate@example.com",
            Password = "Password123",
            Role = UserRole.Student
        }));
    }

    [Fact]
    public async Task LoginAsync_SucceedsForActiveUser()
    {
        var student = new Student
        {
            UserID = 12,
            FullName = "Active Student",
            Email = "active@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("correct-password")
        };
        var repository = new Mock<IGenericRepository<User>>();
        var unitOfWork = CreateUnitOfWork(repository);
        repository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(student);
        var jwt = new Mock<IJwtTokenGenerator>();
        jwt.Setup(x => x.GenerateToken(student)).Returns("login-jwt");
        var service = new AuthService(unitOfWork.Object, jwt.Object, new JwtSettings());

        var result = await service.LoginAsync(new LoginRequestDto
        {
            Email = "  ACTIVE@EXAMPLE.COM ",
            Password = "correct-password"
        });

        Assert.Equal("login-jwt", result.Token);
        Assert.Equal(12, result.UserID);
    }

    [Fact]
    public async Task LoginAsync_ThrowsWhenUserIsBlocked()
    {
        var student = new Student
        {
            Email = "blocked@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("correct-password"),
            IsBlocked = true
        };
        var repository = new Mock<IGenericRepository<User>>();
        var unitOfWork = CreateUnitOfWork(repository);
        repository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(student);
        var service = new AuthService(unitOfWork.Object, Mock.Of<IJwtTokenGenerator>(), new JwtSettings());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new LoginRequestDto
        {
            Email = "blocked@example.com",
            Password = "correct-password"
        }));
    }

    [Fact]
    public async Task LoginAsync_ThrowsForWrongPassword()
    {
        var student = new Student
        {
            Email = "student@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("correct-password")
        };
        var repository = new Mock<IGenericRepository<User>>();
        var unitOfWork = CreateUnitOfWork(repository);
        repository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(student);
        var service = new AuthService(unitOfWork.Object, Mock.Of<IJwtTokenGenerator>(), new JwtSettings());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new LoginRequestDto
        {
            Email = "student@example.com",
            Password = "wrong-password"
        }));
    }

    private static Mock<IUnitOfWork> CreateUnitOfWork(Mock<IGenericRepository<User>> userRepository)
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.Repository<User>()).Returns(userRepository.Object);
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return unitOfWork;
    }
}
