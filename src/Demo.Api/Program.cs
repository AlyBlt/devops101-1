using Demo.Api.Data;
using Demo.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Reflection.PortableExecutable;


var builder = WebApplication.CreateBuilder(args);
//conncetion string: env ie override edilecek
//compose içinde ConnectionStrings_Postgres key'i ile aktaracaðýz.
var connStr = builder.Configuration.GetConnectionString("Postgres");
if (string.IsNullOrWhiteSpace(connStr))
{
    connStr = "Host:localhost;Port:5432;Database:demo;Password:demopass123"; //username eklemek gerekebilir??
}
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(connStr);
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
    }
});

var app = builder.Build();

app.MapGet("/", (HttpContext context) => Results.Ok(new
{
    Service = "Demo.Api",
    machine = Environment.MachineName,
    Environment = app.Environment.EnvironmentName,
    timeUtc = DateTime.UtcNow,
    clientip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown"
}));

app.MapGet("/health", async (AppDbContext dbContext, CancellationToken ct) =>
{
    try
    {
        //var itemCount = await dbContext.Items.CountAsync(ct);
        var canConnectToDb = await dbContext.Database.CanConnectAsync(ct);
        if (!canConnectToDb)
        {
            return Results.Problem(
                title: "Unhealthy",
                detail: "Db unaccessible",
                statusCode: StatusCodes.Status503ServiceUnavailable
            );
        }
        return Results.Ok(new
        {
            status = "Healthy",
            db = "Ok",
            result = canConnectToDb
        });
    }
    catch (Exception ex)
    {
        //Health endpoint: 503 dönsün ki docker healtcheck bunu algýlasýn ve biz dockerdesktop üzerinden görebilelim.
        var errorMessage = app.Environment.IsDevelopment() ? ex.Message
        : "An error occurred";

        return Results.Problem
        (
            title: "Unhealthy",
            detail: errorMessage,
            statusCode: StatusCodes.Status503ServiceUnavailable
        );
    }
});

app.MapPost("/items", async (ItemCreate req, AppDbContext dbContext, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Name))
    {
        var errorDic = new Dictionary<string, string[]>
        {
            { "Name", ["Name can not be null or whitespace" ] }
        };
        return Results.ValidationProblem(errorDic, statusCode: 400);
    }
    var entity = new ItemEntity
    {
        Id = Guid.CreateVersion7(),
        Name = req.Name
    };

    dbContext.Items.Add(entity);
    await dbContext.SaveChangesAsync(ct);

    return Results.Created("/items/{id}", new {});
});

app.MapGet("/items", async (AppDbContext dbContext, CancellationToken ct) =>
{
    var items = await dbContext.Items.ToListAsync(ct);
    Results.Ok(items);
});

app.Lifetime.ApplicationStarted.Register( async() =>
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
});

await app.RunAsync();

record ItemCreate(string Name);