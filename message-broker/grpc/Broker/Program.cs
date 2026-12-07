using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GrpcBroker
{
    public class Program
    {
        public static void Main(string[] args)
        {
            int port = args.Length > 0 ? int.Parse(args[0]) : 5000;

            // the broker's objects: one of each, shared by all the calls
            MessageStore store = new MessageStore("data");
            TokenStore tokens = new TokenStore("tokens.json");
            SubscriberList subscribers = new SubscriberList();
            Delivery delivery = new Delivery(subscribers);
            Topics topics = new Topics(delivery, store);
            delivery.Start();

            WebApplicationBuilder builder = WebApplication.CreateBuilder();

            // gRPC needs HTTP/2; without TLS we must say so; any IP, so other computers can connect
            builder.WebHost.ConfigureKestrel(kestrel =>
                kestrel.ListenAnyIP(port, listen => listen.Protocols = HttpProtocols.Http2));

            builder.Logging.SetMinimumLevel(LogLevel.Warning);   // only our own log lines
            builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(2));
            builder.Services.AddGrpc();
            builder.Services.AddSingleton(topics);
            builder.Services.AddSingleton(subscribers);
            builder.Services.AddSingleton(tokens);

            WebApplication app = builder.Build();
            app.MapGrpcService<BrokerService>();

            Console.WriteLine("gRPC broker listening on port " + port);
            app.Run();
        }
    }
}
