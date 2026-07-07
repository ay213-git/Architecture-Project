using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using MongoDB.Driver;
using ProductCatalogService.Models;
using ProductCatalogService.Repositories;
using SharedKernel.Authentication;
using SharedKernel.Observability;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("ProductCatalogService");

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Product Catalog Service", Version = "v1" });
});

builder.Services.Configure<MongoSettings>(builder.Configuration.GetSection("MongoSettings"));
builder.Services.Configure<RedisSettings>(builder.Configuration.GetSection("RedisSettings"));
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<IConfiguration>().GetSection("MongoSettings").Get<MongoSettings>()!;
    return new MongoClient(settings.ConnectionString);
});
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<RedisSettings>>().Value;
    return ConnectionMultiplexer.Connect(settings.ConnectionString);
});

builder.Services.AddSingleton<ProductRepository>();
builder.Services.AddSingleton<IProductRepository>(sp =>
    new CachingProductRepository(
        sp.GetRequiredService<ProductRepository>(),
        sp.GetRequiredService<IConnectionMultiplexer>(),
        sp.GetRequiredService<ILogger<CachingProductRepository>>(),
        sp.GetRequiredService<IOptions<RedisSettings>>()));
builder.Services.AddSharedAuthentication(builder.Configuration);
builder.Services.AddSharedAuthorization();

var app = builder.Build();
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
