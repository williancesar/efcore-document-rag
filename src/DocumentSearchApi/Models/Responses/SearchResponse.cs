namespace DocumentSearchApi.Models.Responses;

public record SearchResponse(string Answer, IReadOnlyList<SourceDocumentReference> Sources);
