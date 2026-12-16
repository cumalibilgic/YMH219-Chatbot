using Chatbot.Models;
using Chatbot.Services;

namespace Chatbot.Tests;

/// <summary>Gerçek model olmadan ChatServisi'ni denemek için kullanılan istemci.</summary>
internal sealed class SahteIstemci : ILlmIstemcisi
{
    public List<IReadOnlyList<Mesaj>> Istekler { get; } = new();

    public Func<Action<string>, CancellationToken, Task> Davranis { get; set; } =
        (parcaGeldi, _) => { parcaGeldi("tamam"); return Task.CompletedTask; };

    public Task<IReadOnlyList<string>> ModelleriGetirAsync(CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<string>>(new[] { "test" });

    public Task YanitAlAsync(string model, IReadOnlyList<Mesaj> mesajlar, Action<string> parcaGeldi,
        CancellationToken iptal = default)
    {
        Istekler.Add(mesajlar);
        return Davranis(parcaGeldi, iptal);
    }

    public void Dispose() { }
}
