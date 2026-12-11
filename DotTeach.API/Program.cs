using DotTeach.API.Extensions;
using DotTeach.API.Middlewares;
using DotTeach.Infrastructure;
using DotTeach.Infrastructure.Persistence;
using DotTeach.Application.Interfaces;
using DotTeach.Infrastructure.Services;
using DotTeach.API.BackgroundServices;
using DotTeach.Application.Common.Models;
using DotTeach.Infrastructure.Services.Email;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);

var webRoot = builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
builder.Services.AddSingleton<IFileStorageService>(_ => new LocalFileStorageService(webRoot));

var emailSettings = builder.Configuration.GetSection("EmailSettings").Get<EmailSettings>() ?? new EmailSettings();
builder.Services.AddSingleton(emailSettings);
builder.Services.AddSingleton<IEmailQueue, EmailQueue>();
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddSingleton<IEmailService, EmailService>();
builder.Services.AddHostedService<EmailBackgroundService>();

builder.Services.AddScoped<IAdminModerationService, AdminModerationService>();

builder.Services.AddScoped<IBadgeService, BadgeService>();
builder.Services.AddScoped<ICourseCompletionService, CourseCompletionService>();
builder.Services.AddScoped<IProgressService, ProgressService>();
builder.Services.AddScoped<ICertificateService, CertificateService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<ILessonCommentService, LessonCommentService>();
builder.Services.AddScoped<IWishlistService, WishlistService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedAsync(scope.ServiceProvider, app.Environment.IsDevelopment());
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors(ApiServiceCollectionExtensions.CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();