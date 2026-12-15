namespace DotTeach.Application.DTOs.Uploads;
public enum UploadType
{
    ProfileImage = 1,
    CourseThumbnail = 2,
    LessonVideo = 3
}

public class UploadResponseDto
{
    public string Url { get; set; } = string.Empty;
    public string FullUrl { get; set; } = string.Empty;
}