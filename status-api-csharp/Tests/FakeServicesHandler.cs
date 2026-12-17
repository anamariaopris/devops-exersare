using System.Net;
using System.Text;

namespace StatusApi.Tests;

public class FakeServicesHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var host = request.RequestUri!.Host;
        if (host.StartsWith("files"))
        {
            throw new HttpRequestException("connection refused");
        }

        var body = request.RequestUri.AbsolutePath == "/hello"
            ? """{"message":"Hello, status!","instance":"greeting-fake"}"""
            : "Healthy";
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
    }
}
