using System.Drawing.Drawing2D;

namespace AdminApp.Controls;

/// <summary>
/// Biểu đồ cột ngang đơn giản, tự vẽ bằng GDI+ (không cần thư viện ngoài).
/// Mỗi dòng: nhãn bên trái, thanh dài tỉ lệ với giá trị, giá trị ở cuối thanh. Nhiều dòng thì cuộn dọc.
/// </summary>
public sealed class BarChartPanel : Panel
{
    private const int RowHeight = 30;
    private const int LabelWidth = 120;
    private const int ValueWidth = 110;

    private IReadOnlyList<(string Label, long Value)> _data = Array.Empty<(string, long)>();

    public BarChartPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        AutoScroll = true;
        BackColor = Color.White;
    }

    public void SetData(IReadOnlyList<(string Label, long Value)> data)
    {
        _data = data;
        AutoScrollMinSize = new Size(0, _data.Count * RowHeight + 12);
        AutoScrollPosition = new Point(0, 0);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);

        using var font = new Font("Segoe UI", 9F);
        using var textBrush = new SolidBrush(Color.Black);
        using var barBrush = new SolidBrush(Color.FromArgb(52, 120, 200));
        using var leftFormat = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        if (_data.Count == 0)
        {
            g.DrawString("Không có dữ liệu trong khoảng thời gian đã chọn.", font, Brushes.Gray, new PointF(10, 10));
            return;
        }

        var max = Math.Max(1L, _data.Max(d => d.Value));
        var barArea = Math.Max(20, ClientSize.Width - LabelWidth - ValueWidth - 24);

        for (var i = 0; i < _data.Count; i++)
        {
            var (label, value) = _data[i];
            var y = 6 + i * RowHeight;

            g.DrawString(label, font, textBrush, new RectangleF(6, y, LabelWidth - 8, RowHeight - 4), leftFormat);

            var width = (int)(barArea * (double)value / max);
            if (value > 0 && width < 2) width = 2;
            g.FillRectangle(barBrush, LabelWidth, y + 4, width, RowHeight - 12);

            g.DrawString(value.ToString("N0"), font, textBrush,
                new RectangleF(LabelWidth + width + 6, y, ValueWidth + 20, RowHeight - 4), leftFormat);
        }
    }
}
