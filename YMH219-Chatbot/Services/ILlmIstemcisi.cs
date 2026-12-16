using Chatbot.Models;

namespace Chatbot.Services;

/// <summary>
/// Bir dil modeli servisinin sunması gereken işlemler.
/// Başka bir servise (ör. bulut API) geçmek için bu arayüzü uygulayan yeni bir sınıf yazmak yeterlidir.
/// </summary>
public interface ILlmIstemcisi : IDisposable
{
    /// <summary>Serviste kullanılabilir modellerin adlarını getirir.</summary>
    Task<IReadOnlyList<string>> ModelleriGetirAsync(CancellationToken iptal = default);

    /// <summary>Mesajları modele gönderir; yanıtın her parçası geldikçe <paramref name="parcaGeldi"/> çağrılır.</summary>
    Task YanitAlAsync(string model, IReadOnlyList<Mesaj> mesajlar, Action<string> parcaGeldi,
        CancellationToken iptal = default);
}
