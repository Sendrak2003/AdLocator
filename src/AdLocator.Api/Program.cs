using AdLocator.Application.Interfaces;
using AdLocator.Application.Services;
using AdLocator.Infrastructure;
using System.Text;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IAdvertisingStore, InMemoryAdvertisingStore>();
builder.Services.AddSingleton<IFileLoader, TextFileLoader>();
builder.Services.AddSingleton<AdvertisingService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Ok(new
{
    name = "AdLocator API",
    endpoints = new[]
    {
        new { method = "POST", path = "/load", description = "Load ad->locations from request body (text)" },
        new { method = "POST", path = "/load-file", description = "Load ad->locations from uploaded text file (multipart/form-data, field name 'file')" },
        new { method = "GET", path = "/ads?location=/path", description = "Get ads for a location" },
        new { method = "GET", path = "/all", description = "Get all ad->locations currently loaded" }
    }
}));

app.MapPost("/load", async (HttpRequest req, AdvertisingService svc) =>
{
    using var reader = new StreamReader(req.Body, Encoding.UTF8, true, leaveOpen: false);
    var body = await reader.ReadToEndAsync();
    if (string.IsNullOrWhiteSpace(body)) return Results.BadRequest("Body is empty");
    using var ms = new MemoryStream(Encoding.UTF8.GetBytes(body));
    try
    {
        svc.LoadFromStream(ms);
    }
    catch (Exception ex)
    {
        return Results.BadRequest($"Failed to parse input: {ex.Message}");
    }
    return Results.Ok();
}).WithMetadata(new ConsumesAttribute("text/plain"));

app.MapPost("/load-file", async (IFormFile file, AdvertisingService svc) =>
{
    if (file == null || file.Length == 0) return Results.BadRequest("No file uploaded");
    using var ms = new MemoryStream();
    await file.CopyToAsync(ms);
    ms.Position = 0;
    try
    {
        svc.LoadFromStream(ms);
    }
    catch (Exception ex)
    {
        return Results.BadRequest($"Failed to parse file: {ex.Message}");
    }
    return Results.Ok();
}).DisableAntiforgery();

app.MapGet("/ads", (string location, AdvertisingService svc) =>
{
    var ads = svc.GetAds(location);
    return Results.Ok(ads);
});

app.MapGet("/all", (AdvertisingService svc) =>
{
    var map = svc.GetAll();
    return Results.Ok(map);
});

app.Run();
