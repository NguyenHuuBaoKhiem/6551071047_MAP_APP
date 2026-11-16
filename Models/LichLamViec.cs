namespace HotelManagement.Models;

public sealed class LichLamViec
{
    public int Id { get; set; }
    public string MaNv { get; set; } = "";
    public DateTime BatDau { get; set; }
    public DateTime KetThuc { get; set; }
    public string Ca { get; set; } = "";
    public string? GhiChu { get; set; }
    public NhanVien NhanVien { get; set; } = null!;
}
