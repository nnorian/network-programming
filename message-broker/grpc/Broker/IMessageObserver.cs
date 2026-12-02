using BrokerProto;

namespace GrpcBroker
{
    // Observer pattern: the observer.
    // Anything that wants the messages of a topic; the broker (the subject) notifies it.
    public interface IMessageObserver
    {
        string Topic { get; }
        string Client { get; }

        // = Update(): true if the message got there, false if the observer is gone
        bool TrySend(Message message);
    }
}
