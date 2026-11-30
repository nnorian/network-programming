# Message broker - Student B code

## Part 1 (HTTP) - goes into A's http/Broker project
- MessageStore.cs  - Task 2: messages on disk (temp file, then replace), reload at start
- TokenStore.cs    - Task 3: tokens.json reader, "Bearer <token>" lookup
- HttpAuth.cs      - Task 3: 401 + WWW-Authenticate / 403 before every publish
- tokens.json      - known publishers and their topics
- Message.cs       - shared model, agreed with A
- HOOKS_FOR_A.md   - the few lines that go into A's code

## Part 2 (gRPC) - Task 1
- Protos/broker.proto - the contract, shared by all three programs
- Broker/      - gRPC broker (Observer pattern: IMessageObserver, SubscriberList, Delivery.Notify)
- Publisher/   - publishes every typed line
- Subscriber/  - shows messages of a topic, or lists topics

### Build and run
Arch Linux needs the ASP.NET reference pack once: `sudo pacman -S aspnet-targeting-pack`

```bash
cd grpc/Broker     && dotnet run -- 5000
cd grpc/Subscriber && dotnet run -- http://localhost:5000 grades
cd grpc/Publisher  && dotnet run -- http://localhost:5000 grades teacher
cd grpc/Subscriber && dotnet run -- http://localhost:5000          # list topics
```
On two computers: use the broker's IP instead of localhost, and open port 5000.
