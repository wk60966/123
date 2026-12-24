using System.Text;
using System.Security;

namespace Polaris.Atlas;

public sealed class VectorFrame:ICanvas
{
    readonly StringBuilder _output=new();
    readonly string[] _ink=["#FFFFFF","#FFFFFF","#FFFFFF","#08172C"];
    void Put(FormattableString s)=>_output.AppendLine(FormattableString.Invariant(s));

    public static string Render(Film film,DateTime now,double seconds,bool inspect=false)
    {
        if(!double.IsFinite(seconds))throw new ArgumentException("Некорректное время");
        var frame=new VectorFrame();
        var pen=new Pen(frame);
        frame._output.AppendLine("""<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="720" viewBox="0 0 1280 720" stroke-linecap="round">""");
        if(film.Enabled)foreach(var t in film.Clean().Tracks)
        {
            frame._ink[0]=t.Ink;frame._ink[1]=t.Rim;
            pen.Render(t,now,seconds,inspect:inspect);
        }
        return frame._output.AppendLine("</svg>").ToString();
    }

    public void Start(Pose p)=>Put($"<g transform=\"translate({p.X:F3} {p.Y:F3}) rotate({p.Angle:F3}) scale({p.Scale:F4})\" opacity=\"{p.Opacity:F3}\">");
    public void End()=>_output.AppendLine("</g>");
    public void Line(double x,double y,double u,double v,double w,int c,double a)=>
        Put($"<path d=\"M{x:F2} {y:F2} L{u:F2} {v:F2}\" stroke=\"{_ink[c]}\" opacity=\"{a:F3}\" stroke-width=\"{w:F2}\"/>");
    public void Oval(double x,double y,double rx,double ry,int c,double a,double w)=>
        Put($"<ellipse cx=\"{x:F2}\" cy=\"{y:F2}\" rx=\"{rx:F2}\" ry=\"{ry:F2}\" fill=\"{(w==0?_ink[c]:"none")}\" stroke=\"{_ink[c]}\" stroke-width=\"{w:F2}\" opacity=\"{a:F3}\"/>");
    public void Label(string s,double x,double y,double size,int c,double a)=>
        Put($"<text font-family=\"Segoe UI, sans-serif\" font-size=\"{size:F1}\" x=\"{x:F2}\" y=\"{y:F2}\" text-anchor=\"middle\" dominant-baseline=\"central\" fill=\"{_ink[c]}\" opacity=\"{a:F3}\">{SecurityElement.Escape(s)}</text>");
}
