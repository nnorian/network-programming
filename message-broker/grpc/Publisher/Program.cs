using System;

namespace GrpcPublisher
{
    public class Program
    {
        // Publisher <broker address> <topic> <name>
        public static void Main(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine("usage: Publisher <broker address> <topic> <name>");
                Console.WriteLine("example: Publisher http://localhost:5000 grades teacher");
                return;
            }

            string address = args[0].StartsWith("http") ? args[0] : "http://" + args[0];
            Publisher publisher = new Publisher(address, args[1], args[2]);
            publisher.Run();
        }
    }
}
