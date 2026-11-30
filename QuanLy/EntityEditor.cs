using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace HotelManagement.QuanLy;

internal sealed class EntityEditor : Form
{
    private readonly EntityKind kind;
    private readonly string? id;
    private readonly Dictionary<string, Control> fields = new();

    public EntityEditor(EntityKind kind, string? id)
    {
        this.kind = kind; this.id = id;
        Text = (id == null ? "Thêm " : "Cập nhật ") + kind;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(610, kind == EntityKind.NhanVien ? 650 : 520);
        MinimumSize = new Size(560, 430);
        BackColor = Color.White;
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(24) };
        var body = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(8), BackColor = Color.White };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 325));
        var title = new Label { Text = Text, AutoSize = true, Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Color.FromArgb(24, 111, 88), Margin = new Padding(0, 0, 0, 20) };
        body.Controls.Add(title, 0, 0); body.SetColumnSpan(title, 2);
        body.RowCount = 1;
        switch (kind)
        {
            case EntityKind.KhachHang:
                Add(body, "id", "Mã khách hàng", 5); Add(body, "name", "Tên khách hàng", 50);
                Add(body, "phone", "Số điện thoại", 10); Add(body, "identity", "CCCD/Passport", 12);
                Add(body, "nation", "Quốc tịch", 30); AddCombo(body, "gender", "Giới tính", "Nam", "Nữ", "Khác"); break;
            case EntityKind.NhanVien:
                Add(body, "id", "Mã nhân viên", 5); Add(body, "name", "Tên nhân viên", 50);
                Add(body, "position", "Chức vụ", 50); Add(body, "salary", "Lương");
                Add(body, "phone", "Số điện thoại", 10); Add(body, "identity", "CCCD", 12);
                AddDate(body, "birth", "Ngày sinh"); AddCombo(body, "gender", "Giới tính", "Nam", "Nữ", "Khác");
                Add(body, "address", "Địa chỉ", 100); Add(body, "email", "Email", 100); break;
            case EntityKind.DichVu:
                Add(body, "id", "Mã dịch vụ", 5); Add(body, "name", "Tên dịch vụ", 20);
                Add(body, "category", "Loại dịch vụ", 20); Add(body, "price", "Đơn giá");
                Add(body, "stock", "Số lượng (-1: vô hạn)"); break;
            case EntityKind.TienNghi:
                Add(body, "id", "Mã tiện nghi", 5); Add(body, "name", "Tên tiện nghi", 50); break;
            case EntityKind.TaiKhoan:
                Add(body, "id", "Tên tài khoản", 50); AddCombo(body, "employee", "Nhân viên");
                AddCombo(body, "role", "Vai trò", "Nhân viên", "Quản lý", "Admin");
                Add(body, "password", id == null ? "Mật khẩu" : "Mật khẩu mới (để trống nếu giữ nguyên)", 1000, true); break;
        }
        if (id != null && fields["id"] is TextBox key) { key.Text = id; key.ReadOnly = true; }
        var save = UiKit.Button(id == null ? "Thêm mới" : "Lưu thay đổi", 135);
        var cancel = UiKit.Button("Đóng", 85);
        var actions = new FlowLayoutPanel { AutoSize = true, Padding = new Padding(0, 16, 0, 0) };
        actions.Controls.Add(save); actions.Controls.Add(cancel);
        body.Controls.Add(actions, 1, body.RowCount++);
        scroll.Controls.Add(body); Controls.Add(scroll);
        save.Click += async (_, _) => await SaveAsync(); cancel.Click += (_, _) => Close();
        Load += async (_, _) => await LoadAsync();
    }

    private void Add(TableLayoutPanel body, string key, string label, int max = 100, bool password = false)
    {
        var box = new TextBox { Width = 315, MaxLength = max, Font = new Font("Segoe UI", 10), UseSystemPasswordChar = password };
        AddControl(body, key, label, box);
    }

    private void AddCombo(TableLayoutPanel body, string key, string label, params string[] options)
    {
        var box = new ComboBox { Width = 315, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10) };
        box.Items.AddRange(options); if (box.Items.Count > 0) box.SelectedIndex = 0;
        AddControl(body, key, label, box);
    }

    private void AddDate(TableLayoutPanel body, string key, string label) =>
        AddControl(body, key, label, new DateTimePicker { Width = 315, Format = DateTimePickerFormat.Short });

    private void AddControl(TableLayoutPanel body, string key, string label, Control control)
    {
        int row = body.RowCount++;
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
        body.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9) }, 0, row);
        control.Anchor = AnchorStyles.Left; body.Controls.Add(control, 1, row); fields[key] = control;
    }

    private string Value(string key) => fields[key] switch
    {
        ComboBox c => c.SelectedValue?.ToString() ?? c.Text,
        TextBox t => t.Text.Trim(),
        _ => ""
    };

    private void Set(string key, string? value)
    {
        if (fields[key] is ComboBox c)
        {
            if (c.ValueMember.Length > 0) c.SelectedValue = value ?? "";
            else c.SelectedItem = value;
        }
        else fields[key].Text = value ?? "";
    }

    private async Task LoadAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            if (kind == EntityKind.TaiKhoan && fields["employee"] is ComboBox combo)
            {
                combo.DataSource = await db.NhanViens.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.TenNv)
                    .Select(x => new { x.MaNv, Name = x.MaNv + " - " + x.TenNv }).ToListAsync();
                combo.DisplayMember = "Name"; combo.ValueMember = "MaNv";
            }
            if (id == null) { if (kind == EntityKind.DichVu) Set("stock", "-1"); return; }
            switch (kind)
            {
                case EntityKind.KhachHang:
                    var c = await db.KhachHangs.FindAsync(id); if (c == null) return;
                    Set("name", c.TenKh); Set("phone", c.Sdt); Set("identity", c.CccdPassport);
                    Set("nation", c.QuocTich); Set("gender", c.GioiTinh); break;
                case EntityKind.NhanVien:
                    var n = await db.NhanViens.FindAsync(id); if (n == null) return;
                    Set("name", n.TenNv); Set("position", n.ChucVu); Set("salary", n.Luong.ToString(CultureInfo.CurrentCulture));
                    Set("phone", n.Sdt); Set("identity", n.Cccd); Set("gender", n.GioiTinh);
                    Set("address", n.DiaChi); Set("email", n.Email);
                    ((DateTimePicker)fields["birth"]).Value = n.NgaySinh.ToDateTime(TimeOnly.MinValue); break;
                case EntityKind.DichVu:
                    var s = await db.DichVus.FindAsync(id); if (s == null) return;
                    Set("name", s.TenDv); Set("category", s.LoaiDv); Set("price", s.DonGia.ToString(CultureInfo.CurrentCulture));
                    Set("stock", s.SlconLai?.ToString()); break;
                case EntityKind.TienNghi:
                    var a = await db.TienNghis.FindAsync(id); if (a != null) Set("name", a.TenTn); break;
                case EntityKind.TaiKhoan:
                    var t = await db.TaiKhoans.FindAsync(id); if (t == null) return;
                    Set("employee", t.MaNv);
                    Set("role", t.CapDoQuyen switch { 3 => "Admin", 2 => "Quản lý", _ => "Nhân viên" }); break;
            }
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải bản ghi: " + ex.Message); }
    }

    private async Task SaveAsync()
    {
        if (!AppAuth.RequireManager()) return;
        if (Value("id").Length == 0 || fields.ContainsKey("name") && Value("name").Length == 0)
        { MessageBox.Show("Vui lòng nhập mã và tên."); return; }
        if (kind == EntityKind.TaiKhoan && !AppAuth.RequireAdmin()) return;
        try
        {
            await using var db = new HotelManagementContext();
            string key = Value("id");
            switch (kind)
            {
                case EntityKind.KhachHang:
                    if (Value("identity").Length == 0 || Value("nation").Length == 0) { MessageBox.Show("Cần CCCD/Passport và quốc tịch."); return; }
                    var c = id == null ? new Models.KhachHang { MaKh = key } : await db.KhachHangs.FindAsync(id);
                    if (c == null) return;
                    if (id == null) { if (await db.KhachHangs.AnyAsync(x => x.MaKh == key)) { MessageBox.Show("Mã đã tồn tại."); return; } db.KhachHangs.Add(c); }
                    c.TenKh = Value("name"); c.Sdt = Value("phone"); c.CccdPassport = Value("identity");
                    c.QuocTich = Value("nation"); c.GioiTinh = Value("gender"); c.DaXoa = false; break;
                case EntityKind.NhanVien:
                    if (!decimal.TryParse(Value("salary"), out var salary) || salary < 0
                        || Value("phone").Length == 0 || Value("identity").Length == 0 || Value("address").Length == 0)
                    { MessageBox.Show("Thông tin nhân viên hoặc lương không hợp lệ."); return; }
                    var n = id == null ? new Models.NhanVien { MaNv = key } : await db.NhanViens.FindAsync(id);
                    if (n == null) return;
                    if (id == null) { if (await db.NhanViens.AnyAsync(x => x.MaNv == key)) { MessageBox.Show("Mã đã tồn tại."); return; } db.NhanViens.Add(n); }
                    n.TenNv = Value("name"); n.ChucVu = Value("position"); n.Luong = salary;
                    n.Sdt = Value("phone"); n.Cccd = Value("identity"); n.GioiTinh = Value("gender");
                    n.NgaySinh = DateOnly.FromDateTime(((DateTimePicker)fields["birth"]).Value);
                    n.DiaChi = Value("address"); n.Email = Value("email").Length == 0 ? null : Value("email"); n.DaXoa = false; break;
                case EntityKind.DichVu:
                    if (!decimal.TryParse(Value("price"), out var price) || price < 0
                        || !int.TryParse(Value("stock"), out var stock) || stock < -1 || Value("category").Length == 0)
                    { MessageBox.Show("Loại dịch vụ, đơn giá hoặc số lượng không hợp lệ."); return; }
                    var s = id == null ? new Models.DichVu { MaDv = key } : await db.DichVus.FindAsync(id);
                    if (s == null) return;
                    if (id == null) { if (await db.DichVus.AnyAsync(x => x.MaDv == key)) { MessageBox.Show("Mã đã tồn tại."); return; } db.DichVus.Add(s); }
                    s.TenDv = Value("name"); s.LoaiDv = Value("category"); s.DonGia = price; s.SlconLai = stock; s.DaXoa = false; break;
                case EntityKind.TienNghi:
                    var a = id == null ? new Models.TienNghi { MaTn = key } : await db.TienNghis.FindAsync(id);
                    if (a == null) return;
                    if (id == null) { if (await db.TienNghis.AnyAsync(x => x.MaTn == key)) { MessageBox.Show("Mã đã tồn tại."); return; } db.TienNghis.Add(a); }
                    a.TenTn = Value("name"); a.DaXoa = false; break;
                case EntityKind.TaiKhoan:
                    string employeeId = Value("employee");
                    if (employeeId.Length == 0 || id == null && Value("password").Length < 6)
                    { MessageBox.Show("Chọn nhân viên và nhập mật khẩu ít nhất 6 ký tự."); return; }
                    var t = id == null ? new Models.TaiKhoan { TenTk = key } : await db.TaiKhoans.FindAsync(id);
                    if (t == null) return;
                    if (id == null) { if (await db.TaiKhoans.AnyAsync(x => x.TenTk == key)) { MessageBox.Show("Tên tài khoản đã tồn tại."); return; } db.TaiKhoans.Add(t); }
                    t.MaNv = employeeId; t.CapDoQuyen = Value("role") switch { "Admin" => 3, "Quản lý" => 2, _ => 1 };
                    if (Value("password").Length > 0) t.Password = Value("password"); t.DaXoa = false; break;
            }
            await db.SaveChangesAsync(); DialogResult = DialogResult.OK; Close();
        }
        catch (DbUpdateException ex) { MessageBox.Show("Không thể lưu: " + (ex.InnerException?.Message ?? ex.Message)); }
        catch (Exception ex) { MessageBox.Show("Không thể lưu: " + ex.Message); }
    }
}
