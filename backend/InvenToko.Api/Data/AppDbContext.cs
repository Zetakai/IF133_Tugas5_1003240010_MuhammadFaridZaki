using InvenToko.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace InvenToko.Api.Data;

// penghubung antara class C# sama tabel di database
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            // NOCASE biar "Admin" sama "admin" dianggap username yang sama
            entity.Property(u => u.Username).IsRequired().HasMaxLength(30).UseCollation("NOCASE");
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.Role).IsRequired().HasMaxLength(20);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(50);
            // nama kategori ga boleh dobel
            entity.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(100);
            entity.Property(p => p.Description).HasMaxLength(250);
            // sqlite ga punya tipe decimal, jadi disimpan sebagai TEXT biar harganya ga berubah
            entity.Property(p => p.Price).HasColumnType("TEXT");
            entity.Property(p => p.UpdatedBy).HasMaxLength(30);

            // relasi 1 kategori -> banyak produk
            // kalau kategori dihapus, produknya tetap ada tapi CategoryId jadi NULL
            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        SeedData(modelBuilder);
    }

    // data contoh, ikut masuk waktu jalanin `dotnet ef database update`
    private static void SeedData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Elektronik" },
            new Category { Id = 2, Name = "Alat Tulis" },
            new Category { Id = 3, Name = "Aksesoris Komputer" });

        // HasData butuh nilai yang tetap, jadi tanggalnya ditulis manual
        var seedTime = new DateTime(2026, 10, 26, 0, 0, 0, DateTimeKind.Utc);

        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Keyboard Mechanical", Description = "Keyboard 75% hot-swap", Price = 350000m, Stock = 5, CategoryId = 3, UpdatedAt = seedTime },
            new Product { Id = 2, Name = "Mouse Wireless", Description = "Mouse ergonomis 2.4GHz", Price = 150000m, Stock = 12, CategoryId = 3, UpdatedAt = seedTime },
            new Product { Id = 3, Name = "Monitor 24 inch", Description = "Panel IPS 1080p 75Hz", Price = 1750000m, Stock = 3, CategoryId = 1, UpdatedAt = seedTime },
            new Product { Id = 4, Name = "Buku Tulis A5", Description = "Isi 58 lembar", Price = 6500m, Stock = 100, CategoryId = 2, UpdatedAt = seedTime },
            new Product { Id = 5, Name = "Pulpen Gel", Description = "Tinta hitam 0.5mm", Price = 4000m, Stock = 250, CategoryId = 2, UpdatedAt = seedTime });
    }
}
