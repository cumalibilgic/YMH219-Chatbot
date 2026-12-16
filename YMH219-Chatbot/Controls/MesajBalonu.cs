using System.Drawing.Drawing2D;
using Chatbot.Models;

namespace Chatbot.Controls;

/// <summary>Tek bir mesajı konuşma balonu olarak çizen denetim.</summary>
public sealed class MesajBalonu : Control
{
    private const TextFormatFlags YaziBicimi =
        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    private readonly bool _kullanicininMi;
    private Size _yaziBoyutu;

    public MesajBalonu(MesajRolu rol, string metin)
    {
        _kullanicininMi = rol == MesajRolu.Kullanici;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Text = metin;
        AccessibleRole = AccessibleRole.StaticText;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Kopyala", null, (_, _) => Kopyala());
        ContextMenuStrip = menu;
    }

    private int Dolgu => LogicalToDeviceUnits(12);

    /// <summary>Balonu verilen satır genişliğine göre yeniden ölçer.</summary>
    public void GenisligeUydur(int genislik)
    {
        var enFazlaYazi = Math.Max(50, (int)(genislik * 0.78) - 2 * Dolgu);
        var metin = Text.Length == 0 ? " " : Text;
        _yaziBoyutu = TextRenderer.MeasureText(metin, Font, new Size(enFazlaYazi, int.MaxValue), YaziBicimi);
        Size = new Size(genislik, _yaziBoyutu.Height + 2 * Dolgu);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var genislik = _yaziBoyutu.Width + 2 * Dolgu;
        var sol = _kullanicininMi ? Width - genislik - 1 : 0;
        var alan = new Rectangle(sol, 0, genislik, Height - 1);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var yol = YuvarlakDikdortgen(alan, LogicalToDeviceUnits(10));
        using var dolguFircasi = new SolidBrush(_kullanicininMi ? Tema.Vurgu : Tema.BotBalonu);
        e.Graphics.FillPath(dolguFircasi, yol);
        if (!_kullanicininMi)
        {
            using var kalem = new Pen(Tema.Cizgi);
            e.Graphics.DrawPath(kalem, yol);
        }

        var yaziAlani = new Rectangle(sol + Dolgu, Dolgu, _yaziBoyutu.Width, _yaziBoyutu.Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, yaziAlani,
            _kullanicininMi ? Color.White : Tema.Yazi, YaziBicimi);
    }

    private void Kopyala()
    {
        if (Text.Length > 0)
            Clipboard.SetText(Text);
    }

    private static GraphicsPath YuvarlakDikdortgen(Rectangle alan, int yaricap)
    {
        var cap = yaricap * 2;
        var yol = new GraphicsPath();
        yol.AddArc(alan.Left, alan.Top, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap, alan.Top, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap, alan.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(alan.Left, alan.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            ContextMenuStrip?.Dispose();
        base.Dispose(disposing);
    }
}
