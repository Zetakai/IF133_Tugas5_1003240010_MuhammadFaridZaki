using InvenToko.Api.Data;
using InvenToko.Api.Dtos;
using InvenToko.Api.Entities;
using InvenToko.Api.Errors;
using InvenToko.Api.Mappings;
using Microsoft.EntityFrameworkCore;

namespace InvenToko.Api.Services;

// logika kategori dipindah ke sini, controller tinggal manggil
public class CategoryService
{
    private readonly AppDbContext _db;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(AppDbContext db, ILogger<CategoryService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<CategoryDto>> GetAllAsync()
    {
        return await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Products.Count))
            .ToListAsync();
    }

    public async Task<CategoryDto> GetByIdAsync(int id)
    {
        return await _db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Products.Count))
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("Category", id);
    }

    public async Task<List<ProductDto>> GetProductsAsync(int id)
    {
        var category = await _db.Categories
            .AsNoTracking()
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException("Category", id);

        return category.Products
            .OrderBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price, p.Stock, category.Id, category.Name))
            .ToList();
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryDto dto)
    {
        var name = dto.Name!.Trim();
        await EnsureNameAvailableAsync(name, exceptId: null);

        var category = new Category { Name = name };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Category {CategoryId} dibuat: {Name}", category.Id, category.Name);
        return new CategoryDto(category.Id, category.Name, 0);
    }

    public async Task UpdateAsync(int id, UpdateCategoryDto dto)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException("Category", id);

        var name = dto.Name!.Trim();
        await EnsureNameAvailableAsync(name, exceptId: id);

        category.Name = name;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Category {CategoryId} diubah jadi {Name}", id, name);
    }

    public async Task DeleteAsync(int id)
    {
        // produknya di-include biar EF Core ikut ngubah CategoryId produk jadi NULL
        var category = await _db.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException("Category", id);

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Category {CategoryId} dihapus, {Count} produk jadi tanpa kategori", id, category.Products.Count);
    }

    private async Task EnsureNameAvailableAsync(string name, int? exceptId)
    {
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != exceptId))
        {
            throw new ConflictException("Nama category sudah dipakai.", $"Category dengan nama '{name}' sudah ada.");
        }
    }
}
