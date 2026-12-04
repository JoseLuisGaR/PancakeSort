using System.Drawing.Drawing2D;

namespace PancakeSort.WinForms;

/// <summary>
/// Dibuja el arreglo como una pila de tortitas: el índice 0 es la cima.
/// El ancho de cada tortita es proporcional a su posición en el orden final.
/// </summary>
internal sealed class PancakeView : Control
{
    public static readonly Color Butter = Color.FromArgb(233, 162, 59);
    public static readonly Color Blueberry = Color.FromArgb(47, 79, 158);
    public static readonly Color Placed = Color.FromArgb(58, 38, 24);
    public static readonly Color Cream = Color.FromArgb(247, 239, 223);
    public static readonly Color Syrup = Color.FromArgb(36, 23, 15);
    public static readonly Color Spatula = Color.FromArgb(200, 60, 40);

    private string[] _values = [];
    private int[] _ranks = [];
    private int _k = -1;
    private int _sortedFrom;
    private string? _message = "Genera o carga datos y pulsa «Ordenar».\nCon n ≤ 60 y «Registrar volteos» activo, aquí verás cada volteo.";

    public PancakeView()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Cream;
        ForeColor = Syrup;
    }

    /// <summary>Muestra un estado del arreglo.</summary>
    /// <param name="values">Valores como texto, de la cima (índice 0) al fondo.</param>
    /// <param name="ranks">Posición de cada valor en el orden ascendente final.</param>
    /// <param name="k">Último volteo: se invirtió [0..k]; −1 si no hay volteo que resaltar.</param>
    /// <param name="sortedFrom">Índice desde el que todo está en su lugar definitivo.</param>
    public void SetState(string[] values, int[] ranks, int k, int sortedFrom)
    {
        _message = null;
        _values = values;
        _ranks = ranks;
        _k = k;
        _sortedFrom = sortedFrom;
        Invalidate();
    }

    public void ShowMessage(string message)
    {
        _message = message;
        _values = [];
        _ranks = [];
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_message is not null || _values.Length == 0)
        {
            TextRenderer.DrawText(g, _message ?? string.Empty, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }

        int n = _values.Length;
        const int top = 10;
        int bottom = Height - 26;
        float slot = Math.Max(1f, (bottom - top) / (float)n);
        float height = Math.Clamp(slot - 4f, 3f, 34f);

        int maxRank = 1;
        foreach (int r in _ranks) maxRank = Math.Max(maxRank, r);

        float maxWidth = Math.Max(40f, Width - 140f);
        float minWidth = Math.Min(56f, maxWidth * 0.15f);
        float fontSize = Math.Clamp(height * 0.48f, 6.5f, 12f);
        using var font = new Font("Consolas", fontSize, FontStyle.Bold);

        for (int i = 0; i < n; i++)
        {
            int rank = i < _ranks.Length ? _ranks[i] : 0;
            float width = minWidth + (maxWidth - minWidth) * (rank + 1) / (maxRank + 1);
            float x = (Width - width) / 2f;
            float y = top + i * slot + (slot - height) / 2f;
            var rect = new RectangleF(x, y, width, height);

            Color fill = i <= _k ? Blueberry : i >= _sortedFrom ? Placed : Butter;
            Color text = fill == Butter ? Syrup : Cream;

            using (var path = RoundedRectangle(rect, height / 2f))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(Syrup, 1.5f))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            if (height >= 12f)
            {
                TextRenderer.DrawText(g, _values[i], font, Rectangle.Round(rect), text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }

        // La espátula: una línea bajo el prefijo que se acaba de voltear.
        if (_k >= 0 && _k < n)
        {
            float y = top + (_k + 1) * slot - 1f;
            using var pen = new Pen(Spatula, 3f);
            g.DrawLine(pen, 8f, y, Width - 8f, y);
            TextRenderer.DrawText(g, $"flip({_k})", Font, new Point(8, (int)y - Font.Height - 2), Spatula);
        }

        // El plato.
        using var plate = new SolidBrush(Syrup);
        g.FillRectangle(plate, (Width - maxWidth - 20f) / 2f, Height - 16f, maxWidth + 20f, 6f);
    }

    private static GraphicsPath RoundedRectangle(RectangleF r, float radius)
    {
        float d = Math.Max(1f, Math.Min(radius * 2f, Math.Min(r.Width, r.Height)));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
