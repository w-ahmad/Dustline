using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.Graphics.Canvas.Text;
using System.Numerics;
using Windows.UI;
using Windows.Foundation;

namespace Dustline;

sealed class WinInk(CanvasDevice device) : Ink, IDisposable
{
    public CanvasDrawingSession Frame = null!;
    readonly Stack<Matrix3x2> transforms = new();
    readonly Dictionary<(double, bool), CanvasTextFormat> fonts = [];
    readonly Dictionary<uint, CanvasLinearGradientBrush> skies = [];
    CanvasBitmap? haze;
    public bool HazeAvailable => haze != null;
    bool attempted;

    static Color Tint(uint c, double a = 1) => Color.FromArgb((byte)(255 * a), (byte)(c >> 16), (byte)(c >> 8), (byte)c);
    public override void Box(double x, double y, double w, double h, double radius, uint color, double alpha = 1) =>
        Frame.FillRoundedRectangle((float)x, (float)y, (float)w, (float)h, (float)radius, (float)radius, Tint(color, alpha));
    public override void Oval(double x, double y, double rx, double ry, uint color, double alpha = 1) =>
        Frame.FillEllipse((float)x, (float)y, (float)rx, (float)ry, Tint(color, alpha));
    public override void Line(double x, double y, double u, double v, double size, uint color, double alpha = 1) =>
        Frame.DrawLine((float)x, (float)y, (float)u, (float)v, Tint(color, alpha), (float)size);
    readonly Dictionary<int, Vector2[]> storage = [];
    public override void Poly(uint color, params ReadOnlySpan<double> points)
    {
        int n = points.Length / 2;
        if (!storage.TryGetValue(n, out var verts)) storage[n] = verts = new Vector2[n];
        for (int i = 0; i < n; i++) verts[i] = new((float)points[i * 2], (float)points[i * 2 + 1]);
        using var geometry = CanvasGeometry.CreatePolygon(device, verts);
        Frame.FillGeometry(geometry, Tint(color));
    }
    // Trees and gravel share immutable geometry. Only the instance transform changes.
    readonly Dictionary<double[], CanvasGeometry> shapes = [];
    public override void Stamp(uint color, double x, double y, double size, double[] outline)
    {
        if (!shapes.TryGetValue(outline, out var shape))
        {
            var points = new Vector2[outline.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new((float)outline[2 * i], (float)outline[2 * i + 1]);
            shapes[outline] = shape = CanvasGeometry.CreatePolygon(device, points);
        }
        var original = Frame.Transform;
        Frame.Transform = Matrix3x2.CreateScale((float)size) * Matrix3x2.CreateTranslation((float)x, (float)y) * original;
        Frame.FillGeometry(shape, Tint(color));
        Frame.Transform = original;
    }
    public override void Label(string text, double x, double y, double size, uint color, bool center = false)
    {
        if (!fonts.TryGetValue((size, center), out var font))
            fonts[(size, center)] = font = new CanvasTextFormat
            {
                FontFamily = "Segoe UI",
                FontSize = (float)size,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                VerticalAlignment = CanvasVerticalAlignment.Center,
                HorizontalAlignment = center ? CanvasHorizontalAlignment.Center : CanvasHorizontalAlignment.Left,
                WordWrapping = CanvasWordWrapping.NoWrap
            };
        Frame.DrawText(text, new Rect(x - (center ? 512 : 0), y - size, 1024, size * 2), Tint(color), font);
    }
    public override void Push(double x, double y, double scale, double angle)
    {
        transforms.Push(Frame.Transform);
        Frame.Transform = Matrix3x2.CreateScale((float)scale) * Matrix3x2.CreateRotation((float)angle) *
            Matrix3x2.CreateTranslation((float)x, (float)y) * Frame.Transform;
    }
    public override void Pop() => Frame.Transform = transforms.Pop();
    public override void Sky(uint top, uint bottom)
    {
        if (!skies.TryGetValue(top, out var brush))
            skies[top] = brush = new CanvasLinearGradientBrush(device, Tint(top), Tint(bottom)) { EndPoint = new(0, 540) };
        Frame.FillRectangle(0, 0, 1280, 720, brush);
    }
    public override void Haze(double t)
    {
        if (!attempted)
        {
            attempted = true;
            try { haze = SkyLight.Create(device); }
            catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
        }
        if (haze != null)
            Frame.DrawImage(haze, new Rect(-120 + 65 * Math.Sin(t * .13), 0, 1520, 450),
                new Rect(0, 0, 1024, 320), (float)(.66 + .28 * Math.Sin(t * .58)));
    }
    public void Dispose()
    {
        foreach (var item in shapes.Values) item.Dispose();
        foreach (var item in fonts.Values) item.Dispose();
        foreach (var item in skies.Values) item.Dispose();
        haze?.Dispose();
    }
}
