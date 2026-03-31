using System.Net;
using System.Text.Json;
using EndpointApp.Models;
using EndpointApp.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Tests;

public class CatFactApiClientTests
{
    private readonly ILogger<CatFactApiClient> _logger = Substitute.For<ILogger<CatFactApiClient>>();

    private CatFactApiClient CreateClient(HttpResponseMessage response)
    {
        var http = new HttpClient(new FakeHttpMessageHandler(response));

        var options = Options.Create(new FactsOptions
        {
            CatFactApiUrl = "https://catfact.ninja/fact",
            FilePath = "test.txt",
            AutoFetchIntervalSeconds = 10
        });

        return new CatFactApiClient(http, options, _logger);
    }

    [Fact]
    public async Task GetFactAsync_WhenApiReturnsSuccess_ReturnsOkResult()
    {
        var factResponse = new FactsResponse("Cats sleep 70% of their lives.", 31);
        var json = JsonSerializer.Serialize(factResponse, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        var client = CreateClient(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        });
        
        var result = await client.GetFactAsync();
        
        Assert.True(result.IsSuccess);
        Assert.Equal("Cats sleep 70% of their lives.", result.Value.Fact);
    }

    [Fact]
    public async Task GetFactAsync_WhenApiReturnsError_ReturnsFailResult()
    {
        var client = CreateClient(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        
        var result = await client.GetFactAsync();
        
        Assert.True(result.IsFailed);
        Assert.Contains("500", result.Errors[0].Message);
    }

    [Fact]
    public async Task GetFactAsync_WhenNetworkFails_ReturnsFailResult()
    {
        var handler = new ThrowingHttpMessageHandler(new HttpRequestException("Network error"));
        var http = new HttpClient(handler);
        var options = Options.Create(new FactsOptions
        {
            CatFactApiUrl = "https://catfact.ninja/fact",
            FilePath = "test.txt",
            AutoFetchIntervalSeconds = 10
        });

        var client = new CatFactApiClient(http, options, _logger);
        
        var result = await client.GetFactAsync();

        Assert.True(result.IsFailed);
        Assert.Contains("Network error", result.Errors[0].Message);
    }

    [Fact]
    public async Task GetFactAsync_WhenCancelled_ReturnsFailResult()
    {
        var cts = new CancellationTokenSource();
        var handler = new ThrowingHttpMessageHandler(new TaskCanceledException());
        var http = new HttpClient(handler);
        var options = Options.Create(new FactsOptions
        {
            CatFactApiUrl = "https://catfact.ninja/fact",
            FilePath = "test.txt",
            AutoFetchIntervalSeconds = 10
        });

        var client = new CatFactApiClient(http, options, _logger);
        await cts.CancelAsync();
        
        var result = await client.GetFactAsync(cts.Token);
        
        Assert.True(result.IsFailed);
        Assert.Contains("Request cancelled", result.Errors[0].Message);
    }
}

public class FakeHttpMessageHandler(HttpResponseMessage response) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        => Task.FromResult(response);
}

public class ThrowingHttpMessageHandler(Exception exception) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        => throw exception;
}