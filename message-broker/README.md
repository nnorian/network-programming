# Message Broker — Laboratory Work 4

Topic-based publish/subscribe message broker in C# (.NET 10) over HTTP (`HttpListener`) and gRPC (`Grpc.AspNetCore`).

## Part 1: HTTP (`http/`)

- `http/Broker/` — `HttpListener` broker with `BlockingCollection` delivery queue, atomic disk persistence (`data/<topic>.json`), and Bearer token authorization (`tokens.json`)
- `http/Publisher/` — console publisher (`Authorization: Bearer <token>`)
- `http/Subscriber/` — console subscriber (`/topics/{topic}/stream` and `/topics`)

### Build & Run (Part 1)

```bash
cd http
dotnet build Broker/Broker.csproj
dotnet build Publisher/Publisher.csproj
dotnet build Subscriber/Subscriber.csproj

# Terminal 1: Broker
cd Broker && dotnet run -- 8080

# Terminal 2: Subscriber
cd Subscriber && dotnet run -- http://localhost:8080 grades
# or list topics:
cd Subscriber && dotnet run -- http://localhost:8080

# Terminal 3: Publisher
cd Publisher && dotnet run -- http://localhost:8080 grades teacher tok-teacher
```

## Part 2: gRPC (`grpc/`)

- `grpc/Protos/broker.proto` — shared Protocol Buffers contract
- `grpc/Broker/` — gRPC broker (Observer pattern delivery, atomic disk persistence, `authorization` metadata check)
- `grpc/Publisher/` — gRPC publisher sending `authorization: Bearer <token>` metadata
- `grpc/Subscriber/` — gRPC subscriber (`Subscribe` stream and `ListTopics`)

### Build & Run (Part 2)

On Arch Linux, install the ASP.NET Core runtime/targeting pack if needed (`sudo pacman -S aspnet-runtime aspnet-targeting-pack`).

```bash
cd grpc
dotnet build Broker/Broker.csproj
dotnet build Publisher/Publisher.csproj
dotnet build Subscriber/Subscriber.csproj

# Terminal 1: Broker
cd Broker && dotnet run -- 5000

# Terminal 2: Subscriber
cd Subscriber && dotnet run -- http://localhost:5000 grades
# or list topics:
cd Subscriber && dotnet run -- http://localhost:5000

# Terminal 3: Publisher
cd Publisher && dotnet run -- http://localhost:5000 grades teacher tok-teacher
```

On two computers: use the broker's LAN IP instead of `localhost` and open the broker port (`8080` / `5000`).
