using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace BlazorPdfChat.Services
{
    public class OllamaClient
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _cfg;
        private readonly string _baseUrl;
        private readonly string _genModel;
        private readonly string _embModel;

        public OllamaClient(IConfiguration cfg)
        {
            try
            {
                _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true })
                {
                    Timeout = TimeSpan.FromMinutes(10)
                };
                _cfg = cfg;
                _baseUrl = _cfg["Ollama:Url"] ?? "http://localhost:11434";
                _genModel = _cfg["Ollama:GenModel"] ?? "llama3";
                _embModel = _cfg["Ollama:EmbModel"] ?? "nomic-embed-text";
                Console.WriteLine($"OllamaClient initialized with base URL: {_baseUrl}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing OllamaClient: {ex.Message}");
                // Use fallback values
                _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true })
                {
                    Timeout = TimeSpan.FromMinutes(10)
                };
                _cfg = cfg;
                _baseUrl = "http://192.168.1.58:11434";
                _genModel = "llama3.1:8b-instruct-q8_0";
                _embModel = "mxbai-embed-large:latest";
            }
        }

        public string GenerationModel => _genModel;
        public string EmbeddingModel => _embModel;

        public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
        {
            var payload = new { model = _embModel, input = text };
            using var res = await _http.PostAsJsonAsync($"{_baseUrl}/api/embeddings", payload, ct);
            res.EnsureSuccessStatusCode();
            using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, default, ct);
            var vec = doc.RootElement.GetProperty("embedding").EnumerateArray().Select(e => (float)e.GetDouble()).ToArray();
            // Some Ollama versions return { embeddings: [ [..] ] }
            if (vec.Length == 0 && doc.RootElement.TryGetProperty("embeddings", out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
                return arr[0].EnumerateArray().Select(e => (float)e.GetDouble()).ToArray();
            }
            return vec;
        }

        public async IAsyncEnumerable<string> GenerateStreamAsync(string prompt, string? model = null, [EnumeratorCancellation] CancellationToken ct = default)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/generate")
            {
                Content = new StringContent(JsonSerializer.Serialize(new { model = model ?? _genModel, prompt, stream = true }), Encoding.UTF8, "application/json")
            };

            using var res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            res.EnsureSuccessStatusCode();
            await foreach (var token in StreamOllama(res, ct))
                yield return token;
        }

        private static async IAsyncEnumerable<string> StreamOllama(HttpResponseMessage res, [EnumeratorCancellation] CancellationToken ct)
        {
            using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (ct.IsCancellationRequested) yield break;
                if (string.IsNullOrWhiteSpace(line)) continue;

                string? response = null;
                try
                {
                    using var json = JsonDocument.Parse(line);
                    if (json.RootElement.TryGetProperty("response", out var r))
                        response = r.GetString() ?? string.Empty;
                }
                catch { /* ignore partial lines */ }

                if (!string.IsNullOrEmpty(response))
                    yield return response;
            }
        }
    }
}
