using EndpointApp.Models;
using FluentResults;

namespace EndpointApp.Services.Interfaces;

public interface ICatFactApiClient
{
    Task<Result<FactsResponse>> GetFactAsync(CancellationToken ct = default);
}