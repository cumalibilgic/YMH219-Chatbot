using System.Net;
using System.Text.Json;
using Chatbot.Models;
using Chatbot.Services;
using Xunit;

namespace Chatbot.Tests;

public class OllamaIstemcisiTestleri
{
    private sealed class SahteIsleyici : HttpMessageHandler
    {
        public required Func<HttpResponseMessage> Cevap { get; init; }
        public string GonderilenGovde { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            if (istek.Content is not null)
                GonderilenGovde = await istek.Content.ReadAsStringAsync(iptal);
            return Cevap();
        }
    }

    private static readonly Mesaj[] Soru = { Mesaj.Yeni(MesajRolu.Kullanici, "selam") };

    private static SahteIsleyici Isleyici(string govde, HttpStatusCode kod = HttpStatusCode.OK) =>
        new() { Cevap = () => new HttpResponseMessage(kod) { Content = new StringContent(govde) } };

    private static async Task<string> YanitAl(SahteIsleyici isleyici)
    {
        using var istemci = new OllamaIstemcisi(new HttpClient(isleyici));
        var yanit = "";
        await istemci.YanitAlAsync("m", Soru, parca => yanit += parca);
        return yanit;
    }

    [Fact]
    public async Task AkisParcalariBirlestirilirVeGovdeDogruHazirlanir()
    {
        var isleyici = Isleyici("""
            {"message":{"role":"assistant","content":"Mer"},"done":false}
            {"message":{"role":"assistant","content":"haba"},"done":false}
            {"message":{"role":"assistant","content":""},"done":true}
            """);

        Assert.Equal("Merhaba", await YanitAl(isleyici));

        using var govde = JsonDocument.Parse(isleyici.GonderilenGovde);
        Assert.Equal("m", govde.RootElement.GetProperty("model").GetString());
        var mesaj = govde.RootElement.GetProperty("messages")[0];
        Assert.Equal("user", mesaj.GetProperty("role").GetString());
        Assert.Equal("selam", mesaj.GetProperty("content").GetString());
    }

    [Fact]
    public async Task ServisKapaliysaAnlasilirHataVerir()
    {
        var isleyici = new SahteIsleyici { Cevap = () => throw new HttpRequestException("refused") };
        var hata = await Assert.ThrowsAsync<ChatHatasi>(() => YanitAl(isleyici));
        Assert.Contains("ulaşılamadı", hata.Message);
    }

    [Fact]
    public async Task ModelYoksaIndirmeKomutuOnerilir()
    {
        var hata = await Assert.ThrowsAsync<ChatHatasi>(() => YanitAl(Isleyici("{}", HttpStatusCode.NotFound)));
        Assert.Contains("ollama pull m", hata.Message);
    }

    [Theory]
    [InlineData("<html>")]
    [InlineData("""{"error":"bellek yetersiz"}""")]
    [InlineData("""{"message":{"content":"yarım"},"done":false}""")]
    public async Task BozukVeyaYarimYanitHataSayilir(string govde) =>
        await Assert.ThrowsAsync<ChatHatasi>(() => YanitAl(Isleyici(govde)));

    [Fact]
    public async Task ModelListesiOkunur()
    {
        using var istemci = new OllamaIstemcisi(new HttpClient(
            Isleyici("""{"models":[{"name":"qwen3:4b"},{"name":"gemma3:4b"}]}""")));
        Assert.Equal(new[] { "gemma3:4b", "qwen3:4b" }, await istemci.ModelleriGetirAsync());
    }
}
