# Project Memory - EF Core Document RAG API

## Project Overview
A Document RAG (Retrieval Augmented Generation) API using:
- **EF Core 10** with SQL Server 2025 (vector type and Full-Text Search)
- **OpenAI** for embeddings (text-embedding-3-small, 1536 dimensions)
- **Claude (Anthropic)** for LLM responses with multilingual support
- **Hybrid Search** using weighted RRF (70% vector, 30% full-text)

## Key Technologies
- .NET 9 / ASP.NET Core Minimal API
- SQL Server 2025 with native vector type and Full-Text Search
- Testcontainers 4.10.0 (supports .slnx files since 4.7.0)
- PdfPig for PDF text extraction
- DocumentFormat.OpenXml for DOCX text extraction
- NSubstitute for mocking in tests

## Architecture

### Services
- `DocumentService` - Document upload, retrieval, and hybrid search
- `EmbeddingService` - OpenAI embeddings generation
- `LlmService` - Claude responses with prompt injection guards
- `TextExtractionService` - PDF/DOCX/TXT text extraction

### Database Schema
- `Documents` table with `Embedding` column (vector(1536))
- Full-Text catalog and index on `Title` and `Content`
- Created via EF Core migrations (not EnsureCreated)

### Search Algorithm
Weighted RRF (Reciprocal Rank Fusion):
```
Final Score = (0.7 / (k + vector_rank)) + (0.3 / (k + fulltext_rank))
```
Where k=60 (constant to prevent division by zero)

## Important Implementation Details

### SQL Server 2025 in Tests
Tests require SQL Server 2025 for vector type support. Custom Dockerfile at project root:
- `Dockerfile.sqlserver` - SQL Server 2025 with Full-Text Search enabled
- Tests use `ImageFromDockerfileBuilder` to build custom image
- Must use `Database.Migrate()` not `EnsureCreated()` to create Full-Text indexes

### Prompt Injection Guards
Regex-based detection in `LlmService` for:
- System prompt override attempts
- Role/persona manipulation
- Instruction injection
- Encoding bypass attempts (base64, hex, unicode)
- Context manipulation

### File Upload
- Multipart/form-data format
- Supported: PDF, DOCX, TXT
- Automatic text extraction and embedding generation

## Test Structure
- **Unit Tests (107)**: Services, algorithms, prompt injection patterns
- **Integration Tests (6)**: Database operations with real SQL Server
- **Acceptance Tests (20)**: Full API endpoint testing

Note: Run test suites separately to avoid Docker resource contention.

## Common Commands
```bash
# Run all tests
dotnet test

# Run specific test category
dotnet test --filter "Category=Unit"
dotnet test --filter "FullyQualifiedName~Integration"
dotnet test --filter "FullyQualifiedName~Acceptance"

# Run API locally
dotnet run --project src/DocumentSearchApi

# Apply migrations
dotnet ef database update --project src/DocumentSearchApi
```

## Project Structure
```
efcore-document-rag/
├── src/DocumentSearchApi/
│   ├── Controllers/
│   ├── Data/
│   ├── Entities/
│   ├── Migrations/
│   ├── Models/
│   └── Services/
├── test/DocumentSearchApi.Tests/
│   ├── Acceptance/
│   ├── Integration/
│   └── Unit/
├── Dockerfile.sqlserver
└── efcore-document-rag.slnx
```

## Known Issues & Solutions
1. **"Cannot find data type vector"** - Use SQL Server 2025, not 2022
2. **"Cannot find '*.sln'"** - Update Testcontainers to 4.7.0+ for .slnx support
3. **FREETEXTTABLE errors** - Use Migrate() instead of EnsureCreated()
4. **Floating-point test failures** - Use BeApproximately with tolerance for float comparisons
