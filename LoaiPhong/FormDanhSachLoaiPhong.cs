using ClosedXML.Excel;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;
using HotelManagement.QuanLy;

namespace HotelManagement.LoaiPhong;

public class FormDanhSachLoaiPhong : Form
{
    private readonly TextBox txtTimKiem = new() { Width = 210 };
    private readonly DataGridView dtgDanhSachLoaiPhong = new() { Dock = DockStyle.Fill, ReadOnly = true,
        AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AllowUserToAddRows = false, RowHeadersVisible = false, RowTemplate = { Height = 42 },
        BackgroundColor = Color.DarkGray, BorderStyle = BorderStyle.FixedSingle,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private List<TypeRow> allTypes = new();

    public FormDanhSachLoaiPhong()
    {
        Text = "Quản lý thông tin loại phòng";
        BackColor = Color.FromArgb(238, 238, 238);
        ConfigureGrid();
        var bar = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.FromArgb(238, 238, 238) };
        var searchIcon = new PictureBox { Image = Properties.Resources.search, SizeMode = PictureBoxSizeMode.Zoom,
            Location = new Point(20, 21), Size = new Size(30, 30) };
        txtTimKiem.Location = new Point(55, 22);
        var add = new Button { Text = "Thêm mới", Size = new Size(150, 40), BackColor = Color.LightPink,
            Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold) };
        var export = new Button { Text = "Xuất file Excel", Size = new Size(160, 40), BackColor = Color.Turquoise,
            Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold) };
        bar.Controls.AddRange(new Control[] { searchIcon, txtTimKiem, export, add });
        void PositionButtons()
        {
            add.Location = new Point(Math.Max(300, bar.ClientSize.Width - 170), 17);
            export.Location = new Point(Math.Max(300, bar.ClientSize.Width - 355), 17);
        }
        bar.Resize += (_, _) => PositionButtons(); PositionButtons();
        Controls.Add(dtgDanhSachLoaiPhong); Controls.Add(bar);
        Load += async (_, _) => await LoadDataAsync();
        txtTimKiem.TextChanged += (_, _) => LocTheoTuKhoa();
        add.Enabled = AppAuth.CanManage;
        add.Click += async (_, _) => { if (!AppAuth.RequireManager()) return; using var f = new FormThemLoaiPhong(); if (f.ShowDialog(this) == DialogResult.OK) await LoadDataAsync(); };
        dtgDanhSachLoaiPhong.CellContentClick += async (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string name = dtgDanhSachLoaiPhong.Columns[e.ColumnIndex].Name;
            if (name == "colSua" && AppAuth.RequireManager()) await EditAsync();
            else if (name == "colTienNghi" && dtgDanhSachLoaiPhong.Rows[e.RowIndex].DataBoundItem is TypeRow row)
            {
                using var form = new ChiTietTienNghi.FormDanhSachChiTietTienNghi(row.MaLph, row.TenLph);
                form.ShowDialog(this);
            }
        };
        export.Click += (_, _) => XuatExcel();
    }

    private void ConfigureGrid()
    {
        dtgDanhSachLoaiPhong.Columns.Add(new DataGridViewImageColumn { Name = "colIcon", HeaderText = "", Image = Properties.Resources.Giuong,
            Width = 44, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ImageLayout = DataGridViewImageCellLayout.Zoom });
        void TextColumn(string property, string title) => dtgDanhSachLoaiPhong.Columns.Add(new DataGridViewTextBoxColumn
            { Name = property, DataPropertyName = property, HeaderText = title });
        TextColumn("MaLph", "Mã loại"); TextColumn("TenLph", "Tên loại"); TextColumn("SoGiuong", "Số giường");
        TextColumn("SoNguoiToiDa", "Số người tối đa"); TextColumn("GiaNgay", "Giá ngày"); TextColumn("GiaGio", "Giá giờ");
        dtgDanhSachLoaiPhong.Columns["GiaNgay"]!.DefaultCellStyle.Format = "N0";
        dtgDanhSachLoaiPhong.Columns["GiaGio"]!.DefaultCellStyle.Format = "N0";
        dtgDanhSachLoaiPhong.Columns.Add(new DataGridViewImageColumn { Name = "colTienNghi", HeaderText = "Tiện nghi", Image = Properties.Resources.details,
            Width = 88, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ImageLayout = DataGridViewImageCellLayout.Zoom });
        dtgDanhSachLoaiPhong.Columns.Add(new DataGridViewImageColumn { Name = "colSua", HeaderText = "Cập nhật", Image = Properties.Resources.edit,
            Width = 88, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ImageLayout = DataGridViewImageCellLayout.Zoom });
    }

    private async Task EditAsync()
    {
        if (dtgDanhSachLoaiPhong.CurrentRow?.DataBoundItem is not TypeRow row) return;
        using var form = new FormSuaLoaiPhong(row.MaLph);
        if (form.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            allTypes = await db.LoaiPhongs.AsNoTracking().OrderBy(x => x.MaLph)
                .Select(x => new TypeRow(x.MaLph, x.TenLph, x.SoGiuong, x.SoNguoiToiDa, x.GiaNgay, x.GiaGio)).ToListAsync();
            LocTheoTuKhoa();
        }
        catch (Exception ex) { MessageBox.Show("Lỗi khi tải loại phòng: " + ex.Message); }
    }

    private void LocTheoTuKhoa()
    {
        string keyword = txtTimKiem.Text.Trim();
        dtgDanhSachLoaiPhong.DataSource = allTypes.Where(x => x.MaLph.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || x.TenLph.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();
        dtgDanhSachLoaiPhong.ClearSelection();
        dtgDanhSachLoaiPhong.CurrentCell = null;
    }

    private void XuatExcel()
    {
        using var dialog = new SaveFileDialog { Filter = "Excel Workbook|*.xlsx", FileName = "DanhSachLoaiPhong.xlsx" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Loại phòng");
            string[] headers = { "Mã loại phòng", "Tên loại phòng", "Số giường", "Số người tối đa", "Giá ngày", "Giá giờ" };
            for (int i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
            var rows = (List<TypeRow>)dtgDanhSachLoaiPhong.DataSource!;
            for (int i = 0; i < rows.Count; i++)
            {
                var x = rows[i]; int r = i + 2;
                sheet.Cell(r, 1).Value = x.MaLph; sheet.Cell(r, 2).Value = x.TenLph;
                sheet.Cell(r, 3).Value = x.SoGiuong; sheet.Cell(r, 4).Value = x.SoNguoiToiDa;
                sheet.Cell(r, 5).Value = x.GiaNgay; sheet.Cell(r, 6).Value = x.GiaGio;
            }
            sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
            sheet.Columns().AdjustToContents(); workbook.SaveAs(dialog.FileName);
            MessageBox.Show("Xuất Excel thành công!");
        }
        catch (Exception ex) { MessageBox.Show("Lỗi xuất Excel: " + ex.Message); }
    }

    private record TypeRow(string MaLph, string TenLph, int SoGiuong, int SoNguoiToiDa, decimal GiaNgay, decimal GiaGio);
}
