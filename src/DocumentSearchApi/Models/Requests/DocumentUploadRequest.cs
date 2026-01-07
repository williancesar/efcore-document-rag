using Microsoft.AspNetCore.Mvc;

namespace DocumentSearchApi.Models.Requests;

public class DocumentUploadRequest
{
    [FromForm(Name = "file")]
    public IFormFile File { get; set; } = null!;

    [FromForm(Name = "title")]
    public string? Title { get; set; }
}
