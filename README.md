# Blazor PDF Chatbot (Local + Free)

A Blazor Server app that turns your PDFs into a private chatbot using **Ollama**.

## Prerequisites
- .NET 8 SDK
- [Ollama](https://ollama.com) installed and running: `ollama serve`
- Pull models:
  ```bash
  ollama pull llama3
  ollama pull nomic-embed-text
  ```

## Run
```bash
# From solution root
cd BlazorPdfChat

# Restore & run
dotnet restore
dotnet run
```
Then open `https://localhost:5001` (or the URL shown).

## Use
1. Go to **Ingest** page (home)
2. Upload PDFs (stored in `Docs/`)
3. Click **Ingest All PDFs** (embeds & indexes chunks in LiteDB)
4. Go to **Chat** and start asking questions

## Configuration
Edit `appsettings.json` to change model names or Ollama URL.

## Notes
- Everything is local: PDFs, embeddings, and generation.
- LiteDB is fine for small/medium corpora. For bigger data, consider SQLite + vector extensions.
- The app streams tokens from Ollama, so answers appear in real time.