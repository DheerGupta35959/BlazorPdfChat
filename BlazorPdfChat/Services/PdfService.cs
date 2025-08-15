using UglyToad.PdfPig;

namespace BlazorPdfChat.Services
{
    public class PdfService
    {
        private readonly string _docsDir;
        private readonly TextChunker _chunker;

        public PdfService(IConfiguration cfg, TextChunker chunker)
        {
            try
            {
                _docsDir = cfg["Storage:DocsDir"] ?? "Docs";
                Directory.CreateDirectory(_docsDir);
                _chunker = chunker;
                Console.WriteLine($"PdfService initialized with docs directory: {Path.GetFullPath(_docsDir)}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing PdfService: {ex.Message}");
                // Use fallback values
                _docsDir = "Docs";
                Directory.CreateDirectory(_docsDir);
                _chunker = chunker;
            }
        }

        public IEnumerable<string> ListPdfs() => Directory.EnumerateFiles(_docsDir, "*.pdf").Select(Path.GetFileName)!;

        public async IAsyncEnumerable<(string FileName, string Chunk)> ExtractChunksAsync(string fileName, int chunkSize = 1200, int overlap = 200)
        {
            var path = Path.Combine(_docsDir, fileName);
            if (!File.Exists(path)) yield break;

            var text = await Task.Run(() => ExtractText(path));
            foreach (var chunk in _chunker.Split(text, chunkSize, overlap))
                yield return (fileName, chunk);
        }

        public static string ExtractText(string path)
        {
            using var doc = PdfDocument.Open(path);
            var sb = new System.Text.StringBuilder();
            foreach (var page in doc.GetPages())
            {
                foreach (var word in page.GetWords())
                {
                    sb.Append(word.Text);
                    sb.Append(' ');
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        public async Task SaveUploadedAsync(Stream stream, string fileName)
        {
            try
            {
                var dest = Path.Combine(_docsDir, fileName);
                Console.WriteLine($"Saving file to: {dest}");

                // Ensure the directory exists
                Directory.CreateDirectory(_docsDir);

                using var fs = File.Create(dest);
                await stream.CopyToAsync(fs);

                Console.WriteLine($"File saved successfully: {dest}");

                // Verify the file was created
                if (File.Exists(dest))
                {
                    var fileInfo = new FileInfo(dest);
                    Console.WriteLine($"File size: {fileInfo.Length} bytes");
                }
                else
                {
                    Console.WriteLine("File was not created!");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in SaveUploadedAsync: {ex.Message}");
                throw;
            }
        }
    }
}
