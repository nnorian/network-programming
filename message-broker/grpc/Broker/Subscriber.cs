using System;
using BrokerProto;
using Grpc.Core;

namespace GrpcBroker
{
    // Observer pattern: a concrete observer = one open Subscribe stream
    public class Subscriber : IMessageObserver
    {
        // a write that takes longer than this means the subscriber is stuck or gone
        private static readonly TimeSpan WriteTimeout = TimeSpan.FromSeconds(5);

        private readonly IServerStreamWriter<Message> stream;

        public string Topic { get; }
        public string Client { get; }

        public Subscriber(string topic, string client, IServerStreamWriter<Message> stream)
        {
            Topic = topic;
            Client = client;
            this.stream = stream;
        }

        // true if the message was written; false if the subscriber is gone
        public bool TrySend(Message message)
        {
            try
            {
                return stream.WriteAsync(message).Wait(WriteTimeout);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
