using Chatbot.Controls;
using Chatbot.Models;
using Chatbot.Services;

namespace Chatbot.Forms;

/// <summary>Ana pencere. Yalnızca arayüzle ilgilenir; sohbet mantığı <see cref="ChatServisi"/> içindedir.</summary>
public sealed class MainForm : Form
{
    private const string TemizleKomutu = "/temizle";
    private const string DosyaFiltresi = "Sohbet dosyası (*.sohbet.json)|*.sohbet.json|JSON (*.json)|*.json";

    private readonly ChatServisi _servis = new(new OllamaIstemcisi());
    private CancellationTokenSource? _iptal;

    private readonly ComboBox _modelCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly ComboBox _rolCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly Button _yenileBtn = new() { Text = "Modelleri yenile" };
    private readonly Button _kaydetBtn = new() { Text = "Sohbeti kaydet…" };
    private readonly Button _acBtn = new() { Text = "Kayıtlı sohbeti aç…" };
    private readonly Button _temizleBtn = new() { Text = "Geçmişi temizle" };
    private readonly SohbetPaneli _sohbet = new() { Dock = DockStyle.Fill };
    private readonly TextBox _girdi = new()
    {
        Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical,
        PlaceholderText = "Mesajınızı yazın…", AccessibleName = "Mesaj"
    };
    private readonly Button _gonderBtn = new() { Text = "Gönder", Dock = DockStyle.Fill };
    private readonly Label _durum = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };

    public MainForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "YMH219 Sohbet Botu";
        Font = new Font("Segoe UI", 10f);
        ForeColor = Tema.Yazi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1000, 660);
        MinimumSize = new Size(760, 520);

        Controls.Add(SohbetAlaniniKur());
        Controls.Add(YanPaneliKur());
        ResumeLayout();

        _rolCombo.Items.AddRange(BotRolu.Hepsi.ToArray<object>());
        _rolCombo.SelectedIndex = 0;

        _gonderBtn.Click += async (_, _) => await GonderVeyaDurdurAsync();
        _yenileBtn.Click += async (_, _) => await ModelleriYukleAsync();
        _kaydetBtn.Click += async (_, _) => await KaydetAsync();
        _acBtn.Click += async (_, _) => await AcAsync();
        _temizleBtn.Click += (_, _) => GecmisiTemizle(onaySor: true);
        _girdi.KeyDown += GirdiTusuBasildi;
        Shown += async (_, _) =>
        {
            _girdi.Focus();
            await ModelleriYukleAsync();
        };
        FormClosing += (_, _) => _iptal?.Cancel();
        FormClosed += (_, _) => _servis.Dispose();
    }

    private Control YanPaneliKur()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Left, Width = 240, Padding = new Padding(16), BackColor = Tema.YanPanel, ColumnCount = 1
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.Controls.Add(Etiket("Model"));
        panel.Controls.Add(_modelCombo);
        panel.Controls.Add(YanButon(_yenileBtn));
        panel.Controls.Add(Etiket("Botun rolü"));
        panel.Controls.Add(_rolCombo);
        panel.Controls.Add(Etiket("Sohbet"));
        panel.Controls.Add(YanButon(_kaydetBtn));
        panel.Controls.Add(YanButon(_acBtn));
        panel.Controls.Add(YanButon(_temizleBtn));
        panel.Controls.Add(new Label()); // kalan boşluğu doldurur
        return panel;
    }

    private Control SohbetAlaniniKur()
    {
        var alan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White };
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        alan.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        alan.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

        var giris = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(14, 10, 14, 4) };
        giris.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        giris.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        giris.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _gonderBtn.FlatStyle = FlatStyle.Flat;
        _gonderBtn.FlatAppearance.BorderSize = 0;
        _gonderBtn.BackColor = Tema.Vurgu;
        _gonderBtn.ForeColor = Color.White;
        giris.Controls.Add(_girdi, 0, 0);
        giris.Controls.Add(_gonderBtn, 1, 0);

        _sohbet.Margin = Padding.Empty;
        _durum.Padding = new Padding(14, 0, 14, 4);
        alan.Controls.Add(_sohbet, 0, 0);
        alan.Controls.Add(giris, 0, 1);
        alan.Controls.Add(_durum, 0, 2);
        return alan;
    }

    private static Label Etiket(string metin) =>
        new() { Text = metin, AutoSize = true, ForeColor = Tema.SolukYazi, Margin = new Padding(0, 8, 0, 2) };

    private static Button YanButon(Button buton)
    {
        buton.Dock = DockStyle.Top;
        buton.Height = 34;
        buton.FlatStyle = FlatStyle.Flat;
        buton.FlatAppearance.BorderColor = Tema.Cizgi;
        buton.BackColor = Color.White;
        buton.Margin = new Padding(3, 4, 3, 4);
        return buton;
    }

    private async void GirdiTusuBasildi(object? sender, KeyEventArgs e)
    {
        // Enter gönderir, Shift+Enter alt satıra geçer.
        if (e.KeyCode != Keys.Enter || e.Shift)
            return;
        e.SuppressKeyPress = true;
        if (!_servis.Mesgul)
            await GonderVeyaDurdurAsync();
    }

    private async Task ModelleriYukleAsync()
    {
        _yenileBtn.Enabled = false;
        DurumYaz("Modeller alınıyor…");
        try
        {
            var modeller = await _servis.ModelleriGetirAsync();
            var onceki = _modelCombo.SelectedItem as string;
            _modelCombo.Items.Clear();
            _modelCombo.Items.AddRange(modeller.ToArray<object>());

            if (modeller.Count == 0)
            {
                DurumYaz("Kurulu model yok. Terminalde \"ollama pull gemma3:4b\" komutunu çalıştırıp listeyi yenileyin.", hata: true);
                return;
            }
            _modelCombo.SelectedItem = onceki;
            if (_modelCombo.SelectedIndex < 0)
                _modelCombo.SelectedIndex = 0;
            DurumYaz("Hazır. Enter ile gönderin, Shift+Enter ile alt satıra geçin.");
        }
        catch (ChatHatasi hata)
        {
            DurumYaz(hata.Message, hata: true);
        }
        finally
        {
            _yenileBtn.Enabled = true;
        }
    }

    private async Task GonderVeyaDurdurAsync()
    {
        if (_servis.Mesgul)
        {
            _iptal?.Cancel();
            return;
        }

        var metin = _girdi.Text.Trim();
        if (metin.Length == 0)
        {
            DurumYaz("Lütfen bir mesaj yazın.", hata: true);
            return;
        }

        if (metin.Equals(TemizleKomutu, StringComparison.OrdinalIgnoreCase))
        {
            _girdi.Clear();
            GecmisiTemizle(onaySor: false);
            return;
        }

        _servis.Model = _modelCombo.SelectedItem as string ?? "";
        _servis.SistemTalimati = (_rolCombo.SelectedItem as BotRolu)?.Talimat ?? "";
        using var iptal = _iptal = new CancellationTokenSource();
        var soruBalonu = _sohbet.Ekle(MesajRolu.Kullanici, metin);
        var yanitBalonu = _sohbet.Ekle(MesajRolu.Asistan, "…");
        var gelen = "";
        _girdi.Clear();
        MesgulGoster(true);
        DurumYaz("Yanıt bekleniyor… Model ilk kez yükleniyorsa bu bir dakikayı bulabilir.");

        try
        {
            var yanit = await _servis.GonderAsync(metin, parca =>
            {
                gelen += parca;
                _sohbet.MetniGuncelle(yanitBalonu, gelen);
            }, iptal.Token);

            if (IsDisposed)
                return;
            if (yanit is null)
            {
                GeriAl();
                DurumYaz("İstek durduruldu.");
            }
            else
            {
                _sohbet.MetniGuncelle(yanitBalonu, yanit.Icerik);
                DurumYaz(iptal.IsCancellationRequested ? "Yanıt durduruldu." : "Yanıt tamamlandı.");
            }
        }
        catch (ChatHatasi hata)
        {
            GeriAl();
            DurumYaz(hata.Message, hata: true);
        }
        finally
        {
            _iptal = null;
            if (!IsDisposed)
                MesgulGoster(false);
        }

        // Yanıtsız kalan mesajı ekrandan kaldırır, kullanıcı yeniden yazmasın diye kutuya geri koyar.
        void GeriAl()
        {
            _sohbet.Kaldir(yanitBalonu);
            _sohbet.Kaldir(soruBalonu);
            if (_girdi.TextLength == 0)
                _girdi.Text = metin;
        }
    }

    private void GecmisiTemizle(bool onaySor)
    {
        if (_servis.Gecmis.Count == 0)
        {
            DurumYaz("Temizlenecek mesaj yok.");
            return;
        }
        if (onaySor && MessageBox.Show(this, "Konuşmadaki tüm mesajlar silinsin mi?", "Geçmişi temizle",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        _servis.GecmisiTemizle();
        _sohbet.Temizle();
        DurumYaz("Geçmiş temizlendi. Bot önceki mesajları artık hatırlamıyor.");
    }

    private async Task KaydetAsync()
    {
        if (_servis.Gecmis.Count == 0)
        {
            DurumYaz("Kaydedilecek mesaj yok.");
            return;
        }

        using var pencere = new SaveFileDialog
        {
            Filter = DosyaFiltresi, FileName = $"sohbet-{DateTime.Now:yyyy-MM-dd-HHmm}.sohbet.json"
        };
        if (pencere.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            await SohbetDeposu.KaydetAsync(pencere.FileName, _servis.Gecmis);
            DurumYaz($"Sohbet kaydedildi: {Path.GetFileName(pencere.FileName)}");
        }
        catch (ChatHatasi hata)
        {
            DurumYaz(hata.Message, hata: true);
        }
    }

    private async Task AcAsync()
    {
        using var pencere = new OpenFileDialog { Filter = DosyaFiltresi };
        if (pencere.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _servis.GecmisiYukle(await SohbetDeposu.OkuAsync(pencere.FileName));
            _sohbet.Temizle();
            foreach (var mesaj in _servis.Gecmis)
                _sohbet.Ekle(mesaj.Rol, mesaj.Icerik);
            DurumYaz($"{_servis.Gecmis.Count} mesaj yüklendi. Kaldığınız yerden devam edebilirsiniz.");
        }
        catch (ChatHatasi hata)
        {
            DurumYaz(hata.Message, hata: true);
        }
    }

    private void MesgulGoster(bool mesgul)
    {
        _gonderBtn.Text = mesgul ? "Durdur" : "Gönder";
        _gonderBtn.BackColor = mesgul ? Tema.Hata : Tema.Vurgu;
        _modelCombo.Enabled = !mesgul;
        _rolCombo.Enabled = !mesgul;
        _temizleBtn.Enabled = !mesgul;
        _kaydetBtn.Enabled = !mesgul;
        _acBtn.Enabled = !mesgul;
        _yenileBtn.Enabled = !mesgul;
        if (!mesgul)
            _girdi.Focus();
    }

    private void DurumYaz(string metin, bool hata = false)
    {
        _durum.Text = metin;
        _durum.ForeColor = hata ? Tema.Hata : Tema.SolukYazi;
    }
}
