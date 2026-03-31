using EndpointApp.Models;
using EndpointApp.Services.Interfaces;
using FluentResults;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EndpointApp.Services;

public class FactFileService : IFactFileService
{
    private readonly ICatFactApiClient _apiClient;
    private readonly FactsOptions _options;
    private readonly ILogger<FactFileService> _logger;
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public FactFileService(
        ICatFactApiClient apiClient,
        IOptions<FactsOptions> options,
        ILogger<FactFileService> logger)
    {
        _apiClient = apiClient;
        _options = options.Value;
        _logger = logger;
    }

    public Result<FileContentsResult> ReadFile()
    {
        try
        {
            var path = _options.FilePath;

            if (!File.Exists(path))
                return Result.Fail($"File does not exist yet: {path}");

            var lines = File.ReadAllLines(path);
            return Result.Ok(new FileContentsResult(path, lines, lines.Length));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading file");
            return Result.Fail(new Error("File read error").CausedBy(ex));
        }
    }

    public async Task<Result<FactsEntry>> FetchAndAppendAsync(CancellationToken ct = default)
    {
        var fetchResult = await _apiClient.GetFactAsync(ct);
        if (fetchResult.IsFailed)
            return fetchResult.ToResult<FactsEntry>();

        var entry = new FactsEntry(fetchResult.Value.Fact, fetchResult.Value.Length, DateTime.Now);

        await _fileLock.WaitAsync(ct);
        try
        {
            await File.AppendAllTextAsync(_options.FilePath, entry + Environment.NewLine, ct);
            _logger.LogInformation("Appended fact to {Path}", _options.FilePath);
            return Result.Ok(entry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error appending to file");
            return Result.Fail(new Error("File write error").CausedBy(ex));
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<Result<FactsEntry>> FetchAndOverwriteAsync(CancellationToken ct = default)
    {
        var fetchResult = await _apiClient.GetFactAsync(ct);
        if (fetchResult.IsFailed)
            return fetchResult.ToResult<FactsEntry>();

        var entry = new FactsEntry(fetchResult.Value.Fact, fetchResult.Value.Length, DateTime.Now);

        await _fileLock.WaitAsync(ct);
        try
        {
            await File.WriteAllTextAsync(_options.FilePath, entry + Environment.NewLine, ct);
            _logger.LogInformation("Overwrote file {Path}", _options.FilePath);
            return Result.Ok(entry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error writing to file");
            return Result.Fail(new Error("File write error").CausedBy(ex));
        }
        finally
        {
            _fileLock.Release();
        }
    }
}