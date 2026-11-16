using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.QuanLy;

internal sealed class AmenityAssignmentForm : Form
{
    private readonly ComboBox roomType = new() { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox amenity = new() { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown quantity = new() { Width = 80, Minimum = 1, Maximum = 999 };
    private readonly DataGridView grid = UiKit.Grid();

    public AmenityAssignmentForm()
    {
        Text = "Tiện nghi theo loại phòng"; ClientSize = new Size(800, 470); StartPosition = FormStartPosition.CenterParent;
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 90, Padding = new Padding(12) };
        var save = UiKit.Button("Lưu", 80); var remove = UiKit.Button("Bỏ tiện nghi", 125);
        bar.Controls.AddRange(new Control[] { new Label { Text = "Loại phòng", AutoSize = true }, roomType,
            new Label { Text = "Tiện nghi", AutoSize = true }, amenity,
            new Label { Text = "SL", AutoSize = true }, quantity, save, remove });
        Controls.Add(grid); Controls.Add(bar);
        Load += async (_, _) => await InitializeAsync();
        roomType.SelectedIndexChanged += async (_, _) => await LoadAssignmentsAsync();
        save.Click += async (_, _) => await SaveAsync(false);
        remove.Click += async (_, _) => await SaveAsync(true);
    }

    private async Task InitializeAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            roomType.DataSource = await db.LoaiPhongs.AsNoTracking().OrderBy(x => x.TenLph)
                .Select(x => new { x.MaLph, x.TenLph }).ToListAsync();
            roomType.DisplayMember = "TenLph"; roomType.ValueMember = "MaLph";
            amenity.DataSource = await db.TienNghis.AsNoTracking().Where(x => x.DaXoa != true).OrderBy(x => x.TenTn)
                .Select(x => new { x.MaTn, x.TenTn }).ToListAsync();
            amenity.DisplayMember = "TenTn"; amenity.ValueMember = "MaTn";
            await LoadAssignmentsAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải tiện nghi: " + ex.Message); }
    }

    private async Task LoadAssignmentsAsync()
    {
        if (roomType.SelectedValue is not string typeId) return;
        await using var db = new HotelManagementContext();
        grid.DataSource = await db.Cttns.AsNoTracking().Where(x => x.MaLph == typeId && x.DaXoa != true)
            .Select(x => new { x.MaTn, x.MaTnNavigation.TenTn, x.Sl }).ToListAsync();
    }

    private async Task SaveAsync(bool remove)
    {
        if (!AppAuth.RequireManager() || remove && !AppAuth.RequireAdmin()
            || roomType.SelectedValue is not string typeId || amenity.SelectedValue is not string amenityId) return;
        try
        {
            await using var db = new HotelManagementContext();
            var row = await db.Cttns.FindAsync(typeId, amenityId);
            if (row == null)
            {
                if (remove) return;
                row = new Cttn { MaLph = typeId, MaTn = amenityId }; db.Cttns.Add(row);
            }
            row.Sl = (int)quantity.Value; row.DaXoa = remove;
            await db.SaveChangesAsync(); await LoadAssignmentsAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể lưu tiện nghi: " + ex.Message); }
    }
}
