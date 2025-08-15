namespace BlazorPdfChat.Services
{
    public class TextChunker
    {
        public TextChunker()
        {
            try
            {
                Console.WriteLine("TextChunker initialized successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing TextChunker: {ex.Message}");
            }
        }

        public IEnumerable<string> Split(string text, int chunkSize = 1200, int overlap = 200)
        {
            if (string.IsNullOrWhiteSpace(text)) yield break;

            int start = 0;
            while (start < text.Length)
            {
                int len = Math.Min(chunkSize, text.Length - start);
                yield return text.Substring(start, len);
                if (start + len >= text.Length) break;
                start += (chunkSize - overlap);
                if (start < 0) start = 0;
            }
        }
    }
}
