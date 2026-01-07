namespace DocumentSearchApi.Models.Responses;

public record DocumentResponse(
    Guid Id,
    string Title,
    string Content,
    string? FileName,
    string? ContentType,
    long? FileSizeBytes,
    DateTime CreatedAt);
