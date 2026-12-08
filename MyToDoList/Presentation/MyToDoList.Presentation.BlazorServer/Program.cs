using Microsoft.AspNetCore.Components.Server.Circuits;
using MudBlazor.Services;
using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Business;
using MyToDoList.Infrastructure.EFC;
using MyToDoList.Infrastructure.Foundry;
using MyToDoList.Presentation.BlazorServer.Components;
using MyToDoList.Presentation.BlazorServer.Security;
using MyToDoList.Presentation.BlazorServer.State;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddToDoApplicationServices();
builder.Services.AddPersistenceServices(builder.Configuration);

// AI: Foundry Local (in process) or Azure AI Foundry, per "Foundry:Provider" in appsettings.json.
// With Local this waits for the model: the first run downloads it (700 MB).
await builder.Services.AddFoundryServicesAsync(builder.Configuration);

// Who is signed in, per circuit (browser tab).
builder.Services.AddScoped<CurrentUser>();

// Lets the chatbot tell the pages that the to-do list may have changed, per circuit.
builder.Services.AddScoped<ToDoListEvents>();

// Lets the use-case scopes created by the dispatcher reach the circuit's CurrentUser.
builder.Services.AddSingleton<CircuitServicesAccessor>();
builder.Services.AddScoped<CircuitHandler, CircuitServicesAccessorHandler>();
builder.Services.AddScoped<IUserContext, CircuitUserContext>();

builder.Services.AddMudServices();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Creates the database and tables on first run (SQLite or SQL Server, per the "Database" section).
app.Services.EnsureDatabaseCreated();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
