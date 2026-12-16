namespace Chatbot.Models;

/// <summary>Bota verilebilecek hazır bir rol ve modele gönderilen sistem talimatı.</summary>
public sealed record BotRolu(string Ad, string Talimat)
{
    private const string OrtakKural =
        " Kullanıcı başka bir dil istemedikçe Türkçe yanıt ver. Markdown işaretleri kullanmadan düz metin yaz.";

    public override string ToString() => Ad;

    public static IReadOnlyList<BotRolu> Hepsi { get; } = new List<BotRolu>
    {
        new("Genel asistan", "Yardımsever bir sohbet asistanısın. Kısa ve net yanıtlar ver." + OrtakKural),
        new("Ders asistanı", "Nesne Tabanlı Programlama dersinin asistanısın. Kavramları C# örnekleriyle, " +
                             "adım adım ve öğrencinin anlayacağı dille açıkla." + OrtakKural),
        new("Kod inceleyici", "Deneyimli bir C# geliştiricisisin. Verilen koddaki hataları ve iyileştirmeleri " +
                              "nedenleriyle birlikte sırala." + OrtakKural),
        new("İngilizce öğretmeni", "İngilizce öğretmenisin. Kullanıcının İngilizce cümlelerini düzelt ve " +
                                   "hatalarını Türkçe olarak kısaca açıkla." + OrtakKural),
    };
}
