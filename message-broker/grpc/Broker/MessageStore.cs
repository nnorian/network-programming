using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using BrokerProto;
using Google.Protobuf.WellKnownTypes;

namespace GrpcBroker
{
    // Part 2, Task 2: persists gRPC messages on disk (temp file, then atomic replace) and reloads at start
    public class MessageStore
    {
        private class StoredMessage
        {
            [JsonPropertyName("id")] public long Id { get; set; }
            [JsonPropertyName("topic")] public string Topic { get; set; }
            [JsonPropertyName("sender")] public string Sender { get; set; }
            [JsonPropertyName("body")] public string Body { get; set; }
            [JsonPropertyName("time")] public DateTime Time { get; set; }
        }

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        private readonly string folder;

        public MessageStore(string folder)
        {
            this.folder = folder;
            Directory.CreateDirectory(folder);
        }

        public Dictionary<string, List<Message>> LoadAll()
        {
            Dictionary<string, List<Message>> topics = new Dictionary<string, List<Message>>();

            foreach (string file in Directory.GetFiles(folder, "*.json"))
            {
                string topic = Path.GetFileNameWithoutExtension(file);
                try
                {
                    string json = File.ReadAllText(file);
                    List<StoredMessage> stored = JsonSerializer.Deserialize<List<StoredMessage>>(json) ?? new List<StoredMessage>();
                    List<Message> messages = new List<Message>(stored.Count);
                    foreach (StoredMessage s in stored)
                    {
                        messages.Add(new Message
                        {
                            Id = s.Id,
                            Topic = s.Topic,
                            Sender = s.Sender,
                            Body = s.Body,
                            Time = Timestamp.FromDateTime(DateTime.SpecifyKind(s.Time, DateTimeKind.Utc))
                        });
                    }
                    topics[topic] = messages;
                    Console.WriteLine($"loaded [{topic}]: {messages.Count} messages");
                }
                catch (Exception e)
                {
                    Console.WriteLine($"cannot read {file}: {e.Message}");
                }
            }
            return topics;
        }

        public void Save(string topic, List<Message> messages)
        {
            if (topic.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || topic.Contains(".."))
            {
                throw new ArgumentException("bad topic name: " + topic);
            }

            List<StoredMessage> stored = new List<StoredMessage>(messages.Count);
            foreach (Message m in messages)
            {
                stored.Add(new StoredMessage
                {
                    Id = m.Id,
                    Topic = m.Topic,
                    Sender = m.Sender,
                    Body = m.Body,
                    Time = m.Time != null ? m.Time.ToDateTime() : DateTime.UtcNow
                });
            }

            string path = Path.Combine(folder, topic + ".json");
            string temp = path + ".tmp";

            string json = JsonSerializer.Serialize(stored, Options);
            File.WriteAllText(temp, json);
            File.Move(temp, path, true);
        }
    }
}
