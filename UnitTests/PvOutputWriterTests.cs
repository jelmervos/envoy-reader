using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using System.Net;

namespace UnitTests;

public class PvOutputWriterTests
{
    [Fact]
    public async Task Write_WhenPvOutputReturnsError_ThrowsWithStatusCodeAndResponseBody()
    {
        const HttpStatusCode expectedStatusCode = HttpStatusCode.TooManyRequests;
        const string responseBody = "API limit exceeded";
        using var httpClient = new HttpClient(new StubHttpMessageHandler(
            new HttpResponseMessage(expectedStatusCode)
            {
                Content = new StringContent(responseBody)
            }))
        {
            BaseAddress = new Uri("https://pvoutput.example/")
        };
        var writer = new PvOutputWriter(
            httpClient,
            Substitute.For<ILogger<PvOutputWriter>>(),
            Options.Create(new PvOutputSettings { ApiKey = "test", SystemId = 1 }));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => writer.Write(
            new InverterData
            {
                TimeStamp = DateTimeOffset.UtcNow,
                GenerationToday = 100,
                PowerGeneration = 50
            },
            netFrequency: null,
            TestContext.Current.CancellationToken));

        Assert.Equal(expectedStatusCode, exception.StatusCode);
        Assert.Contains(responseBody, exception.Message);
    }

    private sealed class StubHttpMessageHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(response);
    }
}
