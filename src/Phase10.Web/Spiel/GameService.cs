using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace Phase10.Web.Spiel;

/// <summary>Ablage für den Spielstand. Ein Abgleich zwischen mehreren Handys kann später hier ansetzen.</summary>
public interface IGameStorage
{
    string? Load();
    void Save(string json);
}

/// <summary>Speichert im Browser des Handys, funktioniert also auch ohne Netz.</summary>
public class BrowserGameStorage(IJSRuntime js) : IGameStorage
{
    private const string Key = "phase10:spiel";
    private readonly IJSInProcessRuntime _js = (IJSInProcessRuntime)js;

    public string? Load() => _js.Invoke<string?>("localStorage.getItem", Key);
    public void Save(string json) => _js.InvokeVoid("localStorage.setItem", Key, json);
}

/// <summary>Hält das aktuelle Spiel und sichert jede Änderung sofort.</summary>
public class GameService
{
    private readonly IGameStorage _storage;

    public GameService(IGameStorage storage, ILogger<GameService> logger)
    {
        _storage = storage;
        try
        {
            if (storage.Load() is { Length: > 0 } json)
                Current = JsonSerializer.Deserialize(json, GameJson.Default.Game) ?? Game.Empty;
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Der gespeicherte Spielstand ist nicht lesbar.");
        }
    }

    public Game Current { get; private set; } = Game.Empty;

    public event Action? Changed;

    /// <summary>Führt eine Änderung aus. Liefert die Meldung, falls sie gegen eine Regel verstößt.</summary>
    public string? Update(Func<Game, Game> change)
    {
        try
        {
            var next = change(Current);
            _storage.Save(JsonSerializer.Serialize(next, GameJson.Default.Game));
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
}

// Generierter Code statt Reflection, damit das Kürzen beim Veröffentlichen nichts Nötiges entfernt.
[JsonSourceGenerationOptions(IgnoreReadOnlyProperties = true)]
[JsonSerializable(typeof(Game))]
internal partial class GameJson : JsonSerializerContext;
