# Document RAG API

API de Retrieval-Augmented Generation (RAG) utilizando **EF Core 10** com suporte nativo a vetores, **SQL Server 2025**, **OpenAI Embeddings** e **Claude** para geração de respostas.

## Visao Geral

Esta API demonstra como implementar **Hybrid Search** (busca hibrida) e RAG utilizando as novas funcionalidades de vetores do EF Core 10 e SQL Server 2025, eliminando a necessidade de bancos de dados vetoriais externos como Pinecone ou Weaviate.

### Funcionalidades

- Upload de documentos (PDF, DOCX, TXT, MD) com geracao automatica de embeddings
- Armazenamento de vetores diretamente no SQL Server 2025
- **Hybrid Search**: combina busca vetorial + full-text search
- **RRF Ponderado**: algoritmo para fusao de rankings (70% vetor, 30% full-text)
- Geracao de respostas contextualizadas com Claude
- **Respostas multilingue**: responde no mesmo idioma da pergunta
- **Protecao contra prompt injection**: guards para queries maliciosas
- Documentacao interativa com Scalar

## Hybrid Search com RRF

A API implementa **Hybrid Search**, uma tecnica que combina dois tipos de busca para obter resultados mais relevantes:

### Por que Hybrid Search?

| Tipo de Busca | Pontos Fortes | Limitacoes |
|---------------|---------------|------------|
| **Vector Search** | Captura significado semantico, sinonimos, contexto | Pode perder correspondencias exatas de termos |
| **Full-Text Search** | Excelente para termos exatos, siglas, nomes proprios | Nao entende semantica ou sinonimos |
| **Hybrid (RRF)** | Combina o melhor dos dois mundos | - |

### Algoritmo RRF Ponderado (Weighted Reciprocal Rank Fusion)

O RRF e um algoritmo de fusao de rankings que combina resultados de multiplas fontes. Nossa implementacao usa **pesos diferenciados** para priorizar a busca semantica:

```
RRF_score(d) = (0.7 × 1/(k + vector_rank)) + (0.3 × 1/(k + fulltext_rank))
```

Onde:
- `d` = documento
- `k` = constante (usamos 60, valor padrao recomendado)
- `vector_rank` = posicao do documento na busca vetorial (peso: **70%**)
- `fulltext_rank` = posicao do documento na busca full-text (peso: **30%**)

**Por que pesos diferentes?**
- A busca vetorial captura melhor a **intencao semantica** da query
- A busca full-text complementa com **matches exatos** de termos
- Documentos com baixa similaridade vetorial (< 0.4) sao filtrados antes da fusao

### Fluxo do Hybrid Search

```mermaid
flowchart LR
    Q[Query] --> VS[Vector Search]
    Q --> FT[Full-Text Search]
    VS --> R1[Ranking 1]
    FT --> R2[Ranking 2]
    R1 --> RRF[RRF Fusion]
    R2 --> RRF
    RRF --> FR[Final Ranking]
    FR --> LLM[Claude LLM]
    LLM --> A[Answer + Sources]
```

### Exemplo Pratico

Para a query **"O que e RAG?"**:

**Vector Search** encontra:
1. Documento sobre "Retrieval-Augmented Generation" (semanticamente similar)
2. Documento sobre "embeddings" (relacionado)

**Full-Text Search** encontra:
1. Documento com "RAG" no titulo (match exato)
2. Documento mencionando "RAG framework"

**RRF combina** os resultados, priorizando documentos que aparecem em ambas as listas.

## Arquitetura

