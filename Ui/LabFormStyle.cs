namespace HotelManagement.Ui;

internal static class LabFormStyle
{
    public static void Prepare(Form form)
    {
        form.StartPosition = FormStartPosition.CenterParent;
        form.BackColor = SystemColors.Control;
        if (form.Name.StartsWith("FormDanhSach") && !form.Name.Contains("ChiTiet"))
        {
            foreach (Control control in form.Controls)
            {
                if (control is DataGridView)
                {
                    control.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                    if (form.Name == "FormDanhSachKhachHang" || form.Name == "FormDanhSachNhanVien")
                        AddRelatedMenu((DataGridView)control, form.Name);
                }
                else if (control is Button)
                    control.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            }
            if (form.Name is "FormDanhSachPhieuThue" or "FormDanhSachHoaDon" or "FormDanhSachTaiKhoan")
                ArrangeLab3Toolbar(form);
            return;
        }
        form.FormBorderStyle = FormBorderStyle.FixedDialog;
        form.MaximizeBox = false;
        form.MinimizeBox = false;
        var save = form.Controls.OfType<Button>().FirstOrDefault(x => x.Text is "Thêm mới" or "Cập nhật");
        var close = form.Controls.OfType<Button>().FirstOrDefault(x => x.Text == "Thoát");
        if (save != null) form.AcceptButton = save;
        if (close != null)
        {
            close.DialogResult = DialogResult.Cancel;
            form.CancelButton = close;
        }
    }

    private static void ArrangeLab3Toolbar(Form form)
    {
        var search = form.Controls.OfType<TextBox>().Single();
        var icon = form.Controls.OfType<PictureBox>().Single();
        var date = form.Controls.OfType<DateTimePicker>().SingleOrDefault();
        var buttons = form.Controls.OfType<Button>().OrderBy(x => x.Left).ToArray();
        void Arrange()
        {
            icon.SetBounds(20, 16, 28, 28);
            search.SetBounds(60, 16, 186, search.Height);
            int right = form.ClientSize.Width - 12;
            foreach (var button in buttons.Reverse())
            {
                button.Location = new Point(right - button.Width, 12);
                right = button.Left - 18;
            }
            if (date != null)
                date.SetBounds(search.Right + 18, 16, Math.Max(120, Math.Min(360, right - search.Right - 18)), date.Height);
        }
        form.Resize += (_, _) => Arrange();
        form.Load += (_, _) => Arrange();
        Arrange();
    }

    private static void AddRelatedMenu(DataGridView grid, string formName)
    {
        bool customer = formName == "FormDanhSachKhachHang";
        var menu = new ContextMenuStrip();
        menu.Items.Add(customer ? "Lịch sử lưu trú" : "Lịch làm việc", null, (_, _) =>
        {
            var id = grid.CurrentRow?.Cells[customer ? "MaKH" : "MaNV"].Value?.ToString();
            if (string.IsNullOrEmpty(id)) return;
            using Form related = customer ? new QuanLy.CustomerHistoryForm(id) : new QuanLy.WorkScheduleForm(id);
            related.ShowDialog(grid.FindForm());
        });
        grid.CellMouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.ColumnIndex >= 0)
                grid.CurrentCell = grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
        };
        grid.ContextMenuStrip = menu;
        grid.Disposed += (_, _) => menu.Dispose();
    }
}
