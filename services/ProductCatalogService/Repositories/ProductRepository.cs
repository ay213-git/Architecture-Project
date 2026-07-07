using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ProductCatalogService.Models;

namespace ProductCatalogService.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly IMongoCollection<Product> _collection;

    public ProductRepository(IMongoClient mongoClient, IOptions<MongoSettings> settings)
    {
        var mongoSettings = settings.Value;
        var database = mongoClient.GetDatabase(mongoSettings.DatabaseName);
        _collection = database.GetCollection<Product>("Products");
    }

    public async Task<IEnumerable<Product>> GetAllAsync() =>
        await _collection.Find(_ => true).ToListAsync();

    public async Task<Product?> GetByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return null;
        }

        return await _collection.Find(p => p.Id == id).FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<Product>> GetByCategoryAsync(string category) =>
        await _collection.Find(p => p.Category.ToLower() == category.ToLower()).ToListAsync();

    public async Task<IEnumerable<Product>> SearchByNameAsync(string name) =>
        await _collection.Find(p => p.Name.ToLower().Contains(name.ToLower())).ToListAsync();

    public async Task<IEnumerable<Product>> GetByDonorAsync(string donor) =>
        await _collection.Find(p => p.Donor.ToLower() == donor.ToLower()).ToListAsync();

    public async Task<IEnumerable<string>> GetCategoriesAsync() =>
        await _collection.Distinct<string>(nameof(Product.Category), FilterDefinition<Product>.Empty).ToListAsync();

    public async Task<Product> CreateAsync(Product product)
    {
        await _collection.InsertOneAsync(product);
        return product;
    }

    public async Task UpdateAsync(string id, Product product) =>
        await _collection.ReplaceOneAsync(p => p.Id == id, product);

    public async Task DeleteAsync(string id) =>
        await _collection.DeleteOneAsync(p => p.Id == id);
}
