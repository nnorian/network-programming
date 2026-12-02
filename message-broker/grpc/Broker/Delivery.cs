using System;
using System.Collections.Concurrent;
using System.Threading;
using BrokerProto;

namespace GrpcBroker
{
    // the queue and the background delivery:
    // Publish calls are the producers, the delivery thread is the consumer
    public class Delivery
    {
        private readonly BlockingCollection<Message> queue = new BlockingCollection<Message>();
        private readonly SubscriberList subscribers;

        public Delivery(SubscriberList subscribers)
        {
            this.subscribers = subscribers;
        }

        public void Start()
        {
            Thread thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Name = "delivery";
            thread.Start();
        }

        // producer side: called by Publish, returns at once
        public void Enqueue(Message message)
        {
            queue.Add(message);
        }

        // consumer side: waits for messages, takes them out in order
        private void Run()
        {
            foreach (Message message in queue.GetConsumingEnumerable())
            {
                try
                {
                    Notify(message);
                }
                catch (Exception e)
                {
                    // never let one bad message stop the delivery thread
                    Log.Write("-", "DELIVER", message.Topic, message.Id, "error: " + e.Message);
                }
            }
        }

        // Observer pattern: notify every observer of the message's topic
        private void Notify(Message message)
        {
            foreach (IMessageObserver observer in subscribers.OfTopic(message.Topic))
            {
                if (observer.TrySend(message))
                {
                    Log.Write(observer.Client, "DELIVER", message.Topic, message.Id, "ok");
                }
                else
                {
                    // gone: forget it, and go on with the others
                    subscribers.Detach(observer);
                    Log.Write(observer.Client, "DELIVER", message.Topic, message.Id, "failed, subscriber dropped");
                }
            }
        }
    }
}
