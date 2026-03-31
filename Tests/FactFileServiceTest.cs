using EndpointApp.Models;
using EndpointApp.Services;
using EndpointApp.Services.Interfaces;
using FluentResults;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Tests;

public class FactFileServiceTests : IDisposable
{
    private readonly ICatFactApiClient _apiClient = Substitute.For<ICatFactApiClient>();
    private readonly ILogger<FactFileService> _logger = Substitute.For<ILogger<FactFileService>>();
    private readonly string _testFilePath = Path.GetTempFileName();

    private FactFileService CreateService()
    {
        var options = Options.Create(new FactsOptions
        {
            FilePath = _testFilePath,
            CatFactApiUrl = "https://catfact.ninja/fact",
            AutoFetchIntervalSeconds = 10
        });

        return new FactFileService(_apiClient, options, _logger);
    }
    

    [Fact]
    public void ReadFile_WhenFileExists_ReturnsOkWithLines()
    {
        File.WriteAllLines(_testFilePath, ["line one", "line two"]);
        var service = CreateService();
        
        var result = service.ReadFile();
        
        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.TotalLines);
        Assert.Equal(_testFilePath, result.Value.FilePath);
    }

    [Fact]
    public void ReadFile_WhenFileDoesNotExist_ReturnsFailResult()
    {
        var options = Options.Create(new FactsOptions
        {
            FilePath = "nonexistent_file.txt",
            CatFactApiUrl = "https://catfact.ninja/fact",
            AutoFetchIntervalSeconds = 10
        });
        var service = new FactFileService(_apiClient, options, _logger);
        
        var result = service.ReadFile();
        
        Assert.True(result.IsFailed);
        Assert.Contains("nonexistent_file.txt", result.Errors[0].Message);
    }

    [Fact]
    public async Task FetchAndAppendAsync_WhenApiFails_ReturnsFailResult()
    {
        _apiClient
            .GetFactAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("API error"));

        var service = CreateService();

        var result = await service.FetchAndAppendAsync();

        Assert.True(result.IsFailed);
        Assert.Contains("API error", result.Errors[0].Message);
    }

    [Fact]
    public async Task FetchAndAppendAsync_WhenApiSucceeds_AppendsToFile()
    {
        _apiClient
            .GetFactAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Ok(new FactsResponse("Cats are cool.", 14)));

        var service = CreateService();
        
        await service.FetchAndAppendAsync();
        await service.FetchAndAppendAsync();
        var lines = await File.ReadAllLinesAsync(_testFilePath);
        
        Assert.Equal(2, lines.Length);
        Assert.All(lines, line => Assert.Contains("Cats are cool.", line));
    }

    [Fact]
    public async Task FetchAndAppendAsync_WhenApiSucceeds_ReturnsEntry()
    {
        _apiClient
            .GetFactAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Ok(new FactsResponse("Cats are cool.", 14)));

        var service = CreateService();

        var result = await service.FetchAndAppendAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal("Cats are cool.", result.Value.Fact);
        Assert.Equal(14, result.Value.Length);
    }
    

    [Fact]
    public async Task FetchAndOverwriteAsync_WhenApiFails_ReturnsFailResult()
    {
        _apiClient
            .GetFactAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("API error"));

        var service = CreateService();
        
        var result = await service.FetchAndOverwriteAsync();
        
        Assert.True(result.IsFailed);
    }

    [Fact]
    public async Task FetchAndOverwriteAsync_WhenCalledTwice_FileContainsOnlyLastEntry()
    {
        _apiClient
            .GetFactAsync(Arg.Any<CancellationToken>())
            .Returns(
                Result.Ok(new FactsResponse("First fact.", 11)),
                Result.Ok(new FactsResponse("Second fact.", 12))
            );

        var service = CreateService();
        
        await service.FetchAndOverwriteAsync();
        await service.FetchAndOverwriteAsync();
        var lines = await File.ReadAllLinesAsync(_testFilePath);
        
        Assert.Equal(1, lines.Length);
        Assert.Contains("Second fact.", lines[0]);
    }

    public void Dispose()
    {
        if (File.Exists(_testFilePath))
            File.Delete(_testFilePath);
    }
}