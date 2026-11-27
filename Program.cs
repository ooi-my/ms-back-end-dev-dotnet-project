using System.Net.Mail;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Middleware Pipeline
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<LoggingMiddleware>();
app.UseMiddleware<AuthenticationMiddleware>();

var users = new List<User>
{
    new(1, "Maya Patel", "maya.patel@techhive.io", "HR", "HR Specialist"),
    new(2, "Liam Chen", "liam.chen@techhive.io", "IT", "Systems Admin")
};

var nextId = 3;
var gate = new object();

bool IsValidEmail(string email)
{
    try
    {
        var addr = new MailAddress(email);
        return addr.Address == email;
    }
    catch
    {
        return false;
    }
}

// GET ALL USERS WITH PAGINATION
app.MapGet("/api/users", (int page = 1, int pageSize = 10) =>
{
    if (page < 1) page = 1;
    if (pageSize < 1) pageSize = 10;

    var result = users
        .Skip((page - 1) * pageSize)
        .Take(pageSize);

    return Results.Ok(result);
});

// GET USER BY ID
app.MapGet("/api/users/{id:int}", (int id) =>
{
    lock (gate)
    {
        var user = users.FirstOrDefault(u => u.Id == id);

        return user is null
            ? Results.NotFound($"User with ID {id} not found.")
            : Results.Ok(user);
    }
});

// CREATE USER
app.MapPost("/api/users", (UserInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.FullName) ||
        string.IsNullOrWhiteSpace(input.Email))
    {
        return Results.BadRequest(
            "FullName and Email are required.");
    }

    if (!IsValidEmail(input.Email))
    {
        return Results.BadRequest(
            "Invalid email format.");
    }

    lock (gate)
    {
        if (users.Any(u =>
            u.Email.Equals(
                input.Email.Trim(),
                StringComparison.OrdinalIgnoreCase)))
        {
            return Results.BadRequest(
                "A user with this email already exists.");
        }

        var created = new User(
            nextId++,
            input.FullName.Trim(),
            input.Email.Trim(),
            input.Department?.Trim() ?? "",
            input.Role?.Trim() ?? ""
        );

        users.Add(created);

        return Results.Created(
            $"/api/users/{created.Id}",
            created);
    }
});

// UPDATE USER
app.MapPut("/api/users/{id:int}", (int id, UserInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.FullName) ||
        string.IsNullOrWhiteSpace(input.Email))
    {
        return Results.BadRequest(
            "FullName and Email are required.");
    }

    if (!IsValidEmail(input.Email))
    {
        return Results.BadRequest(
            "Invalid email format.");
    }

    lock (gate)
    {
        var index = users.FindIndex(u => u.Id == id);

        if (index < 0)
        {
            return Results.NotFound(
                $"User with ID {id} not found.");
        }

        if (users.Any(u =>
                u.Id != id &&
                u.Email.Equals(
                    input.Email.Trim(),
                    StringComparison.OrdinalIgnoreCase)))
        {
            return Results.BadRequest(
                "A user with this email already exists.");
        }

        var updated = new User(
            id,
            input.FullName.Trim(),
            input.Email.Trim(),
            input.Department?.Trim() ?? "",
            input.Role?.Trim() ?? ""
        );

        users[index] = updated;

        return Results.Ok(updated);
    }
});

// DELETE USER
app.MapDelete("/api/users/{id:int}", (int id) =>
{
    lock (gate)
    {
        var removed = users.RemoveAll(u => u.Id == id);

        return removed == 0
            ? Results.NotFound($"User with ID {id} not found.")
            : Results.NoContent();
    }
});

// TEST ENDPOINT FOR ERROR HANDLING MIDDLEWARE
app.MapGet("/api/test-error", () =>
{
    throw new Exception("Test exception");
});

app.Lifetime.ApplicationStarted.Register(() =>
{
    var url =
        app.Urls.FirstOrDefault(u =>
            u.StartsWith(
                "http://",
                StringComparison.OrdinalIgnoreCase))
        ?? app.Urls.FirstOrDefault();

    var portNumber =
        url is not null &&
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Port > 0
            ? uri.Port
            : 5009;

    app.Logger.LogInformation(
        "Go to http://localhost:{portNumber}/api/users",
        portNumber);
});

app.Run();

public record User(
    int Id,
    string FullName,
    string Email,
    string Department,
    string Role);

public record UserInput(
    string FullName,
    string Email,
    string Department,
    string Role);