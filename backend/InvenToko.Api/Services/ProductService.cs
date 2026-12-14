using InvenToko.Api.Data;
using InvenToko.Api.Dtos;
using InvenToko.Api.Entities;
using InvenToko.Api.Errors;
using InvenToko.Api.Mappings;
using Microsoft.EntityFrameworkCore;

namespace InvenToko.Api.Services;

// logika produk dipindah ke sini, controller tinggal manggil
public class ProductService
{
    private readonly AppDbContext _db;
    private readonly ILogger<ProductService> _logger;

    public ProductService(AppDbContext db, ILogger<ProductService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<ProductDto>> GetAllAsync(int? categoryId, string? search)
    {
        var query = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        if (categoryId is not null)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        // cari berdasarkan nama produk, huruf besar/kecil dianggap sama
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(keyword));
        }

        var products = await query.OrderBy(p => p.Id).ToListAsync();

        _logger.LogDebug("Ambil {Count} produk (filter categoryId={CategoryId}, search={Search})", products.Count, categoryId, search);
        return products.Select(p => p.ToDto()).ToList();
    }

    public async Task<ProductDto> GetByIdAsync(int id)
    {
        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException("Product", id);

        return product.ToDto();
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto, string? username)
    {
        await EnsureCategoryExistsAsync(dto.CategoryId);

        var product = new Product
        {
            Name = dto.Name!.Trim(),
            Description = dto.Description?.Trim(),
            Price = dto.Price!.Value,
            Stock = dto.Stock!.Value,
            CategoryId = dto.CategoryId,
            UpdatedAt = DateTime.UtcNow,
            UpdatedBy = username
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        // load kategorinya dulu biar CategoryName di response ga null
        await _db.Entry(product).Reference(p => p.Category).LoadAsync();

        _logger.LogInformation("Product {ProductId} dibuat oleh {Username}: {Name}", product.Id, username, product.Name);
        return product.ToDto();
    }

    public async Task UpdateAsync(int id, UpdateProductDto dto, string? username)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException("Product", id);

        await EnsureCategoryExistsAsync(dto.CategoryId);

        product.Name = dto.Name!.Trim();
        product.Description = dto.Description?.Trim();
        product.Price = dto.Price!.Value;
        product.Stock = dto.Stock!.Value;
        product.CategoryId = dto.CategoryId;
        product.UpdatedAt = DateTime.UtcNow;
        product.UpdatedBy = username;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Product {ProductId} diubah oleh {Username}", id, username);
    }

    public async Task DeleteAsync(int id, string? username)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException("Product", id);

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Product {ProductId} dihapus oleh {Username}", id, username);
    }

    // categoryId kosong boleh (produk tanpa kategori), tapi kalau diisi harus ada di database
    // dicek di sini biar balikinnya 400, bukan error 500 dari foreign key
    private async Task EnsureCategoryExistsAsync(int? categoryId)
    {
        if (categoryId is not null && !await _db.Categories.AnyAsync(c => c.Id == categoryId))
        {
            throw new BusinessValidationException("CategoryId", $"Category dengan id {categoryId} tidak ditemukan.");
        }
    }
}
