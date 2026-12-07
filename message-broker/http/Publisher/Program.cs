using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace HttpPublisher
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine("usage: Publisher <broker address> <topic> <name> [token]");
                Console.WriteLine("example: Publisher http://localhost:8080 grades teacher tok-teacher");
                return;
            }

            string broker = args[0].StartsWith("http") ? args[0].TrimEnd('/') : "http://" + args[0].TrimEnd('/');
            string topic = args[1];
            string name = args[2];
            string token = args.Length >= 4 ? args[3] : null;

            using HttpClient http = new HttpClient();
            if (!string.IsNullOrEmpty(token))
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            string url = $"{broker}/topics/{Uri.EscapeDataString(topic)}/messages";
            Console.WriteLine($"publishing to [{topic}] as {name}; type a line and press Enter");

            string line;
            while ((line = Console.ReadLine()) != null)
            {
                if (line.Trim().Length == 0) continue;

                string json = JsonSerializer.Serialize(new { sender = name, body = line });
                using StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

                try
                {
                    HttpResponseMessage response = http.PostAsync(url, content).GetAwaiter().GetResult();
                    string body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                    if (response.StatusCode == HttpStatusCode.Accepted)
                    {
                        using JsonDocument doc = JsonDocument.Parse(body);
                        long id = doc.RootElement.GetProperty("id").GetInt64();
                        Console.WriteLine("  sent, id " + id);
                    }
                    else if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        Console.WriteLine("  401: token missing or unknown");
                    }
                    else if (response.StatusCode == HttpStatusCode.Forbidden)
                    {
                        Console.WriteLine("  403: this token may not publish to " + topic);
                    }
                    else
                    {
                        Console.WriteLine($"  error {(int)response.StatusCode}: {body}");
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine("  error: " + e.Message);
                }
            }
        }
    }
}
