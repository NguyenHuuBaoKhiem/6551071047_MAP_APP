using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.QuanLy;

internal sealed class CustomerHistoryForm : Form
{
    private readonly string customerId;
    private readonly DataGridView grid = UiKit.Grid();

    public CustomerHistoryForm(string customerId)
    {
        this.customerId = customerId;
        Text = "Lịch sử lưu trú - " + customerId;
        ClientSize = new Size(850, 450); StartPosition = FormStartPosition.CenterParent;
        Controls.Add(grid);
        Load += async (_, _) => await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            grid.DataSource = await db.Ctdps.AsNoTracking().Where(x => x.MaPtNavigation.MaKh == customerId && x.DaXoa != true)
                .OrderByDescending(x => x.CheckIn)
                .Select(x => new { x.MaPt, x.MaPh, x.CheckIn, x.CheckOut, x.TrangThai, x.ThanhTien }).ToListAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải lịch sử lưu trú: " + ex.Message); }
    }
}
