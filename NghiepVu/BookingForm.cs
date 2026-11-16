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
        add.Click += async (_, _) => { using var f = new NewBookingDialog(); if (f.ShowDialog(this) == DialogResult.OK) await ReloadAsync(); };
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
            if (target == "Đã xong")
            {
                var room = await db.Phongs.FindAsync(booking.MaPh);
                if (room != null) room.Ttdd = "Chưa dọn dẹp";
            }
            await db.SaveChangesAsync(); await ReloadAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể cập nhật đặt phòng: " + ex.Message); }
    }

    private record BookingRow(string MaCtdp, string MaPt, string MaPh, string KhachHang,
        DateTime CheckIn, DateTime CheckOut, int? SoNguoi, string TrangThai, decimal? ThanhTien);
}

internal sealed class NewBookingDialog : Form
{
    private readonly ComboBox customer = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270 };
    private readonly ComboBox room = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270 };
    private readonly DateTimePicker from = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy HH:mm", Width = 270 };
    private readonly DateTimePicker to = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy HH:mm", Width = 270 };
    private readonly NumericUpDown people = new() { Minimum = 1, Maximum = 30, Width = 270 };

    public NewBookingDialog()
    {
        Text = "Đặt phòng mới"; ClientSize = new Size(560, 420); StartPosition = FormStartPosition.CenterParent;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28), ColumnCount = 2, RowCount = 7 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Add(layout, 0, "Khách hàng", customer); Add(layout, 1, "Phòng", room);
        Add(layout, 2, "Nhận phòng", from); Add(layout, 3, "Trả phòng", to); Add(layout, 4, "Số người", people);
        var save = UiKit.Button("Xác nhận đặt phòng", 180);
        layout.Controls.Add(save, 1, 5); Controls.Add(layout);
        from.Value = DateTime.Now.AddMinutes(30); to.Value = DateTime.Now.AddDays(1);
        Load += async (_, _) => await LoadChoicesAsync();
        save.Click += async (_, _) => await SaveAsync();
    }

    private static void Add(TableLayoutPanel layout, int row, string label, Control input)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        layout.Controls.Add(input, 1, row);
    }

    private async Task LoadChoicesAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            customer.DataSource = await db.KhachHangs.AsNoTracking().Where(x => x.DaXoa != true)
                .Select(x => new { x.MaKh, Name = x.MaKh + " - " + x.TenKh }).ToListAsync();
            customer.DisplayMember = "Name"; customer.ValueMember = "MaKh";
            room.DataSource = await db.Phongs.AsNoTracking().Where(x => x.DaXoa != true && x.Ttph != "Đang sửa chữa")
                .Select(x => new { x.MaPh, Name = x.MaPh + " - " + x.MaLphNavigation.TenLph, x.MaLphNavigation.SoNguoiToiDa }).ToListAsync();
            room.DisplayMember = "Name"; room.ValueMember = "MaPh";
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải phòng/khách: " + ex.Message); }
    }

    private async Task SaveAsync()
    {
        if (customer.SelectedValue is not string customerId || room.SelectedValue is not string roomId) return;
        DateTime start = from.Value, end = to.Value;
        if (end <= start) { MessageBox.Show("Thời gian trả phòng phải sau thời gian nhận phòng."); return; }
        if (start < DateTime.Now.AddMinutes(-5)) { MessageBox.Show("Ngày nhận phòng không thể ở quá khứ."); return; }
        try
        {
            await using var db = new HotelManagementContext();
            var chosen = await db.Phongs.Include(x => x.MaLphNavigation).FirstAsync(x => x.MaPh == roomId);
            if (people.Value > chosen.MaLphNavigation.SoNguoiToiDa)
            { MessageBox.Show("Số người vượt quá sức chứa loại phòng."); return; }
            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            bool occupied = await db.Ctdps.AnyAsync(x => x.MaPh == roomId && x.DaXoa != true
                && (x.TrangThai == "Đã đặt" || x.TrangThai == "Đang thuê")
                && x.CheckIn < end && start < x.CheckOut);
            if (occupied) { MessageBox.Show("Phòng đã có khách trong khoảng thời gian chọn."); return; }
            int nextPt = await db.PhieuThues.Select(x => x.MaPt).ToListAsync() is var ids
                ? ids.Select(x => int.TryParse(x.AsSpan(2), out var n) ? n : 0).DefaultIfEmpty().Max() + 1 : 1;
            int nextDetail = await db.Ctdps.Select(x => x.MaCtdp).ToListAsync() is var detailIds
                ? detailIds.Select(x => int.TryParse(x.AsSpan(4), out var n) ? n : 0).DefaultIfEmpty().Max() + 1 : 1;
            string pt = $"PT{nextPt:000}"; string detail = $"CTDP{nextDetail:000}";
            if (pt.Length > 5 || detail.Length > 7) { MessageBox.Show("Đã hết dải mã đặt phòng."); return; }
            db.PhieuThues.Add(new PhieuThue { MaPt = pt, NgPt = DateTime.Now, MaKh = customerId,
                MaNv = FormDangNhap.MaNV_DangNhap, DaXoa = false });
            await db.SaveChangesAsync();
            db.Ctdps.Add(new Ctdp { MaCtdp = detail, MaPt = pt, MaPh = roomId, SoNguoi = (int)people.Value,
                CheckIn = start, CheckOut = end, TrangThai = "Đã đặt", DaXoa = false });
            await db.SaveChangesAsync(); await transaction.CommitAsync();
            MessageBox.Show($"Đã tạo phiếu {pt} cho phòng {roomId}."); DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex) { MessageBox.Show("Không thể đặt phòng: " + ex.Message); }
    }
}
