using HotelManagement.DangNhap;
using HotelManagement.LoaiPhong;
using HotelManagement.Phong;
using HotelManagement.SoDoPhong;
using HotelManagement.NghiepVu;
using HotelManagement.QuanLy;
using HotelManagement.BaoCao;
using HotelManagement.Ui;

namespace HotelManagement;

public class FormMain : Form
{
    private readonly Panel panelMain = new() { Dock = DockStyle.Fill, BackColor = Color.Honeydew };
    private readonly Label lblTenNguoiDung = new() { Dock = DockStyle.Top, Height = 28,
        TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold), ForeColor = Color.Black };

    public FormMain()
    {
        Text = "Hotel Management";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1000, 650);
        var header = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Color.SeaGreen };
        header.Controls.Add(new PictureBox { Image = Properties.Resources.Menu, Location = new Point(14, 20), Size = new Size(44, 46), SizeMode = PictureBoxSizeMode.Zoom });
        header.Controls.Add(new Label { Text = "Hotel Management", AutoSize = true, Location = new Point(78, 22),
            ForeColor = Color.LightSalmon, Font = new Font("Segoe UI", 16, FontStyle.Bold) });
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 230, AutoScroll = true, BackColor = Color.MediumSeaGreen };
        var logout = new LinkLabel { Text = "Đăng xuất", AutoSize = true, LinkColor = Color.Blue,
            Location = new Point(12, 9), Font = new Font("Microsoft Sans Serif", 9, FontStyle.Underline) };
        logout.LinkClicked += (_, _) => DangXuat();
        sidebar.Controls.Add(logout);
        var changePassword = new LinkLabel { Text = "Đổi mật khẩu", AutoSize = true, LinkColor = Color.Blue,
            Location = new Point(100, 9), Font = new Font("Microsoft Sans Serif", 9, FontStyle.Underline) };
        changePassword.LinkClicked += (_, _) => { using var form = new FormDoiMatKhau(); form.ShowDialog(this); };
        sidebar.Controls.Add(changePassword);
        sidebar.Controls.Add(new PictureBox { Image = Properties.Resources.user, Location = new Point(79, 36),
            Size = new Size(72, 72), SizeMode = PictureBoxSizeMode.Zoom });
        lblTenNguoiDung.Dock = DockStyle.None;
        lblTenNguoiDung.Location = new Point(10, 110);
        lblTenNguoiDung.Size = new Size(198, 38);
        sidebar.Controls.Add(lblTenNguoiDung);
        AddMenu(sidebar, "Trang chủ", "MenuTrangChu", () => LoadControl(new FormTrangChu()));
        AddMenu(sidebar, "Sơ đồ phòng", "MenuSoDoPhong", () => LoadForm(new FormSoDoPhong()));
        AddMenu(sidebar, "Phòng", "MenuPhong", () => LoadForm(new FormDanhSachPhong()));
        AddMenu(sidebar, "Loại phòng", "MenuLoaiPhong", () => LoadForm(new FormDanhSachLoaiPhong()));
        AddMenu(sidebar, "Danh sách đặt phòng", "MenuDatPhong", () => LoadForm(new PhieuThue.FormDanhSachPhieuThue()));
        AddMenu(sidebar, "Danh sách hóa đơn", "MenuDanhSachHoaDon", () => LoadForm(new HoaDon.FormDanhSachHoaDon()));
        AddMenu(sidebar, "Danh sách dịch vụ", "MenuQuanLyDichVu", () => LoadForm(new DichVu.FormDanhSachDichVu()));
        AddMenu(sidebar, "Danh sách tiện nghi", "MenuTienNghi", () => LoadForm(new TienNghi.FormDanhSachTienNghi()));
        AddMenu(sidebar, "Danh sách khách hàng", "MenuQuanLyKhachHang", () => LoadForm(new KhachHang.FormDanhSachKhachHang()));
        AddMenu(sidebar, "Danh sách nhân viên", "MenuQuanLyNhanVien", () => LoadForm(new NhanVien.FormDanhSachNhanVien()));
        AddMenu(sidebar, "Danh sách tài khoản", "MenuQuanLyTaiKhoan", () => { if (AppAuth.RequireAdmin()) LoadForm(new TaiKhoan.FormDanhSachTaiKhoan()); });
        AddMenu(sidebar, "Thống kê", "MenuThongKe", () => LoadForm(new StatisticsForm()));
        sidebar.Resize += (_, _) =>
        {
            foreach (var button in sidebar.Controls.OfType<Button>()) button.Width = Math.Max(180, sidebar.ClientSize.Width - 6);
        };
        Controls.Add(panelMain);
        Controls.Add(sidebar);
        Controls.Add(header);
        HienThiThongTinNguoiDung();
        LoadControl(new FormTrangChu());
    }

    private static void AddMenu(Panel panel, string text, string iconName, Action action)
    {
        int top = 149 + (panel.Controls.Count - 4) * 53;
        var button = new Button
        {
            Text = text, Image = AppImages.Get(iconName), Width = 200, Height = 48,
            FlatStyle = FlatStyle.Flat, BackColor = Color.Teal, ForeColor = Color.White,
            Location = new Point(3, top), Padding = Padding.Empty,
            ImageAlign = ContentAlignment.MiddleLeft, TextAlign = ContentAlignment.MiddleCenter,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            Font = new Font("Microsoft Sans Serif", 9, FontStyle.Regular)
        };
        button.FlatAppearance.BorderColor = Color.White;
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
    }

    private void HienThiThongTinNguoiDung()
    {
        lblTenNguoiDung.Text = FormDangNhap.TenNV_DangNhap;
        float size = 10;
        Font font = new("Microsoft Sans Serif", size, FontStyle.Bold);
        while (size > 7 && TextRenderer.MeasureText(lblTenNguoiDung.Text, font).Width > lblTenNguoiDung.Width)
        {
            font.Dispose();
            size -= 0.5f;
            font = new Font("Microsoft Sans Serif", size, FontStyle.Bold);
        }
        var previous = lblTenNguoiDung.Font;
        lblTenNguoiDung.Font = font;
        previous.Dispose();
    }

    private void DangXuat()
    {
        if (MessageBox.Show("Bạn có chắc muốn đăng xuất?", "Đăng xuất", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Hide();
        using var login = new FormDangNhap();
        if (login.ShowDialog() == DialogResult.OK)
        {
            HienThiThongTinNguoiDung();
            LoadControl(new FormTrangChu());
            Show();
        }
        else Close();
    }

    private void LoadControl(Control control)
    {
        ClearPanel();
        control.Dock = DockStyle.Fill;
        panelMain.Controls.Add(control);
    }

    private void LoadForm(Form form)
    {
        ClearPanel();
        form.TopLevel = false;
        form.FormBorderStyle = FormBorderStyle.None;
        form.Dock = DockStyle.Fill;
        panelMain.Controls.Add(form);
        form.Show();
    }

    private void ClearPanel()
    {
        foreach (Control child in panelMain.Controls.Cast<Control>().ToArray())
        {
            panelMain.Controls.Remove(child);
            child.Dispose();
        }
    }
}
