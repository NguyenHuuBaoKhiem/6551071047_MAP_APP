using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.DangNhap;

internal sealed class FormQuenMatKhau : Form
{
    private readonly TextBox user = new();
    private readonly TextBox id = new();
    private readonly DateTimePicker birth = new() { Format = DateTimePickerFormat.Short };
    private readonly TextBox password = new() { UseSystemPasswordChar = true };
    private readonly TextBox confirm = new() { UseSystemPasswordChar = true };

    public FormQuenMatKhau()
    {
        Text = "Đặt lại mật khẩu";
        StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(470, 370);
        var layout = PasswordLayout.Create(this, "Xác minh nhân viên để đặt lại mật khẩu",
            ("Tên đăng nhập", user), ("CCCD nhân viên", id), ("Ngày sinh", birth),
            ("Mật khẩu mới", password), ("Xác nhận mật khẩu", confirm));
        var save = Ui.UiKit.Button("Đặt lại", 130);
        save.Click += async (_, _) => await ResetAsync();
        layout.Controls.Add(save, 1, 6);
    }

    private async Task ResetAsync()
    {
        if (password.Text.Length < 6 || password.Text != confirm.Text)
        { MessageBox.Show("Mật khẩu mới cần ít nhất 6 ký tự và hai ô phải trùng nhau."); return; }
        try
        {
            await using var db = new HotelManagementContext();
            var account = await db.TaiKhoans.Include(x => x.MaNvNavigation)
                .FirstOrDefaultAsync(x => x.TenTk == user.Text.Trim() && x.DaXoa != true);
            if (account == null || account.MaNvNavigation.DaXoa == true
                || account.MaNvNavigation.Cccd != id.Text.Trim()
                || account.MaNvNavigation.NgaySinh != DateOnly.FromDateTime(birth.Value))
            { MessageBox.Show("Thông tin xác minh không đúng."); return; }
            account.Password = password.Text;
            await db.SaveChangesAsync();
            MessageBox.Show("Đã đặt lại mật khẩu."); Close();
        }
        catch (Exception ex) { MessageBox.Show("Lỗi đặt lại mật khẩu: " + ex.Message); }
    }
}

internal sealed class FormDoiMatKhau : Form
{
    private readonly TextBox oldPassword = new() { UseSystemPasswordChar = true };
    private readonly TextBox newPassword = new() { UseSystemPasswordChar = true };
    private readonly TextBox confirm = new() { UseSystemPasswordChar = true };

    public FormDoiMatKhau()
    {
        Text = "Đổi mật khẩu";
        StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(470, 300);
        var layout = PasswordLayout.Create(this, "Đổi mật khẩu tài khoản " + FormDangNhap.TenTK_DangNhap,
            ("Mật khẩu hiện tại", oldPassword), ("Mật khẩu mới", newPassword), ("Xác nhận mật khẩu", confirm));
        var save = Ui.UiKit.Button("Đổi mật khẩu", 140);
        save.Click += async (_, _) => await ChangeAsync();
        layout.Controls.Add(save, 1, 4);
    }

    private async Task ChangeAsync()
    {
        if (newPassword.Text.Length < 6 || newPassword.Text != confirm.Text)
        { MessageBox.Show("Mật khẩu mới cần ít nhất 6 ký tự và hai ô phải trùng nhau."); return; }
        try
        {
            await using var db = new HotelManagementContext();
            var account = await db.TaiKhoans.FirstOrDefaultAsync(x => x.TenTk == FormDangNhap.TenTK_DangNhap && x.DaXoa != true);
            if (account == null || !string.Equals(account.Password, oldPassword.Text, StringComparison.Ordinal))
            { MessageBox.Show("Mật khẩu hiện tại không đúng."); return; }
            account.Password = newPassword.Text; await db.SaveChangesAsync();
            MessageBox.Show("Đã đổi mật khẩu."); Close();
        }
        catch (Exception ex) { MessageBox.Show("Lỗi đổi mật khẩu: " + ex.Message); }
    }
}

internal static class PasswordLayout
{
    public static TableLayoutPanel Create(Form form, string heading, params (string Label, Control Input)[] fields)
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = fields.Length + 2,
            Padding = new Padding(24), BackColor = Color.White };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.Controls.Add(new Label { Text = heading, AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Color.FromArgb(24, 111, 88) }, 0, 0);
        grid.SetColumnSpan(grid.GetControlFromPosition(0, 0)!, 2);
        for (int i = 0; i < fields.Length; i++)
        {
            grid.Controls.Add(new Label { Text = fields[i].Label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, i + 1);
            fields[i].Input.Dock = DockStyle.Fill; grid.Controls.Add(fields[i].Input, 1, i + 1);
        }
        form.Controls.Add(grid);
        return grid;
    }
}
