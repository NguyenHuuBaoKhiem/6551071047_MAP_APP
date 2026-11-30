using HotelManagement.DangNhap;
using HotelManagement.Models;
using HotelManagement.Ui;
using Microsoft.EntityFrameworkCore;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using System.Drawing.Printing;

namespace HotelManagement.NghiepVu;

internal sealed class InvoiceForm : Form
{
    private readonly DataGridView grid = UiKit.Grid();
    private readonly TextBox search = new() { Width = 200, PlaceholderText = "Mã HĐ, phòng, khách" };
    private List<InvoiceRow> rows = new();

    public InvoiceForm()
    {
        Text = "Hóa đơn";
        var title = new Label { Text = "Hóa đơn thanh toán", Dock = DockStyle.Top, Height = 60,
            Padding = new Padding(18, 12, 0, 0), Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(24, 111, 88) };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 94, Padding = new Padding(12, 6, 0, 0), AutoScroll = true };
        var create = UiKit.Button("Tạo hóa đơn", 135); var paid = UiKit.Button("Đã thanh toán", 145);
        var pdf = UiKit.Button("Xuất PDF", 100); var print = UiKit.Button("In hóa đơn", 110);
        var excel = UiKit.Button("Xuất Excel", 110);
        bar.Controls.AddRange(new Control[] { search, create, paid, pdf, print, excel });
        Controls.Add(grid); Controls.Add(bar); Controls.Add(title);
        Load += async (_, _) => await ReloadAsync();
        search.TextChanged += (_, _) => Filter();
        create.Click += async (_, _) => await CreateAsync();
        paid.Click += async (_, _) => await PayAsync();
        pdf.Click += async (_, _) => await ExportPdfAsync();
        print.Click += async (_, _) => await PrintAsync();
        excel.Click += (_, _) => UiKit.Export(grid, "DanhSachHoaDon.xlsx", "Hóa đơn");
    }

    private InvoiceRow? Selected() => grid.CurrentRow?.DataBoundItem as InvoiceRow;

    private async Task ReloadAsync()
    {
        try
        {
            await using var db = new HotelManagementContext();
            rows = await db.HoaDons.AsNoTracking().Where(x => x.DaXoa != true).OrderByDescending(x => x.NgHd)
                .Select(x => new InvoiceRow(x.MaHd, x.MaCtdp, x.MaCtdpNavigation.MaPh,
                    x.MaCtdpNavigation.MaPtNavigation.MaKhNavigation.TenKh, x.NgHd,
                    x.TriGia, x.TrangThai)).ToListAsync();
            Filter();
        }
        catch (Exception ex) { MessageBox.Show("Không thể tải hóa đơn: " + ex.Message); }
    }

    private void Filter()
    {
        string q = search.Text.Trim();
        grid.DataSource = rows.Where(x => x.MaHd.Contains(q, StringComparison.OrdinalIgnoreCase)
            || x.MaPh.Contains(q, StringComparison.OrdinalIgnoreCase)
            || x.KhachHang.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private async Task CreateAsync()
    {
        if (!AppAuth.RequireManager()) return;
        using var picker = new Form { Text = "Chọn đặt phòng để lập hóa đơn", ClientSize = new Size(420, 170), StartPosition = FormStartPosition.CenterParent };
        var combo = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, Height = 35 };
        var button = UiKit.Button("Tạo hóa đơn", 130);
        picker.Controls.Add(button); picker.Controls.Add(combo);
        button.Top = 75; button.Left = 140; button.Click += (_, _) => { picker.DialogResult = DialogResult.OK; picker.Close(); };
        try
        {
            await using var db = new HotelManagementContext();
            combo.DataSource = await db.Ctdps.AsNoTracking().Where(x => x.DaXoa != true && x.TrangThai != "Đã hủy"
                && !db.HoaDons.Any(h => h.MaCtdp == x.MaCtdp && h.DaXoa != true))
                .Select(x => new { x.MaCtdp, Name = x.MaCtdp + " - " + x.MaPh }).ToListAsync();
            combo.DisplayMember = "Name"; combo.ValueMember = "MaCtdp";
            if (picker.ShowDialog(this) != DialogResult.OK || combo.SelectedValue is not string detailId) return;
            var ids = await db.HoaDons.Select(x => x.MaHd).ToListAsync();
            int next = ids.Select(x => int.TryParse(x.AsSpan(2), out int n) ? n : 0).DefaultIfEmpty().Max() + 1;
            string invoiceId = $"HD{next:000}";
            if (invoiceId.Length > 5) { MessageBox.Show("Đã hết dải mã hóa đơn."); return; }
            db.HoaDons.Add(new Models.HoaDon { MaHd = invoiceId, MaCtdp = detailId, MaNv = FormDangNhap.MaNV_DangNhap,
                NgHd = DateTime.Now, TrangThai = "Chưa thanh toán", DaXoa = false });
            await db.SaveChangesAsync(); await ReloadAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể lập hóa đơn: " + ex.Message); }
    }

    private async Task PayAsync()
    {
        if (!AppAuth.RequireManager()) return;
        var row = Selected(); if (row == null || row.TrangThai == "Đã thanh toán") return;
        if (MessageBox.Show($"Xác nhận đã thanh toán hóa đơn {row.MaHd}?", "Xác nhận", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try
        {
            await using var db = new HotelManagementContext();
            var invoice = await db.HoaDons.FindAsync(row.MaHd); if (invoice == null) return;
            invoice.TrangThai = "Đã thanh toán"; invoice.NgHd = DateTime.Now;
            await db.SaveChangesAsync(); await ReloadAsync();
        }
        catch (Exception ex) { MessageBox.Show("Không thể cập nhật thanh toán: " + ex.Message); }
    }

    private async Task<InvoiceDetail?> DetailAsync(string id)
    {
        await using var db = new HotelManagementContext();
        var invoice = await db.HoaDons.AsNoTracking().Include(x => x.MaCtdpNavigation)
            .ThenInclude(x => x.MaPtNavigation).ThenInclude(x => x.MaKhNavigation)
            .FirstOrDefaultAsync(x => x.MaHd == id);
        if (invoice == null) return null;
        var services = await db.Ctdvs.AsNoTracking().Where(x => x.MaCtdp == invoice.MaCtdp && x.DaXoa != true)
            .Select(x => new ServiceLine(x.MaDvNavigation.TenDv, x.Sl, x.DonGia ?? 0, x.ThanhTien ?? 0)).ToListAsync();
        return new InvoiceDetail(invoice.MaHd, invoice.NgHd, invoice.MaCtdpNavigation.MaPtNavigation.MaKhNavigation.TenKh,
            invoice.MaCtdpNavigation.MaPh, invoice.MaCtdpNavigation.CheckIn, invoice.MaCtdpNavigation.CheckOut,
            invoice.MaCtdpNavigation.ThanhTien ?? 0, invoice.TriGia ?? 0, invoice.TrangThai, services);
    }

    private async Task ExportPdfAsync()
    {
        if (Selected() is not { } row) return;
        using var dialog = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = row.MaHd + ".pdf" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var detail = await DetailAsync(row.MaHd); if (detail == null) return;
            PdfInvoiceWriter.Save(detail, dialog.FileName);
            MessageBox.Show("Đã xuất hóa đơn PDF.");
        }
        catch (Exception ex) { MessageBox.Show("Không thể xuất PDF: " + ex.Message); }
    }

    private async Task PrintAsync()
    {
        if (Selected() is not { } row) return;
        var detail = await DetailAsync(row.MaHd); if (detail == null) return;
        using var doc = new PrintDocument { DocumentName = "Hóa đơn " + row.MaHd };
        doc.PrintPage += (_, e) =>
        {
            if (e.Graphics == null) return;
            float y = 70;
            using var heading = new Font("Arial", 18, FontStyle.Bold);
            using var body = new Font("Arial", 11);
            e.Graphics.DrawString("HOTEL MANAGEMENT - HÓA ĐƠN", heading, Brushes.DarkGreen, 70, y); y += 55;
            foreach (var line in detail.Lines()) { e.Graphics.DrawString(line, body, Brushes.Black, 70, y); y += 27; }
        };
        using var preview = new PrintPreviewDialog { Document = doc, Width = 900, Height = 700 };
        preview.ShowDialog(this);
    }

    private sealed record InvoiceRow(string MaHd, string MaCtdp, string MaPh, string KhachHang,
        DateTime? NgHd, decimal? TriGia, string TrangThai);
}

internal sealed record ServiceLine(string Name, int Quantity, decimal Price, decimal Total);

internal sealed record InvoiceDetail(string Id, DateTime? Date, string Customer, string Room,
    DateTime CheckIn, DateTime CheckOut, decimal RoomTotal, decimal GrandTotal, string Status,
    List<ServiceLine> Services)
{
    public IEnumerable<string> Lines()
    {
        yield return "Mã hóa đơn: " + Id;
        yield return "Ngày: " + Date?.ToString("dd/MM/yyyy HH:mm");
        yield return "Khách hàng: " + Customer;
        yield return "Phòng: " + Room;
        yield return "Nhận: " + CheckIn.ToString("dd/MM/yyyy HH:mm") + "  Trả: " + CheckOut.ToString("dd/MM/yyyy HH:mm");
        yield return "Tiền phòng: " + RoomTotal.ToString("N0") + " đ";
        foreach (var s in Services) yield return $"{s.Name}  x{s.Quantity}  {s.Price:N0} đ  = {s.Total:N0} đ";
        yield return "TỔNG CỘNG: " + GrandTotal.ToString("N0") + " đ";
        yield return "Trạng thái: " + Status;
    }
}

internal static class PdfInvoiceWriter
{
    public static void Save(InvoiceDetail detail, string path)
    {
        if (GlobalFontSettings.FontResolver == null) GlobalFontSettings.FontResolver = new WindowsArialResolver();
        using var pdf = new PdfDocument();
        var page = pdf.AddPage(); page.Size = PdfSharp.PageSize.A4;
        using var gfx = XGraphics.FromPdfPage(page);
        var heading = new XFont("Arial", 18, XFontStyleEx.Bold);
        var body = new XFont("Arial", 11);
        double y = 80;
        gfx.DrawString("HOTEL MANAGEMENT - HÓA ĐƠN", heading, XBrushes.DarkGreen, new XPoint(55, y)); y += 55;
        foreach (var line in detail.Lines())
        {
            gfx.DrawString(line, body, XBrushes.Black, new XPoint(55, y)); y += 27;
        }
        pdf.Save(path);
    }

    private sealed class WindowsArialResolver : IFontResolver
    {
        public byte[]? GetFont(string faceName) => File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            faceName == "arial-bold" ? "arialbd.ttf" : "arial.ttf"));
        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
            new(isBold ? "arial-bold" : "arial");
    }
}
