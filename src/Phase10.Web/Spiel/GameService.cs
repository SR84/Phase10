using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace Phase10.Web.Spiel;

/// <summary>Ablage für die Spielstände. Ein Abgleich zwischen mehreren Handys kann später hier ansetzen.</summary>
public interface IGameStorage
{
    string? Load(string name);
    void Save(string name, string value);
}

/// <summary>Speichert im Browser des Handys, funktioniert also auch ohne Netz.</summary>
public class BrowserGameStorage(IJSRuntime js) : IGameStorage
{
    private const string Prefix = "phase10:";
    private readonly IJSInProcessRuntime _js = (IJSInProcessRuntime)js;

    public string? Load(string name) => _js.Invoke<string?>("localStorage.getItem", Prefix + name);
    public void Save(string name, string value) => _js.InvokeVoid("localStorage.setItem", Prefix + name, value);
}

/// <summary>Hält das aktuelle Spiel und sichert jede Änderung sofort. Jede Spielart hat ihren eigenen Spielstand.</summary>
public class GameService
{
    private const string ActiveKind = "spielart";

    private readonly IGameStorage _storage;
    private readonly ILogger<GameService> _logger;

    public GameService(IGameStorage storage, ILogger<GameService> logger)
    {
        _storage = storage;
        _logger = logger;
        Current = Load(Enum.TryParse<GameKind>(storage.Load(ActiveKind), out var kind) ? kind : GameKind.Phase10);
    }

    public Game Current { get; private set; }

    public event Action? Changed;

    /// <summary>Führt eine Änderung aus. Liefert die Meldung, falls sie gegen eine Regel verstößt.</summary>
    public string? Update(Func<Game, Game> change)
    {
        try
        {
            var next = change(Current);
            Save(next);
            Current = next;
        }
        catch (GameRuleException ex)
        {
            return ex.Message;
        }
        catch (JSException)
        {
            return "Der Browser konnte den Spielstand nicht speichern. Ist der private Modus an oder der Speicher voll?";
        }

        Changed?.Invoke();
        return null;
    }

    /// <summary>
    /// Wechselt die Spielart. Das bisherige Spiel bleibt liegen und geht beim Zurückwechseln weiter.
    /// Läuft in der anderen Spielart noch nichts, kommen die Spieler mit.
    /// </summary>
    public string? SwitchTo(GameKind kind) =>
        kind == Current.Kind ? null : Update(current =>
        {
            var other = Load(kind);
            if (!other.IsStarted && !current.Players.IsEmpty) other = current.Restart() with { Kind = kind };
            _storage.Save(ActiveKind, kind.ToString());
            return other;
        });

    private void Save(Game game) => _storage.Save(NameOf(game.Kind), JsonSerializer.Serialize(game, GameJson.Default.Game));

    private Game Load(GameKind kind)
    {
        try
        {
            if (_storage.Load(NameOf(kind)) is { Length: > 0 } json && JsonSerializer.Deserialize(json, GameJson.Default.Game) is { } game)
            {
                game = game with { Kind = kind };
                return game.CountsWins ? game.Normalize() : game;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Der gespeicherte Spielstand ist nicht lesbar.");
        }

        return Game.Empty with { Kind = kind };
    }

    // "spiel" heißt so, weil es anfangs nur Phase 10 gab.
    private static string NameOf(GameKind kind) => kind == GameKind.Phase10 ? "spiel" : kind.ToString().ToLowerInvariant();
}

// Generierter Code statt Reflection, damit das Kürzen beim Veröffentlichen nichts Nötiges entfernt.
[JsonSourceGenerationOptions(IgnoreReadOnlyProperties = true)]
[JsonSerializable(typeof(Game))]
internal partial class GameJson : JsonSerializerContext;
