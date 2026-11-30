using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace HotelManagement.BaoCao;
internal sealed class StatisticsForm : Form
{
    private readonly DateTimePicker from = new()
    {
        Format = DateTimePickerFormat.Short,
        Dock = DockStyle.Fill
    };
    private readonly DateTimePicker to = new()
    {
        Format = DateTimePickerFormat.Short,
        Dock = DockStyle.Fill
    };
    private readonly Label roomRevenue = ValueLabel(Color.White), serviceRevenue = ValueLabel(Color.White), bookingCount = ValueLabel(Color.White);
    private readonly Label topRoomRevenue = ValueLabel(Color.Blue), topRoomBookings = ValueLabel(Color.Blue), topService = ValueLabel(Color.Blue);
    private readonly DashboardChart revenueChart = new(), bookingChart = new(), serviceChart = new()
    {
        IsPie = true
    };
    private readonly Button refresh = new()
    {
        Text = "Xem thống kê",
        Dock = DockStyle.Fill
    };
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    public StatisticsForm()
    {
        Text = "Thống kê tình hình kinh doanh";
        BackColor = Color.Lavender;
        AutoScroll = true;
        AutoScrollMinSize = new Size(720, 680);
        from.Value = new DateTime(2022, 1, 1);
        to.Value = DateTime.Today;
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.None,
            MinimumSize = new Size(720, 680),
            Padding = new Padding(12),
            ColumnCount = 1,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var filters = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            Padding = new Padding(8, 5, 8, 8)
        };
        foreach (var width in new[]
        {
            80,
            190,
            90,
            190,
            135
        }

        )
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, width));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        filters.Controls.Add(Caption("Từ ngày"), 0, 0);
        filters.Controls.Add(from, 1, 0);
        filters.Controls.Add(Caption("Đến ngày"), 2, 0);
        filters.Controls.Add(to, 3, 0);
        filters.Controls.Add(refresh, 4, 0);
        var cards = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            Margin = Padding.Empty
        };
        for (int i = 0; i < 3; i++)
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        cards.Controls.Add(Card("Doanh thu thuê phòng", roomRevenue, Properties.Resources.ThuePhongChart, Color.FromArgb(255, 133, 123)), 0, 0);
        cards.Controls.Add(Card("Doanh thu dịch vụ", serviceRevenue, Properties.Resources.DichVuChart, Color.FromArgb(181, 177, 95)), 1, 0);
        cards.Controls.Add(Card("Số phòng đặt", bookingCount, Properties.Resources.DatPhongChart, Color.FromArgb(134, 177, 136)), 2, 0);
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        var left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = Padding.Empty
        };
        for (int i = 0; i < 3; i++)
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.Controls.Add(Rank("Loại phòng doanh thu cao nhất", topRoomRevenue), 0, 0);
        left.Controls.Add(Rank("Loại phòng được đặt nhiều nhất", topRoomBookings), 0, 1);
        left.Controls.Add(Rank("Dịch vụ doanh thu cao nhất", topService), 0, 2);
        left.Controls.Add(ChartBox("Các dịch vụ được sử dụng", serviceChart), 0, 3);
        var right = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty
        };
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        right.Controls.Add(ChartBox("Doanh thu thuê phòng", revenueChart), 0, 0);
        right.Controls.Add(ChartBox("Số phòng được đặt", bookingChart), 0, 1);
        body.Controls.Add(left, 0, 0);
        body.Controls.Add(right, 1, 0);
        layout.Controls.Add(filters, 0, 0);
        layout.Controls.Add(cards, 0, 1);
        layout.Controls.Add(body, 0, 2);
        Controls.Add(layout);
        void ResizeDashboard()
        {
            int scrollbar = ClientSize.Height < 680 ? SystemInformation.VerticalScrollBarWidth : 0;
            layout.Size = new Size(Math.Max(720, ClientSize.Width - scrollbar), Math.Max(680, ClientSize.Height));
        }

        Resize += (_, _) => ResizeDashboard();
        ResizeDashboard();
        Load += async (_, _) => await ReloadAsync();
        refresh.Click += async (_, _) => await ReloadAsync();
    }

    private static Label ValueLabel(Color color) => new()
    {
        Dock = DockStyle.Fill,
        ForeColor = color,
        Font = new Font("Microsoft Sans Serif", 10),
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = false
    };
    private static Label Caption(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter
    };
    private static Panel Card(string title, Label value, Image image, Color color)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = color,
            Margin = new Padding(4, 4, 12, 10),
            Padding = new Padding(10)
        };
        var text = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 0, 0, 0)
        };
        text.Controls.Add(value);
        text.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 36, ForeColor = Color.White, Font = new Font("Microsoft Sans Serif", 9, FontStyle.Bold) });
        panel.Controls.Add(text);
        panel.Controls.Add(new PictureBox { Image = image, Dock = DockStyle.Left, Width = 48, SizeMode = PictureBoxSizeMode.Zoom });
        return panel;
    }

    private static Panel Rank(string title, Label value)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(218, 197, 217),
            Margin = new Padding(4, 2, 4, 2),
            Padding = new Padding(8)
        };
        var text = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 0, 0, 0)
        };
        text.Controls.Add(value);
        text.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 36, ForeColor = Color.Teal, Font = new Font("Microsoft Sans Serif", 9, FontStyle.Bold) });
        panel.Controls.Add(text);
        panel.Controls.Add(new PictureBox { Image = Properties.Resources.top1, Dock = DockStyle.Left, Width = 50, SizeMode = PictureBoxSizeMode.Zoom });
        return panel;
    }

    private static Panel ChartBox(string title, DashboardChart chart)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(218, 197, 217),
            Padding = new Padding(12),
            Margin = new Padding(4, 2, 4, 2)
        };
        chart.Dock = DockStyle.Fill;
        panel.Controls.Add(chart);
        panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 40, ForeColor = Color.Teal, Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold) });
        return panel;
    }

    private async Task ReloadAsync()
    {
        if (to.Value.Date < from.Value.Date)
        {
            MessageBox.Show("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
            return;
        }

        refresh.Enabled = false;
        try
        {
            var data = await DashboardData.LoadAsync(from.Value.Date, to.Value.Date.AddDays(1));
            if (IsDisposed)
                return;
            roomRevenue.Text = data.RoomRevenue.ToString("N0", Vi) + " VND";
            serviceRevenue.Text = data.ServiceRevenue.ToString("N0", Vi) + " VND";
            bookingCount.Text = data.BookingCount.ToString("N0", Vi);
            topRoomRevenue.Text = Best(data.RevenueByType, "VND");
            topRoomBookings.Text = Best(data.BookingsByType, "lượt");
            topService.Text = Best(data.RevenueByService, "VND");
            revenueChart.SetData(data.RevenueByType, "Doanh thu theo loại phòng", "VND");
            bookingChart.SetData(data.BookingsByType, "Số lượng đặt", "lượt");
            serviceChart.SetData(data.ServiceUsage, "Dịch vụ", "lượt");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không thể thống kê: " + ex.Message);
        }
        finally
        {
            if (!IsDisposed)
                refresh.Enabled = true;
        }
    }

    private static string Best(IReadOnlyList<ChartValue> values, string unit)
    {
        var best = values.OrderByDescending(x => x.Value).FirstOrDefault();
        return best == null ? "Chưa có dữ liệu" : $"{best.Name} ({best.Value.ToString("N0", Vi)} {unit})";
    }
}

