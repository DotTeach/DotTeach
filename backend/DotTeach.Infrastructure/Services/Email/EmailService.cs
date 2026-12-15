using System.Net;
using DotTeach.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace DotTeach.Infrastructure.Services.Email;

public class EmailService : IEmailService
{
    private readonly IEmailQueue _queue;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IEmailQueue queue, ILogger<EmailService> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    public Task SendCourseApprovedAsync(string toEmail, string toName, string courseTitle) =>
        Enqueue(toEmail, toName, "Your course was approved",
            $"<p>Great news! Your course <b>{E(courseTitle)}</b> has been approved and is now live on DotTeach.</p>");

    public Task SendCourseRejectedAsync(string toEmail, string toName, string courseTitle, string reason) =>
        Enqueue(toEmail, toName, "Your course needs changes",
            $"<p>Your course <b>{E(courseTitle)}</b> was not approved.</p><p><b>Reason:</b> {E(reason)}</p>" +
            "<p>You can edit the course and submit it again.</p>");

    public Task SendOrderConfirmationAsync(string toEmail, string toName, int orderId, decimal finalAmount, IEnumerable<string> courseTitles)
    {
        var items = string.Join("", courseTitles.Select(t => $"<li>{E(t)}</li>"));
        return Enqueue(toEmail, toName, $"Order #{orderId} confirmed",
            $"<p>Thank you for your purchase! You are now enrolled in:</p><ul>{items}</ul>" +
            $"<p><b>Total paid:</b> {finalAmount:0.00}</p>");
    }

    public Task SendCertificateIssuedAsync(string toEmail, string toName, string courseTitle, string certificateCode) =>
        Enqueue(toEmail, toName, "Your certificate is ready",
            $"<p>Congratulations! You completed <b>{E(courseTitle)}</b>.</p>" +
            $"<p>Certificate code: <b>{E(certificateCode)}</b></p><p>You can download it from your enrollments page.</p>");

    public Task SendBadgeAwardedAsync(string toEmail, string toName, string badgeTitle) =>
        Enqueue(toEmail, toName, "You earned a new badge",
            $"<p>You just earned the <b>{E(badgeTitle)}</b> badge. Keep learning!</p>");

    private Task Enqueue(string toEmail, string toName, string subject, string bodyHtml)
    {
        try
        {
            var html = $"<div style=\"font-family:Arial,sans-serif;max-width:560px\"><h2>DotTeach</h2><p>Hi {E(toName)},</p>{bodyHtml}</div>";
            if (!_queue.TryEnqueue(new EmailMessage(toEmail, toName, subject, html)))
                _logger.LogWarning("Email queue full; dropped \"{Subject}\"", subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enqueue email \"{Subject}\"", subject);
        }
        return Task.CompletedTask;
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);
}