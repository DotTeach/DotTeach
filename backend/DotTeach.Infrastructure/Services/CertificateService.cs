using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Learning;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DotTeach.Infrastructure.Services;

public class CertificateService : ICertificateService
{
    private readonly IUnitOfWork _uow;

    static CertificateService() => QuestPDF.Settings.License = LicenseType.Community;

    public CertificateService(IUnitOfWork uow) => _uow = uow;

    public async Task<ServiceResult<CertificateFileDto>> GenerateAsync(int enrollmentId, int userId, CancellationToken ct = default)
    {
        var data = await _uow.Repository<Enrollment>().Query()
            .Where(e => e.EnrollmentID == enrollmentId)
            .Select(e => new
            {
                e.UserID,
                e.CertificateCode,
                e.CertificateIssuedAt,
                StudentName = e.User.FullName,
                CourseTitle = e.Course.Title,
                InstructorName = e.Course.Instructor.FullName
            })
            .FirstOrDefaultAsync(ct);

        if (data is null)
            return ServiceResult<CertificateFileDto>.Fail(ResultStatus.NotFound, "Enrollment not found.");
        if (data.UserID != userId)
            return ServiceResult<CertificateFileDto>.Fail(ResultStatus.Forbidden, "This enrollment does not belong to you.");
        if (string.IsNullOrEmpty(data.CertificateCode) || data.CertificateIssuedAt is null)
            return ServiceResult<CertificateFileDto>.Fail(ResultStatus.Conflict, "Certificate has not been issued yet. Complete all lessons first.");

        var issued = data.CertificateIssuedAt.Value;

        var pdf = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(16));

                page.Content()
                    .Border(4).BorderColor(Colors.Blue.Darken2)
                    .Padding(30)
                    .Column(col =>
                    {
                        col.Spacing(18);
                        col.Item().AlignCenter().Text("Certificate of Completion").FontSize(36).Bold().FontColor(Colors.Blue.Darken2);
                        col.Item().AlignCenter().Text("This is to certify that");
                        col.Item().AlignCenter().Text(data.StudentName).FontSize(30).Bold();
                        col.Item().AlignCenter().Text("has successfully completed the course");
                        col.Item().AlignCenter().Text(data.CourseTitle).FontSize(24).SemiBold();
                        col.Item().AlignCenter().Text($"Instructor: {data.InstructorName}");
                        col.Item().AlignCenter().Text($"Issued on {issued:yyyy-MM-dd}");
                        col.Item().AlignCenter().Text($"Certificate code: {data.CertificateCode}").FontSize(12);
                    });
            });
        }).GeneratePdf();

        return ServiceResult<CertificateFileDto>.Ok(new CertificateFileDto
        {
            Content = pdf,
            FileName = $"Certificate-{data.CertificateCode}.pdf"
        });
    }
}