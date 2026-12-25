using Microsoft.AspNetCore.Components;
using Phase10.Web.Spiel;

namespace Phase10.Web.Components;

/// <summary>Basis für alles, was den Spielstand anzeigt: zeichnet sich bei jeder Änderung neu.</summary>
public abstract class GameComponent : ComponentBase, IDisposable
{
    [Inject] protected GameService Games { get; set; } = null!;

    protected Game Current => Games.Current;

    protected override void OnInitialized() => Games.Changed += StateHasChanged;

    public virtual void Dispose()
    {
        Games.Changed -= StateHasChanged;
        GC.SuppressFinalize(this);
    }
}
