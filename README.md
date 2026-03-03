# Git Server — Local Ollama-powered Git Assistant

A local service that uses Ollama to answer git questions with context-aware responses. Reads your actual repo state (status, log, diff, branches) to give specific answers.

Two implementations with identical functionality:

| | Go (`go/`) | .NET (`net/`) |
|---|---|---|
| **Runtime** | Go 1.21+ | .NET 10 |
| **CLI framework** | Cobra | System.CommandLine |
| **HTTP** | net/http | ASP.NET Minimal API |
| **Streaming** | bufio.Scanner | ReadAsStreamAsync |

Both expose the same REST API (`POST /ask` with SSE, `GET /health`) and CLI (`serve`, `ask` commands), and use the same env vars (`OLLAMA_URL`, `MODEL`, `ADDR`).

## Getting Started

### Prerequisites

- macOS with Homebrew
- Git installed
- Go 1.21+ (`brew install go`) and/or .NET 10 (`brew install dotnet`)

### 1. Install Ollama

```bash
brew install ollama
```

### 2. Start the Ollama service

```bash
brew services start ollama
```

Verify it's running:

```bash
curl -s http://localhost:11434/api/tags
```

You should see a JSON response (e.g. `{"models":[]}`).

### 3. Pull a model

```bash
ollama pull llama3.2
```

This downloads ~2GB. Wait for it to complete before proceeding.

Verify the model is available:

```bash
ollama list
```

### 4. Build and run

#### Go

```bash
cd go
make build
./bin/git-ask ask "how do I undo my last commit?"
./bin/git-ask ask --repo /path/to/repo "summarize recent changes"
./bin/git-ask serve
```

#### .NET

```bash
cd net
dotnet build
dotnet run --project src/GitServer.Cli -- ask "how do I undo my last commit?"
dotnet run --project src/GitServer.Cli -- ask --repo /path/to/repo "summarize recent changes"
dotnet run --project src/GitServer.Cli -- serve
```

You can also run the .NET API server standalone:

```bash
dotnet run --project src/GitServer.Api
```

## REST API

Both implementations serve the same endpoints:

```bash
# Ask a question (SSE streaming response)
curl -N -X POST http://localhost:8080/ask \
  -H "Content-Type: application/json" \
  -d '{"question": "how do I squash my last 3 commits?"}'

# With repo context
curl -N -X POST http://localhost:8080/ask \
  -H "Content-Type: application/json" \
  -d '{"question": "what files have I changed?", "repo_path": "/path/to/repo"}'

# Health check
curl http://localhost:8080/health
```

## Tear Down

### Remove a pulled model

```bash
ollama rm llama3.2
```

To see all installed models first:

```bash
ollama list
```

### Stop the Ollama service

```bash
brew services stop ollama
```

### Uninstall Ollama entirely

```bash
brew services stop ollama
brew uninstall ollama
```

### Clean up build artifacts

```bash
cd go && make clean
```
