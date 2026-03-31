using EndpointApp.Models;
using EndpointApp.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace EndpointApp.Services;

public class AutoFetchState
{
    private volatile bool _isRunning;
    public bool IsRunning => _isRunning;

    public void Start() => _isRunning = true;
    public void Stop() => _isRunning = false;
}

public class AutoFetchService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AutoFetchState _state;
    private readonly FactsOptions _options;
    private readonly ILogger<AutoFetchService> _logger;

    public AutoFetchService(
        IServiceScopeFactory scopeFactory,
        AutoFetchState state,
        IOptions<FactsOptions> options,
        ILogger<AutoFetchService> logger)
    {
        _scopeFactory = scopeFactory;
        _state = state;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AutoFetchService started. Interval: {Interval}s", _options.AutoFetchIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            if (_state.IsRunning)
            {
                using var scope = _scopeFactory.CreateScope();
                var fileService = scope.ServiceProvider.GetRequiredService<IFactFileService>();

                var result = await fileService.FetchAndAppendAsync(stoppingToken);
                if (result.IsFailed)
                    _logger.LogWarning("AutoFetch failed: {Errors}", string.Join(", ", result.Errors));
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.AutoFetchIntervalSeconds), stoppingToken);
        }
    }
}