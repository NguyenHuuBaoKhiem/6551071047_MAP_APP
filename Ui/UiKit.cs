using ClosedXML.Excel;
using System.Data;

namespace HotelManagement.Ui;

internal static class UiKit
{
    public static Button Button(string title, int width = 110)
    {
        string? icon = title switch
        {
            _ when title.StartsWith("Thêm") => "Add",
            _ when title.StartsWith("Cập nhật") || title.StartsWith("Sửa") => "edit",
            _ when title.StartsWith("Xóa") || title.StartsWith("Bỏ") || title.StartsWith("Hủy") => "delete",
            _ when title.StartsWith("In") => "printer",
            _ when title.StartsWith("Lưu") || title.StartsWith("Xác nhận") => "tickblack",
            _ when title.StartsWith("Đặt phòng") => "MenuDatPhong",
            _ => null
        };
        return new Button
        {
            Text = title, Width = width, Height = 36, FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(24, 111, 88), ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0),
            Image = icon == null ? null : AppImages.Small(icon),
            TextImageRelation = TextImageRelation.ImageBeforeText,
            ImageAlign = ContentAlignment.MiddleLeft, TextAlign = ContentAlignment.MiddleCenter
        };
    }

    public static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
        BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
        RowHeadersVisible = false, RowTemplate = { Height = 36 }
    };

    public static void Export(DataGridView grid, string fileName, string sheetName)
    {
        if (grid.Rows.Count == 0) { MessageBox.Show("Không có dữ liệu để xuất."); return; }
        using var dialog = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = fileName };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add(sheetName);
            var cols = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToArray();
            for (int c = 0; c < cols.Length; c++) ws.Cell(1, c + 1).Value = cols[c].HeaderText;
            for (int r = 0; r < grid.Rows.Count; r++)
                for (int c = 0; c < cols.Length; c++)
                {
                    object? value = grid.Rows[r].Cells[cols[c].Index].Value;
                    var cell = ws.Cell(r + 2, c + 1);
                    if (value is decimal m) cell.Value = m;
                    else if (value is int n) cell.Value = n;
                    else if (value is DateTime d) cell.Value = d;
                    else cell.Value = value?.ToString() ?? "";
                }
            ws.Range(1, 1, 1, cols.Length).Style.Font.Bold = true;
            ws.Columns().AdjustToContents();
            wb.SaveAs(dialog.FileName);
            MessageBox.Show("Xuất Excel thành công.");
        }
        catch (Exception ex) { MessageBox.Show("Không thể xuất Excel: " + ex.Message); }
    }

    public static DataTable Table(params string[] columns)
    {
        var table = new DataTable();
        foreach (var column in columns) table.Columns.Add(column);
        return table;
    }
}
