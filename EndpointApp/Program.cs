using EndpointApp.Models;
using EndpointApp.Services;
using EndpointApp.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<FactsOptions>(
    builder.Configuration.GetSection(FactsOptions.SectionName));

builder.Services.AddHttpClient<ICatFactApiClient, CatFactApiClient>();

builder.Services.AddScoped<IFactFileService, FactFileService>();
builder.Services.AddSingleton<AutoFetchState>();
builder.Services.AddHostedService<AutoFetchService>();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Facts API",
        Version = "v1",
        Description = "API for fetching cat facts and managing the results file."
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Facts API v1");
    c.RoutePrefix = string.Empty;
});

app.MapControllers();

app.Run();