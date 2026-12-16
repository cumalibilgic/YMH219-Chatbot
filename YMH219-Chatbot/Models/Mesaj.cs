namespace Chatbot.Models;

/// <summary>Konuşmadaki tek bir mesaj. Oluşturulduktan sonra değiştirilemez.</summary>
public sealed record Mesaj(MesajRolu Rol, string Icerik, DateTime Zaman)
{
    public static Mesaj Yeni(MesajRolu rol, string icerik) => new(rol, icerik, DateTime.Now);
}
