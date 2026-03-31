namespace EndpointApp.Models;

public record FactsResponse(string Fact, int Length);
 
public record FactsEntry(string Fact, int Length, DateTime FetchedAt)
{
    public override string ToString() =>
        $"[{FetchedAt:yyyy-MM-dd HH:mm:ss}] (length: {Length}) {Fact}";
}
 
public record FileContentsResult(string FilePath, string[] Lines, int TotalLines);