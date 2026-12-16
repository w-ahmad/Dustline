using Dustline;
using System.Text;
using System.Security;

sealed class Svg : Ink
{
    readonly StringBuilder sb = new("<svg xmlns='http://www.w3.org/2000/svg' width='1280' height='720'>");
    public override void Box(double x, double y, double w, double h, double radius, uint color, double alpha = 1) =>
        sb.Append($"<rect x='{x}' y='{y}' width='{w}' height='{h}' rx='{radius}' fill='#{color:x6}' opacity='{alpha}'/>");
    public override void Oval(double x, double y, double rx, double ry, uint color, double alpha = 1) =>
        sb.Append($"<ellipse cx='{x}' cy='{y}' rx='{rx}' ry='{ry}' fill='#{color:x6}' opacity='{alpha}'/>");
    public override void Line(double x, double y, double u, double v, double size, uint color, double alpha = 1) =>
        sb.Append($"<path d='M{x} {y}L{u} {v}' stroke='#{color:x6}' stroke-width='{size}' opacity='{alpha}'/>");
    public override void Poly(uint color, params ReadOnlySpan<double> points) =>
        sb.Append($"<polygon fill='#{color:x6}' points='{string.Join(" ", points.ToArray())}'/>");
    public override void Label(string text, double x, double y, double size, uint color, bool center = false) =>
        sb.Append($"<text x='{x}' y='{y + size * .35}' font-family='Liberation Sans' font-weight='bold' font-size='{size}' fill='#{color:x6}' text-anchor='{(center ? "middle" : "start")}'>{SecurityElement.Escape(text)}</text>");
    public override void Push(double x, double y, double scale, double angle) =>
        sb.Append($"<g transform='translate({x} {y}) rotate({angle * 180 / Math.PI}) scale({scale})'>");
    public override void Pop() => sb.Append("</g>");
    public override void Sky(uint top, uint bottom) => sb.Append($"<linearGradient id='s' x2='0' y2='100%'><stop stop-color='#{top:x6}'/><stop offset='1' stop-color='#{bottom:x6}'/></linearGradient><rect width='1280' height='540' fill='url(#s)'/>");
    public void Write(string path) => File.WriteAllText(path, sb.ToString() + "</svg>");
}
