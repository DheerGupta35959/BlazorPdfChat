using BlazorPdfChat.Models;
using LiteDB;

namespace BlazorPdfChat.Services
{
    public class VectorStoreService
    {
        private readonly string _dbPath;

        public VectorStoreService(IConfiguration cfg)
        {
            try
            {
                _dbPath = cfg["Storage:LiteDbPath"] ?? Path.Combine("Data", "index.db");
                Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
                Console.WriteLine($"VectorStoreService initialized with database path: {Path.GetFullPath(_dbPath)}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing VectorStoreService: {ex.Message}");
                // Use fallback values
                _dbPath = Path.Combine("Data", "index.db");
                Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
            }
        }

        public void UpsertMany(IEnumerable<ChunkDocument> docs)
        {
            using var db = new LiteDatabase(_dbPath);
            var col = db.GetCollection<ChunkDocument>("chunks");
            col.EnsureIndex(x => x.Source);
            foreach (var d in docs)
            {
                col.Upsert(d);
            }
        }

        public List<(ChunkDocument Doc, float Score)> TopKSimilar(float[] query, int k = 6)
        {
            using var db = new LiteDatabase(_dbPath);
            var col = db.GetCollection<ChunkDocument>("chunks");
            var all = col.FindAll().ToList();
            var scored = all.Select(d => (Doc: d, Score: CosineSimilarity(query, d.Embedding))).OrderByDescending(t => t.Score).Take(k).ToList();
            return scored;
        }

        private static float CosineSimilarity(float[] a, float[] b)
        {
            if (a.Length != b.Length || a.Length == 0) return 0f;
            double dot = 0, na = 0, nb = 0;
            for (int i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                na += a[i] * a[i];
                nb += b[i] * b[i];
            }
            return (float)(dot / (Math.Sqrt(na) * Math.Sqrt(nb) + 1e-8));
        }
    }
}
