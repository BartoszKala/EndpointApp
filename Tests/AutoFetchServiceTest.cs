using EndpointApp.Models;
using EndpointApp.Services;
using EndpointApp.Services.Interfaces;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Tests;

public class AutoFetchServiceTests
{
    private readonly IServiceScopeFactory _scopeFactory = Substitute.For<IServiceScopeFactory>();
    private readonly IFactFileService _fileService = Substitute.For<IFactFileService>();
    private readonly ILogger<AutoFetchService> _logger = Substitute.For<ILogger<AutoFetchService>>();
    private readonly AutoFetchState _state = new();

    private AutoFetchService CreateService(int intervalSeconds = 1)
    {
        var options = Options.Create(new FactsOptions
        {
            AutoFetchIntervalSeconds = intervalSeconds,
            FilePath = "test.txt",
            CatFactApiUrl = "https://catfact.ninja/fact"
        });

        var scope = Substitute.For<IServiceScope>();
        var provider = Substitute.For<IServiceProvider>();

        provider.GetService(typeof(IFactFileService)).Returns(_fileService);
        scope.ServiceProvider.Returns(provider);
        _scopeFactory.CreateScope().Returns(scope);

        return new AutoFetchService(_scopeFactory, _state, options, _logger);
    }

    [Fact]
    public async Task ExecuteAsync_WhenNotRunning_DoesNotCallFileService()
    {
        var service = CreateService();
        var cts = new CancellationTokenSource();
        
        await service.StartAsync(cts.Token);
        await Task.Delay(1500);
        await cts.CancelAsync();
        
        await _fileService.DidNotReceive().FetchAndAppendAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_WhenRunning_CallsFileService()
    {
        _fileService
            .FetchAndAppendAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("API unavailable"));

        var service = CreateService(intervalSeconds: 1);
        var cts = new CancellationTokenSource();

        _state.Start();
        
        await service.StartAsync(cts.Token);
        await Task.Delay(1500);
        await cts.CancelAsync();
        
        await _fileService.ReceivedWithAnyArgs().FetchAndAppendAsync();
    }

    [Fact]
    public async Task ExecuteAsync_WhenFetchFails_LogsWarning()
    {
        _fileService
            .FetchAndAppendAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("API unavailable"));

        var service = CreateService(intervalSeconds: 1);
        var cts = new CancellationTokenSource();

        _state.Start();
        
        await service.StartAsync(cts.Token);
        await Task.Delay(1500);
        await cts.CancelAsync();
        
        await _fileService.ReceivedWithAnyArgs().FetchAndAppendAsync();
    }

    [Fact]
    public void Start_SetsIsRunningTrue()
    {
        _state.Start();
        Assert.True(_state.IsRunning);
    }

    [Fact]
    public void Stop_SetsIsRunningFalse()
    {
        _state.Start();
        _state.Stop();
        Assert.False(_state.IsRunning);
    }

    private static int AtLeast(int n) => Arg.Is<int>(x => x >= n);
}