using System;
using System.IO;

namespace GrpcBroker
{
    // one line for every request and every delivery:
    // time | client | action | topic | message id | result
    public static class Log
    {
        private static readonly object Sync = new object();
        private const string FilePath = "broker.log";

        public static void Write(string client, string action, string topic, long id, string result)
        {
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} | {client} | {action} | {topic} | #{id} | {result}";

            // many calls log at the same time, so one at a time here
            lock (Sync)
            {
                Console.WriteLine(line);
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
        }
    }
}
