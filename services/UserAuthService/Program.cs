using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SharedKernel.Authentication;
using SharedKernel.Observability;
using UserAuthService.Data;
using UserAuthService.Interfaces;
using UserAuthService.Repositories;
using UserAuthService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("UserAuthService");

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "User Auth Service", Version = "v1" });
});

builder.Services.AddDbContext<UserAuthDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("UserAuthConnection"), sqlOptions =>
        sqlOptions.EnableRetryOnFailure()));

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddSharedAuthentication(builder.Configuration);
builder.Services.AddSharedAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<UserAuthDbContext>();
    EnsureDatabaseCreated(db, logger);
}

static void EnsureDatabaseCreated(DbContext db, ILogger logger)
{
    const int maxRetries = 12;
    var retries = 0;

    while (true)
    {
        try
        {
            db.Database.EnsureCreated();
            break;
        }
        catch (SqlException ex) when (ex.Number == 1801)
        {
            logger.LogInformation("Database already exists, continuing startup.");
            break;
        }
        catch (Exception ex)
        {
            retries++;
            if (retries >= maxRetries)
            {
                logger.LogError(ex, "Could not connect to the database after {Retries} attempts.", retries);
                throw;
            }

            logger.LogWarning(ex, "Database is not ready yet. Retrying in 5 seconds ({Attempt}/{MaxAttempts})...", retries, maxRetries);
            System.Threading.Thread.Sleep(TimeSpan.FromSeconds(5));
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCorrelationIdLogging();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
