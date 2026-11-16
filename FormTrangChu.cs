namespace HotelManagement;

public sealed class FormTrangChu : UserControl
{
    public FormTrangChu()
    {
        BackColor = Color.Honeydew;
        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "Trang chủ\n(chức năng đang được xây dựng)",
            TextAlign = ContentAlignment.BottomCenter,
            Padding = new Padding(0, 0, 0, 14),
            Font = new Font("Microsoft Sans Serif", 11, FontStyle.Italic),
            ForeColor = Color.DarkCyan,
            BackColor = Color.Honeydew,
        });
    }
}
