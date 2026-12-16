using Chatbot.Models;
using Chatbot.Services;
using Xunit;

namespace Chatbot.Tests;

public class ChatServisiTestleri
{
    private readonly SahteIstemci _istemci = new();
    private readonly ChatServisi _servis;

    public ChatServisiTestleri() => _servis = new ChatServisi(_istemci) { Model = "test" };

    [Fact]
    public async Task OncekiMesajlarModeleTekrarGonderilir()
    {
        _servis.SistemTalimati = "Kısa yanıt ver.";
        await _servis.GonderAsync("Adım Ali");
        await _servis.GonderAsync("Adım ne?");

        Assert.Equal(new[] { "Kısa yanıt ver.", "Adım Ali", "tamam", "Adım ne?" },
            _istemci.Istekler[1].Select(m => m.Icerik));
        Assert.Equal(MesajRolu.Sistem, _istemci.Istekler[1][0].Rol);
    }

    [Fact]
    public async Task BaglamSinirlanirAmaGecmisKorunur()
    {
        for (var i = 0; i < 15; i++)
            await _servis.GonderAsync($"soru {i}");

        Assert.Equal(ChatServisi.BaglamSiniri, _istemci.Istekler[^1].Count);
        Assert.Equal("soru 14", _istemci.Istekler[^1][^1].Icerik);
        Assert.Equal(30, _servis.Gecmis.Count);
    }

    [Fact]
    public async Task HataOlursaSoruGecmistenCikarilir()
    {
        _istemci.Davranis = (_, _) => throw new ChatHatasi("servis kapalı");

        await Assert.ThrowsAsync<ChatHatasi>(() => _servis.GonderAsync("merhaba"));

        Assert.Empty(_servis.Gecmis);
        Assert.False(_servis.Mesgul);
    }

    [Fact]
    public async Task IptaldeGelenKisimSaklanir()
    {
        using var iptal = new CancellationTokenSource();
        _istemci.Davranis = (parcaGeldi, belirtec) =>
        {
            parcaGeldi("yarım");
            iptal.Cancel();
            belirtec.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        };

        var yanit = await _servis.GonderAsync("merhaba", iptal: iptal.Token);

        Assert.Equal("yarım", yanit!.Icerik);
        Assert.Equal(2, _servis.Gecmis.Count);
    }

    [Fact]
    public async Task YanitGelmedenIptalEdilirseNullDoner()
    {
        using var iptal = new CancellationTokenSource();
        iptal.Cancel();
        _istemci.Davranis = (_, belirtec) => Task.FromCanceled(belirtec);

        Assert.Null(await _servis.GonderAsync("merhaba", iptal: iptal.Token));
        Assert.Empty(_servis.Gecmis);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BosMesajReddedilir(string metin) =>
        await Assert.ThrowsAsync<ChatHatasi>(() => _servis.GonderAsync(metin));

    [Fact]
    public async Task GecmisTemizlenir()
    {
        await _servis.GonderAsync("merhaba");
        _servis.GecmisiTemizle();
        Assert.Empty(_servis.Gecmis);
    }
}
