using System.Text.Json;
using Microsoft.Extensions.Options;
using ProductCatalogService.Models;
using StackExchange.Redis;

namespace ProductCatalogService.Repositories;

public class CachingProductRepository : IProductRepository
{
    private readonly ProductRepository _innerRepository;
    private readonly IDatabase _database;
    private readonly ILogger<CachingProductRepository> _logger;
    private readonly RedisSettings _settings;

    public CachingProductRepository(ProductRepository innerRepository, IConnectionMultiplexer connectionMultiplexer, ILogger<CachingProductRepository> logger, IOptions<RedisSettings> settings)
    {
        _innerRepository = innerRepository;
        _database = connectionMultiplexer.GetDatabase();
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        var cacheKey = "catalog:products:all";
        var cached = await _database.StringGetAsync(cacheKey);
        if (!cached.IsNullOrEmpty)
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return JsonSerializer.Deserialize<IEnumerable<Product>>(cached!) ?? Array.Empty<Product>();
        }

        _logger.LogInformation("Cache miss for {CacheKey}", cacheKey);
        var products = await _innerRepository.GetAllAsync();
        await _database.StringSetAsync(cacheKey, JsonSerializer.Serialize(products), TimeSpan.FromSeconds(_settings.DefaultTtlSeconds));
        return products;
    }

    public async Task<Product?> GetByIdAsync(string id)
    {
        var cacheKey = $"catalog:product:{id}";
        var cached = await _database.StringGetAsync(cacheKey);
        if (!cached.IsNullOrEmpty)
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return JsonSerializer.Deserialize<Product>(cached!);
        }

        _logger.LogInformation("Cache miss for {CacheKey}", cacheKey);
        var product = await _innerRepository.GetByIdAsync(id);
        if (product is not null)
        {
            await _database.StringSetAsync(cacheKey, JsonSerializer.Serialize(product), TimeSpan.FromSeconds(_settings.DefaultTtlSeconds));
        }
        return product;
    }

    public async Task<IEnumerable<Product>> GetByCategoryAsync(string category) => await _innerRepository.GetByCategoryAsync(category);

    public async Task<IEnumerable<Product>> SearchByNameAsync(string name) => await _innerRepository.SearchByNameAsync(name);

    public async Task<IEnumerable<Product>> GetByDonorAsync(string donor) => await _innerRepository.GetByDonorAsync(donor);

    public async Task<IEnumerable<string>> GetCategoriesAsync() => await _innerRepository.GetCategoriesAsync();

    public async Task<Product> CreateAsync(Product product)
    {
        var created = await _innerRepository.CreateAsync(product);
        await InvalidateCatalogCacheAsync();
        return created;
    }

    public async Task UpdateAsync(string id, Product product)
    {
        await _innerRepository.UpdateAsync(id, product);
        await InvalidateCatalogCacheAsync();
        await _database.KeyDeleteAsync($"catalog:product:{id}");
    }

    public async Task DeleteAsync(string id)
    {
        await _innerRepository.DeleteAsync(id);
        await InvalidateCatalogCacheAsync();
        await _database.KeyDeleteAsync($"catalog:product:{id}");
    }

    private async Task InvalidateCatalogCacheAsync()
    {
        await _database.KeyDeleteAsync("catalog:products:all");
        await _database.KeyDeleteAsync("catalog:products:categories");
    }
}
