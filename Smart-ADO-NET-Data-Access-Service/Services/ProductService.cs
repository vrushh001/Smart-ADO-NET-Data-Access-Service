using Microsoft.Extensions.Caching.Memory;
using SmartAdoNetApi.Data;
using SmartAdoNetApi.Models;

namespace SmartAdoNetApi.Services;

public sealed class ProductService
{
    private const string AllProductsKey = "products:all";
    private readonly ProductRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly int _cacheSeconds;

    public ProductService(ProductRepository repository, IMemoryCache cache, IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;
        _cacheSeconds = Math.Max(1, configuration.GetValue<int?>("CacheSettings:DurationSeconds") ?? 60);
    }

    public List<Product> GetAll() =>
        _cache.GetOrCreate(AllProductsKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(_cacheSeconds);
            return _repository.GetAll();
        }) ?? new List<Product>();

    public Product? GetById(int id) =>
        _cache.GetOrCreate($"products:{id}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(_cacheSeconds);
            return _repository.GetById(id);
        });

    public Product Create(ProductCreateRequest request)
    {
        var result = _repository.Create(request);
        InvalidateCache(result.Id);
        return result;
    }

    public bool Update(int id, ProductUpdateRequest request)
    {
        var result = _repository.Update(id, request);
        if (result) InvalidateCache(id);
        return result;
    }

    public bool Delete(int id)
    {
        var result = _repository.Delete(id);
        if (result) InvalidateCache(id);
        return result;
    }

    public System.Data.DataSet GetAllDataSet() => _repository.GetAllDataSet();

    private void InvalidateCache(int id)
    {
        _cache.Remove(AllProductsKey);
        _cache.Remove($"products:{id}");
    }
}
