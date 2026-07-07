using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using OrderService.Data;
using OrderService.Services;
using SharedKernel.Observability;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("OrderService");

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Order Service", Version = "v1" });
});

builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("OrderConnection"), sqlOptions =>
        sqlOptions.EnableRetryOnFailure()));

builder.Services.AddSingleton<ITicketPurchasePublisher, RabbitMqTicketPurchasePublisher>();
builder.Services.AddHostedService<OrderSagaConsumer>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    EnsureDatabaseCreated(db, logger);
    EnsureOrderSchema(db, logger);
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

static void EnsureOrderSchema(DbContext db, ILogger logger)
{
    try
    {
        // Align legacy/local databases with the current Order model used by controllers and saga handlers.
        db.Database.ExecuteSqlRaw(@"
IF COL_LENGTH('Orders', 'IsCancelled') IS NULL
BEGIN
    ALTER TABLE [Orders] ADD [IsCancelled] bit NOT NULL CONSTRAINT [DF_Orders_IsCancelled] DEFAULT(0);
END;
");

        db.Database.ExecuteSqlRaw(@"
IF COL_LENGTH('Orders', 'Status') IS NULL
BEGIN
    ALTER TABLE [Orders] ADD [Status] nvarchar(64) NOT NULL CONSTRAINT [DF_Orders_Status] DEFAULT(N'Pending');
END;
");

        db.Database.ExecuteSqlRaw(@"
UPDATE [Orders]
SET [IsCancelled] = 0
WHERE [IsCancelled] IS NULL;
");

        db.Database.ExecuteSqlRaw(@"
UPDATE [Orders]
SET [Status] = CASE
    WHEN [IsConfirmed] = 1 THEN N'Confirmed'
    WHEN [IsCancelled] = 1 THEN N'Cancelled'
    ELSE N'Pending'
END
WHERE [Status] IS NULL OR LTRIM(RTRIM([Status])) = N'';
");

        logger.LogInformation("Order schema check completed successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Order schema check failed.");
        throw;
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCorrelationIdLogging();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
