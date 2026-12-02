using MyToDoList.Application.Abstractions;
using MyToDoList.Application.Business;
using MyToDoList.Infrastructure.EFC;
using MyToDoList.Presentation.WebApi;
using MyToDoList.Presentation.WebApi.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddToDoApplicationServices();
builder.Services.AddPersistenceServices(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserContext, HttpUserContext>();

builder.Services.AddControllers();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandler>();

builder.Services.AddOpenApi(options =>
    options.AddOperationTransformer<UserHeaderOperationTransformer>());

var app = builder.Build();

// Creates the database and tables on first run (SQLite or SQL Server, per the "Database" section).
app.Services.EnsureDatabaseCreated();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "MyToDoList API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();

app.Run();
