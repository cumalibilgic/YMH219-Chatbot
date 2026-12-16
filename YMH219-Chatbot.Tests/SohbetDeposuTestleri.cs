using Chatbot.Models;
using Chatbot.Services;
using Xunit;

namespace Chatbot.Tests;

public sealed class SohbetDeposuTestleri : IDisposable
{
    private readonly string _yol = Path.GetTempFileName();

    [Fact]
    public async Task KaydedilenSohbetAynenOkunur()
    {
        var mesajlar = new[]
        {
            Mesaj.Yeni(MesajRolu.Kullanici, "Çığ nedir?"),
            Mesaj.Yeni(MesajRolu.Asistan, "Kar kütlesinin\nkaymasıdır.")
        };

        await SohbetDeposu.KaydetAsync(_yol, mesajlar);

        Assert.Contains("Çığ nedir?", await File.ReadAllTextAsync(_yol));
        Assert.Equal(mesajlar, await SohbetDeposu.OkuAsync(_yol));
    }

    [Theory]
    [InlineData("bu json değil")]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("[{}]")]
    public async Task BozukDosyaAnlasilirHataVerir(string icerik)
    {
        await File.WriteAllTextAsync(_yol, icerik);
        await Assert.ThrowsAsync<ChatHatasi>(() => SohbetDeposu.OkuAsync(_yol));
    }

    public void Dispose() => File.Delete(_yol);
}
