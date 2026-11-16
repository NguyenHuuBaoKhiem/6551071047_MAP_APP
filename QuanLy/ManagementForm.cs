using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace HotelManagement.QuanLy;

internal enum EntityKind { KhachHang, NhanVien, DichVu, TienNghi, TaiKhoan }

internal sealed class ManagementForm : Form
{
    private readonly EntityKind kind;
    private readonly DataGridView grid = UiKit.Grid();
    private readonly TextBox search = new() { Width = 230, PlaceholderText = "Tìm trong danh sách" };
    private DataTable? data;

    public ManagementForm(EntityKind kind)
    {
        this.kind = kind;
        Text = Title;
        var title = new Label { Text = Title, Dock = DockStyle.Top, Height = 62, Padding = new Padding(20, 13, 0, 0),
            Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(24, 111, 88) };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(16, 5, 0, 0) };
        var add = UiKit.Button("Thêm mới"); var edit = UiKit.Button("Cập nhật");
        var delete = UiKit.Button("Xóa", 80); var export = UiKit.Button("Xuất Excel");
        add.Enabled = edit.Enabled = kind == EntityKind.TaiKhoan ? AppAuth.IsAdmin : AppAuth.CanManage;
        delete.Enabled = AppAuth.IsAdmin;
        bar.Controls.AddRange(new Control[] { search, add, edit, delete, export });
        Controls.Add(grid); Controls.Add(bar); Controls.Add(title);
        Load += async (_, _) => await ReloadAsync();
        search.TextChanged += (_, _) => Filter();
        add.Click += async (_, _) => await OpenEditorAsync(null);
        edit.Click += async (_, _) => await OpenEditorAsync(SelectedId());
        grid.CellDoubleClick += async (_, _) => { if (AppAuth.CanManage) await OpenEditorAsync(SelectedId()); };
        delete.Click += async (_, _) => await DeleteAsync();
        export.Click += (_, _) => UiKit.Export(grid, $"{kind}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx", Title);
        if (kind == EntityKind.TienNghi)
        {
            var assign = UiKit.Button("Gắn vào loại phòng", 170);
            assign.Enabled = AppAuth.CanManage;
            assign.Click += (_, _) => { using var form = new AmenityAssignmentForm(); form.ShowDialog(this); };
            bar.Controls.Add(assign);
        }
        if (kind == EntityKind.NhanVien)
        {
            var schedule = UiKit.Button("Lịch làm việc", 145);
            schedule.Click += (_, _) => { using var form = new WorkScheduleForm(SelectedId()); form.ShowDialog(this); };
            bar.Controls.Add(schedule);
        }
        if (kind == EntityKind.KhachHang)
        {
            var history = UiKit.Button("Lịch sử lưu trú", 155);
            history.Click += (_, _) => { if (SelectedId() is { } id) { using var form = new CustomerHistoryForm(id); form.ShowDialog(this); } };
            bar.Controls.Add(history);
        }
    }

    private string Title => kind switch
    {
        EntityKind.KhachHang => "Quản lý khách hàng",
        EntityKind.NhanVien => "Quản lý nhân viên",
        EntityKind.DichVu => "Quản lý dịch vụ",
        EntityKind.TienNghi => "Quản lý tiện nghi",
        _ => "Quản lý tài khoản"
    };

    private string? SelectedId() => grid.CurrentRow?.Cells[0].Value?.ToString();

    private async Task ReloadAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            data = kind switch
            {
                EntityKind.KhachHang => await Customers(db),
                EntityKind.NhanVien => await Employees(db),
                EntityKind.DichVu => await Services(db),
                EntityKind.TienNghi => await Amenities(db),
                _ => await Accounts(db)
            };
            grid.DataSource = data.DefaultView;
            Filter();
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải dữ liệu: " + ex.Message); }
    }

    private static async Task<DataTable> Customers(HotelManagementContext db)
    {
        var t = UiKit.Table("Mã KH", "Tên khách hàng", "Số điện thoại", "CCCD/Passport", "Quốc tịch", "Giới tính");
        foreach (var x in await db.KhachHangs.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.MaKh).ToListAsync())
            t.Rows.Add(x.MaKh, x.TenKh, x.Sdt, x.CccdPassport, x.QuocTich, x.GioiTinh);
        return t;
    }

    private static async Task<DataTable> Employees(HotelManagementContext db)
    {
        var t = UiKit.Table("Mã NV", "Tên nhân viên", "Chức vụ", "Lương", "SĐT", "CCCD", "Ngày sinh", "Giới tính", "Địa chỉ", "Email");
        foreach (var x in await db.NhanViens.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.MaNv).ToListAsync())
            t.Rows.Add(x.MaNv, x.TenNv, x.ChucVu, x.Luong.ToString("N0"), x.Sdt, x.Cccd, x.NgaySinh.ToString("dd/MM/yyyy"), x.GioiTinh, x.DiaChi, x.Email);
        return t;
    }

    private static async Task<DataTable> Services(HotelManagementContext db)
    {
        var t = UiKit.Table("Mã DV", "Tên dịch vụ", "Loại dịch vụ", "Đơn giá", "Số lượng còn lại");
        foreach (var x in await db.DichVus.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.MaDv).ToListAsync())
            t.Rows.Add(x.MaDv, x.TenDv, x.LoaiDv, x.DonGia.ToString("N0"), x.SlconLai == -1 ? "Không giới hạn" : x.SlconLai?.ToString());
        return t;
    }

    private static async Task<DataTable> Amenities(HotelManagementContext db)
    {
        var t = UiKit.Table("Mã TN", "Tên tiện nghi");
        foreach (var x in await db.TienNghis.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.MaTn).ToListAsync())
            t.Rows.Add(x.MaTn, x.TenTn);
        return t;
    }

    private static async Task<DataTable> Accounts(HotelManagementContext db)
    {
        var t = UiKit.Table("Tên tài khoản", "Mã nhân viên", "Tên nhân viên", "Vai trò");
        foreach (var x in await db.TaiKhoans.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.TenTk)
            .Select(x => new { x.TenTk, x.MaNv, x.MaNvNavigation.TenNv, x.CapDoQuyen }).ToListAsync())
            t.Rows.Add(x.TenTk, x.MaNv, x.TenNv, x.CapDoQuyen switch { 3 => "Admin", 2 => "Quản lý", _ => "Nhân viên" });
        return t;
    }

    private void Filter()
    {
        if (data == null) return;
        string query = search.Text.Trim();
        if (query.Length == 0) { data.DefaultView.RowFilter = ""; return; }
        query = query.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
        data.DefaultView.RowFilter = string.Join(" OR ", data.Columns.Cast<DataColumn>()
            .Select(c => $"[{c.ColumnName.Replace("]", "]]" )}] LIKE '%{query}%'"));
    }

    private async Task OpenEditorAsync(string? id)
    {
        if (!AppAuth.RequireManager()) return;
        if (kind == EntityKind.TaiKhoan && !AppAuth.RequireAdmin()) return;
        using var editor = new EntityEditor(kind, id);
        if (editor.ShowDialog(this) == DialogResult.OK) await ReloadAsync();
    }

    private async Task DeleteAsync()
    {
        if (!AppAuth.RequireAdmin()) return;
        string? id = SelectedId(); if (id == null) return;
        if (MessageBox.Show($"Xóa {id}? Dữ liệu sẽ được đánh dấu đã xóa.", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try
        {
            await using var db = new HotelManagementContext();
            switch (kind)
            {
                case EntityKind.KhachHang:
                    var customer = await db.KhachHangs.FindAsync(id); if (customer != null) customer.DaXoa = true; break;
                case EntityKind.NhanVien:
                    var employee = await db.NhanViens.FindAsync(id); if (employee != null) employee.DaXoa = true; break;
                case EntityKind.DichVu:
                    var service = await db.DichVus.FindAsync(id); if (service != null) service.DaXoa = true; break;
                case EntityKind.TienNghi:
                    var amenity = await db.TienNghis.FindAsync(id); if (amenity != null) amenity.DaXoa = true; break;
                case EntityKind.TaiKhoan:
                    if (id == DangNhap.FormDangNhap.TenTK_DangNhap) { MessageBox.Show("Không thể xóa tài khoản đang đăng nhập."); return; }
                    var account = await db.TaiKhoans.FindAsync(id); if (account != null) account.DaXoa = true; break;
            }
            await db.SaveChangesAsync(); await ReloadAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể xóa: " + ex.Message); }
    }
}
