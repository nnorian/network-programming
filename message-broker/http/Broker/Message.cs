using System;
using System.Text.Json.Serialization;

namespace HttpBroker
{
    // agreed with A: one message, as it travels in JSON and as it is saved on disk
    public class Message
    {
        [JsonPropertyName("id")] public long Id { get; set; }
        [JsonPropertyName("topic")] public string Topic { get; set; }
        [JsonPropertyName("sender")] public string Sender { get; set; }
        [JsonPropertyName("body")] public string Body { get; set; }
        [JsonPropertyName("time")] public DateTime Time { get; set; }
    }
}
