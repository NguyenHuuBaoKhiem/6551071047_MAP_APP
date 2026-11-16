using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.QuanLy;

internal sealed class WorkScheduleForm : Form
{
    private readonly string? employeeId;
    private readonly DataGridView grid = UiKit.Grid();

    public WorkScheduleForm(string? employeeId)
    {
        this.employeeId = employeeId;
        Text = "Lịch làm việc" + (employeeId == null ? "" : " - " + employeeId);
        ClientSize = new Size(850, 470); StartPosition = FormStartPosition.CenterParent;
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(12) };
        var add = UiKit.Button("Thêm ca", 100); var edit = UiKit.Button("Sửa ca", 100); var delete = UiKit.Button("Xóa ca", 100);
        add.Enabled = edit.Enabled = AppAuth.CanManage; delete.Enabled = AppAuth.IsAdmin;
        bar.Controls.AddRange(new Control[] { add, edit, delete });
        Controls.Add(grid); Controls.Add(bar);
        Load += async (_, _) => await ReloadAsync();
        add.Click += async (_, _) => await OpenAsync(null);
        edit.Click += async (_, _) => { if (SelectedId() is int id) await OpenAsync(id); };
        delete.Click += async (_, _) => await DeleteAsync();
    }

    private int? SelectedId() => grid.CurrentRow?.DataBoundItem is ScheduleRow row ? row.Id : null;

    private async Task ReloadAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            grid.DataSource = await db.LichLamViecs.AsNoTracking()
                .Where(x => employeeId == null || x.MaNv == employeeId)
                .OrderByDescending(x => x.BatDau)
                .Select(x => new ScheduleRow(x.Id, x.MaNv, x.NhanVien.TenNv, x.BatDau, x.KetThuc, x.Ca, x.GhiChu)).ToListAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải lịch làm việc: " + ex.Message); }
    }

    private async Task OpenAsync(int? id)
    {
        if (!AppAuth.RequireManager()) return;
        using var f = new ScheduleEditor(employeeId, id);
        if (f.ShowDialog(this) == DialogResult.OK) await ReloadAsync();
    }

    private async Task DeleteAsync()
    {
        if (!AppAuth.RequireAdmin() || SelectedId() is not int id) return;
        if (MessageBox.Show("Xóa ca làm việc này?", "Xác nhận", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try
        {
            await using var db = new HotelManagementContext();
            var row = await db.LichLamViecs.FindAsync(id);
            if (row != null) { db.LichLamViecs.Remove(row); await db.SaveChangesAsync(); }
            await ReloadAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể xóa ca: " + ex.Message); }
    }

    private sealed record ScheduleRow(int Id, string MaNv, string TenNv, DateTime BatDau, DateTime KetThuc, string Ca, string? GhiChu);
}

internal sealed class ScheduleEditor : Form
{
    private readonly string? employeeId;
    private readonly int? id;
    private readonly ComboBox employee = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly DateTimePicker from = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy HH:mm", Width = 260 };
    private readonly DateTimePicker to = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy HH:mm", Width = 260 };
    private readonly ComboBox shift = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox note = new() { Width = 260, MaxLength = 200 };

    public ScheduleEditor(string? employeeId, int? id)
    {
        this.employeeId = employeeId; this.id = id;
        Text = id == null ? "Thêm ca làm việc" : "Cập nhật ca làm việc";
        ClientSize = new Size(540, 380); StartPosition = FormStartPosition.CenterParent;
        shift.Items.AddRange(new object[] { "Ca sáng", "Ca chiều", "Ca tối", "Ca đêm" }); shift.SelectedIndex = 0;
        from.Value = DateTime.Now.AddHours(1); to.Value = DateTime.Now.AddHours(9);
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(25), ColumnCount = 2, RowCount = 6 };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Add(grid, 0, "Nhân viên", employee); Add(grid, 1, "Bắt đầu", from); Add(grid, 2, "Kết thúc", to);
        Add(grid, 3, "Ca", shift); Add(grid, 4, "Ghi chú", note);
        var save = UiKit.Button("Lưu ca", 100); grid.Controls.Add(save, 1, 5); Controls.Add(grid);
        Load += async (_, _) => await LoadAsync(); save.Click += async (_, _) => await SaveAsync();
    }

    private static void Add(TableLayoutPanel grid, int row, string label, Control input)
    {
        grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        grid.Controls.Add(input, 1, row);
    }

    private async Task LoadAsync()
    {
        await using var db = new HotelManagementContext();
        employee.DataSource = await db.NhanViens.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.TenNv)
            .Select(x => new { x.MaNv, Name = x.MaNv + " - " + x.TenNv }).ToListAsync();
        employee.DisplayMember = "Name"; employee.ValueMember = "MaNv";
        if (id != null)
        {
            var row = await db.LichLamViecs.FindAsync(id.Value);
            if (row != null) { employee.SelectedValue = row.MaNv; from.Value = row.BatDau; to.Value = row.KetThuc; shift.Text = row.Ca; note.Text = row.GhiChu; }
        }
        else if (employeeId != null) employee.SelectedValue = employeeId;
    }

    private async Task SaveAsync()
    {
        if (!AppAuth.RequireManager() || employee.SelectedValue is not string employeeKey) return;
        if (to.Value <= from.Value) { MessageBox.Show("Thời gian kết thúc phải sau bắt đầu."); return; }
        try
        {
            await using var db = new HotelManagementContext();
            var row = id == null ? new LichLamViec() : await db.LichLamViecs.FindAsync(id.Value);
            if (row == null) return;
            if (id == null) db.LichLamViecs.Add(row);
            row.MaNv = employeeKey; row.BatDau = from.Value; row.KetThuc = to.Value;
            row.Ca = shift.Text; row.GhiChu = note.Text.Trim();
            await db.SaveChangesAsync(); DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex) { MessageBox.Show("Không thể lưu ca làm việc: " + ex.Message); }
    }
}
