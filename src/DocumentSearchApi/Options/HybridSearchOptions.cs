namespace DocumentSearchApi.Options;

/// <summary>
/// Configuration options for the hybrid search algorithm using weighted Reciprocal Rank Fusion.
/// </summary>
public class HybridSearchOptions
{
    /// <summary>
    /// Configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "HybridSearch";

    /// <summary>
    /// RRF constant (k parameter). Commonly set to 60 to prevent division by zero
    /// and reduce the impact of high rankings. Default: 60.
    /// </summary>
    public int RrfK { get; set; } = 60;

    /// <summary>
    /// Weight for vector (semantic) search results in the RRF formula.
    /// Value between 0 and 1. Default: 0.7 (70%).
    /// </summary>
    public double VectorWeight { get; set; } = 0.7;

    /// <summary>
    /// Weight for full-text (lexical) search results in the RRF formula.
    /// Value between 0 and 1. Default: 0.3 (30%).
    /// </summary>
    public double FullTextWeight { get; set; } = 0.3;

    /// <summary>
    /// Minimum cosine similarity threshold for vector search results.
    /// Results below this threshold are filtered out. Default: 0.4.
    /// </summary>
    public double VectorSimilarityThreshold { get; set; } = 0.4;

    /// <summary>
    /// Minimum combined RRF score threshold to include a result.
    /// Results below this threshold are filtered out. Default: 0.005.
    /// </summary>
    public double MinCombinedScoreThreshold { get; set; } = 0.005;
}
