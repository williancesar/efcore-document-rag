namespace DocumentSearchApi.Exceptions;

/// <summary>
/// Exception thrown when a requested document is not found in the database.
/// </summary>
public class DocumentNotFoundException : Exception
{
    /// <summary>
    /// Gets the ID of the document that was not found.
    /// </summary>
    public Guid DocumentId { get; }

    public DocumentNotFoundException(Guid documentId)
        : base($"Document with ID '{documentId}' was not found.")
    {
        DocumentId = documentId;
    }

    public DocumentNotFoundException(Guid documentId, Exception innerException)
        : base($"Document with ID '{documentId}' was not found.", innerException)
    {
        DocumentId = documentId;
    }
}
