using DotTeach.Application.Common.Models;
using DotTeach.Application.Interfaces;
using DotTeach.Infrastructure.Authentication;
using DotTeach.Infrastructure.Persistence;
using DotTeach.Infrastructure.Persistence.Repositories;
using DotTeach.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotTeach.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        var jwtSettings = new JwtSettings
        {
            SecretKey = configuration["JwtSettings:SecretKey"]
                ?? Environment.GetEnvironmentVariable("DOTTEACH_JWT_SECRET")
                ?? throw new InvalidOperationException(
                    "JWT SecretKey is missing. Set it in appsettings.json or the DOTTEACH_JWT_SECRET environment variable."),
            Issuer = configuration["JwtSettings:Issuer"] ?? "DotTeach.API",
            Audience = configuration["JwtSettings:Audience"] ?? "DotTeach.Client",
            ExpiryInMinutes = int.TryParse(configuration["JwtSettings:ExpiryInMinutes"], out var mins) ? mins : 60
        };

        services.AddSingleton(jwtSettings);
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<ICourseBuilderService, CourseBuilderService>();
        services.AddScoped<ICourseWorkflowService, CourseWorkflowService>();
        services.AddScoped<ICourseCatalogService, CourseCatalogService>();
        services.AddScoped<IInstructorDashboardService, InstructorDashboardService>();
        services.AddScoped<IAdminManagementService, AdminManagementService>();

        var stripeSettings = new StripeSettings
        {
            SecretKey = configuration["StripeSettings:SecretKey"] ?? string.Empty,
            PublishableKey = configuration["StripeSettings:PublishableKey"] ?? string.Empty,
            WebhookSecret = configuration["StripeSettings:WebhookSecret"] ?? string.Empty,
            Currency = configuration["StripeSettings:Currency"] ?? "usd"
        };
        services.AddSingleton(stripeSettings);

        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IPaymentService, StripePaymentService>();
        services.AddScoped<IQuizService, QuizService>();

        return services;
    }
}
