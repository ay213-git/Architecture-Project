using InventoryService.Models;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace InventoryService.Repositories
{
    public class RedisInventoryRepository : IInventoryRepository
    {
        private readonly IDatabase _database;

        public RedisInventoryRepository(IConnectionMultiplexer multiplexer, IOptions<RedisSettings> settings)
        {
            _database = multiplexer.GetDatabase();
        }

        public async Task<int?> GetStockAsync(string productId)
        {
            var value = await _database.StringGetAsync(GetKey(productId));
            if (value.IsNullOrEmpty)
            {
                return null;
            }

            return int.TryParse(value.ToString(), out var parsed) ? parsed : null;
        }

        public async Task SetStockAsync(string productId, int quantity)
        {
            await _database.StringSetAsync(GetKey(productId), quantity);
        }

        public async Task<bool> TryReserveStockAsync(string productId, int quantity)
        {
            var key = GetKey(productId);
            var script = @"
                local current = redis.call('GET', KEYS[1])
                if not current then
                    return 0
                end
                current = tonumber(current)
                if current < tonumber(ARGV[1]) then
                    return 0
                end
                redis.call('DECRBY', KEYS[1], ARGV[1])
                return 1
            ";

            var result = (int)await _database.ScriptEvaluateAsync(script, new RedisKey[] { key }, new RedisValue[] { quantity });
            return result == 1;
        }

        private static string GetKey(string productId) => $"inventory:{productId}";
    }
}
