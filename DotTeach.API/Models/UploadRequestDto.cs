using System.ComponentModel.DataAnnotations;
using DotTeach.Application.DTOs.Uploads;
namespace DotTeach.API.Models;
public class UploadRequestDto
{
    [Required] public IFormFile File { get; set; } = null!;
    [Required] public UploadType Type { get; set; }
}