using HotelManagement.DangNhap;
using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.NghiepVu;

internal sealed class BookingForm : Form
{
    private readonly DataGridView grid = UiKit.Grid();
    private readonly DateTimePicker date = new() { Width = 130, Format = DateTimePickerFormat.Short };
    private readonly TextBox search = new() { Width = 190, PlaceholderText = "Mã phòng, khách hàng" };
    private List<BookingRow> rows = new();

    public BookingForm()
    {
        Text = "Đặt phòng và lịch đặt";
        var title = new Label { Text = Text, Dock = DockStyle.Top, Height = 60, Padding = new Padding(18, 12, 0, 0), Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(24, 111, 88) };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(12, 6, 0, 0), AutoScroll = true };
        var add = UiKit.Button("Đặt phòng", 115); var cancel = UiKit.Button("Hủy đặt", 105);
        var checkin = UiKit.Button("Nhận phòng", 110); var checkout = UiKit.Button("Trả phòng", 105);
        var service = UiKit.Button("Dịch vụ sử dụng", 150); var excel = UiKit.Button("Xuất Excel", 100);
        bar.Controls.AddRange(new Control[] { new Label { Text = "Ngày xem", AutoSize = true }, date, search, add, cancel, checkin, checkout, service, excel });
        Controls.Add(grid); Controls.Add(bar); Controls.Add(title);
        Load += async (_, _) => await ReloadAsync();
        date.ValueChanged += (_, _) => Filter(); search.TextChanged += (_, _) => Filter();
        add.Click += async (_, _) => { using var f = new HotelManagement.SoDoPhong.FormDatPhong(); if (f.ShowDialog(this) == DialogResult.OK) await ReloadAsync(); };
        cancel.Click += async (_, _) => await ChangeStatusAsync("Đã hủy");
        checkin.Click += async (_, _) => await ChangeStatusAsync("Đang thuê");
        checkout.Click += async (_, _) => await ChangeStatusAsync("Đã xong");
        service.Click += async (_, _) => { if (SelectedId() is { } id) { using var f = new BookingServiceDialog(id); f.ShowDialog(this); await ReloadAsync(); } };
        excel.Click += (_, _) => UiKit.Export(grid, "LichDatPhong.xlsx", "Lịch đặt phòng");
    }

    private string? SelectedId() => grid.CurrentRow?.DataBoundItem is BookingRow row ? row.MaCtdp : null;

    private async Task ReloadAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            rows = await db.Ctdps.AsNoTracking().Where(x => x.DaXoa != true).OrderByDescending(x => x.CheckIn)
                .Select(x => new BookingRow(x.MaCtdp, x.MaPt, x.MaPh, x.MaPtNavigation.MaKhNavigation.TenKh,
                    x.CheckIn, x.CheckOut, x.SoNguoi, x.TrangThai, x.ThanhTien)).ToListAsync();
            Filter();
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải lịch đặt phòng: " + ex.Message); }
    }

    private void Filter()
    {
        string term = search.Text.Trim(); var day = date.Value.Date;
        grid.DataSource = rows.Where(x => x.CheckIn.Date <= day && x.CheckOut.Date >= day
            && (x.MaPh.Contains(term, StringComparison.OrdinalIgnoreCase) || x.KhachHang.Contains(term, StringComparison.OrdinalIgnoreCase))).ToList();
    }

    private async Task ChangeStatusAsync(string target)
    {
        var id = SelectedId(); if (id == null) return;
        if (target == "Đã hủy" && !AppAuth.RequireManager()) return;
        try
        {
            await using var db = new HotelManagementContext();
            var booking = await db.Ctdps.FirstOrDefaultAsync(x => x.MaCtdp == id && x.DaXoa != true);
            if (booking == null) return;
            bool valid = target switch
            {
                "Đã hủy" => booking.TrangThai == "Đã đặt",
                "Đang thuê" => booking.TrangThai == "Đã đặt",
                "Đã xong" => booking.TrangThai == "Đang thuê",
                _ => false
            };
            if (!valid) { MessageBox.Show("Trạng thái hiện tại không cho phép thao tác này."); return; }
            if (target == "Đã hủy" && MessageBox.Show("Hủy đặt phòng này?", "Xác nhận", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            booking.TrangThai = target;
            await db.SaveChangesAsync();
            var room = await db.Phongs.FindAsync(booking.MaPh);
            if (room != null)
            {
                if (target == "Đã xong") room.Ttdd = "Chưa dọn dẹp";
                if (room.Ttph != "Đang sửa chữa")
                    room.Ttph = await db.Ctdps.AnyAsync(x => x.MaPh == booking.MaPh && x.DaXoa != true && x.TrangThai == "Đang thuê")
                        ? "Đang thuê"
                        : await db.Ctdps.AnyAsync(x => x.MaPh == booking.MaPh && x.DaXoa != true && x.TrangThai == "Đã đặt")
                            ? "Đã đặt" : "Bình thường";
                await db.SaveChangesAsync();
            }
            await ReloadAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể cập nhật đặt phòng: " + ex.Message); }
    }

    private record BookingRow(string MaCtdp, string MaPt, string MaPh, string KhachHang,
        DateTime CheckIn, DateTime CheckOut, int? SoNguoi, string TrangThai, decimal? ThanhTien);
}
