using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.LoaiPhong;

public class FormLoaiPhongEditor : Form
{
    private readonly string? typeId;
    private readonly TextBox txtMaLoaiPhong = new() { MaxLength = 5 };
    private readonly TextBox txtTenLP = new() { MaxLength = 20 };
    private readonly TextBox txtSoGiuong = new();
    private readonly TextBox txtSoNguoiToiDa = new();
    private readonly TextBox txtGiaNgay = new();
    private readonly TextBox txtGiaGio = new();

    protected FormLoaiPhongEditor(string? typeId)
    {
        this.typeId = typeId;
        Text = typeId == null ? "Thêm mới loại phòng" : "Cập nhật thông tin loại phòng";
        StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        ClientSize = typeId == null ? new Size(650, 650) : new Size(650, 590);
        BackColor = Color.FromArgb(238, 238, 238);
        Font = new Font("Microsoft Sans Serif", 11);
        Controls.Add(new Label { Text = typeId == null ? "Thêm mới thông tin loại phòng" : "Cập nhật thông tin loại phòng",
            AutoSize = true, Location = new Point(80, 30), Font = new Font("Microsoft Sans Serif", 17, FontStyle.Bold),
            ForeColor = Color.FromArgb(192, 64, 0) });
        var fields = new Panel { Location = new Point(45, 92), Size = new Size(560, typeId == null ? 450 : 380),
            BorderStyle = BorderStyle.FixedSingle, BackColor = BackColor };
        int row = 0;
        if (typeId == null) AddRow(fields, row++, "Mã loại phòng", txtMaLoaiPhong);
        AddRow(fields, row++, "Tên loại phòng", txtTenLP);
        AddRow(fields, row++, "Số giường", txtSoGiuong);
        AddRow(fields, row++, "Số người tối đa", txtSoNguoiToiDa);
        AddRow(fields, row++, "Giá ngày", txtGiaNgay);
        AddRow(fields, row++, "Giá giờ", txtGiaGio);
        Controls.Add(fields);
        var save = new Button { Text = typeId == null ? "Thêm mới" : "Cập nhật", Width = 140, Height = 52,
            Location = new Point(170, fields.Bottom + 20), BackColor = Color.FromArgb(255, 231, 183) };
        var close = new Button { Text = "Thoát", Width = 140, Height = 52,
            Location = new Point(350, fields.Bottom + 20), BackColor = Color.LightSteelBlue };
        Controls.Add(save); Controls.Add(close); AcceptButton = save; CancelButton = close;
        save.Click += async (_, _) => await SaveAsync(); close.Click += (_, _) => Close();
        Load += async (_, _) => await LoadDataAsync();
        foreach (var box in new[] { txtSoGiuong, txtSoNguoiToiDa })
            box.KeyPress += (_, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
    }

    private static void AddRow(Panel panel, int row, string label, TextBox input)
    {
        int y = 27 + row * 64;
        panel.Controls.Add(new Label { Text = label, Location = new Point(20, y), Size = new Size(175, 33),
            TextAlign = ContentAlignment.MiddleRight });
        input.Location = new Point(210, y);
        input.Size = new Size(310, 34);
        panel.Controls.Add(input);
    }

    private async Task LoadDataAsync()
    {
        if (typeId == null) return;
        try
        {
            await using var db = new HotelManagementContext();
            var x = await db.LoaiPhongs.AsNoTracking().FirstOrDefaultAsync(p => p.MaLph == typeId);
            if (x == null) { MessageBox.Show("Không tìm thấy loại phòng."); Close(); return; }
            txtMaLoaiPhong.Text = x.MaLph; txtMaLoaiPhong.ReadOnly = true; txtTenLP.Text = x.TenLph;
            txtSoGiuong.Text = x.SoGiuong.ToString(); txtSoNguoiToiDa.Text = x.SoNguoiToiDa.ToString();
            txtGiaNgay.Text = x.GiaNgay.ToString(); txtGiaGio.Text = x.GiaGio.ToString();
        }
        catch (Exception ex) { MessageBox.Show("Lỗi tải loại phòng: " + ex.Message); }
    }

    private async Task SaveAsync()
    {
        if (!AppAuth.RequireManager()) return;
        string ma = txtMaLoaiPhong.Text.Trim().ToUpperInvariant(), ten = txtTenLP.Text.Trim();
        if (ma.Length == 0 || ten.Length == 0 || !int.TryParse(txtSoGiuong.Text, out var beds) || beds <= 0
            || !int.TryParse(txtSoNguoiToiDa.Text, out var people) || people <= 0
            || !decimal.TryParse(txtGiaNgay.Text, out var daily) || daily <= 0
            || !decimal.TryParse(txtGiaGio.Text, out var hourly) || hourly <= 0)
        { MessageBox.Show("Vui lòng nhập đầy đủ thông tin hợp lệ; số giường, số người và giá phải lớn hơn 0."); return; }
        try
        {
            await using var db = new HotelManagementContext();
            Models.LoaiPhong? x;
            if (typeId == null)
            {
                if (await db.LoaiPhongs.AnyAsync(p => p.MaLph == ma)) { MessageBox.Show("Mã loại phòng đã tồn tại."); return; }
                x = new Models.LoaiPhong { MaLph = ma }; db.LoaiPhongs.Add(x);
            }
            else x = await db.LoaiPhongs.FirstOrDefaultAsync(p => p.MaLph == typeId);
            if (x == null) { MessageBox.Show("Không tìm thấy loại phòng."); return; }
            x.TenLph = ten; x.SoGiuong = beds; x.SoNguoiToiDa = people; x.GiaNgay = daily; x.GiaGio = hourly;
            await db.SaveChangesAsync(); DialogResult = DialogResult.OK; Close();
        }
        catch (DbUpdateException ex) { MessageBox.Show("Lỗi lưu loại phòng: " + (ex.InnerException?.Message ?? ex.Message)); }
        catch (Exception ex) { MessageBox.Show("Lỗi lưu loại phòng: " + ex.Message); }
    }
}

public sealed class FormThemLoaiPhong : FormLoaiPhongEditor { public FormThemLoaiPhong() : base(null) { } }
public sealed class FormSuaLoaiPhong : FormLoaiPhongEditor { public FormSuaLoaiPhong(string maLph) : base(maLph) { } }
