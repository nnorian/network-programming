using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace HttpBroker
{
    // Part 1, Task 2: keeps the messages on disk, one JSON file per topic: data/grades.json, ...
    public class MessageStore
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        private readonly string folder;

        public MessageStore(string folder)
        {
            this.folder = folder;
            Directory.CreateDirectory(folder);   // does nothing if it is already there
        }

        // at start: every topic found on disk, with its messages in order
        public Dictionary<string, List<Message>> LoadAll()
        {
            Dictionary<string, List<Message>> topics = new Dictionary<string, List<Message>>();

            // only *.json: a *.tmp left by a crash is never read, its .json is still whole
            foreach (string file in Directory.GetFiles(folder, "*.json"))
            {
                string topic = Path.GetFileNameWithoutExtension(file);
                try
                {
                    string json = File.ReadAllText(file);
                    List<Message> messages = JsonSerializer.Deserialize<List<Message>>(json);
                    topics[topic] = messages ?? new List<Message>();
                    Console.WriteLine($"loaded [{topic}]: {topics[topic].Count} messages");
                }
                catch (Exception e)
                {
                    Console.WriteLine($"cannot read {file}: {e.Message}");
                }
            }
            return topics;
        }

        // after every publish, called INSIDE the lock of the topics,
        // so two saves of the same topic never run at the same time
        public void Save(string topic, List<Message> messages)
        {
            if (topic.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || topic.Contains(".."))
            {
                throw new ArgumentException("bad topic name: " + topic);
            }

            string path = Path.Combine(folder, topic + ".json");
            string temp = path + ".tmp";

            string json = JsonSerializer.Serialize(messages, Options);
            File.WriteAllText(temp, json);   // 1. the new content goes into a temporary file
            File.Move(temp, path, true);     // 2. it takes the place of the old file, in one step
        }
    }
}
