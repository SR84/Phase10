using Microsoft.Extensions.Logging.Abstractions;
using Phase10.Web.Spiel;

namespace Phase10.Tests;

public class GameServiceTests
{
    private class MemoryStorage : IGameStorage
    {
        public readonly Dictionary<string, string> Values = [];
        public string? Load(string name) => Values.GetValueOrDefault(name);
        public void Save(string name, string value) => Values[name] = value;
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
        Assert.Empty(games.Current.Players);
        Assert.Empty(storage.Values);
    }

    [Fact]
    public void Kaputter_Spielstand_startet_leer()
    {
        Assert.Empty(Open(new MemoryStorage { Values = { ["spiel"] = "{kaputt" } }).Current.Players);
    }

    [Fact]
    public void Spielstand_von_vor_Skip_Bo_bleibt_lesbar()
    {
        const string id = "11111111-1111-1111-1111-111111111111", other = "22222222-2222-2222-2222-222222222222";
        var json = $$$"""
            {"Players":[{"Id":"{{{id}}}","Name":"Sebastian","Active":true},{"Id":"{{{other}}}","Name":"Patty","Active":true}],
             "Rounds":[{"DealerId":"{{{id}}}","Entries":{"{{{id}}}":{"PhaseDone":true,"Points":45}},"Closed":false}],"FirstDealerId":null}
            """;

        var game = Open(new MemoryStorage { Values = { ["spiel"] = json } }).Current;

        Assert.Equal(GameKind.Phase10, game.Kind);
        Assert.Equal(new ScoreEntry(true, 45), game.GetEntry(0, Guid.Parse(id)));
        Assert.Equal(["Patty"], game.MissingPlayers().Select(p => p.Name));
    }

    [Fact]
    public void Wechsel_der_Spielart_laesst_das_andere_Spiel_liegen()
    {
        var storage = new MemoryStorage();
        var games = Open(storage);
        games.Update(g => g.AddPlayer("Anna").AddPlayer("Ben").Start());
        var anna = games.Current.Players[0].Id;
        games.Update(g => g.SetEntry(0, anna, new ScoreEntry(true, 45)));

        Assert.Null(games.SwitchTo(GameKind.SkipBo));
        Assert.False(games.Current.IsStarted);
        Assert.Equal(["Anna", "Ben"], games.Current.Players.Select(p => p.Name));
        games.Update(g => g.Start());

        var reopened = Open(storage);
        Assert.Equal(GameKind.SkipBo, reopened.Current.Kind);
        Assert.True(reopened.Current.IsStarted);

        reopened.SwitchTo(GameKind.Phase10);
        Assert.Equal(45, reopened.Current.TotalPoints(anna));
        reopened.SwitchTo(GameKind.SkipBo);
        Assert.True(reopened.Current.IsStarted);
        reopened.SwitchTo(GameKind.Uno);
        Assert.False(reopened.Current.IsStarted);
        Assert.Equal(GameKind.Uno, Open(storage).Current.Kind);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(3, true)]
    public void Skip_Bo_Stand_mit_Punkten_wird_zu_Siegen(int wins, bool finished)
    {
        const string id = "11111111-1111-1111-1111-111111111111", other = "22222222-2222-2222-2222-222222222222";
        var won = $$$"""{"DealerId":"{{{id}}}","Entries":{"{{{id}}}":{"PhaseDone":false,"Points":75,"CardsLeft":0},"{{{other}}}":{"PhaseDone":false,"Points":0,"CardsLeft":10}},"Closed":true},""";
        var json = $$$"""
            {"Players":[{"Id":"{{{id}}}","Name":"Sebastian","Active":true},{"Id":"{{{other}}}","Name":"Patty","Active":true}],
             "Rounds":[{{{string.Concat(Enumerable.Repeat(won, wins))}}}{"DealerId":"{{{other}}}","Entries":{},"Closed":false}],"FirstDealerId":null,"Kind":"SkipBo"}
            """;

        var game = Open(new MemoryStorage { Values = { ["skipbo"] = json, ["spielart"] = "SkipBo" } }).Current;

        Assert.Equal(finished, game.IsFinished);
        Assert.Equal(Math.Min(2, wins), game.Wins(Guid.Parse(id)));
        Assert.Equal(0, game.Wins(Guid.Parse(other)));
    }
}
