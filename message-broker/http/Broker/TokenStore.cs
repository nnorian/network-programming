using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HttpBroker
{
    // one line of tokens.json: a token, the name of its publisher, the topics it may publish to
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

    // Part 1, Task 3: the known publishers, read once from a file
    public class TokenStore
    {
        private const string Prefix = "Bearer ";

        // only read after the constructor, so many threads can read it safely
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

        public int Count
        {
            get { return byToken.Count; }
        }

        // "Bearer abc123" -> the entry of abc123;
        // null if there is no header, it is not Bearer, or the token is unknown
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
