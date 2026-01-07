namespace DocumentSearchApi.Tests.Unit.Services;

/// <summary>
/// Tests for the RRF (Reciprocal Rank Fusion) algorithm logic.
/// The formula is: RRF_score = Σ weight * (1 / (k + rank))
/// </summary>
public class RrfAlgorithmTests
{
    private const int RrfK = 60;
    private const double VectorWeight = 0.7;
    private const double FullTextWeight = 0.3;
    private const double VectorSimilarityThreshold = 0.4;
    private const double MinCombinedScoreThreshold = 0.005;

    #region Basic RRF Score Calculation

    [Theory]
    [InlineData(1, 0.01639)] // 1/(60+1) ≈ 0.01639
    [InlineData(2, 0.01613)] // 1/(60+2) ≈ 0.01613
    [InlineData(10, 0.01429)] // 1/(60+10) ≈ 0.01429
    public void RrfScore_ShouldCalculateCorrectly_ForSingleRank(int rank, double expectedScore)
    {
        // Arrange & Act
        var score = 1.0 / (RrfK + rank);

        // Assert
        score.Should().BeApproximately(expectedScore, 0.0001);
    }

    [Fact]
    public void RrfScore_ShouldBeHigher_ForDocumentInBothLists()
    {
        // Arrange
        var docAVectorRank = 1;
        var docAFullTextRank = 2;
        var docBVectorRank = 3;

        // Act
        var docAScore = (1.0 / (RrfK + docAVectorRank)) + (1.0 / (RrfK + docAFullTextRank));
        var docBScore = 1.0 / (RrfK + docBVectorRank);

        // Assert - Document A should have higher score (appears in both lists)
        docAScore.Should().BeGreaterThan(docBScore);
    }

    [Fact]
    public void RrfScore_ShouldDecreaseWithHigherRank()
    {
        // Arrange
        var rank1Score = 1.0 / (RrfK + 1);
        var rank5Score = 1.0 / (RrfK + 5);
        var rank10Score = 1.0 / (RrfK + 10);

        // Assert
        rank1Score.Should().BeGreaterThan(rank5Score);
        rank5Score.Should().BeGreaterThan(rank10Score);
    }

    #endregion

    #region Weighted RRF Tests

    [Fact]
    public void WeightedRrfScore_ShouldApplyWeightsCorrectly()
    {
        // Arrange
        var rank = 1;

        // Act
        var unweightedScore = 1.0 / (RrfK + rank);
        var vectorWeightedScore = VectorWeight * unweightedScore;
        var fullTextWeightedScore = FullTextWeight * unweightedScore;

        // Assert
        vectorWeightedScore.Should().BeApproximately(0.01148, 0.0001); // 0.7 * 0.01639
        fullTextWeightedScore.Should().BeApproximately(0.00492, 0.0001); // 0.3 * 0.01639
        (vectorWeightedScore + fullTextWeightedScore).Should().BeApproximately(unweightedScore, 0.0001);
    }

    [Fact]
    public void WeightedRrf_VectorSearchShouldHaveMoreInfluence()
    {
        // Arrange
        // DocA: rank 1 in vector only
        // DocB: rank 1 in full-text only
        var docAVectorRank = 1;
        var docBFullTextRank = 1;

        // Act
        var docAScore = VectorWeight * (1.0 / (RrfK + docAVectorRank));
        var docBScore = FullTextWeight * (1.0 / (RrfK + docBFullTextRank));

        // Assert - DocA should have higher score due to vector weight (0.7 > 0.3)
        docAScore.Should().BeGreaterThan(docBScore);
        (docAScore / docBScore).Should().BeApproximately(VectorWeight / FullTextWeight, 0.01);
    }

    [Fact]
    public void WeightedRrf_CombinedScoreShouldBeSum()
    {
        // Arrange
        var vectorRank = 1;
        var fullTextRank = 2;

        // Act
        var vectorContribution = VectorWeight * (1.0 / (RrfK + vectorRank));
        var fullTextContribution = FullTextWeight * (1.0 / (RrfK + fullTextRank));
        var combinedScore = vectorContribution + fullTextContribution;

        // Assert
        combinedScore.Should().BeApproximately(0.01148 + 0.00484, 0.0001);
    }

    #endregion

    #region Fusion Algorithm Tests

