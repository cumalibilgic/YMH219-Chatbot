using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Chatbot.Models;

namespace Chatbot.Services;

/// <summary>Konuşma geçmişini JSON dosyasına yazar ve geri okur.</summary>
public static class SohbetDeposu
{
    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        // Türkçe karakterlerin dosyada \u0131 gibi kaçışlarla yazılmasını önler.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task KaydetAsync(string yol, IReadOnlyList<Mesaj> mesajlar)
    {
        try
        {
            await File.WriteAllTextAsync(yol, JsonSerializer.Serialize(mesajlar, Secenekler));
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            throw new ChatHatasi("Dosya kaydedilemedi. Klasöre yazma izniniz olduğundan emin olun.", hata);
        }
    }

    public static async Task<IReadOnlyList<Mesaj>> OkuAsync(string yol)
    {
        try
        {
            var mesajlar = JsonSerializer.Deserialize<List<Mesaj>>(await File.ReadAllTextAsync(yol), Secenekler);
            if (mesajlar is null || mesajlar.Any(m => m is null || string.IsNullOrEmpty(m.Icerik)))
                throw new ChatHatasi("Dosya geçerli bir sohbet kaydı içermiyor.");
            return mesajlar;
        }
        catch (JsonException hata)
        {
            throw new ChatHatasi("Dosya geçerli bir sohbet kaydı değil.", hata);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            throw new ChatHatasi("Dosya okunamadı.", hata);
        }
    }
}
