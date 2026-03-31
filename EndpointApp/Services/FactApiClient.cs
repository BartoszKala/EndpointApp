using System.Text.Json;
using EndpointApp.Models;
using EndpointApp.Services.Interfaces;
using FluentResults;
using Microsoft.Extensions.Options;

namespace EndpointApp.Services;

public class CatFactApiClient : ICatFactApiClient
{
    private readonly HttpClient _http;
    private readonly FactsOptions _options;
    private readonly ILogger<CatFactApiClient> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public CatFactApiClient(HttpClient http, IOptions<FactsOptions> options, ILogger<CatFactApiClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Result<FactsResponse>> GetFactAsync(CancellationToken ct = default)
    {
        try
        {
            var response = await _http.GetAsync(_options.CatFactApiUrl, ct);

            if (!response.IsSuccessStatusCode)
                return Result.Fail($"API returned {(int)response.StatusCode}: {response.ReasonPhrase}");

            var content = await response.Content.ReadAsStringAsync(ct);
            var fact = JsonSerializer.Deserialize<FactsResponse>(content, _jsonOptions);

            if (fact is null)
                return Result.Fail("Failed to deserialize response from cat facts API.");

            _logger.LogInformation("Fetched cat fact: {Fact}", fact.Fact);
            return Result.Ok(fact);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while fetching cat fact");
            return Result.Fail(new ExceptionalError("Network error", ex));
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning("Cat fact request was cancelled");
            return Result.Fail(new ExceptionalError("Request cancelled", ex));
        }
    }
}