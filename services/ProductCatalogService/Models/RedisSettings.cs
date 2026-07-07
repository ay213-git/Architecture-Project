namespace ProductCatalogService.Models;

public class RedisSettings
{
    public string ConnectionString { get; set; } = "localhost:6379";
    public int DefaultTtlSeconds { get; set; } = 60;
}
