using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using BrokerProto;
using Grpc.Core;

namespace GrpcBroker
{
    // the three calls of broker.proto; ASP.NET creates one of these per call
    public class BrokerService : Broker.BrokerBase
    {
        private static readonly Regex TopicName = new Regex("^[a-zA-Z0-9_-]{1,50}$");

        private readonly Topics topics;
        private readonly SubscriberList subscribers;
        private readonly TokenStore tokens;

        public BrokerService(Topics topics, SubscriberList subscribers, TokenStore tokens)
        {
            this.topics = topics;
            this.subscribers = subscribers;
            this.tokens = tokens;
        }

        public override Task<PublishReply> Publish(PublishRequest request, ServerCallContext context)
        {
            string client = context.Peer;
            CheckTopic(client, "PUBLISH", request.Topic);

            // Part 2, Task 3: read token from authorization metadata
            string authHeader = context.RequestHeaders.GetValue("authorization");
            TokenEntry who = tokens.FindByHeader(authHeader);
            if (who == null)
            {
                throw Reject(client, "PUBLISH", request.Topic, StatusCode.Unauthenticated, "missing or unknown token");
            }
            if (!who.Allows(request.Topic))
            {
                throw Reject(client, "PUBLISH", request.Topic, StatusCode.PermissionDenied, who.Name + " may not publish to " + request.Topic);
            }

            if (string.IsNullOrWhiteSpace(request.Body))
            {
                throw Reject(client, "PUBLISH", request.Topic, StatusCode.InvalidArgument, "body is required");
            }

            // into the queue, and answer at once: we do not wait for the delivery
            Message message = topics.Publish(request.Topic, who.Name, request.Body);
            Log.Write(client, "PUBLISH", message.Topic, message.Id, "accepted");

            PublishReply reply = new PublishReply { Id = message.Id, Time = message.Time };
            return Task.FromResult(reply);
        }

        public override async Task Subscribe(SubscribeRequest request, IServerStreamWriter<Message> responseStream, ServerCallContext context)
        {
            string client = context.Peer;
            CheckTopic(client, "SUBSCRIBE", request.Topic);

            Subscriber subscriber = new Subscriber(request.Topic, client, responseStream);
            subscribers.Attach(subscriber);   // the new observer joins
            Log.Write(client, "SUBSCRIBE", request.Topic, 0, "stream open");

            try
            {
                // the delivery thread writes into the stream;
                // this call only keeps it open until the client goes away
                await Task.Delay(Timeout.Infinite, context.CancellationToken);
            }
            catch (OperationCanceledException)
            {
                // the client closed the stream, or the connection broke
            }
            finally
            {
                subscribers.Detach(subscriber);   // the observer leaves
                Log.Write(client, "SUBSCRIBE", request.Topic, 0, "stream closed");
            }
        }

        public override Task<ListTopicsReply> ListTopics(ListTopicsRequest request, ServerCallContext context)
        {
            ListTopicsReply reply = new ListTopicsReply();
            reply.Topics.AddRange(topics.List());
            Log.Write(context.Peer, "LIST", "-", 0, reply.Topics.Count + " topics");
            return Task.FromResult(reply);
        }

        private static void CheckTopic(string client, string action, string topic)
        {
            if (!TopicName.IsMatch(topic))
            {
                throw Reject(client, action, topic, StatusCode.InvalidArgument, "bad topic name");
            }
        }

        // logs the error and builds the gRPC error that the client gets
        private static RpcException Reject(string client, string action, string topic, StatusCode code, string detail)
        {
            Log.Write(client, action, topic, 0, "rejected: " + code + " " + detail);
            return new RpcException(new Status(code, detail));
        }
    }
}
