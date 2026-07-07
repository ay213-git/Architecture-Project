namespace InventoryService.Repositories
{
    public interface IInventoryRepository
    {
        Task<int?> GetStockAsync(string productId);
        Task SetStockAsync(string productId, int quantity);
        Task<bool> TryReserveStockAsync(string productId, int quantity);
    }
}
