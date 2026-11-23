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
