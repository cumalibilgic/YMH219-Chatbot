namespace Chatbot.Services;

/// <summary>Sohbet sırasında oluşan ve mesajı doğrudan kullanıcıya gösterilebilecek hata.</summary>
public sealed class ChatHatasi : Exception
{
    public ChatHatasi(string mesaj, Exception? icHata = null) : base(mesaj, icHata) { }
}
