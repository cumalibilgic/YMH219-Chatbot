using Chatbot.Models;

namespace Chatbot.Controls;

/// <summary>Mesaj balonlarını alt alta dizen, kaydırılabilir sohbet alanı.</summary>
public sealed class SohbetPaneli : FlowLayoutPanel
{
    public SohbetPaneli()
    {
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoScroll = true;
        DoubleBuffered = true;
        BackColor = Tema.SohbetArkaPlan;
        // Dikey iç boşluk kaydırma aralığına katılmadığı için boşluk balonların Margin değeriyle verilir.
        Padding = new Padding(18, 0, 18, 0);
    }

    private int SatirGenisligi =>
        Math.Max(200, Width - Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4);

    public MesajBalonu Ekle(MesajRolu rol, string metin)
    {
        var balon = new MesajBalonu(rol, metin) { Font = Font, Margin = new Padding(0, 10, 0, 6) };
        Controls.Add(balon);
        balon.GenisligeUydur(SatirGenisligi);
        ScrollControlIntoView(balon);
        return balon;
    }

    public void MetniGuncelle(MesajBalonu balon, string metin)
    {
        balon.Text = metin;
        balon.GenisligeUydur(SatirGenisligi);
        AltaKaydir();
    }

    public void Kaldir(MesajBalonu balon)
    {
        Controls.Remove(balon);
        balon.Dispose();
    }

    public void Temizle()
    {
        SuspendLayout();
        while (Controls.Count > 0)
            Controls[0].Dispose();
        ResumeLayout();
    }

    private void AltaKaydir()
    {
        PerformLayout(); // kaydırma aralığı balonun yeni boyutuna göre güncellensin
        AutoScrollPosition = new Point(0, DisplayRectangle.Height);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        SuspendLayout();
        foreach (var balon in Controls.OfType<MesajBalonu>())
            balon.GenisligeUydur(SatirGenisligi);
        ResumeLayout();
    }
}
