using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using RaffleService.Data;
using RaffleService.Mapping;
using RaffleService.Repositories;
using RaffleService.Services;
using SharedKernel.Authentication;
using SharedKernel.Observability;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("RaffleService");

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Raffle Service", Version = "v1" });
});

builder.Services.AddDbContext<RaffleDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("RaffleConnection"), sqlOptions =>
        sqlOptions.EnableRetryOnFailure()));

builder.Services.AddAutoMapper(typeof(RaffleMappingProfile));
builder.Services.AddSharedAuthentication(builder.Configuration);
builder.Services.AddSharedAuthorization();
builder.Services.AddScoped<IGiftRepository, GiftRepository>();
builder.Services.AddScoped<IPurchaseRepository, PurchaseRepository>();
builder.Services.AddScoped<IRaffleService, RaffleServiceManager>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<RaffleDbContext>();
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
