using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ClaudeAcademyAPI.Helpers
{
    public static class RAGHelper
    {
        public static string[] ChunkByChar(string text, int chunkSize = 150, int chunkOverlap = 20)
        {
            var chunks = new List<string>();
            int startIdx = 0;

            while (startIdx < text.Length)
            {
                int endIdx = Math.Min(startIdx + chunkSize, text.Length);
                string chunkText = text.Substring(startIdx, endIdx - startIdx);
                chunks.Add(chunkText);

                startIdx = endIdx < text.Length
                    ? endIdx - chunkOverlap
                    : text.Length;
            }

            return chunks.ToArray();
        }



        public static string[] ChunkBySentence(string text, int maxSentencesPerChunk = 5, int overlapSentences = 1)
        {
            string[] sentences = Regex.Split(text, @"(?<=[.!?])\s+");
            var chunks = new List<string>();
            int startIdx = 0;
            int step = Math.Max(1, maxSentencesPerChunk - overlapSentences);

            while (startIdx < sentences.Length)
            {
                int endIdx = Math.Min(startIdx + maxSentencesPerChunk, sentences.Length);
                string chunkText = string.Join(" ", sentences, startIdx, endIdx - startIdx);
                chunks.Add(chunkText);

                startIdx += step;
            }

            return chunks.ToArray();
        }

        public static string[] ChunkBySection(string documentText)
        {
            return Regex.Split(documentText, @"\n## ");
        }
    }
}
