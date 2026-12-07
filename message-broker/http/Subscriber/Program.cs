using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace HttpSubscriber
{
    public class Message
    {
        [JsonPropertyName("id")] public long Id { get; set; }
        [JsonPropertyName("topic")] public string Topic { get; set; }
        [JsonPropertyName("sender")] public string Sender { get; set; }
        [JsonPropertyName("body")] public string Body { get; set; }
        [JsonPropertyName("time")] public DateTime Time { get; set; }
    }

    public static class Program
    {
        public static void Main(string[] args)
        {
            if (args.Length < 1)
            {
                Console.WriteLine("usage: Subscriber <broker address> [topic]");
                Console.WriteLine("example: Subscriber http://localhost:8080 grades");
                Console.WriteLine("         Subscriber http://localhost:8080          (list topics)");
                return;
            }

            string broker = args[0].StartsWith("http") ? args[0].TrimEnd('/') : "http://" + args[0].TrimEnd('/');

            using HttpClient http = new HttpClient();
            http.Timeout = Timeout.InfiniteTimeSpan;

            if (args.Length == 1)
            {
                string listJson = http.GetStringAsync(broker + "/topics").GetAwaiter().GetResult();
                using JsonDocument doc = JsonDocument.Parse(listJson);
                if (doc.RootElement.GetArrayLength() == 0)
                {
                    Console.WriteLine("(no topics)");
                    return;
                }
                foreach (JsonElement item in doc.RootElement.EnumerateArray())
                {
                    string t = item.GetProperty("topic").GetString();
                    int size = item.GetProperty("size").GetInt32();
                    Console.WriteLine($"{t}: {size} messages");
                }
                return;
            }

            string topic = args[1];
            string url = $"{broker}/topics/{Uri.EscapeDataString(topic)}/stream";

            try
            {
                using HttpResponseMessage response = http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"error: {(int)response.StatusCode} {response.StatusCode}");
                    return;
                }

                Console.WriteLine($"subscribed to [{topic}]; Ctrl+C to stop");
                using Stream stream = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult();
                using StreamReader reader = new StreamReader(stream);

                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    Message msg = JsonSerializer.Deserialize<Message>(line);
                    if (msg != null)
                    {
                        Console.WriteLine($"[{msg.Topic}] {msg.Sender}: {msg.Body}");
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("disconnected: " + e.Message);
            }
        }
    }
}
