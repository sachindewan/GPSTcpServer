using Microsoft.AspNetCore.Http.HttpResults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
app.MapGet("/profile/me", () =>
{
    return Results.Ok("sachin");
});

app.MapGet("/profile/update/me", () =>
{
    return Results.Ok("sachin kumar");
});

app.MapGet("/profile/delete/me", () =>
{
    return Results.NoContent();
});

app.Run();

