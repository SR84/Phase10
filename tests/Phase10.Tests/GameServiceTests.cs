using Microsoft.Extensions.Logging.Abstractions;
using Phase10.Web.Spiel;

namespace Phase10.Tests;

public class GameServiceTests
{
    private class MemoryStorage : IGameStorage
    {
        public string? Json;
        public string? Load() => Json;
        public void Save(string json) => Json = json;
    }

    private static GameService Open(IGameStorage storage) => new(storage, NullLogger<GameService>.Instance);

    [Fact]
    public void Spielstand_uebersteht_einen_Neustart()
    {
        var storage = new MemoryStorage();
        var games = Open(storage);
        games.Update(g => g.AddPlayer("Jörg").AddPlayer("Ben").Start());
        var id = games.Current.Players[0].Id;
        games.Update(g => g.SetEntry(0, id, new ScoreEntry(true, 45)));

        var reopened = Open(storage).Current;

        Assert.Equal("Jörg", reopened.Players[0].Name);
        Assert.Equal("Jörg", reopened.Dealer!.Name);
        Assert.Equal(new ScoreEntry(true, 45), reopened.GetEntry(0, id));
        Assert.Equal(["Ben"], reopened.MissingPlayers().Select(p => p.Name));
    }

    [Fact]
    public void Regelverstoss_liefert_Meldung_und_aendert_nichts()
    {
        var storage = new MemoryStorage();
        var games = Open(storage);

        Assert.NotNull(games.Update(g => g.Start()));
        Assert.Same(Game.Empty, games.Current);
        Assert.Null(storage.Json);
    }

    [Fact]
    public void Kaputter_Spielstand_startet_leer()
    {
        Assert.Same(Game.Empty, Open(new MemoryStorage { Json = "{kaputt" }).Current);
    }
}
