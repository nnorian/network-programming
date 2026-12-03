using System;
using System.Collections.Generic;
using BrokerProto;
using Google.Protobuf.WellKnownTypes;

namespace GrpcBroker
{
    // every topic and its messages, in order; gives the ids
    public class Topics
    {
        private readonly Dictionary<string, List<Message>> topics = new Dictionary<string, List<Message>>();
        private readonly object sync = new object();
        private readonly Delivery delivery;

        public Topics(Delivery delivery)
        {
            this.delivery = delivery;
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
                // Part 2, Task 2 (A): save the topic to disk here, inside the lock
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
