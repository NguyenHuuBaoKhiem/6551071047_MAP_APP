using System.Drawing.Drawing2D;

namespace HotelManagement.BaoCao;
internal sealed class DashboardChart : Control
{
    private IReadOnlyList<ChartValue> values = Array.Empty<ChartValue>();
    private readonly ToolTip tooltip = new();
    private readonly List<(RectangleF Bounds, int Index)> regions = new();
    private readonly Color[] colors =
    {
        Color.FromArgb(52, 143, 235),
        Color.Orange,
        Color.SeaGreen,
        Color.Goldenrod,
        Color.MediumPurple,
        Color.Coral
    };
    private string legend = "", unit = "";
    private int hovered = -1, selected = -1;
    private RectangleF pieBounds;
    [System.ComponentModel.DefaultValue(false)]
    public bool IsPie { get; set; }

    public DashboardChart()
    {
        BackColor = Color.White;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        MouseMove += (_, e) => Hover(e.Location);
        MouseLeave += (_, _) =>
        {
            tooltip.Hide(this);
            hovered = -1;
        };
        MouseClick += (_, _) =>
        {
            selected = hovered;
            Invalidate();
        };
    }

    public void SetData(IReadOnlyList<ChartValue> data, string legendText, string valueUnit)
    {
        values = data;
        legend = legendText;
        unit = valueUnit;
        selected = -1;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            tooltip.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        regions.Clear();
        if (Width < 80 || Height < 60)
            return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Arial", 8);
        if (values.Count == 0 || values.All(x => x.Value <= 0))
        {
            g.DrawString("Chưa có dữ liệu trong khoảng thời gian này", font, Brushes.Gray, new RectangleF(10, Height / 2f - 14, Width - 20, 40));
            return;
        }

        if (IsPie)
            PaintPie(g, font);
        else
            PaintBars(g, font);
    }

    private void PaintBars(Graphics g, Font font)
    {
        decimal step = Math.Ceiling(Math.Max(1, values.Max(x => x.Value)) / 4);
        decimal max = step * 4;
        float labelWidth = Math.Max(40, g.MeasureString(max.ToString("N0"), font).Width + 8);
        var plot = new RectangleF(labelWidth, 20, Math.Max(30, Width - labelWidth - 135), Math.Max(30, Height - 90));
        using var gridPen = new Pen(Color.Silver);
        using var right = new StringFormat
        {
            Alignment = StringAlignment.Far
        };
        using var center = new StringFormat
        {
            Alignment = StringAlignment.Center
        };
        for (int i = 0; i <= 4; i++)
        {
            float y = plot.Bottom - plot.Height * i / 4;
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            g.DrawString((step * i).ToString("N0"), font, Brushes.Black, new RectangleF(0, y - 8, labelWidth - 5, 18), right);
        }

        g.DrawRectangle(Pens.Black, plot.X, plot.Y, plot.Width, plot.Height);
        float spacing = plot.Width / values.Count;
        for (int i = 0; i < values.Count; i++)
        {
            var h = plot.Height * (float)(values[i].Value / max);
            var rect = new RectangleF(plot.Left + i * spacing + spacing * .15f, plot.Bottom - h, spacing * .7f, h);
            using var fill = new SolidBrush(selected == i ? Color.Orange : colors[0]);
            g.FillRectangle(fill, rect);
            regions.Add((rect, i));
            g.DrawString(values[i].Name, font, Brushes.Black, new RectangleF(plot.Left + i * spacing, plot.Bottom + 5, spacing, 60), center);
        }

        using var legendBrush = new SolidBrush(colors[0]);
        g.FillRectangle(legendBrush, plot.Right + 12, 22, 12, 8);
        g.DrawString(legend, font, Brushes.Black, new RectangleF(plot.Right + 30, 18, 95, 60));
    }

    private void PaintPie(Graphics g, Font font)
    {
        float diameter = Math.Max(30, Math.Min(Width * .50f, Height - 30));
        pieBounds = new RectangleF(10, (Height - diameter) / 2, diameter, diameter);
        decimal total = values.Sum(x => x.Value);
        float angle = -90;
        for (int i = 0; i < values.Count; i++)
        {
            float sweep = (float)(values[i].Value / total * 360);
            using var brush = new SolidBrush(colors[i % colors.Length]);
            g.FillPie(brush, pieBounds.X, pieBounds.Y, diameter, diameter, angle, sweep);
            if (selected == i)
                g.DrawPie(Pens.Black, pieBounds.X, pieBounds.Y, diameter, diameter, angle, sweep);
            double radians = (angle + sweep / 2) * Math.PI / 180;
            g.DrawString(values[i].Value.ToString("N0"), font, Brushes.Black, pieBounds.X + diameter / 2 + (float)Math.Cos(radians) * diameter * .32f, pieBounds.Y + diameter / 2 + (float)Math.Sin(radians) * diameter * .32f);
            float legendStep = Math.Min(24, Math.Max(14, (Height - 20f) / values.Count));
            float ly = 10 + i * legendStep;
            g.FillRectangle(brush, pieBounds.Right + 12, ly + 2, 12, 10);
            g.DrawString(values[i].Name, font, Brushes.Black, new RectangleF(pieBounds.Right + 30, ly, Math.Max(20, Width - pieBounds.Right - 35), 24));
            angle += sweep;
        }
    }

    private void Hover(Point point)
    {
        int index = -1;
        if (IsPie && values.Count > 0 && values.Sum(x => x.Value) > 0)
        {
            float dx = point.X - pieBounds.X - pieBounds.Width / 2, dy = point.Y - pieBounds.Y - pieBounds.Height / 2;
            if (dx * dx + dy * dy <= pieBounds.Width * pieBounds.Width / 4)
            {
                var angle = (Math.Atan2(dy, dx) * 180 / Math.PI + 450) % 360;
                double end = 0;
                for (int i = 0; i < values.Count; i++)
                {
                    end += (double)(values[i].Value / values.Sum(x => x.Value) * 360);
                    if (angle < end)
                    {
                        index = i;
                        break;
                    }
                }
            }
        }
        else
            foreach (var region in regions)
                if (region.Bounds.Contains(point))
                {
                    index = region.Index;
                    break;
                }

        if (hovered == index)
            return;
        hovered = index;
        Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
        if (index >= 0)
            tooltip.Show($"{values[index].Name}: {values[index].Value:N0} {unit}", this, point.X + 10, point.Y + 10, 3000);
        else
            tooltip.Hide(this);
    }
}
