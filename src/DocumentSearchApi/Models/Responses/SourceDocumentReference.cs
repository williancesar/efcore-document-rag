namespace DocumentSearchApi.Models.Responses;

public record SourceDocumentReference(
    Guid Id,
    string Title,
    double CombinedScore,
    double? VectorScore,
    double? FullTextScore);
