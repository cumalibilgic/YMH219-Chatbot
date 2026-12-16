# YMH219-Chatbot

Nesne Tabanlı Programlama (YMH 219) ek uygulama ödevi: **LLM ile Sohbet Botu**.
Bilgisayarda yerel çalışan bir büyük dil modeline [Ollama](https://ollama.com) üzerinden bağlanan, konuşma geçmişini tutarak bağlamı koruyan bir Windows Forms uygulamasıdır.

## Kullanılan Teknolojiler
- C# / .NET 8, Windows Forms
- `HttpClient` ile POST isteği, `async/await`, `System.Text.Json`
- **Model servisi: Ollama (yerel, ücretsiz).** API anahtarı gerekmez, bu yüzden depoda anahtar yoktur.
- Ana uygulamada ek NuGet paketi yoktur. Test projesi `xunit`, `xunit.runner.visualstudio` ve `Microsoft.NET.Test.Sdk` kullanır.

## Kurulum ve Çalıştırma
1. Ollama'yı [ollama.com/download](https://ollama.com/download) adresinden kurun.
2. Bir model indirin (yaklaşık 3,3 GB):
   ```powershell
   ollama pull gemma3:4b
   ```
3. Depoyu klonlayın:
   ```powershell
   git clone https://github.com/cumalibilgic/YMH219-Chatbot.git
   ```
4. `YMH219-Chatbot.sln` dosyasını Visual Studio ile açıp `F5` ile çalıştırın. Komut satırından:
   ```powershell
   dotnet run --project YMH219-Chatbot
   ```

Testler için: `dotnet test`

## Temel Özellikler
- Yanıt, model ürettikçe ekrana yazılır; istek sürerken arayüz donmaz ve **Durdur** ile kesilebilir
- Önceki mesajlar her istekte modele gönderilir, böylece bot bağlamı hatırlar
- Kurulu modeller arasından seçim
- Bota rol verme: genel asistan, ders asistanı, kod inceleyici, İngilizce öğretmeni
- Sohbeti JSON dosyasına kaydetme ve kaldığı yerden açma
- Geçmişi düğmeyle veya `/temizle` komutuyla silme
- Servis kapalıysa, model yoksa veya bağlantı koparsa anlaşılır hata mesajı; gönderilemeyen mesaj yazı kutusuna geri konur
- `Enter` gönderir, `Shift+Enter` alt satıra geçer; balona sağ tıklayınca metin kopyalanır

## Proje Yapısı
| Dosya | Görevi |
|---|---|
| `Services/ChatServisi.cs` | Sohbet mantığı: geçmiş, bağlam, iptal ve hata durumunda geçmişi tutarlı bırakma |
| `Services/ILlmIstemcisi.cs` | Model servisi arayüzü; başka bir servis bu arayüzle eklenebilir |
| `Services/OllamaIstemcisi.cs` | Ollama'ya HTTP isteği ve JSON çözümleme |
| `Services/SohbetDeposu.cs` | Sohbeti dosyaya yazma ve okuma |
| `Services/ChatHatasi.cs` | Kullanıcıya gösterilebilen hata türü |
| `Models/` | `Mesaj`, `MesajRolu`, `BotRolu` |
| `Controls/` | Mesaj balonu, sohbet paneli, renkler |
| `Forms/MainForm.cs` | Arayüz |
| `YMH219-Chatbot.Tests/` | Birim testleri |

## Ekran Görüntüleri
| Sohbet | Ollama çalışmıyorken |
|---|---|
| ![Sohbet](docs/ekran1-sohbet.png) | ![Hata](docs/ekran2-hata.png) |

Soldaki sohbet `gemma3:4b` modeliyle alınmıştır; bot, ilk mesajda söylenen adı ve konuyu son soruda hatırlar.

## Bilinen Sınırlamalar
- Modele en fazla son 20 mesaj gönderilir; daha eskiler ekranda kalır ama bot onları hatırlamaz.
- Yanıtlardaki Markdown biçimlendirmesi işlenmez, düz metin olarak gösterilir.
- Servis adresi sabittir: `http://localhost:11434`.
- İlk yanıt, model belleğe yüklendiği için bir dakikayı bulabilir; sonrakiler daha hızlıdır.
- Yanıt hızı ve kalitesi seçilen modele ve bilgisayarın donanımına bağlıdır.
- Uygulama eğitim amaçlıdır; model yanlış bilgi üretebilir.

## Öğrenci
**Cumali Bilgiç** — Öğrenci No: 250541008