internal sealed record ChartValue(string Name, decimal Value);
internal sealed record DashboardSnapshot(decimal RoomRevenue, decimal ServiceRevenue, int BookingCount, List<ChartValue> RevenueByType, List<ChartValue> BookingsByType, List<ChartValue> RevenueByService, List<ChartValue> ServiceUsage);
internal static class DashboardData
{
    public static async Task<DashboardSnapshot> LoadAsync(DateTime start, DateTime end)
    {
        await using var db = new HotelManagementContext();
        var stays = await db.Ctdps.AsNoTracking().Where(x => x.DaXoa != true && x.TrangThai != "Đã hủy" && x.CheckIn >= start && x.CheckIn < end).Select(x => new { x.MaCtdp, Type = x.MaPhNavigation.MaLphNavigation.TenLph }).ToListAsync();
        var paid = db.HoaDons.Where(x => x.DaXoa != true && x.TrangThai == "Đã thanh toán" && x.NgHd >= start && x.NgHd < end).Select(x => x.MaCtdp);
        var rooms = await db.Ctdps.AsNoTracking().Where(x => x.DaXoa != true && paid.Contains(x.MaCtdp)).Select(x => new { Type = x.MaPhNavigation.MaLphNavigation.TenLph, Total = x.ThanhTien ?? 0 }).ToListAsync();
        var services = await db.Ctdvs.AsNoTracking().Where(x => x.DaXoa != true && paid.Contains(x.MaCtdp)).Select(x => new { Name = x.MaDvNavigation.TenDv, x.Sl, Total = x.ThanhTien ?? x.Sl * (x.DonGia ?? x.MaDvNavigation.DonGia) }).ToListAsync();
        return new(rooms.Sum(x => x.Total), services.Sum(x => x.Total), stays.Count, rooms.GroupBy(x => x.Type).Select(x => new ChartValue(x.Key, x.Sum(v => v.Total))).OrderBy(x => x.Name).ToList(), stays.GroupBy(x => x.Type).Select(x => new ChartValue(x.Key, x.Count())).OrderBy(x => x.Name).ToList(), services.GroupBy(x => x.Name).Select(x => new ChartValue(x.Key, x.Sum(v => v.Total))).OrderBy(x => x.Name).ToList(), services.GroupBy(x => x.Name).Select(x => new ChartValue(x.Key, x.Sum(v => v.Sl))).OrderBy(x => x.Name).ToList());
    }
}
