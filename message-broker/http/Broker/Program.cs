using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;

namespace HttpBroker
{
    // Part 1, Task 1: HttpListener broker with queue, background delivery, and open /stream answers
    public static class Program
    {
        private static readonly Regex TopicName = new Regex("^[a-zA-Z0-9_-]{1,50}$");
        private static readonly object Sync = new object();
        private static readonly object SubSync = new object();

        private static Dictionary<string, List<Message>> topics;
        private static MessageStore store;
        private static HttpAuth auth;

        private static readonly BlockingCollection<Message> Queue = new BlockingCollection<Message>();
        private static readonly Dictionary<string, List<SubscriberStream>> Subscribers = new Dictionary<string, List<SubscriberStream>>();

        private class SubscriberStream
        {
            public string Client;
            public HttpListenerResponse Response;
            public StreamWriter Writer;
        }

        public static void Main(string[] args)
        {
            int port = args.Length > 0 ? int.Parse(args[0]) : 8080;

            store = new MessageStore("data");
            topics = store.LoadAll();
            auth = new HttpAuth(new TokenStore("tokens.json"));

            Thread deliveryThread = new Thread(DeliveryLoop);
            deliveryThread.IsBackground = true;
            deliveryThread.Name = "delivery";
            deliveryThread.Start();

            HttpListener listener = new HttpListener();
            listener.Prefixes.Add($"http://+:{port}/");
            listener.Start();
            Console.WriteLine("HTTP broker listening on port " + port);

            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                Queue.CompleteAdding();
                listener.Stop();
            };

            while (listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = listener.GetContext();
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }

