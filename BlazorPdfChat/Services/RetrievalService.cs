using BlazorPdfChat.Models;
using System.Runtime.CompilerServices;

namespace BlazorPdfChat.Services
{
    public class RetrievalService
    {
        private readonly OllamaClient _ollama;
        private readonly VectorStoreService _store;

        public RetrievalService(OllamaClient ollama, VectorStoreService store)
        {
            try
            {
                _ollama = ollama;
                _store = store;
                Console.WriteLine("RetrievalService initialized successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing RetrievalService: {ex.Message}");
                throw; // Re-throw as this service is critical
            }
        }

        public async Task IngestPdfAsync(string fileName, IAsyncEnumerable<(string FileName, string Chunk)> chunks, CancellationToken ct = default)
        {
            var batch = new List<ChunkDocument>();
            await foreach (var (src, text) in chunks.WithCancellation(ct))
            {
                var emb = await _ollama.EmbedAsync(text, ct);
                batch.Add(new ChunkDocument { Source = src, Text = text, Embedding = emb });
                if (batch.Count >= 16)
                {
                    _store.UpsertMany(batch);
                    batch.Clear();
                }
            }
            if (batch.Count > 0) _store.UpsertMany(batch);
        }

        public async IAsyncEnumerable<string> AskAsync(string question, int topK = 6, [EnumeratorCancellation] CancellationToken ct = default)
        {
            var qEmb = await _ollama.EmbedAsync(question, ct);
            var top = _store.TopKSimilar(qEmb, topK);
            var context = string.Join("\n\n---\n\n", top.Select(t => $"Source: {t.Doc.Source}\n{t.Doc.Text}"));
            var prompt = $"You are a helpful assistant. Answer ONLY using the CONTEXT below. If unsure, say you don't know.\n\nCONTEXT:\n{context}\n\nQUESTION: {question}\n\nAnswer:";

            await foreach (var token in _ollama.GenerateStreamAsync(prompt, null, ct))
            {
                yield return token;
            }
        }
    }
}
