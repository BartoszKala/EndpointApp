using EndpointApp.Models;
using FluentResults;

namespace EndpointApp.Services.Interfaces;

public interface IFactFileService
{
    Result<FileContentsResult> ReadFile();
    Task<Result<FactsEntry>> FetchAndAppendAsync(CancellationToken ct = default);
    Task<Result<FactsEntry>> FetchAndOverwriteAsync(CancellationToken ct = default);
}