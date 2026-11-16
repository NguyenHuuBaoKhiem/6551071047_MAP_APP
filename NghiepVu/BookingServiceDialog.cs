using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.NghiepVu;

internal sealed class BookingServiceDialog : Form
{
    private readonly string bookingId;
    private readonly ComboBox service = new() { Width = 245, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown quantity = new() { Width = 80, Minimum = 1, Maximum = 1000 };
    private readonly DataGridView grid = UiKit.Grid();

    public BookingServiceDialog(string bookingId)
    {
        this.bookingId = bookingId;
        Text = "Dịch vụ cho đặt phòng " + bookingId;
        ClientSize = new Size(780, 460); StartPosition = FormStartPosition.CenterParent;
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 65, Padding = new Padding(12) };
        var save = UiKit.Button("Lưu dịch vụ", 125); var remove = UiKit.Button("Bỏ dịch vụ", 115);
        bar.Controls.AddRange(new Control[] { new Label { Text = "Dịch vụ", AutoSize = true }, service,
            new Label { Text = "Số lượng", AutoSize = true }, quantity, save, remove });
        Controls.Add(grid); Controls.Add(bar);
        Load += async (_, _) => await ReloadAsync();
        save.Click += async (_, _) => await SaveAsync(false);
        remove.Click += async (_, _) => await SaveAsync(true);
    }

    private async Task ReloadAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            service.DataSource = await db.DichVus.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.TenDv)
                .Select(x => new { x.MaDv, Name = x.TenDv + " - " + x.DonGia }).ToListAsync();
            service.DisplayMember = "Name"; service.ValueMember = "MaDv";
            grid.DataSource = await db.Ctdvs.AsNoTracking().Where(x => x.MaCtdp == bookingId && x.DaXoa != true)
                .Select(x => new { x.MaDv, x.MaDvNavigation.TenDv, x.Sl, x.DonGia, x.ThanhTien }).ToListAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải dịch vụ: " + ex.Message); }
    }

    private async Task SaveAsync(bool remove)
    {
        if (remove && !AppAuth.RequireAdmin()) return;
        if (service.SelectedValue is not string serviceId) return;
        try
        {
            await using var db = new HotelManagementContext();
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var item = await db.DichVus.FindAsync(serviceId);
            var booking = await db.Ctdps.FindAsync(bookingId);
            if (item == null || booking == null || booking.TrangThai is "Đã hủy" or "Đã xong")
            { MessageBox.Show("Không thể thay đổi dịch vụ của đặt phòng này."); return; }
            var row = await db.Ctdvs.FindAsync(bookingId, serviceId);
            int oldQty = row?.DaXoa == false ? row.Sl : 0;
            int newQty = remove ? 0 : (int)quantity.Value;
            int delta = newQty - oldQty;
            if (item.SlconLai is >= 0 && item.SlconLai < delta)
            { MessageBox.Show("Số lượng dịch vụ còn lại không đủ."); return; }
            if (row == null)
            {
                if (remove) return;
                row = new Ctdv { MaCtdp = bookingId, MaDv = serviceId }; db.Ctdvs.Add(row);
            }
            row.Sl = newQty == 0 ? Math.Max(oldQty, 1) : newQty;
            row.DaXoa = remove; row.DonGia = item.DonGia; row.ThanhTien = remove ? 0 : item.DonGia * newQty;
            if (item.SlconLai is >= 0) item.SlconLai -= delta;
            await db.SaveChangesAsync();
            var invoices = await db.HoaDons.Where(x => x.MaCtdp == bookingId && x.DaXoa != true).ToListAsync();
            foreach (var invoice in invoices)
                invoice.TriGia = (booking.ThanhTien ?? 0) + await db.Ctdvs
                    .Where(x => x.MaCtdp == bookingId && x.DaXoa != true).SumAsync(x => x.ThanhTien ?? 0);
            await db.SaveChangesAsync(); await tx.CommitAsync(); await ReloadAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể lưu dịch vụ: " + ex.Message); }
    }
}
