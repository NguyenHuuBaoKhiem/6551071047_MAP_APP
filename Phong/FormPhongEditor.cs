using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Phong;

public class FormPhongEditor : Form
{
    private readonly string? roomId;
    private readonly TextBox txtMaPhong = new() { MaxLength = 5 };
    private readonly TextBox txtGhiChu = new() { MaxLength = 100, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly ComboBox cbLoaiPhong = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox cbTinhTrangDonDep = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox cbTrangThaiPhong = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    protected FormPhongEditor(string? roomId)
    {
        this.roomId = roomId;
        Text = roomId == null ? "Thêm mới phòng" : "Cập nhật thông tin phòng";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        ClientSize = roomId == null ? new Size(570, 545) : new Size(650, 600);
        BackColor = Color.FromArgb(238, 238, 238);
        Font = new Font("Microsoft Sans Serif", 11);
        cbTrangThaiPhong.Items.AddRange(new object[] { "Bình thường", "Đang sửa chữa", "Đang thuê", "Đã đặt" });
        cbTinhTrangDonDep.Items.AddRange(new object[] { "Đã dọn dẹp", "Chưa dọn dẹp" });
        int panelTop = roomId == null ? 40 : 100;
        var fields = new Panel { Location = new Point(43, panelTop), Size = new Size(ClientSize.Width - 86, roomId == null ? 390 : 350),
            BorderStyle = BorderStyle.FixedSingle, BackColor = BackColor };
        int row = 0;
        if (roomId == null) AddRow(fields, row++, "Mã số phòng", txtMaPhong);
        AddRow(fields, row++, "Trạng thái phòng", cbTrangThaiPhong);
        AddRow(fields, row++, "Loại phòng", cbLoaiPhong);
        AddRow(fields, row++, "Tình trạng dọn dẹp", cbTinhTrangDonDep);
        AddRow(fields, row++, "Ghi chú", txtGhiChu, true);
        Controls.Add(fields);
        if (roomId != null)
            Controls.Add(new Label { Text = "Cập nhật thông tin phòng", AutoSize = true,
                Location = new Point(115, 38), Font = new Font("Microsoft Sans Serif", 17, FontStyle.Bold),
                ForeColor = Color.FromArgb(192, 64, 0) });
        var save = new Button { Text = roomId == null ? "Thêm mới" : "Cập nhật", Width = 140, Height = 52,
            Location = new Point(ClientSize.Width / 2 - 160, panelTop + fields.Height + 22), BackColor = Color.FromArgb(255, 231, 183) };
        var close = new Button { Text = "Thoát", Width = 140, Height = 52,
            Location = new Point(ClientSize.Width / 2 + 25, panelTop + fields.Height + 22), BackColor = Color.LightSteelBlue };
        Controls.Add(save); Controls.Add(close); AcceptButton = save; CancelButton = close;
        save.Click += async (_, _) => await SaveAsync();
        close.Click += (_, _) => Close();
        Load += async (_, _) => await LoadDataAsync();
    }

    private static void AddRow(Panel panel, int row, string label, Control input, bool multiline = false)
    {
        int y = 28 + row * 61;
        panel.Controls.Add(new Label { Text = label, Location = new Point(14, y), Size = new Size(175, 32),
            TextAlign = ContentAlignment.MiddleRight });
        input.Location = new Point(201, y);
        input.Size = new Size(panel.ClientSize.Width - 220, multiline ? 82 : 34);
        panel.Controls.Add(input);
    }

    private async Task LoadDataAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            var types = await db.LoaiPhongs.AsNoTracking().OrderBy(x => x.MaLph).Select(x => new { x.MaLph, x.TenLph }).ToListAsync();
            cbLoaiPhong.DisplayMember = "TenLph"; cbLoaiPhong.ValueMember = "MaLph"; cbLoaiPhong.DataSource = types;
            if (roomId == null) { cbTinhTrangDonDep.SelectedIndex = 0; cbTrangThaiPhong.SelectedIndex = 0; return; }
            var p = await db.Phongs.AsNoTracking().FirstOrDefaultAsync(x => x.MaPh == roomId);
            if (p == null) { MessageBox.Show("Không tìm thấy phòng."); Close(); return; }
            txtMaPhong.Text = p.MaPh; txtMaPhong.ReadOnly = true;
            cbLoaiPhong.SelectedValue = p.MaLph; cbTinhTrangDonDep.Text = p.Ttdd; cbTrangThaiPhong.Text = p.Ttph; txtGhiChu.Text = p.GhiChu;
        }
        catch (Exception ex) { MessageBox.Show("Lỗi tải thông tin phòng: " + ex.Message); }
    }

    private async Task SaveAsync()
    {
        if (!AppAuth.RequireManager()) return;
        var ma = txtMaPhong.Text.Trim().ToUpperInvariant();
        if (ma.Length == 0 || cbLoaiPhong.SelectedValue is not string loai || cbTinhTrangDonDep.SelectedIndex < 0 || cbTrangThaiPhong.SelectedIndex < 0)
        { MessageBox.Show("Vui lòng nhập đầy đủ thông tin."); return; }
        try
        {
            await using var db = new HotelManagementContext();
            Models.Phong? p;
            if (roomId == null)
            {
                if (await db.Phongs.AnyAsync(x => x.MaPh == ma)) { MessageBox.Show("Mã phòng đã tồn tại."); return; }
                p = new Models.Phong { MaPh = ma, DaXoa = false }; db.Phongs.Add(p);
            }
            else p = await db.Phongs.FirstOrDefaultAsync(x => x.MaPh == roomId && x.DaXoa != true);
            if (p == null) { MessageBox.Show("Không tìm thấy phòng."); return; }
            p.MaLph = loai; p.Ttdd = cbTinhTrangDonDep.Text; p.Ttph = cbTrangThaiPhong.Text; p.GhiChu = txtGhiChu.Text.Trim();
            await db.SaveChangesAsync();
            DialogResult = DialogResult.OK; Close();
        }
        catch (DbUpdateException ex) { MessageBox.Show("Lỗi lưu phòng: " + (ex.InnerException?.Message ?? ex.Message)); }
        catch (Exception ex) { MessageBox.Show("Lỗi lưu phòng: " + ex.Message); }
    }
}

public sealed class FormThemPhong : FormPhongEditor { public FormThemPhong() : base(null) { } }
public sealed class FormSuaPhong : FormPhongEditor { public FormSuaPhong(string maPhong) : base(maPhong) { } }