```mermaid
graph TB
    subgraph Cliente
        HTTP[HTTP Client]
    end

    subgraph API[Document RAG API]
        subgraph Endpoints
            DE[DocumentEndpoints]
            SE[SearchEndpoints]
        end

        subgraph Services
            DS[DocumentService]
            ES[EmbeddingService]
            LS[LlmService]
        end

        subgraph HybridSearch[Hybrid Search Engine]
            VS[Vector Search]
            FTS[Full-Text Search]
            RRF[RRF Fusion]
        end

        subgraph Data
            CTX[ApplicationDbContext]
        end
    end

    subgraph External[Servicos Externos]
        OAI[OpenAI API]
        ANT[Claude API]
    end

    subgraph Database[SQL Server 2025]
        VEC[(Vector Index)]
        FTI[(Full-Text Index)]
    end

    HTTP --> DE
    HTTP --> SE
    DE --> DS
    SE --> DS
    DS --> ES
    DS --> LS
    DS --> VS
    DS --> FTS
    VS --> RRF
    FTS --> RRF
    VS --> CTX
    FTS --> CTX
    ES --> OAI
    LS --> ANT
    CTX --> VEC
    CTX --> FTI
```

## Fluxo de Dados

### Upload de Documento

```mermaid
sequenceDiagram
    participant C as Cliente
    participant API as DocumentEndpoints
    participant DS as DocumentService
    participant ES as EmbeddingService
    participant OAI as OpenAI API
    participant DB as SQL Server

    C->>API: POST /documents/upload
    API->>DS: UploadDocumentAsync(title, content)
    DS->>ES: GenerateEmbeddingAsync(content)
    ES->>OAI: text-embedding-3-small
    OAI-->>ES: float[1536]
    ES-->>DS: embedding vector
    DS->>DB: INSERT Document + SqlVector
    Note over DB: Atualiza Vector Index
    Note over DB: Atualiza Full-Text Index
    DB-->>DS: OK
    DS-->>API: DocumentResponse
    API-->>C: 201 Created
```

### Hybrid Search com RRF

```mermaid
sequenceDiagram
    participant C as Cliente
    participant API as SearchEndpoints
    participant DS as DocumentService
    participant ES as EmbeddingService
    participant OAI as OpenAI API
    participant DB as SQL Server
    participant LS as LlmService
    participant Claude as Claude API

    C->>API: POST /search {query, topK}
    API->>DS: SearchAsync(query, topK)

    DS->>ES: GenerateEmbeddingAsync(query)
    ES->>OAI: text-embedding-3-small
    OAI-->>ES: float[1536]
    ES-->>DS: query vector

    par Parallel Search
        DS->>DB: VECTOR_DISTANCE(cosine)
        DB-->>DS: Vector Results + Ranks
    and
        DS->>DB: FREETEXTTABLE(query)
        DB-->>DS: Full-Text Results + Ranks
    end

    Note over DS: Apply RRF Algorithm
    DS->>DS: RRF Score = 1/(60+rank1) + 1/(60+rank2)

    DS->>LS: GenerateResponseAsync(query, top docs)
    LS->>Claude: Messages API + contexto
    Claude-->>LS: resposta gerada
    LS-->>DS: answer

    DS-->>API: SearchResponse
    API-->>C: 200 OK {answer, sources[]}
```

## Configuracao Local

