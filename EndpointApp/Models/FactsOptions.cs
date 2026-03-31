namespace EndpointApp.Models;

public class FactsOptions
{
    public const string SectionName = "CatFacts";
 
    public string FilePath { get; set; } = "cat_facts.txt";
    public int AutoFetchIntervalSeconds { get; set; } = 10;
    public string CatFactApiUrl { get; set; } = "https://catfact.ninja/fact";
}