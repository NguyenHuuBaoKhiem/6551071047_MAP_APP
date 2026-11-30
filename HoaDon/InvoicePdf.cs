using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using System.Globalization;

namespace HotelManagement.HoaDon;
internal static class InvoicePdf
{
    public static void Save(string path, string id, DateTime date, string customer, string employee, string room, string type, string duration, string roomPrice, string total, DataGridView services)
    {
        if (GlobalFontSettings.FontResolver == null)
            GlobalFontSettings.FontResolver = new ArialResolver();
        using var document = new PdfDocument();
        document.Info.Title = "Hóa đơn " + id;
        var body = new XFont("Arial", 11);
        var bold = new XFont("Arial", 11, XFontStyleEx.Bold);
        var heading = new XFont("Arial", 18, XFontStyleEx.Bold);
        var italic = new XFont("Arial", 11, XFontStyleEx.Italic);
        PdfPage page = null!;
        XGraphics graphics = null!;
        double y = 0;
        void NewPage()
        {
            graphics?.Dispose();
            page = document.AddPage();
            page.Size = PdfSharp.PageSize.A4;
            graphics = XGraphics.FromPdfPage(page);
            y = 35;
        }

        void Text(string text, XFont font, double x, double top, double width, double height = 22) => new XTextFormatter(graphics).DrawString(text, font, XBrushes.Black, new XRect(x, top, width, height));
        void Need(double height)
        {
            if (y + height > page.Height.Point - 40)
                NewPage();
        }

        void TableRow(string[] values, bool header = false)
        {
            double[] widths =
            {
                190,
                105,
                75,
                175
            };
            double height = values[0].Length > 26 ? 44 : 30;
            Need(height);
            double x = 25;
            for (int i = 0; i < values.Length; i++)
            {
                if (header)
                    graphics.DrawRectangle(XBrushes.LightGray, x, y, widths[i], height);
                graphics.DrawRectangle(XPens.Black, x, y, widths[i], height);
                Text(values[i], header ? bold : body, x + 5, y + 6, widths[i] - 10, height - 8);
                x += widths[i];
            }

            y += height;
        }

        try
        {
            NewPage();
            graphics.DrawString("HÓA ĐƠN THANH TOÁN", heading, XBrushes.Black, new XRect(25, y, 545, 30), XStringFormats.TopCenter);
            y += 48;
            foreach (var item in new (string Label, string Value)[]
            {
                ("Mã hóa đơn:", id),
                ("Ngày lập:", date.ToString("dd/MM/yyyy")),
                ("Khách hàng:", customer),
                ("Nhân viên lập:", employee),
                ("Phòng:", room),
                ("Loại phòng:", type),
                ("Thời gian thuê:", duration),
                ("Tiền thuê phòng:", roomPrice)
            }

            )
            {
                Text(item.Label, bold, 30, y, 160);
                Text(item.Value, body, 190, y, 375);
                y += 28;
            }

            y += 14;
            Text("DỊCH VỤ ĐÃ SỬ DỤNG:", italic, 25, y, 545);
            y += 28;
            TableRow(new[] { "Tên dịch vụ", "Đơn giá", "Số lượng", "Thành tiền" }, true);
            var rows = services.Rows.Cast<DataGridViewRow>().Where(x => !x.IsNewRow).ToList();
            var vi = CultureInfo.GetCultureInfo("vi-VN");
            foreach (var row in rows)
                TableRow(new[] { row.Cells["TenDV"].Value?.ToString() ?? "", Convert.ToDecimal(row.Cells["DonGia"].Value ?? 0).ToString("N0", vi), row.Cells["SL"].Value?.ToString() ?? "", Convert.ToDecimal(row.Cells["ThanhTien"].Value ?? 0).ToString("N0", vi) });
            if (rows.Count == 0)
            {
                Need(30);
                graphics.DrawRectangle(XPens.Black, 25, y, 545, 30);
                Text("Không sử dụng dịch vụ", italic, 35, y + 7, 525);
                y += 30;
            }

            Need(100);
            y += 20;
            graphics.DrawString(total, bold, XBrushes.Black, new XRect(25, y, 545, 28), XStringFormats.TopRight);
            y += 50;
            graphics.DrawString("Cảm ơn quý khách!", italic, XBrushes.Black, new XRect(25, y, 545, 25), XStringFormats.TopCenter);
            graphics.Dispose();
            graphics = null!;
            document.Save(path);
        }
        finally
        {
            graphics?.Dispose();
        }
    }

    private sealed class ArialResolver : IFontResolver
    {
        public byte[] GetFont(string faceName) => File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), faceName + ".ttf"));
        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) => new(isBold ? isItalic ? "arialbi" : "arialbd" : isItalic ? "ariali" : "arial");
    }
}
