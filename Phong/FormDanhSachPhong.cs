using ClosedXML.Excel;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Phong;

public class FormDanhSachPhong : Form
{
    private readonly TextBox txtTimKiem = new() { Width = 210 };
    private readonly DataGridView dtgDanhSachPhong = new() { Dock = DockStyle.Fill, ReadOnly = true,
        AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AllowUserToAddRows = false, RowHeadersVisible = false, RowTemplate = { Height = 42 },
        BackgroundColor = Color.DarkGray, BorderStyle = BorderStyle.FixedSingle,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private List<RoomRow> allRooms = new();

    public FormDanhSachPhong()
    {
        Text = "Quản lý thông tin phòng";
        BackColor = Color.FromArgb(238, 238, 238);
        ConfigureGrid();
        var bar = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.FromArgb(238, 238, 238) };
        var searchIcon = new PictureBox { Image = Properties.Resources.search, SizeMode = PictureBoxSizeMode.Zoom,
            Location = new Point(20, 21), Size = new Size(30, 30) };
        txtTimKiem.Location = new Point(55, 22);
        var add = new Button { Text = "Thêm mới phòng", Size = new Size(160, 40), BackColor = Color.Aquamarine,
            Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold) };
        var export = new Button { Text = "Xuất file Excel", Size = new Size(160, 40), BackColor = Color.Turquoise,
            Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold) };
        bar.Controls.AddRange(new Control[] { searchIcon, txtTimKiem, export, add });
        void PositionButtons()
        {
            add.Location = new Point(Math.Max(300, bar.ClientSize.Width - 180), 17);
            export.Location = new Point(Math.Max(300, bar.ClientSize.Width - 365), 17);
        }
        bar.Resize += (_, _) => PositionButtons(); PositionButtons();
        Controls.Add(dtgDanhSachPhong); Controls.Add(bar);
        Load += async (_, _) => await LoadDataAsync();
        txtTimKiem.TextChanged += (_, _) => Filter();
        add.Enabled = AppAuth.CanManage;
        add.Click += async (_, _) => { if (!AppAuth.RequireManager()) return; using var f = new FormThemPhong(); if (f.ShowDialog(this) == DialogResult.OK) await LoadDataAsync(); };
        export.Click += (_, _) => XuatExcel();
        dtgDanhSachPhong.CellContentClick += async (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string name = dtgDanhSachPhong.Columns[e.ColumnIndex].Name;
            if (name == "colSua" && AppAuth.RequireManager()) await EditAsync();
            else if (name == "colXoa") await XoaPhong();
        };
    }

    private void ConfigureGrid()
    {
        dtgDanhSachPhong.Columns.Add(new DataGridViewImageColumn { Name = "colIcon", HeaderText = "", Image = Properties.Resources.Phong,
            Width = 44, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ImageLayout = DataGridViewImageCellLayout.Zoom });
        void TextColumn(string property, string title) => dtgDanhSachPhong.Columns.Add(new DataGridViewTextBoxColumn
            { Name = property, DataPropertyName = property, HeaderText = title });
        TextColumn("MaPh", "Mã phòng"); TextColumn("Ttph", "Tình trạng phòng");
        TextColumn("Ttdd", "Dọn dẹp"); TextColumn("TenLoaiPhong", "Loại phòng");
        dtgDanhSachPhong.Columns.Add(new DataGridViewImageColumn { Name = "colSua", HeaderText = "Sửa", Image = Properties.Resources.edit,
            Width = 58, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ImageLayout = DataGridViewImageCellLayout.Zoom });
        dtgDanhSachPhong.Columns.Add(new DataGridViewImageColumn { Name = "colXoa", HeaderText = "Xóa", Image = Properties.Resources.delete,
            Width = 58, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ImageLayout = DataGridViewImageCellLayout.Zoom });
    }

    private async Task EditAsync()
    {
        if (SelectedId() is not { } id) return;
        using var form = new FormSuaPhong(id);
        if (form.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private string? SelectedId() => dtgDanhSachPhong.CurrentRow?.DataBoundItem is RoomRow row ? row.MaPh : null;

    private async Task LoadDataAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            allRooms = await db.Phongs.AsNoTracking().Where(p => p.DaXoa != true)
                .Select(p => new RoomRow(p.MaPh, p.MaLph, p.MaLphNavigation.TenLph, p.Ttph, p.Ttdd, p.GhiChu)).ToListAsync();
            Filter();
        }
        catch (Exception ex) { MessageBox.Show("Lỗi khi tải phòng: " + ex.Message); }
    }

    private void Filter()
    {
        string keyword = txtTimKiem.Text.Trim();
        dtgDanhSachPhong.DataSource = allRooms.Where(p => p.MaPh.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || p.TenLoaiPhong.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();
        dtgDanhSachPhong.ClearSelection();
        dtgDanhSachPhong.CurrentCell = null;
    }

    private async Task XoaPhong()
    {
        if (!AppAuth.RequireAdmin()) return;
        var id = SelectedId(); if (id == null) return;
        if (MessageBox.Show($"Bạn có chắc muốn xóa phòng {id}?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            await using var db = new HotelManagementContext();
            var room = await db.Phongs.FirstOrDefaultAsync(p => p.MaPh == id && p.DaXoa != true);
            if (room == null) { MessageBox.Show("Không tìm thấy phòng để xóa."); return; }
            bool hasActiveBooking = await db.Ctdps.AnyAsync(x => x.MaPh == id && x.DaXoa != true
                && (x.TrangThai == "Đã đặt" || x.TrangThai == "Đang thuê"));
            if (room.Ttph is "Đang thuê" or "Đã đặt" || hasActiveBooking)
            { MessageBox.Show("Phòng đang thuê hoặc đã đặt nên không thể xóa."); return; }
            room.DaXoa = true;
            await db.SaveChangesAsync();
            await LoadDataAsync();
        }
        catch (Exception ex) { MessageBox.Show("Lỗi khi xóa phòng: " + ex.Message); }
    }

    private void XuatExcel()
    {
        using var dialog = new SaveFileDialog { Filter = "Excel Workbook|*.xlsx", FileName = "DanhSachPhong.xlsx" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Danh sách phòng");
            var headers = new[] { "Mã phòng", "Mã loại phòng", "Loại phòng", "Trạng thái", "Dọn dẹp", "Ghi chú" };
            for (int i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
            var rows = (List<RoomRow>)dtgDanhSachPhong.DataSource!;
            for (int i = 0; i < rows.Count; i++)
            {
                var p = rows[i]; int r = i + 2;
                sheet.Cell(r, 1).Value = p.MaPh; sheet.Cell(r, 2).Value = p.MaLph;
                sheet.Cell(r, 3).Value = p.TenLoaiPhong; sheet.Cell(r, 4).Value = p.Ttph;
                sheet.Cell(r, 5).Value = p.Ttdd; sheet.Cell(r, 6).Value = p.GhiChu;
            }
            sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
            sheet.Columns().AdjustToContents(); workbook.SaveAs(dialog.FileName);
            MessageBox.Show("Xuất Excel thành công!");
        }
        catch (Exception ex) { MessageBox.Show("Lỗi xuất Excel: " + ex.Message); }
    }

    private record RoomRow(string MaPh, string MaLph, string TenLoaiPhong, string Ttph, string Ttdd, string? GhiChu);
}
