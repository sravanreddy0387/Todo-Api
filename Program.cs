using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();
app.UseCors();

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Request.Headers.TryGetValue("X-Api-Key", out var apiKey);
        if (string.IsNullOrEmpty(apiKey) || apiKey != builder.Configuration["ApiKey"])
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
    }

    await next(context);
});

var todos = new ConcurrentDictionary<int, Todo>();
var nextTodoId = 0;

app.MapGet("/api/todos", () => todos.Values);

app.MapPost("/api/todos", (TodoRequest request) =>
{
    var id = Interlocked.Increment(ref nextTodoId);
    var todo = new Todo(id, request.Title, false);
    todos[id] = todo;
    return Results.Created($"/api/todos/{id}", todo);
});

app.MapDelete("/api/todos/{id:int}", (int id) => todos.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());

app.MapPut("/api/todos/{id:int}", (int id, TodoRequest request) =>
{
    if (todos.TryGetValue(id, out var value))
    {
        var todo = value with
        {
            Title = request.Title,
            Completed = request.Completed
        };

        todos[id] = todo;
        return Results.Ok(todo);
    }

    return Results.NotFound();
});

app.Run();

public record Todo(int Id, string Title, bool Completed);

public record TodoRequest(string Title, bool Completed);