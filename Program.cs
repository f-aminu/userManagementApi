using System.ComponentModel.DataAnnotations;
using System.Net.Mail;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<UserStore>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // OpenAPI document at /openapi/v1.json
}

// ---- Middleware pipeline: the order matters ----
// 1. Error handling first, so it can catch exceptions thrown by everything after it.
// 2. Authentication next, so unauthenticated requests are stopped before reaching the endpoints.
// 3. Logging last, so it records what the endpoints actually did. (Requests rejected by
//    authentication never reach it, so the authentication middleware logs those itself.)
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<TokenAuthenticationMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

app.UseHttpsRedirection();

var users = app.MapGroup("/api/users").WithTags("Users");

// GET /api/users?page=1&pageSize=50 -> one page of users; total count is in the X-Total-Count header
users.MapGet("/", (UserStore store, HttpContext http, int page = 1, int pageSize = 50) =>
{
    if (page < 1 || pageSize < 1 || pageSize > 100)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["paging"] = ["page must be 1 or more and pageSize must be between 1 and 100."]
        });
    }

    var (items, total) = store.GetPage(page, pageSize);
    http.Response.Headers["X-Total-Count"] = total.ToString();
    return Results.Ok(items);
});

// GET /api/users/{id} -> a single user
users.MapGet("/{id:int}", (int id, UserStore store) =>
    store.Get(id) is { } user ? Results.Ok(user) : Results.NotFound());

// POST /api/users -> create a user
users.MapPost("/", (UserInput? input, UserStore store) =>
{
    if (!TryValidate(input, out var errors))
        return Results.ValidationProblem(errors);

    return ToResult(store.Add(input!), user => Results.Created($"/api/users/{user.Id}", user));
});

// PUT /api/users/{id} -> update an existing user
users.MapPut("/{id:int}", (int id, UserInput? input, UserStore store) =>
{
    if (!TryValidate(input, out var errors))
        return Results.ValidationProblem(errors);

    return ToResult(store.Update(id, input!), user => Results.Ok(user));
});

// DELETE /api/users/{id} -> remove a user
users.MapDelete("/{id:int}", (int id, UserStore store) =>
    store.Remove(id) ? Results.NoContent() : Results.NotFound());

if (app.Environment.IsDevelopment())
{
    // Test helper for the error-handling middleware: always throws. Development only.
    app.MapGet("/api/debug/error", IResult () => throw new InvalidOperationException("Simulated failure"));
}

app.Run();

static IResult ToResult(StoreResult result, Func<User, IResult> onSuccess) => result.Status switch
{
    StoreStatus.Ok => onSuccess(result.User!),
    StoreStatus.NotFound => Results.NotFound(),
    StoreStatus.DuplicateEmail => Results.Problem(
        title: "Email already in use.",
        detail: "Another user already has this email address.",
        statusCode: StatusCodes.Status409Conflict),
    _ => Results.Problem(statusCode: 500)
};

static bool TryValidate(UserInput? input, out Dictionary<string, string[]> errors)
{
    if (input is null)
    {
        errors = new() { ["body"] = ["A JSON request body is required."] };
        return false;
    }

    var results = new List<ValidationResult>();
    Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);

    errors = results
        .SelectMany(r => r.MemberNames.DefaultIfEmpty(string.Empty)
            .Select(member => (member, message: r.ErrorMessage ?? "Invalid value.")))
        .GroupBy(x => x.member)
        .ToDictionary(g => g.Key, g => g.Select(x => x.message).ToArray());

    // [EmailAddress] accepts values like "a@b", so check the format more strictly
    if (!errors.ContainsKey(nameof(UserInput.Email)) && !IsValidEmail(input.Email!))
        errors[nameof(UserInput.Email)] = ["Email must be a valid address such as name@company.com."];

    return errors.Count == 0;
}

static bool IsValidEmail(string email)
{
    var trimmed = email.Trim();
    return MailAddress.TryCreate(trimmed, out var address)
        && address.Address == trimmed
        && address.Host.Contains('.');
}

// ---- Models ----

public class UserInput
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string? Name { get; set; }

    [Required, EmailAddress, StringLength(254)]
    public string? Email { get; set; }

    [Required, StringLength(50)]
    public string? Department { get; set; } // e.g. "HR" or "IT"
}

public record User(int Id, string Name, string Email, string Department);

public enum StoreStatus { Ok, NotFound, DuplicateEmail }

public record StoreResult(StoreStatus Status, User? User = null);

// ---- In-memory store ----
// A single lock keeps the user list and the email index consistent, so concurrent requests
// cannot create duplicate emails or bring back a user that was just deleted.

public class UserStore
{
    private readonly object _lock = new();
    private readonly SortedDictionary<int, User> _users = new();
    private readonly Dictionary<string, int> _emailIndex = new(StringComparer.OrdinalIgnoreCase);
    private int _nextId;

    public UserStore()
    {
        Add(new UserInput { Name = "Ada Okafor", Email = "ada.okafor@techhive.com", Department = "HR" });
        Add(new UserInput { Name = "Musa Bello", Email = "musa.bello@techhive.com", Department = "IT" });
    }

    public (IReadOnlyList<User> Items, int Total) GetPage(int page, int pageSize)
    {
        lock (_lock)
        {
            var offset = (long)(page - 1) * pageSize;
            if (offset >= _users.Count)
                return (Array.Empty<User>(), _users.Count);

            var items = _users.Values.Skip((int)offset).Take(pageSize).ToList();
            return (items, _users.Count);
        }
    }

    public User? Get(int id)
    {
        lock (_lock)
        {
            return _users.TryGetValue(id, out var user) ? user : null;
        }
    }

    public StoreResult Add(UserInput input)
    {
        var email = input.Email!.Trim();
        lock (_lock)
        {
            if (_emailIndex.ContainsKey(email))
                return new StoreResult(StoreStatus.DuplicateEmail);

            var id = ++_nextId;
            var user = new User(id, input.Name!.Trim(), email, input.Department!.Trim());
            _users[id] = user;
            _emailIndex[email] = id;
            return new StoreResult(StoreStatus.Ok, user);
        }
    }

    public StoreResult Update(int id, UserInput input)
    {
        var email = input.Email!.Trim();
        lock (_lock)
        {
            if (!_users.TryGetValue(id, out var existing))
                return new StoreResult(StoreStatus.NotFound);

            if (_emailIndex.TryGetValue(email, out var ownerId) && ownerId != id)
                return new StoreResult(StoreStatus.DuplicateEmail);

            _emailIndex.Remove(existing.Email);
            _emailIndex[email] = id;

            var updated = new User(id, input.Name!.Trim(), email, input.Department!.Trim());
            _users[id] = updated;
            return new StoreResult(StoreStatus.Ok, updated);
        }
    }

    public bool Remove(int id)
    {
        lock (_lock)
        {
            if (!_users.TryGetValue(id, out var existing))
                return false;

            _users.Remove(id);
            _emailIndex.Remove(existing.Email);
            return true;
        }
    }
}