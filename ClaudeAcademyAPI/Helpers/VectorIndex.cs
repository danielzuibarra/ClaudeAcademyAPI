using System;
using System.Collections.Generic;
using System.Text;

namespace ClaudeAcademyAPI.Helpers
{
    public class VectorIndex
    {
        private readonly List<(float[] Vector, string Content)> _items = new();

        public void AddVector(float[] vector, string content)
            => _items.Add((vector, content));

        public List<(string Content, float Distance)> Search(float[] query, int k = 1)
            => _items
                .Select(i => (i.Content, Distance: CosineDistance(query, i.Vector)))
                .OrderBy(r => r.Distance)   // menor distancia = más parecido
                .Take(k)
                .ToList();

        private static float CosineDistance(float[] a, float[] b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException("Los vectores deben tener la misma dimensión");

            float dot = 0, normA = 0, normB = 0;
            for (int i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                normA += a[i] * a[i];
                normB += b[i] * b[i];
            }
            return (float)(1 - dot / (Math.Sqrt(normA) * Math.Sqrt(normB)));
        }
    }
}
