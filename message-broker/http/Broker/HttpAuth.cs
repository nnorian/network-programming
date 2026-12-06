using System.Net;
using System.Text.Json;

namespace HttpBroker
{
    // Part 1, Task 3: the check in front of every publish
    public class HttpAuth
    {
        private readonly TokenStore tokens;

        public HttpAuth(TokenStore tokens)
        {
            this.tokens = tokens;
        }

        // returns the publisher if it may publish to the topic;
        // otherwise answers 401 or 403 itself, logs it, and returns null
        public TokenEntry Check(HttpListenerContext context, string topic)
        {
            string client = context.Request.RemoteEndPoint.ToString();
            TokenEntry who = tokens.FindByHeader(context.Request.Headers["Authorization"]);

            if (who == null)
            {
                context.Response.AddHeader("WWW-Authenticate", "Bearer");
                Answer(context.Response, 401, "missing or unknown token");
                Log.Write(client, "PUBLISH", topic, 0, "401 Unauthorized");
                return null;
            }

            if (!who.Allows(topic))
            {
                Answer(context.Response, 403, who.Name + " may not publish to " + topic);
                Log.Write(client, "PUBLISH", topic, 0, "403 Forbidden (" + who.Name + ")");
                return null;
            }

            return who;
        }

        private static void Answer(HttpListenerResponse response, int status, string error)
        {
            byte[] body = JsonSerializer.SerializeToUtf8Bytes(new { error = error });
            response.StatusCode = status;
            response.ContentType = "application/json";
            response.ContentLength64 = body.Length;
            response.OutputStream.Write(body, 0, body.Length);
            response.Close();
        }
    }
}
