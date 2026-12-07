using System;

namespace GrpcPublisher
{
    public class Program
    {
        // Publisher <broker address> <topic> <name> [token]
        public static void Main(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine("usage: Publisher <broker address> <topic> <name> [token]");
                Console.WriteLine("example: Publisher http://localhost:5000 grades teacher tok-teacher");
                return;
            }

            string address = args[0].StartsWith("http") ? args[0] : "http://" + args[0];
            string token = args.Length >= 4 ? args[3] : null;
            Publisher publisher = new Publisher(address, args[1], args[2], token);
            publisher.Run();
        }
    }
}
