using EndpointApp.Models;
using EndpointApp.Services;
using EndpointApp.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EndpointApp.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CatFactsController : ControllerBase
{
    private readonly IFactFileService _fileService;
    private readonly AutoFetchState _autoFetchState;

    public CatFactsController(IFactFileService fileService, AutoFetchState autoFetchState)
    {
        _fileService = fileService;
        _autoFetchState = autoFetchState;
    }
    
    [HttpGet("file")]
    [ProducesResponseType(typeof(FileContentsResult), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public IActionResult GetFileContents()
    {
        var result = _fileService.ReadFile();

        if (result.IsFailed)
            return NotFound(new { errors = result.Errors.Select(e => e.Message) });

        return Ok(result.Value);
    }
    
    [HttpPost("fetch")]
    [ProducesResponseType(typeof(FactsEntry), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 502)]
    public async Task<IActionResult> FetchAndOverwrite(CancellationToken ct)
    {
        var result = await _fileService.FetchAndOverwriteAsync(ct);

        if (result.IsFailed)
            return StatusCode(502, new { errors = result.Errors.Select(e => e.Message) });

        return Ok(result.Value);
    }
    
    [HttpPost("auto-fetch")]
    [ProducesResponseType(typeof(AutoFetchStatusResponse), 200)]
    public IActionResult SetAutoFetch([FromQuery] bool enable)
    {
        if (enable)
            _autoFetchState.Start();
        else
            _autoFetchState.Stop();

        return Ok(new AutoFetchStatusResponse(
            IsRunning: _autoFetchState.IsRunning,
            Message: enable ? "Auto-fetching enabled." : "Auto-fetching disabled."
        ));
    }
    
    [HttpGet("auto-fetch/status")]
    [ProducesResponseType(typeof(AutoFetchStatusResponse), 200)]
    public IActionResult GetAutoFetchStatus()
    {
        return Ok(new AutoFetchStatusResponse(
            IsRunning: _autoFetchState.IsRunning,
            Message: _autoFetchState.IsRunning ? "Auto-fetching is running." : "Auto-fetching is stopped."
        ));
    }
}

public record AutoFetchStatusResponse(bool IsRunning, string Message);