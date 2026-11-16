using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Models;

public partial class HotelManagementContext
{
    public DbSet<LichLamViec> LichLamViecs => Set<LichLamViec>();
    private const string ConnectionString =
        "Server=LAPTOP-Q51MF0C1\\SQLEXPRESS;Database=HotelManagement;Trusted_Connection=True;TrustServerCertificate=True;";

    public HotelManagementContext() { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(ConnectionString);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LichLamViec>(entity =>
        {
            entity.ToTable("LichLamViec");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MaNv).HasColumnName("MaNV").HasMaxLength(5);
            entity.Property(x => x.Ca).HasMaxLength(30);
            entity.Property(x => x.GhiChu).HasMaxLength(200);
            entity.HasOne(x => x.NhanVien).WithMany().HasForeignKey(x => x.MaNv);
        });
    }
}
