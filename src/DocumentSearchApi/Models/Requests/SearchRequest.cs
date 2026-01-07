namespace DocumentSearchApi.Models.Requests;

public record SearchRequest(string Query, int TopK = 5);
