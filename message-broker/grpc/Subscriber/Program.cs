using System;
using System.Threading.Tasks;

namespace GrpcSubscriber
{
    public class Program
    {
        // Subscriber <broker address> <topic>   shows the messages of the topic
        // Subscriber <broker address>           shows the topics and their sizes
        public static async Task Main(string[] args)
        {
            if (args.Length < 1)
            {
                Console.WriteLine("usage: Subscriber <broker address> [topic]");
                Console.WriteLine("example: Subscriber http://localhost:5000 grades");
                return;
            }

            string address = args[0].StartsWith("http") ? args[0] : "http://" + args[0];
            Subscriber subscriber = new Subscriber(address);

            if (args.Length == 1)
            {
                await subscriber.ShowTopics();
            }
            else
            {
                await subscriber.Listen(args[1]);
            }
        }
    }
}
