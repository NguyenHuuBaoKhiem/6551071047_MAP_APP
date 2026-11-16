using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.DangNhap;

public class FormDangNhap : Form
{
    public static string MaNV_DangNhap = string.Empty;
    public static string TenNV_DangNhap = string.Empty;
    public static int CapDoQuyen_DangNhap;
    public static string TenTK_DangNhap = string.Empty;

    private readonly TextBox txtTenDangNhap = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 12), BorderStyle = BorderStyle.FixedSingle };
    private readonly TextBox txtMatKhau = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 12), PasswordChar = '●', BorderStyle = BorderStyle.FixedSingle };
    private readonly Button btnDangNhap = new() { Text = "Đăng nhập", Size = new Size(170, 52),
        Anchor = AnchorStyles.None, BackColor = Color.FromArgb(198, 198, 255), ForeColor = Color.Black,
        Font = new Font("Microsoft Sans Serif", 11, FontStyle.Bold) };

    public FormDangNhap()
    {
        Text = "Đăng nhập - Hotel Management";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(940, 580);
        MinimumSize = new Size(840, 540);
        BackColor = Color.Beige;
        Font = new Font("Microsoft Sans Serif", 10);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        var visual = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(185, 211, 162) };
        visual.BackgroundImage = Properties.Resources.pictureIcon;
        visual.BackgroundImageLayout = ImageLayout.Zoom;
        layout.Controls.Add(visual, 0, 0);
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(58, 50, 58, 42), ColumnCount = 1, RowCount = 9, BackColor = Color.Beige };
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.Controls.Add(new PictureBox { Image = Properties.Resources.DangNhap, Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom }, 0, 0);
        right.Controls.Add(new Label { Text = "Tên đăng nhập", Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft, ForeColor = Color.DarkRed }, 0, 2);
        right.Controls.Add(txtTenDangNhap, 0, 3);
        right.Controls.Add(new Label { Text = "Mật khẩu", Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft, ForeColor = Color.DarkRed }, 0, 4);
        right.Controls.Add(txtMatKhau, 0, 5);
        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var forgot = new LinkLabel { Text = "Quên mật khẩu?", AutoSize = true, LinkColor = Color.Blue,
            Font = new Font("Microsoft Sans Serif", 10, FontStyle.Italic) };
        forgot.LinkClicked += (_, _) => { using var f = new FormQuenMatKhau(); f.ShowDialog(this); };
        options.Controls.Add(forgot);
        right.Controls.Add(options, 0, 6);
        right.Controls.Add(btnDangNhap, 0, 7);
        layout.Controls.Add(right, 1, 0);
        Controls.Add(layout);
        AcceptButton = btnDangNhap;
        btnDangNhap.Click += btnDangNhap_Click;
        txtMatKhau.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnDangNhap.PerformClick(); } };
        Shown += (_, _) => txtTenDangNhap.Focus();
    }

    private async void btnDangNhap_Click(object? sender, EventArgs e)
    {
        string tenDangNhap = txtTenDangNhap.Text.Trim();
        string matKhau = txtMatKhau.Text;
        if (tenDangNhap.Length == 0 || matKhau.Length == 0)
        {
            MessageBox.Show("Vui lòng nhập đầy đủ thông tin.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        btnDangNhap.Enabled = false;
        try
        {
            bool hopLe = await KiemTraDangNhapAsync(tenDangNhap, matKhau);
            if (hopLe) DialogResult = DialogResult.OK;
            else
            {
                MessageBox.Show("Sai tên đăng nhập hoặc mật khẩu.", "Đăng nhập thất bại", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtMatKhau.Clear();
                txtMatKhau.Focus();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Lỗi kết nối CSDL: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { btnDangNhap.Enabled = true; }
    }

    private async Task<bool> KiemTraDangNhapAsync(string tenDangNhap, string matKhau)
    {
        await using var db = new HotelManagementContext();
        var tk = await db.TaiKhoans.AsNoTracking()
            .Where(t => t.TenTk == tenDangNhap && t.DaXoa != true)
            .Select(t => new { t.Password, t.MaNv, t.CapDoQuyen,
                TenNv = t.MaNvNavigation.TenNv, NhanVienDaXoa = t.MaNvNavigation.DaXoa })
            .FirstOrDefaultAsync();
        if (tk == null || tk.NhanVienDaXoa == true) return false;
        if (!string.Equals(tk.Password, matKhau, StringComparison.Ordinal)) return false;
        MaNV_DangNhap = tk.MaNv;
        TenTK_DangNhap = tenDangNhap;
        TenNV_DangNhap = tk.TenNv;
        CapDoQuyen_DangNhap = tk.CapDoQuyen;
        Tag = tk.TenNv;
        return true;
    }
}
