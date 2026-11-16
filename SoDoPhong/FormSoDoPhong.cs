using HotelManagement.Models;
using HotelManagement.NghiepVu;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.SoDoPhong;

public sealed class FormSoDoPhong : Form
{
    private readonly DataGridView grid = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.DarkGray, BorderStyle = BorderStyle.FixedSingle,
        RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private readonly DateTimePicker date = new() { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker time = new() { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom,
        CustomFormat = "HH:mm", ShowUpDown = true };
    private readonly TextBox search = new() { Dock = DockStyle.Fill };
    private readonly GroupBox typeGroup = new() { Text = "Loại phòng", Dock = DockStyle.Top, Height = 225, BackColor = Color.GreenYellow };
    private readonly System.Windows.Forms.Timer refreshDelay = new() { Interval = 220 };
    private List<RoomInfo> rooms = new();
    private int loadVersion;
    private bool typesLoaded;

    public FormSoDoPhong()
    {
        Text = "Sơ đồ phòng";
        BackColor = Color.Honeydew;
        var filterSide = new Panel { Dock = DockStyle.Left, Width = 255, BackColor = Color.GreenYellow, AutoScroll = true };
        var statusGroup = new GroupBox { Text = "Trạng thái phòng", Dock = DockStyle.Top, Height = 238, BackColor = Color.GreenYellow };
        AddRadio(statusGroup, "Phòng trống", "Trống", 22);
        AddRadio(statusGroup, "Phòng đã đặt", "Đã đặt", 56);
        AddRadio(statusGroup, "Phòng đang thuê", "Đang thuê", 90);
        AddRadio(statusGroup, "Phòng đang sửa chữa", "Đang sửa chữa", 124);
        AddRadio(statusGroup, "Tất cả phòng", null, 158, true);
        var cleaningGroup = new GroupBox { Text = "Tình trạng dọn dẹp", Dock = DockStyle.Top, Height = 145, BackColor = Color.GreenYellow };
        AddRadio(cleaningGroup, "Đã dọn dẹp", "Đã dọn dẹp", 22);
        AddRadio(cleaningGroup, "Chưa dọn dẹp", "Chưa dọn dẹp", 56);
        AddRadio(cleaningGroup, "Tất cả", null, 90, true);
        filterSide.Controls.Add(cleaningGroup);
        filterSide.Controls.Add(typeGroup);
        filterSide.Controls.Add(statusGroup);

        var top = new TableLayoutPanel { Dock = DockStyle.Top, Height = 76, BackColor = Color.Honeydew,
            Padding = new Padding(10, 7, 10, 5), ColumnCount = 4, RowCount = 2 };
        foreach (int percent in new[] { 22, 22, 30, 26 }) top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, percent));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        AddTop(top, 0, "Chọn ngày", date);
        AddTop(top, 1, "Chọn giờ", time);
        var searchPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 31));
        searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        searchPanel.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = Properties.Resources.search,
            SizeMode = PictureBoxSizeMode.Zoom }, 0, 0);
        searchPanel.Controls.Add(search, 1, 0);
        top.Controls.Add(searchPanel, 2, 1);
        var book = new Button { Text = "Đặt phòng", Dock = DockStyle.Fill, BackColor = SystemColors.Control,
            ForeColor = Color.Blue, Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold) };
        top.Controls.Add(book, 3, 1);
        var main = new Panel { Dock = DockStyle.Fill, BackColor = Color.DarkGray };
        main.Controls.Add(grid); main.Controls.Add(top);
        Controls.Add(main); Controls.Add(filterSide);

        Load += async (_, _) => await ReloadAsync();
        date.ValueChanged += (_, _) => ScheduleReload();
        time.ValueChanged += (_, _) => ScheduleReload();
        refreshDelay.Tick += async (_, _) => { refreshDelay.Stop(); await ReloadAsync(); };
        search.TextChanged += (_, _) => Filter();
        book.Click += async (_, _) => { using var dialog = new NewBookingDialog(); if (dialog.ShowDialog(this) == DialogResult.OK) await ReloadAsync(); };
        FormClosed += (_, _) => refreshDelay.Dispose();
    }

    private void AddRadio(GroupBox group, string label, string? value, int y, bool selected = false)
    {
        var radio = new RadioButton { Text = label, Tag = value, Location = new Point(8, y),
            Width = 225, Height = 24, Checked = selected, Font = new Font("Microsoft Sans Serif", 9) };
        radio.CheckedChanged += (_, _) => { if (radio.Checked) Filter(); };
        group.Controls.Add(radio);
    }

    private static void AddTop(TableLayoutPanel panel, int column, string text, Control input)
    {
        panel.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft Sans Serif", 8) }, column, 0);
        input.Margin = new Padding(4, 0, 6, 0);
        panel.Controls.Add(input, column, 1);
    }

    private void ScheduleReload() { refreshDelay.Stop(); refreshDelay.Start(); }

    private async Task ReloadAsync()
    {
        int version = ++loadVersion;
        try
        {
            await using var db = new HotelManagementContext();
            var all = await db.Phongs.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.MaPh)
                .Select(x => new { x.MaPh, x.Ttph, x.Ttdd, x.GhiChu, RoomType = x.MaLphNavigation.TenLph }).ToListAsync();
            DateTime when = date.Value.Date + time.Value.TimeOfDay;
            var active = await db.Ctdps.AsNoTracking().Where(x => x.DaXoa != true
                && (x.TrangThai == "Đã đặt" || x.TrangThai == "Đang thuê")
                && x.CheckIn <= when && x.CheckOut > when)
                .Select(x => new { x.MaPh, x.TrangThai }).ToListAsync();
            if (version != loadVersion || IsDisposed) return;
            var occupied = active.GroupBy(x => x.MaPh).ToDictionary(x => x.Key, x => x.First().TrangThai);
            rooms = all.Select(x => new RoomInfo(x.MaPh, Floor(x.MaPh), x.RoomType,
                occupied.TryGetValue(x.MaPh, out var status) ? status
                    : x.Ttph == "Đang sửa chữa" ? "Đang sửa chữa" : "Trống",
                x.Ttdd, x.GhiChu)).ToList();
            if (!typesLoaded)
            {
                int y = 22;
                foreach (var type in rooms.Select(x => x.LoaiPhong).Distinct().OrderBy(x => x))
                { AddRadio(typeGroup, "Phòng " + type, type, y); y += 34; }
                AddRadio(typeGroup, "Tất cả phòng", null, y, true);
                typeGroup.Height = y + 40; typesLoaded = true;
            }
            Filter();
        }
        catch (Exception ex) { if (version == loadVersion && !IsDisposed) MessageBox.Show("Lỗi tải sơ đồ phòng: " + ex.Message); }
    }

    private static string Floor(string room) => room.Length > 1 && char.IsDigit(room[1]) ? room[1].ToString() : "";

    private string? CheckedTag(int groupIndex)
    {
        var side = Controls.OfType<Panel>().First(x => x.BackColor == Color.GreenYellow);
        var groups = side.Controls.OfType<GroupBox>().ToArray();
        var group = groupIndex switch { 0 => groups.First(x => x.Text == "Trạng thái phòng"),
            1 => typeGroup, _ => groups.First(x => x.Text == "Tình trạng dọn dẹp") };
        return group.Controls.OfType<RadioButton>().FirstOrDefault(x => x.Checked)?.Tag as string;
    }

    private void Filter()
    {
        if (rooms.Count == 0) return;
        string query = search.Text.Trim();
        string? status = CheckedTag(0), type = CheckedTag(1), cleaning = CheckedTag(2);
        grid.DataSource = rooms.Where(x => x.MaPhong.Contains(query, StringComparison.OrdinalIgnoreCase)
            && (status == null || x.TrangThaiPhong == status)
            && (type == null || x.LoaiPhong == type)
            && (cleaning == null || x.TinhTrangDonDep == cleaning)).ToList();
        grid.ClearSelection();
        grid.CurrentCell = null;
        if (grid.Columns.Count > 0)
        {
            grid.Columns[nameof(RoomInfo.MaPhong)]!.HeaderText = "Mã phòng";
            grid.Columns[nameof(RoomInfo.Tang)]!.HeaderText = "Tầng";
            grid.Columns[nameof(RoomInfo.LoaiPhong)]!.HeaderText = "Loại phòng";
            grid.Columns[nameof(RoomInfo.TrangThaiPhong)]!.HeaderText = "Trạng thái phòng";
            grid.Columns[nameof(RoomInfo.TinhTrangDonDep)]!.HeaderText = "Tình trạng dọn dẹp";
            grid.Columns[nameof(RoomInfo.GhiChu)]!.HeaderText = "Ghi chú";
        }
    }

    private sealed record RoomInfo(string MaPhong, string Tang, string LoaiPhong,
        string TrangThaiPhong, string TinhTrangDonDep, string? GhiChu);
}
