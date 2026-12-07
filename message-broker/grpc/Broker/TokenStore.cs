using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GrpcBroker
{
    public class TokenEntry
    {
        [JsonPropertyName("token")] public string Token { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("topics")] public List<string> Topics { get; set; } = new List<string>();

        public bool Allows(string topic)
        {
            return Topics.Contains(topic) || Topics.Contains("*");
        }
    }

    // Part 2, Task 3: reads known publishers and allowed topics from tokens.json
    public class TokenStore
    {
        private const string Prefix = "Bearer ";
        private readonly Dictionary<string, TokenEntry> byToken = new Dictionary<string, TokenEntry>();

        public TokenStore(string path)
        {
            string json = File.ReadAllText(path);
            List<TokenEntry> entries = JsonSerializer.Deserialize<List<TokenEntry>>(json);
            foreach (TokenEntry entry in entries)
            {
                byToken[entry.Token] = entry;
            }
        }

        public TokenEntry FindByHeader(string header)
        {
            if (header == null || !header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string token = header.Substring(Prefix.Length).Trim();
            byToken.TryGetValue(token, out TokenEntry entry);
            return entry;
        }
    }
}
