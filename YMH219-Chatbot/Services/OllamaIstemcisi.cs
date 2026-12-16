using System.Net;
using System.Text;
using System.Text.Json;
using Chatbot.Models;

namespace Chatbot.Services;

/// <summary>Bilgisayarda yerel çalışan Ollama servisiyle HTTP üzerinden konuşur.</summary>
public sealed class OllamaIstemcisi : ILlmIstemcisi
{
    public const string VarsayilanAdres = "http://localhost:11434";

    private readonly HttpClient _http;

    public OllamaIstemcisi(HttpClient? http = null)
    {
        // Modelin belleğe ilk yüklenmesi uzun sürebildiği için süre geniş tutuldu.
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        _http.BaseAddress ??= new Uri(VarsayilanAdres);
    }

    public async Task<IReadOnlyList<string>> ModelleriGetirAsync(CancellationToken iptal = default)
    {
        try
        {
            using var cevap = await _http.GetAsync("/api/tags", iptal);
            cevap.EnsureSuccessStatusCode();

            using var belge = JsonDocument.Parse(await cevap.Content.ReadAsStringAsync(iptal));
            return belge.RootElement.GetProperty("models").EnumerateArray()
                .Select(m => m.GetProperty("name").GetString() ?? "")
                .Where(ad => ad.Length > 0)
                .OrderBy(ad => ad)
                .ToList();
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            throw HatayaCevir(hata);
        }
    }

    public async Task YanitAlAsync(string model, IReadOnlyList<Mesaj> mesajlar, Action<string> parcaGeldi,
        CancellationToken iptal = default)
    {
        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
            {
                Content = new StringContent(GovdeHazirla(model, mesajlar), Encoding.UTF8, "application/json")
            };

            // ResponseHeadersRead: yanıtın tamamını beklemeden okumaya başlamayı sağlar.
            using var cevap = await _http.SendAsync(istek, HttpCompletionOption.ResponseHeadersRead, iptal);
            if (!cevap.IsSuccessStatusCode)
                throw DurumHatasi(cevap.StatusCode, model);

            await using var akis = await cevap.Content.ReadAsStreamAsync(iptal);
            using var okuyucu = new StreamReader(akis, Encoding.UTF8);

            // Ollama yanıtı satır satır gönderir; her satır ayrı bir JSON nesnesidir.
            while (await okuyucu.ReadLineAsync(iptal) is { } satir)
            {
                if (string.IsNullOrWhiteSpace(satir))
                    continue;

                var (metin, bitti) = SatirCozumle(satir);
                if (metin.Length > 0)
                    parcaGeldi(metin);
                if (bitti)
                    return;
            }

            throw new ChatHatasi("Yanıt tamamlanmadan bağlantı kesildi. Lütfen tekrar deneyin.");
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            throw HatayaCevir(hata);
        }
    }

    private static string GovdeHazirla(string model, IReadOnlyList<Mesaj> mesajlar) =>
        JsonSerializer.Serialize(new
        {
            model,
            stream = true,
            messages = mesajlar.Select(m => new { role = RolAdi(m.Rol), content = m.Icerik })
        });

    private static string RolAdi(MesajRolu rol) => rol switch
    {
        MesajRolu.Sistem => "system",
        MesajRolu.Asistan => "assistant",
        _ => "user"
    };

    private static (string Metin, bool Bitti) SatirCozumle(string satir)
    {
        using var belge = JsonDocument.Parse(satir);
        var kok = belge.RootElement;

        if (kok.TryGetProperty("error", out var hata))
            throw new ChatHatasi($"Model hata döndürdü: {hata}");

        var metin = kok.TryGetProperty("message", out var mesaj) && mesaj.TryGetProperty("content", out var icerik)
            ? icerik.GetString() ?? ""
            : "";
        var bitti = kok.TryGetProperty("done", out var durum) && durum.GetBoolean();
        return (metin, bitti);
    }

    private static ChatHatasi DurumHatasi(HttpStatusCode kod, string model) => kod == HttpStatusCode.NotFound
        ? new ChatHatasi($"\"{model}\" modeli bulunamadı. Terminalde \"ollama pull {model}\" komutuyla indirebilirsiniz.")
        : new ChatHatasi($"Ollama isteği işleyemedi (HTTP {(int)kod}).");

    /// <summary>Teknik hataları kullanıcının anlayabileceği bir açıklamaya dönüştürür.</summary>
    private static ChatHatasi HatayaCevir(Exception hata) => hata switch
    {
        ChatHatasi bilinen => bilinen,
        HttpRequestException { StatusCode: { } kod } => new ChatHatasi($"Ollama isteği işleyemedi (HTTP {(int)kod}).", hata),
        HttpRequestException => new ChatHatasi(
            "Ollama servisine ulaşılamadı. Ollama'nın kurulu ve çalışır durumda olduğundan emin olun.", hata),
        TaskCanceledException => new ChatHatasi("Model zamanında yanıt vermedi. Lütfen tekrar deneyin.", hata),
        IOException => new ChatHatasi("Yanıt alınırken bağlantı kesildi. Lütfen tekrar deneyin.", hata),
        JsonException or KeyNotFoundException or InvalidOperationException =>
            new ChatHatasi("Servisten beklenmeyen biçimde bir yanıt geldi.", hata),
        _ => new ChatHatasi($"Beklenmeyen bir hata oluştu: {hata.Message}", hata)
    };

    public void Dispose() => _http.Dispose();
}
