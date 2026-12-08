using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using ChannelApp.Data;
using ChannelApp.Repositories;
using ChannelApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Forwarded Headers
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// Database Connection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=app.db";
var dbDir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
while (dbDir != null && !File.Exists(Path.Combine(dbDir.FullName, "channel-app.csproj")))
{
    dbDir = dbDir.Parent;
}
if (dbDir != null)
{
    connectionString = $"Data Source={Path.Combine(dbDir.FullName, "app.db")}";
}
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

// Repositories & Services
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<IStudentService, StudentService>();

// Controllers & JSON configuration
builder.Services.AddControllers(options =>
{
    options.SuppressAsyncSuffixInActionNames = false;
}).AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
});

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var app = builder.Build();

app.UseForwardedHeaders();

// Global Exception Handling Middleware adhering to RFC 9457
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        context.Response.ContentType = "application/problem+json";
        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        var exception = exceptionHandlerPathFeature?.Error;

        var statusCode = StatusCodes.Status500InternalServerError;
        var title = "An unexpected error occurred.";
        var detail = exception?.Message;
        object? errors = null;

        if (exception is ValidationException valEx)
        {
            statusCode = StatusCodes.Status400BadRequest;
            title = "One or more validation errors occurred.";
            detail = valEx.Message;
            errors = valEx.Errors;
        }
        else if (exception is DuplicateEmailException dupEx)
        {
            statusCode = StatusCodes.Status409Conflict;
            title = "Conflict Error";
            detail = dupEx.Message;
        }
        else if (exception is TaskCanceledException || exception is TimeoutException)
        {
            statusCode = StatusCodes.Status504GatewayTimeout;
            title = "Gateway Timeout";
        }
        else if (exception is HttpRequestException || exception is SocketException)
        {
            statusCode = StatusCodes.Status502BadGateway;
            title = "Bad Gateway";
        }
        else if (exception is Microsoft.Data.Sqlite.SqliteException)
        {
            statusCode = StatusCodes.Status503ServiceUnavailable;
            title = "Service Unavailable";
        }
        else if (exception is OverflowException)
        {
            statusCode = StatusCodes.Status422UnprocessableEntity;
            title = "Unprocessable Entity";
        }

        context.Response.StatusCode = statusCode;

        var problemDetails = new
        {
            type = $"https://tools.ietf.org/html/rfc9110#section-15.5.{statusCode switch { 400 => 1, 409 => 9, 422 => 22, 503 => 3, 504 => 4, _ => 0 }}",
            title,
            status = statusCode,
            detail,
            instance = context.Request.Path,
            errors
        };

        await context.Response.WriteAsJsonAsync(problemDetails);
    });
});

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/healthz");

// Database initialization & seeding
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    DbInitializer.Initialize(db);
}

app.Run();

public partial class Program { }
