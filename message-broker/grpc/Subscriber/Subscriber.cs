using System;
using System.Threading.Tasks;
using BrokerProto;
using Grpc.Core;
using Grpc.Net.Client;

namespace GrpcSubscriber
{
    // opens a Subscribe stream and shows every message that comes on it
    public class Subscriber
    {
        private readonly Broker.BrokerClient client;

        public Subscriber(string address)
        {
            GrpcChannel channel = GrpcChannel.ForAddress(address);
            client = new Broker.BrokerClient(channel);
        }

        public async Task ShowTopics()
        {
            ListTopicsReply reply = await client.ListTopicsAsync(new ListTopicsRequest());
            Console.WriteLine("topics:");
            foreach (TopicInfo topic in reply.Topics)
            {
                Console.WriteLine($"  {topic.Name}: {topic.Size} messages");
            }
        }

        public async Task Listen(string topic)
        {
            // if the broker goes away, try again every 2 seconds
            while (true)
            {
                try
                {
                    using (AsyncServerStreamingCall<Message> call = client.Subscribe(new SubscribeRequest { Topic = topic }))
                    {
                        Console.WriteLine($"subscribed to [{topic}]");
                        await foreach (Message message in call.ResponseStream.ReadAllAsync())
                        {
                            Console.WriteLine($"[{message.Topic}] {message.Sender}: {message.Body}");
                        }
                    }
                    Console.WriteLine("the broker closed the stream");
                }
                catch (RpcException e) when (e.StatusCode == StatusCode.InvalidArgument)
                {
                    Console.WriteLine("error: " + e.Status.Detail);
                    return;
                }
                catch (RpcException e)
                {
                    Console.WriteLine("connection lost: " + e.StatusCode);
                }

                await Task.Delay(2000);
                Console.WriteLine("reconnecting...");
            }
        }
    }
}
