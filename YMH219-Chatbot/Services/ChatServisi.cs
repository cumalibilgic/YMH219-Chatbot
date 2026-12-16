using System.Text;
using Chatbot.Models;

namespace Chatbot.Services;

/// <summary>
/// Sohbet mantığını kapsülleyen servis: konuşma geçmişini tutar, modele gönderilecek
/// bağlamı hazırlar ve başarısız isteklerde geçmişi tutarlı bırakır.
/// </summary>
public sealed class ChatServisi : IDisposable
{
    /// <summary>Modele gönderilen en fazla geçmiş mesaj sayısı. Daha eskiler yalnızca ekranda kalır.</summary>
    public const int BaglamSiniri = 20;

    private readonly ILlmIstemcisi _istemci;
    private readonly List<Mesaj> _gecmis = new();

    public ChatServisi(ILlmIstemcisi istemci) => _istemci = istemci;

    public IReadOnlyList<Mesaj> Gecmis => _gecmis;

    public string Model { get; set; } = "";

    public string SistemTalimati { get; set; } = "";

    public bool Mesgul { get; private set; }

    public Task<IReadOnlyList<string>> ModelleriGetirAsync(CancellationToken iptal = default) =>
        _istemci.ModelleriGetirAsync(iptal);

    /// <summary>
    /// Kullanıcı mesajını gönderir ve botun tam yanıtını döndürür.
    /// İptal edilirse o ana kadar gelen metin yanıt sayılır; hiç metin gelmediyse null döner.
    /// </summary>
    public async Task<Mesaj?> GonderAsync(string metin, Action<string>? parcaGeldi = null,
        CancellationToken iptal = default)
    {
        if (Mesgul)
            throw new ChatHatasi("Önceki yanıt henüz tamamlanmadı.");
        if (string.IsNullOrWhiteSpace(metin))
            throw new ChatHatasi("Lütfen bir mesaj yazın.");
        if (string.IsNullOrWhiteSpace(Model))
            throw new ChatHatasi("Önce bir model seçin.");

        Mesgul = true;
        var soru = Mesaj.Yeni(MesajRolu.Kullanici, metin.Trim());
        _gecmis.Add(soru);
        var yanit = new StringBuilder();

        try
        {
            await _istemci.YanitAlAsync(Model, BaglamHazirla(), parca =>
            {
                yanit.Append(parca);
                parcaGeldi?.Invoke(parca);
            }, iptal);

            if (string.IsNullOrWhiteSpace(yanit.ToString()))
                throw new ChatHatasi("Model boş bir yanıt döndürdü. Lütfen tekrar deneyin.");
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            if (string.IsNullOrWhiteSpace(yanit.ToString()))
            {
                _gecmis.Remove(soru);
                return null;
            }
        }
        catch
        {
            // Yanıtsız kalan soru geçmişte kalırsa sonraki isteklerin bağlamını bozar.
            _gecmis.Remove(soru);
            throw;
        }
        finally
        {
            Mesgul = false;
        }

        var cevap = Mesaj.Yeni(MesajRolu.Asistan, yanit.ToString().Trim());
        _gecmis.Add(cevap);
        return cevap;
    }

    public void GecmisiTemizle()
    {
        MesgulseReddet();
        _gecmis.Clear();
    }

    /// <summary>Daha önce kaydedilmiş bir konuşmayı geçerli konuşmanın yerine koyar.</summary>
    public void GecmisiYukle(IEnumerable<Mesaj> mesajlar)
    {
        MesgulseReddet();
        var yeni = mesajlar.Where(m => m.Rol != MesajRolu.Sistem).ToList();
        _gecmis.Clear();
        _gecmis.AddRange(yeni);
    }

    /// <summary>Sistem talimatını ve geçmişin son kısmını modele gönderilecek sıraya koyar.</summary>
    private List<Mesaj> BaglamHazirla()
    {
        var baglam = new List<Mesaj>();
        if (!string.IsNullOrWhiteSpace(SistemTalimati))
            baglam.Add(Mesaj.Yeni(MesajRolu.Sistem, SistemTalimati));
        baglam.AddRange(_gecmis.TakeLast(BaglamSiniri));
        return baglam;
    }

    private void MesgulseReddet()
    {
        if (Mesgul)
            throw new ChatHatasi("Yanıt beklenirken geçmiş değiştirilemez.");
    }

    public void Dispose() => _istemci.Dispose();
}
