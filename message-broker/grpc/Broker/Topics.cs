using System;
using System.Collections.Generic;
using BrokerProto;
using Google.Protobuf.WellKnownTypes;

namespace GrpcBroker
{
    // every topic and its messages, in order; gives the ids
    public class Topics
    {
        private readonly Dictionary<string, List<Message>> topics;
        private readonly object sync = new object();
        private readonly Delivery delivery;
        private readonly MessageStore store;

        public Topics(Delivery delivery, MessageStore store)
        {
            this.delivery = delivery;
            this.store = store;
            // Part 2, Task 2: reload persisted messages on start so ids continue
            this.topics = store.LoadAll();
        }

        public Message Publish(string topic, string sender, string body)
        {
            // one publish at a time: two publishers never get the same id,
            // and the messages enter the queue in the order of their ids
            lock (sync)
            {
                if (!topics.TryGetValue(topic, out List<Message> messages))
                {
                    messages = new List<Message>();
                    topics[topic] = messages;
                }

                long id = messages.Count == 0 ? 1 : messages[messages.Count - 1].Id + 1;

                Message message = new Message
                {
                    Id = id,
                    Topic = topic,
                    Sender = sender,
                    Body = body,
                    Time = Timestamp.FromDateTime(DateTime.UtcNow)
                };

                messages.Add(message);

                // Part 2, Task 2: save the topic to disk inside the lock
                try
                {
                    store.Save(topic, messages);
                }
                catch
                {
                    messages.RemoveAt(messages.Count - 1);
                    throw;
                }

                delivery.Enqueue(message);
                return message;
            }
        }

        public List<TopicInfo> List()
        {
            lock (sync)
            {
                List<TopicInfo> result = new List<TopicInfo>();
                foreach (KeyValuePair<string, List<Message>> pair in topics)
                {
                    result.Add(new TopicInfo { Name = pair.Key, Size = pair.Value.Count });
                }
                return result;
            }
        }
    }
}
