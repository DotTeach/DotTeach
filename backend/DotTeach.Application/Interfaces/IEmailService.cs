namespace DotTeach.Application.Interfaces;

public record EmailMessage(string ToEmail, string ToName, string Subject, string HtmlBody);

public interface IEmailService
{
    Task SendCourseApprovedAsync(string toEmail, string toName, string courseTitle);
    Task SendCourseRejectedAsync(string toEmail, string toName, string courseTitle, string reason);
    Task SendOrderConfirmationAsync(string toEmail, string toName, int orderId, decimal finalAmount, IEnumerable<string> courseTitles);
    Task SendCertificateIssuedAsync(string toEmail, string toName, string courseTitle, string certificateCode);
    Task SendBadgeAwardedAsync(string toEmail, string toName, string badgeTitle);
}

public interface IEmailQueue
{
    bool TryEnqueue(EmailMessage message);
    IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken ct);
}

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}