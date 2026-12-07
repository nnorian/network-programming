using System;
using BrokerProto;
using Grpc.Core;
using Grpc.Net.Client;

namespace GrpcPublisher
{
    // reads lines from the console and publishes each one to a topic
    public class Publisher
    {
        private readonly Broker.BrokerClient client;
        private readonly string topic;
        private readonly string name;
        private readonly string token;

        public Publisher(string address, string topic, string name, string token = null)
        {
            GrpcChannel channel = GrpcChannel.ForAddress(address);
            client = new Broker.BrokerClient(channel);   // generated from broker.proto
            this.topic = topic;
            this.name = name;
            this.token = token;
        }

        public void Run()
        {
            Console.WriteLine($"publishing to [{topic}] as {name}; type a line and press Enter");
            string line;
            while ((line = Console.ReadLine()) != null)
            {
                if (line.Trim().Length > 0)
                {
                    Publish(line);
                }
            }
        }

        private void Publish(string body)
        {
            PublishRequest request = new PublishRequest { Topic = topic, Sender = name, Body = body };
            Metadata headers = new Metadata();
            if (!string.IsNullOrEmpty(token))
            {
                headers.Add("authorization", "Bearer " + token);
            }

            try
            {
                PublishReply reply = client.Publish(request, headers, deadline: DateTime.UtcNow.AddSeconds(5));
                Console.WriteLine("  sent, id " + reply.Id);
            }
            catch (RpcException e)
            {
                Console.WriteLine("  error: " + e.StatusCode + " " + e.Status.Detail);
            }
        }
    }
}