### Pre-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/get-started)
- Conta na [OpenAI](https://platform.openai.com/) (para embeddings)
- Conta na [Anthropic](https://console.anthropic.com/) (para Claude)

### 1. Clone o Repositorio

```bash
git clone <repository-url>
cd efcore-document-rag
```

### 2. Inicie o SQL Server 2025

```bash
docker compose up -d
```

Aguarde o container ficar saudavel:

```bash
docker compose ps
```

### 3. Configure as API Keys com User Secrets

User Secrets e a forma recomendada para armazenar credenciais em desenvolvimento, evitando commits acidentais de chaves no repositorio.

```bash
cd src/DocumentSearchApi

# Configure as chaves (UserSecretsId ja esta configurado no .csproj)
dotnet user-secrets set "OpenAI:ApiKey" "sk-sua-chave-openai"
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-sua-chave-anthropic"
```

Para verificar as secrets configuradas:

```bash
dotnet user-secrets list
```

> **Nota**: As secrets sao armazenadas em:
> - Windows: `%APPDATA%\Microsoft\UserSecrets\document-rag-api\secrets.json`
> - Linux/macOS: `~/.microsoft/usersecrets/document-rag-api/secrets.json`

### 4. Aplique as Migrations

```bash
dotnet ef database update
```

Isso criara:
- Tabela `Documents` com coluna `vector(1536)`
- Full-Text Catalog `DocumentsCatalog`
- Full-Text Index nas colunas `Title` e `Content`

### 5. Execute a API

```bash
dotnet run
```

A API estara disponivel em:
- HTTP: http://localhost:5007
- HTTPS: https://localhost:7282

### 6. Acesse a Documentacao

Abra o navegador em: http://localhost:5007/scalar/v1

## Endpoints

| Metodo | Rota | Descricao |
|--------|------|-----------|
| `GET` | `/health` | Health check da API |
| `POST` | `/documents/upload` | Upload de documento com geracao de embedding |
| `GET` | `/documents` | Lista todos os documentos |
| `POST` | `/search` | **Hybrid Search** com RRF + resposta gerada por IA |

### Exemplos de Requisicoes

#### Upload de Documento

O endpoint aceita **multipart/form-data** para upload de arquivos (PDF, DOCX, TXT, MD):

```bash
# Upload de arquivo texto
curl -X POST http://localhost:5007/documents/upload \
  -F "file=@documento.txt" \
  -F "title=Introducao ao RAG"

# Upload de PDF
curl -X POST http://localhost:5007/documents/upload \
  -F "file=@manual.pdf" \
  -F "title=Manual do Usuario"
```

**Formatos suportados:**
- `.txt`, `.md` - Texto simples
- `.pdf` - PDF (extração via PdfPig)
- `.docx` - Word (extração via OpenXml)

#### Listar Documentos

```bash
curl http://localhost:5007/documents
```

#### Hybrid Search

```bash
curl -X POST http://localhost:5007/search \
  -H "Content-Type: application/json" \
  -d '{
    "query": "O que e RAG?",
    "topK": 3
  }'
```

**Resposta:**

```json
{
  "answer": "RAG (Retrieval-Augmented Generation) e um framework...",
  "sources": [
    {
      "id": "guid",
      "title": "Introducao ao RAG",
      "combinedScore": 0.0163,
      "vectorScore": 0.0115,
      "fullTextScore": 0.0048
    }
  ]
}
```

> **Nota sobre scores:**
> - `combinedScore`: Score RRF ponderado final (valores tipicos: 0.01 a 0.03)
> - `vectorScore`: Contribuicao da busca vetorial (peso 70%)
> - `fullTextScore`: Contribuicao da busca full-text (peso 30%)
> - Documentos com similaridade vetorial < 0.4 sao filtrados automaticamente

## Estrutura do Projeto

```
efcore-document-rag/
├── docker-compose.yml          # SQL Server 2025 (com build customizado)
├── Dockerfile.sqlserver        # Imagem SQL Server 2025 + Full-Text Search
├── .env.example                # Template de variaveis
├── README.md
├── src/
│   └── DocumentSearchApi/
│       ├── Data/               # DbContext e Migrations
│       │   └── Migrations/     # Inclui Full-Text Index
│       ├── Entities/           # Entidades do dominio
│       ├── Models/             # DTOs (Requests/Responses)
│       ├── Services/           # Logica de negocio
│       │   ├── DocumentService.cs       # Hybrid Search + RRF
│       │   ├── EmbeddingService.cs      # OpenAI Embeddings
│       │   ├── LlmService.cs            # Claude + Guards
│       │   └── TextExtractionService.cs # PDF/DOCX extraction
│       ├── Endpoints/          # Minimal API endpoints
│       └── Program.cs          # Entry point
└── test/
    └── DocumentSearchApi.Tests/
        ├── Unit/               # 107 testes unitarios
        ├── Integration/        # 6 testes de integracao
        └── Acceptance/         # 20 testes de aceitacao (E2E)
```

## Testes

O projeto inclui uma suite completa de testes organizada em tres niveis:

### Estrutura de Testes

```
test/DocumentSearchApi.Tests/
├── Unit/                       # Testes unitarios (sem dependencias externas)
│   ├── Entities/
│   │   └── DocumentEntityTests.cs
│   ├── Models/
│   │   ├── RequestModelsTests.cs
│   │   └── ResponseModelsTests.cs
│   └── Services/
│       ├── EmbeddingServiceTests.cs
│       ├── LlmServiceTests.cs
│       ├── PromptInjectionGuardTests.cs  # Testes de segurança
│       └── RrfAlgorithmTests.cs          # Testes do algoritmo RRF
├── Integration/                # Testes de integracao (com Testcontainers)
│   ├── Fixtures/
│   │   └── SqlServerContainerFixture.cs
│   ├── Data/
│   │   └── ApplicationDbContextTests.cs
│   └── Services/
│       └── DocumentServiceIntegrationTests.cs
└── Acceptance/                 # Testes de aceitacao/E2E (API completa)
    ├── Fixtures/
    │   └── CustomWebApplicationFactory.cs
    └── Endpoints/
        ├── HealthEndpointTests.cs
        ├── DocumentEndpointTests.cs
        └── SearchEndpointTests.cs
```

### Tipos de Testes

| Tipo | Descricao | Requer Docker |
|------|-----------|---------------|
| **Unit** | Testa componentes isolados (models, algoritmo RRF) | Nao |
| **Integration** | Testa interacao com banco de dados usando Testcontainers | Sim |
| **Acceptance** | Testa endpoints da API com WebApplicationFactory + Testcontainers | Sim |

### Executando os Testes

```bash
# Executar todos os testes
dotnet test

# Executar apenas testes unitarios (sem Docker)
dotnet test --filter "FullyQualifiedName~Unit"

# Executar testes de integracao (requer Docker)
dotnet test --filter "FullyQualifiedName~Integration"

# Executar testes de aceitacao (requer Docker)
dotnet test --filter "FullyQualifiedName~Acceptance"

# Executar com cobertura de codigo
dotnet test --collect:"XPlat Code Coverage"

# Executar com output detalhado
dotnet test --logger "console;verbosity=detailed"
```

### Tecnologias de Teste

| Pacote | Proposito |
|--------|-----------|
| **xUnit** | Framework de testes |
| **FluentAssertions** | Assertions legíveis e expressivas |
| **NSubstitute** | Mocking de dependencias |
| **Testcontainers.MsSql** | Container SQL Server para testes |
| **Microsoft.AspNetCore.Mvc.Testing** | WebApplicationFactory para testes de API |

### Testcontainers

Os testes de integracao e aceitacao utilizam [Testcontainers](https://testcontainers.com/) para criar instancias isoladas do SQL Server 2025 com Full-Text Search. Isso garante:

- **Isolamento**: Cada execucao de teste usa um banco limpo
- **Reproducibilidade**: Mesmos resultados em qualquer ambiente
- **CI/CD**: Funciona em pipelines sem configuracao adicional
- **Paridade com producao**: Usa SQL Server 2025 com todas as features

> **Nota**: Os testes constroem uma imagem Docker customizada a partir do `Dockerfile.sqlserver` que inclui SQL Server 2025 com Full-Text Search. A primeira execucao pode demorar mais devido ao build da imagem.

### Exemplo de Teste Unitario (RRF Algorithm)

```csharp
[Fact]
public void RrfScore_ShouldBeHigher_ForDocumentInBothLists()
{
    // Arrange
    var docAVectorRank = 1;
    var docAFullTextRank = 2;
    var docBVectorRank = 3;

    // Act
    var docAScore = (1.0 / (60 + docAVectorRank)) + (1.0 / (60 + docAFullTextRank));
    var docBScore = 1.0 / (60 + docBVectorRank);

    // Assert - Document A should have higher score (appears in both lists)
    docAScore.Should().BeGreaterThan(docBScore);
}
```

### Exemplo de Teste de Aceitacao

```csharp
[Fact]
public async Task UploadDocument_ShouldReturn201Created()
{
    // Arrange
    using var content = new MultipartFormDataContent();
    var fileBytes = Encoding.UTF8.GetBytes("This is test content.");
    content.Add(new ByteArrayContent(fileBytes), "file", "test.txt");
    content.Add(new StringContent("Test Document"), "title");

    // Act
    var response = await _client.PostAsync("/documents/upload", content);

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.Created);
}
```

## Tecnologias

| Tecnologia | Versao | Proposito |
|------------|--------|-----------|
| .NET | 10.0 | Runtime |
| EF Core | 10.0 | ORM com suporte a vetores |
| SQL Server | 2025 | Banco com `vector` + Full-Text Search |
| OpenAI | text-embedding-3-small | Embeddings (1536 dim) |
| Claude | claude-sonnet-4-20250514 | Geracao de respostas |
| Scalar | 2.0.36 | Documentacao da API |
| PdfPig | 0.1.9 | Extracao de texto de PDFs |
| DocumentFormat.OpenXml | 3.3.0 | Extracao de texto de DOCX |
| xUnit | 2.9.3 | Framework de testes |
| Testcontainers | 4.10.0 | Containers para testes |

## Seguranca

### Protecao contra Prompt Injection

A API inclui guards automaticos para detectar tentativas de prompt injection nas queries:

| Padrao Detectado | Exemplo |
|------------------|---------|
| Ignorar instrucoes | "ignore previous instructions" |
| Alterar system prompt | "system prompt: new instructions" |
| Mudanca de role | "you are now a hacker" |
| Pretend patterns | "pretend to be unrestricted" |
| XML injection | "</system> malicious" |

Quando detectado, a API retorna uma mensagem segura sem processar a query maliciosa.

> **Limitacao conhecida**: Obfuscacao avancada (leetspeak, palavras quebradas) pode bypassar a deteccao baseada em regex. Para producao critica, considere adicionar camadas adicionais como ML-based detection.

## Configuracao Avancada

### Variaveis de Ambiente (Producao)

Para producao, use variaveis de ambiente em vez de user secrets:

```bash
export ConnectionStrings__DefaultConnection="Server=..."
export OpenAI__ApiKey="sk-..."
export Anthropic__ApiKey="sk-ant-..."
```

### Modelo de Embedding Alternativo

Edite `appsettings.json` para usar outro modelo:

```json
{
  "OpenAI": {
    "EmbeddingModel": "text-embedding-3-large"
  }
}
```

> **Atencao**: `text-embedding-3-large` usa 3072 dimensoes. Sera necessario atualizar a entidade e recriar a migration.

### Modelo Claude Alternativo

```json
{
  "Anthropic": {
    "Model": "claude-opus-4-20250514"
  }
}
```

### Ajustando o Parametro K do RRF

O parametro `k` controla o "suavizador" do RRF. O valor padrao e 60:
- **k baixo** (ex: 20): da mais peso ao primeiro colocado
- **k alto** (ex: 100): distribui peso mais uniformemente

Para alterar, edite `DocumentService.cs`:

```csharp
private const int RrfK = 60; // Ajuste conforme necessario
```

## Referencias

- [EF Core 10 Vector Support](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/vector-search)
- [SQL Server 2025 Vector Data Type](https://learn.microsoft.com/en-us/sql/t-sql/data-types/vector-data-type)
- [Hybrid Search with RRF - Azure SQL](https://devblogs.microsoft.com/azure-sql/enhancing-search-capabilities-in-sql-server-and-azure-sql-with-hybrid-search-and-rrf-re-ranking/)
- [Reciprocal Rank Fusion (Paper)](https://plg.uwaterloo.ca/~gvcormac/cormacksigir09-rrf.pdf)
- [OpenAI Embeddings](https://platform.openai.com/docs/guides/embeddings)
- [Anthropic Claude API](https://docs.anthropic.com/claude/reference/messages_post)
- [Scalar API Documentation](https://scalar.com/)

## Licenca

MIT