    [Fact]
    public void RrfFusion_ShouldCombineRankingsCorrectly()
    {
        // Arrange - Simulate two ranking lists
        var vectorResults = new Dictionary<string, int>
        {
            { "DocA", 1 },
            { "DocB", 2 },
            { "DocC", 3 }
        };

        var fullTextResults = new Dictionary<string, int>
        {
            { "DocB", 1 }, // DocB is #1 in full-text
            { "DocA", 3 }, // DocA is #3 in full-text
            { "DocD", 2 }  // DocD only appears in full-text
        };

        // Act - Calculate RRF scores (unweighted for this test)
        var scores = new Dictionary<string, double>();

        foreach (var (doc, rank) in vectorResults)
        {
            scores[doc] = scores.GetValueOrDefault(doc) + (1.0 / (RrfK + rank));
        }

        foreach (var (doc, rank) in fullTextResults)
        {
            scores[doc] = scores.GetValueOrDefault(doc) + (1.0 / (RrfK + rank));
        }

        var rankedResults = scores.OrderByDescending(x => x.Value).ToList();

        // Assert
        // DocB should be first (rank 2 in vector + rank 1 in full-text)
        rankedResults[0].Key.Should().Be("DocB");

        // DocA should be second (rank 1 in vector + rank 3 in full-text)
        rankedResults[1].Key.Should().Be("DocA");
    }

    [Fact]
    public void WeightedRrfFusion_ShouldFavorVectorResults()
    {
        // Arrange
        // DocA: rank 2 in vector, rank 1 in full-text
        // DocB: rank 1 in vector, rank 3 in full-text

        // Act
        var docAScore = VectorWeight * (1.0 / (RrfK + 2)) + FullTextWeight * (1.0 / (RrfK + 1));
        var docBScore = VectorWeight * (1.0 / (RrfK + 1)) + FullTextWeight * (1.0 / (RrfK + 3));

        // Assert - DocB should win because vector has higher weight and DocB is rank 1 in vector
        docBScore.Should().BeGreaterThan(docAScore);
    }

    [Fact]
    public void WeightedRrfFusion_DocumentOnlyInVector_ShouldStillRank()
    {
        // Arrange
        // DocA: rank 1 in vector only
        // DocB: rank 1 in full-text only

        // Act
        var docAScore = VectorWeight * (1.0 / (RrfK + 1)) + 0; // No full-text score
        var docBScore = 0 + FullTextWeight * (1.0 / (RrfK + 1)); // No vector score

        // Assert - Both should have scores, but DocA should be higher
        docAScore.Should().BeGreaterThan(0);
        docBScore.Should().BeGreaterThan(0);
        docAScore.Should().BeGreaterThan(docBScore);
    }

    #endregion

    #region Threshold Tests

    [Fact]
    public void SimilarityThreshold_ShouldFilterLowSimilarityDocuments()
    {
        // Arrange
        var documents = new[]
        {
            (Id: "DocA", Similarity: 0.8),  // Above threshold
            (Id: "DocB", Similarity: 0.5),  // Above threshold
            (Id: "DocC", Similarity: 0.35), // Below threshold
            (Id: "DocD", Similarity: 0.2)   // Below threshold
        };

        // Act
        var filteredDocs = documents
            .Where(d => d.Similarity >= VectorSimilarityThreshold)
            .ToList();

        // Assert
        filteredDocs.Should().HaveCount(2);
        filteredDocs.Should().Contain(d => d.Id == "DocA");
        filteredDocs.Should().Contain(d => d.Id == "DocB");
        filteredDocs.Should().NotContain(d => d.Id == "DocC");
        filteredDocs.Should().NotContain(d => d.Id == "DocD");
    }

    [Fact]
    public void MinCombinedScoreThreshold_ShouldFilterLowScoreResults()
    {
        // Arrange
        var results = new Dictionary<string, double>
        {
            { "DocA", 0.016 },  // Above threshold
            { "DocB", 0.010 },  // Above threshold
            { "DocC", 0.004 },  // Below threshold
            { "DocD", 0.001 }   // Below threshold
        };

        // Act
        var filteredResults = results
            .Where(r => r.Value >= MinCombinedScoreThreshold)
            .ToList();

        // Assert
        filteredResults.Should().HaveCount(2);
        filteredResults.Should().Contain(r => r.Key == "DocA");
        filteredResults.Should().Contain(r => r.Key == "DocB");
    }

    [Fact]
    public void ThresholdAtBoundary_ShouldIncludeExactMatch()
    {
        // Arrange
        var similarity = VectorSimilarityThreshold; // Exactly at threshold

        // Act & Assert
        (similarity >= VectorSimilarityThreshold).Should().BeTrue();
    }

    #endregion

    #region K Parameter Variations

