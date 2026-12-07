# Lines that go into A's Part 1 code

## Broker Main
```csharp
MessageStore store = new MessageStore("data");
Dictionary<string, List<Message>> topics = store.LoadAll();   // topics start from the disk
HttpAuth auth = new HttpAuth(new TokenStore("tokens.json"));
```

## Publish method, inside A's lock (Task 2)
```csharp
lock (sync)
{
    if (!topics.TryGetValue(topic, out List<Message> list))
    {
        list = new List<Message>();
        topics[topic] = list;
    }

    message.Id = list.Count == 0 ? 1 : list[list.Count - 1].Id + 1;   // ids go on after restart
    message.Topic = topic;
    message.Time = DateTime.UtcNow;
    list.Add(message);

    try
    {
        store.Save(topic, list);                 // to disk, before 202
    }
    catch
    {
        list.RemoveAt(list.Count - 1);           // not saved -> not accepted
        throw;                                   // A's handler answers 500
    }

    queue.Add(message);                          // A: into the delivery queue
}
```

## POST /topics/{topic}/messages handler, first thing (Task 3)
```csharp
TokenEntry who = auth.Check(context, topic);
if (who == null)
{
    return;               // 401 / 403 already sent and logged
}
// ... A reads the JSON body into `message` ...
message.Sender = who.Name;   // the name comes from the token file
```

## Publisher (Task 3): args <broker> <topic> <name> <token>
```csharp
using System.Net;
using System.Net.Http.Headers;

string token = args[3];
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

// after each PostAsync:
if (response.StatusCode == HttpStatusCode.Unauthorized)
{
    Console.WriteLine("  401: token missing or unknown");
}
else if (response.StatusCode == HttpStatusCode.Forbidden)
{
    Console.WriteLine("  403: this token may not publish to " + topic);
}
```

## Agreed with A
- `Message` class (http/Broker/Message.cs)
- `Log.Write(string client, string action, string topic, long id, string result)`
