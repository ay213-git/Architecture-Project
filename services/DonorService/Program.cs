using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using DonorService.Data;
using DonorService.Mapping;
using DonorService.Repositories;
using DonorService.Services;
using SharedKernel.Observability;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("DonorService");

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Donor Service", Version = "v1" });
});

builder.Services.AddDbContext<DonorDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DonorConnection"), sqlOptions =>
        sqlOptions.EnableRetryOnFailure()));

builder.Services.AddAutoMapper(typeof(DonorMappingProfile));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<IDonorRepository, DonorRepository>();
builder.Services.AddScoped<IDonorService, DonorServiceManager>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<DonorDbContext>();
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