    [Theory]
    [InlineData(20)]  // Low k - more weight to top results
    [InlineData(60)]  // Default k
    [InlineData(100)] // High k - more uniform distribution
    public void RrfScore_ShouldVaryWithK(int k)
    {
        // Arrange
        var rank1 = 1;
        var rank10 = 10;

        // Act
        var score1 = 1.0 / (k + rank1);
        var score10 = 1.0 / (k + rank10);
        var ratio = score1 / score10;

        // Assert
        // With lower k, the ratio between scores should be higher
        // k=20: ratio ≈ 1.43 (21/30)
        // k=60: ratio ≈ 1.15 (61/70)
        // k=100: ratio ≈ 1.09 (101/110)
        score1.Should().BeGreaterThan(score10);

        if (k == 20)
            ratio.Should().BeGreaterThan(1.4);
        else if (k == 100)
            ratio.Should().BeLessThan(1.1);
    }

    #endregion

    #region Score Normalization Tests

    [Fact]
    public void FullTextRankNormalization_ShouldProduceValuesBetween0And1()
    {
        // Arrange
        var ftRanks = new[] { 450, 237, 100, 50 };
        var maxRank = ftRanks.Max();

        // Act
        var normalizedScores = ftRanks.Select(r => (double)r / maxRank).ToList();

        // Assert
        normalizedScores.Should().AllSatisfy(s => s.Should().BeInRange(0, 1));
        normalizedScores[0].Should().Be(1.0); // Max rank should normalize to 1
    }

    [Fact]
    public void VectorSimilarity_ShouldBeCalculatedFromDistance()
    {
        // Arrange
        var distances = new[] { 0.1, 0.3, 0.5, 0.8 }; // Cosine distances
        var expectedSimilarities = new[] { 0.9, 0.7, 0.5, 0.2 };

        // Act
        var similarities = distances.Select(d => 1.0 - d).ToList();

        // Assert - Use approximate comparison for floating-point values
        similarities.Should().HaveCount(expectedSimilarities.Length);
        for (int i = 0; i < expectedSimilarities.Length; i++)
        {
            similarities[i].Should().BeApproximately(expectedSimilarities[i], 0.0001);
        }
        // Lower distance = higher similarity
        similarities.Should().BeInDescendingOrder();
    }

    #endregion

    #region Real-World Scenario Tests

    [Fact]
    public void RealScenario_SemanticQueryShouldFavorVectorResults()
    {
        // Simulate: Query "What is Svelte theme?"
        // DocA (Svelte): high vector similarity, medium full-text match
        // DocB (C# News): low vector similarity, high full-text match (contains common words)

        // Arrange
        var docASimilarity = 0.57;  // Semantically relevant
        var docBSimilarity = 0.33;  // Semantically less relevant

        var docAFtRank = 2;  // Lower full-text rank
        var docBFtRank = 1;  // Higher full-text rank (matched common words)

        // Filter by threshold first
        var docAPassesThreshold = docASimilarity >= VectorSimilarityThreshold;
        var docBPassesThreshold = docBSimilarity >= VectorSimilarityThreshold;

        // Act - Calculate weighted RRF (only for docs passing threshold)
        var docAScore = docAPassesThreshold
            ? VectorWeight * (1.0 / (RrfK + 1)) + FullTextWeight * (1.0 / (RrfK + docAFtRank))
            : 0;

        var docBScore = docBPassesThreshold
            ? VectorWeight * (1.0 / (RrfK + 2)) + FullTextWeight * (1.0 / (RrfK + docBFtRank))
            : 0;

        // Assert
        docAPassesThreshold.Should().BeTrue();
        docBPassesThreshold.Should().BeFalse(); // 0.33 < 0.4 threshold

        docAScore.Should().BeGreaterThan(0);
        docBScore.Should().Be(0); // Filtered out by threshold
    }

    [Fact]
    public void RealScenario_MirroredRanks_ShouldProduceDifferentScoresWithWeights()
    {
        // Scenario: Two documents with mirrored ranks should NOT have equal scores
        // when weights are applied

        // Arrange
        // DocA: vector rank 1, full-text rank 2
        // DocB: vector rank 2, full-text rank 1

        // Act
        var docAScore = VectorWeight * (1.0 / (RrfK + 1)) + FullTextWeight * (1.0 / (RrfK + 2));
        var docBScore = VectorWeight * (1.0 / (RrfK + 2)) + FullTextWeight * (1.0 / (RrfK + 1));

        // Assert - With weights (0.7 vector, 0.3 full-text), DocA should win
        // because it has the better rank in the higher-weighted search (vector)
        // The scores will be close but not equal due to weighted differences
        docAScore.Should().BeGreaterThan(docBScore, "Vector rank 1 with higher weight (0.7) should win");

        // Verify they're actually different (not exactly equal)
        docAScore.Should().NotBe(docBScore);
    }

    #endregion
}
