using System.Collections.Generic;

namespace GrpcBroker
{
    // Observer pattern: the subject's list of observers.
    // Subscribe calls attach and detach, the delivery reads.
    public class SubscriberList
    {
        private readonly List<IMessageObserver> observers = new List<IMessageObserver>();
        private readonly object sync = new object();

        public void Attach(IMessageObserver observer)
        {
            lock (sync)
            {
                observers.Add(observer);
            }
        }

        public void Detach(IMessageObserver observer)
        {
            lock (sync)
            {
                observers.Remove(observer);
            }
        }

        // a copy, so the delivery can write without holding the lock
        public List<IMessageObserver> OfTopic(string topic)
        {
            lock (sync)
            {
                return observers.FindAll(o => o.Topic == topic);
            }
        }
    }
}
