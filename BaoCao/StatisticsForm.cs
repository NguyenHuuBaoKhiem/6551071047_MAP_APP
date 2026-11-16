using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace HotelManagement.BaoCao;

internal sealed class StatisticsForm : Form
{
    private readonly DateTimePicker from = new() { Width = 125, Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker to = new() { Width = 125, Format = DateTimePickerFormat.Short };
    private readonly ComboBox group = new() { Width = 155, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DataGridView grid = UiKit.Grid();
    private readonly Panel chart = new() { Dock = DockStyle.Top, Height = 270, BackColor = Color.White };
    private List<(string Name, decimal Total)> bars = new();

    public StatisticsForm()
    {
        Text = "Thống kê doanh thu";
        from.Value = new DateTime(2022, 1, 1); to.Value = DateTime.Today;
        group.Items.AddRange(new object[] { "Theo ngày", "Theo tháng", "Theo loại phòng", "Theo nhân viên" }); group.SelectedIndex = 0;
        var title = new Label { Text = Text, Dock = DockStyle.Top, Height = 58, Padding = new Padding(18, 10, 0, 0),
            Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(24, 111, 88) };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 65, Padding = new Padding(12) };
        var refresh = UiKit.Button("Xem báo cáo", 125); var excel = UiKit.Button("Xuất Excel", 110);
        bar.Controls.AddRange(new Control[] { new Label { Text = "Từ", AutoSize = true }, from,
            new Label { Text = "Đến", AutoSize = true }, to, group, refresh, excel });
        Controls.Add(grid); Controls.Add(chart); Controls.Add(bar); Controls.Add(title);
        Load += async (_, _) => await ReloadAsync();
        refresh.Click += async (_, _) => await ReloadAsync();
        excel.Click += (_, _) => UiKit.Export(grid, "ThongKeDoanhThu.xlsx", "Doanh thu");
        chart.Paint += (_, e) => PaintChart(e.Graphics);
    }

    private async Task ReloadAsync()
    {
        if (to.Value.Date < from.Value.Date) { MessageBox.Show("Ngày kết thúc phải từ ngày bắt đầu trở đi."); return; }
        try
        {
            await using var db = new HotelManagementContext();
            var start = from.Value.Date; var end = to.Value.Date.AddDays(1);
            var invoices = await db.HoaDons.AsNoTracking()
                .Where(x => x.DaXoa != true && x.TrangThai == "Đã thanh toán" && x.NgHd >= start && x.NgHd < end)
                .Select(x => new { x.NgHd, x.TriGia, Type = x.MaCtdpNavigation.MaPhNavigation.MaLphNavigation.TenLph,
                    Staff = x.MaNvNavigation != null ? x.MaNvNavigation.TenNv : "Không rõ" }).ToListAsync();
            bars = invoices.GroupBy(x => group.SelectedIndex switch
            {
                0 => x.NgHd?.ToString("dd/MM/yyyy") ?? "",
                1 => x.NgHd?.ToString("MM/yyyy") ?? "",
                2 => x.Type,
                _ => x.Staff
            }).Select(g => (g.Key, g.Sum(x => x.TriGia ?? 0))).OrderBy(x => x.Key).ToList();
            var table = UiKit.Table("Nhóm", "Doanh thu");
            foreach (var item in bars) table.Rows.Add(item.Name, item.Total.ToString("N0") + " đ");
            table.Rows.Add("Tổng cộng", bars.Sum(x => x.Total).ToString("N0") + " đ");
            grid.DataSource = table; chart.Invalidate();
        }
        catch (Exception ex) { MessageBox.Show("Không thể thống kê: " + ex.Message); }
    }

    private void PaintChart(Graphics g)
    {
        g.Clear(Color.White);
        if (bars.Count == 0) { g.DrawString("Chưa có doanh thu trong khoảng thời gian này", Font, Brushes.Gray, 20, 30); return; }
        var top = bars.OrderByDescending(x => x.Total).Take(8).ToArray();
        decimal max = Math.Max(1, top.Max(x => x.Total));
        float width = Math.Max(50, (chart.Width - 80f) / top.Length);
        using var fill = new SolidBrush(Color.FromArgb(38, 144, 108));
        using var textBrush = new SolidBrush(Color.FromArgb(40, 60, 54));
        for (int i = 0; i < top.Length; i++)
        {
            float h = 190f * (float)(top[i].Total / max);
            float x = 30 + i * width;
            g.FillRectangle(fill, x, 220 - h, width - 12, h);
            g.DrawString(top[i].Name, new Font("Segoe UI", 8), textBrush, x, 225);
            g.DrawString(top[i].Total.ToString("N0"), new Font("Segoe UI", 8), textBrush, x, 205 - h);
        }
    }
}
