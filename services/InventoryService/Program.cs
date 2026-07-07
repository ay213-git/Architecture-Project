using InventoryService.Models;
using InventoryService.Repositories;
using InventoryService.Services;
using Microsoft.OpenApi.Models;
using SharedKernel.Observability;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("InventoryService");

builder.WebHost.UseUrls("http://+:80");

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Inventory Service", Version = "v1" });
});

builder.Services.Configure<RedisSettings>(builder.Configuration.GetSection("RedisSettings"));
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var settings = sp.GetRequiredService<IConfiguration>().GetSection("RedisSettings").Get<RedisSettings>()!;
    return ConnectionMultiplexer.Connect(settings.ConnectionString);
});

builder.Services.AddSingleton<IInventoryRepository, RedisInventoryRepository>();
builder.Services.AddHostedService<InventorySagaConsumer>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCorrelationIdLogging();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
