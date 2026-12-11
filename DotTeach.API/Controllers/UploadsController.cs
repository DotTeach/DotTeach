using DotTeach.API.Models;
using DotTeach.Application.DTOs.Uploads;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/uploads")]
[Authorize]
public class UploadsController : ControllerBase
{
    private const long MaxImageBytes = 5L * 1024 * 1024;
    private const long MaxVideoBytes = 500L * 1024 * 1024;

    private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private static readonly string[] VideoExtensions = { ".mp4", ".webm" };

    private readonly IFileStorageService _storage;

    public UploadsController(IFileStorageService storage) => _storage = storage;

    [HttpPost]
    [RequestSizeLimit(MaxVideoBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxVideoBytes)]
    [ProducesResponseType(typeof(UploadResponseDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Upload([FromForm] UploadRequestDto request, CancellationToken ct)
    {
        var file = request.File;
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "File is empty." });

        bool isVideo = request.Type == UploadType.LessonVideo;

        if (isVideo && !(User.IsInRole("Instructor") || User.IsInRole("Admin") || User.IsInRole("SuperAdmin")))
            return Forbid();

        var allowed = isVideo ? VideoExtensions : ImageExtensions;
        var maxBytes = isVideo ? MaxVideoBytes : MaxImageBytes;
        var folder = request.Type switch
        {
            UploadType.ProfileImage => "profiles",
            UploadType.CourseThumbnail => "courses",
            UploadType.LessonVideo => "videos",
            _ => null
        };
        if (folder is null) return BadRequest(new { message = "Invalid upload type." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext))
            return BadRequest(new { message = $"Allowed extensions: {string.Join(", ", allowed)}" });

        if (file.Length > maxBytes)
            return BadRequest(new { message = $"File is too large. Max {maxBytes / 1024 / 1024} MB." });

        await using var stream = file.OpenReadStream();

        if (!await HasValidSignatureAsync(stream, ext, ct))
            return BadRequest(new { message = "File content does not match its extension." });
        stream.Position = 0;

        var url = await _storage.SaveAsync(stream, ext, folder, ct);
        var fullUrl = $"{Request.Scheme}://{Request.Host}{url}";

        return StatusCode(StatusCodes.Status201Created, new UploadResponseDto { Url = url, FullUrl = fullUrl });
    }

    private static async Task<bool> HasValidSignatureAsync(Stream s, string ext, CancellationToken ct)
    {
        var h = new byte[12];
        var read = await s.ReadAsync(h.AsMemory(0, 12), ct);
        if (read < 12) return false;

        return ext switch
        {
            ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
            ".png" => h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
            ".gif" => h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46,
            ".webp" => h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
                       && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50,
            ".mp4" => h[4] == 0x66 && h[5] == 0x74 && h[6] == 0x79 && h[7] == 0x70,
            ".webm" => h[0] == 0x1A && h[1] == 0x45 && h[2] == 0xDF && h[3] == 0xA3,
            _ => false
        };
    }
}