                ThreadPool.QueueUserWorkItem(_ => Handle(context));
            }
        }

        private static void Handle(HttpListenerContext context)
        {
            HttpListenerRequest req = context.Request;
            HttpListenerResponse res = context.Response;
            string client = req.RemoteEndPoint?.ToString() ?? "unknown";
            string path = req.Url?.AbsolutePath ?? "/";

            try
            {
                if (req.HttpMethod == "GET" && path == "/topics")
                {
                    HandleListTopics(res, client);
                    return;
                }

                string[] parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 3 && parts[0] == "topics")
                {
                    string topic = Uri.UnescapeDataString(parts[1]);
                    string action = parts[2];

                    if (!TopicName.IsMatch(topic))
                    {
                        AnswerJson(res, 400, new { error = "bad topic name" });
                        Log.Write(client, req.HttpMethod, topic, 0, "400 bad topic name");
                        return;
                    }

                    if (req.HttpMethod == "POST" && action == "messages")
                    {
                        HandlePublish(context, client, topic);
                        return;
                    }

                    if (req.HttpMethod == "GET" && action == "stream")
                    {
                        HandleStream(res, client, topic);
                        return;
                    }
                }

                AnswerJson(res, 404, new { error = "not found" });
                Log.Write(client, req.HttpMethod, "-", 0, "404 " + path);
            }
            catch (Exception ex)
            {
                try
                {
                    AnswerJson(res, 500, new { error = "internal error" });
                }
                catch { }
                Log.Write(client, req.HttpMethod, "-", 0, "500 " + ex.Message);
            }
        }

        private static void HandleListTopics(HttpListenerResponse res, string client)
        {
            List<object> list = new List<object>();
            lock (Sync)
            {
                foreach (KeyValuePair<string, List<Message>> pair in topics)
                {
                    list.Add(new { topic = pair.Key, size = pair.Value.Count });
                }
            }
            AnswerJson(res, 200, list);
            Log.Write(client, "LIST", "-", 0, $"200 ({list.Count} topics)");
        }

        private static void HandlePublish(HttpListenerContext context, string client, string topic)
        {
            // Task 3: check Authorization: Bearer token
            TokenEntry who = auth.Check(context, topic);
            if (who == null)
            {
                return;
            }

            Message message;
            try
            {
                using StreamReader reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding ?? Encoding.UTF8);
                string raw = reader.ReadToEnd();
                message = JsonSerializer.Deserialize<Message>(raw);
            }
            catch
            {
                AnswerJson(context.Response, 400, new { error = "invalid json" });
                Log.Write(client, "PUBLISH", topic, 0, "400 invalid json");
                return;
            }

            if (message == null || string.IsNullOrWhiteSpace(message.Body))
            {
                AnswerJson(context.Response, 400, new { error = "body is required" });
                Log.Write(client, "PUBLISH", topic, 0, "400 missing body");
                return;
            }

            message.Sender = who.Name;

            lock (Sync)
            {
                if (!topics.TryGetValue(topic, out List<Message> list))
                {
                    list = new List<Message>();
                    topics[topic] = list;
                }

                message.Id = list.Count == 0 ? 1 : list[list.Count - 1].Id + 1;
                message.Topic = topic;
                message.Time = DateTime.UtcNow;
                list.Add(message);

                try
                {
                    store.Save(topic, list);
                }
                catch
                {
                    list.RemoveAt(list.Count - 1);
                    throw;
                }

                Queue.Add(message);
            }

            AnswerJson(context.Response, 202, message);
            Log.Write(client, "PUBLISH", topic, message.Id, "202 Accepted");
        }

        private static void HandleStream(HttpListenerResponse res, string client, string topic)
        {
            res.StatusCode = 200;
            res.ContentType = "application/x-ndjson";
            res.SendChunked = true;

            StreamWriter writer = new StreamWriter(res.OutputStream, new UTF8Encoding(false))
            {
                AutoFlush = true
            };
            // write a blank line so HttpClient receives 200 OK headers immediately
            writer.WriteLine();

            SubscriberStream sub = new SubscriberStream
            {
                Client = client,
                Response = res,
                Writer = writer
            };

            lock (SubSync)
            {
                if (!Subscribers.TryGetValue(topic, out List<SubscriberStream> list))
                {
                    list = new List<SubscriberStream>();
                    Subscribers[topic] = list;
                }
                list.Add(sub);
            }

            Log.Write(client, "SUBSCRIBE", topic, 0, "200 stream open");
        }

        private static void DeliveryLoop()
        {
            foreach (Message message in Queue.GetConsumingEnumerable())
            {
                string json = JsonSerializer.Serialize(message);
                List<SubscriberStream> targets;

                lock (SubSync)
                {
                    if (!Subscribers.TryGetValue(message.Topic, out List<SubscriberStream> list) || list.Count == 0)
                    {
                        continue;
                    }
                    targets = new List<SubscriberStream>(list);
                }

                List<SubscriberStream> dead = null;
                foreach (SubscriberStream sub in targets)
                {
                    try
                    {
                        sub.Writer.WriteLine(json);
                        Log.Write(sub.Client, "DELIVER", message.Topic, message.Id, "ok");
                    }
                    catch
                    {
                        Log.Write(sub.Client, "DELIVER", message.Topic, message.Id, "failed, subscriber dropped");
                        if (dead == null) dead = new List<SubscriberStream>();
                        dead.Add(sub);
                    }
                }

                if (dead != null)
                {
                    lock (SubSync)
                    {
                        if (Subscribers.TryGetValue(message.Topic, out List<SubscriberStream> list))
                        {
                            foreach (SubscriberStream d in dead)
                            {
                                list.Remove(d);
                                try { d.Writer.Dispose(); } catch { }
                                try { d.Response.Close(); } catch { }
                            }
                        }
                    }
                }
            }
        }

        private static void AnswerJson(HttpListenerResponse response, int status, object data)
        {
            byte[] body = JsonSerializer.SerializeToUtf8Bytes(data);
            response.StatusCode = status;
            response.ContentType = "application/json";
            response.ContentLength64 = body.Length;
            response.OutputStream.Write(body, 0, body.Length);
            response.Close();
        }
    }
}
