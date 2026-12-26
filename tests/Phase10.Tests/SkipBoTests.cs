using Phase10.Web.Spiel;

namespace Phase10.Tests;

public class SkipBoTests
{
    private static Game NewGame(params string[] names) =>
        names.Aggregate(Game.Empty with { Kind = GameKind.SkipBo }, (game, name) => game.AddPlayer(name)).Start();

    private static Guid Id(Game game, string name) => game.Players.Single(p => p.Name == name).Id;

    private static Game Play(Game game, int round, string winner, params (string Name, int Cards)[] others) =>
        game.SetSkipBoRound(round, Id(game, winner), others.ToDictionary(o => Id(game, o.Name), o => o.Cards));

    [Fact]
    public void Sieger_bekommt_25_plus_5_je_Restkarte()
    {
        var game = Play(NewGame("Anna", "Ben", "Cora"), 0, "Anna", ("Ben", 8), ("Cora", 3));

        Assert.Equal(25 + 11 * 5, game.TotalPoints(Id(game, "Anna")));
        Assert.Equal(0, game.TotalPoints(Id(game, "Ben")));
        Assert.Equal(8, game.GetEntry(0, Id(game, "Ben"))!.CardsLeft);
        Assert.Equal([1, 2, 2], game.Players.Select(p => game.Place(p.Id)));
        Assert.Equal(1, game.CurrentRound);
        Assert.Equal("Ben", game.Dealer!.Name);
        Assert.Equal("Cora", game.Starter!.Name);
    }

    [Theory]
    [InlineData(2, 30)]
    [InlineData(4, 30)]
    [InlineData(5, 20)]
    [InlineData(6, 20)]
    public void Stapel_haengt_von_der_Spielerzahl_ab(int players, int cards) => Assert.Equal(cards, SkipBoRules.StockSize(players));

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void Unmoegliche_Restkarten_werden_abgelehnt(int cards) =>
        Assert.Throws<GameRuleException>(() => Play(NewGame("Anna", "Ben"), 0, "Anna", ("Ben", cards)));

    [Fact]
    public void Fehlende_Restkarten_werden_abgelehnt() =>
        Assert.Throws<GameRuleException>(() => Play(NewGame("Anna", "Ben", "Cora"), 0, "Anna", ("Ben", 5)));

    [Fact]
    public void Ab_500_Punkten_ist_Schluss_und_eine_Korrektur_setzt_fort()
    {
        var game = NewGame("Anna", "Ben");
        for (var i = 0; i < 2; i++) game = Play(game, i, "Anna", ("Ben", 30)); // 350
        game = Play(game, 2, "Anna", ("Ben", 24)); // 495
        Assert.False(game.IsFinished);

        game = Play(game, 2, "Anna", ("Ben", 25)); // 500
        Assert.True(game.IsFinished);
        Assert.Equal(3, game.Rounds.Count);
        Assert.Equal(["Anna"], game.Winners().Select(p => p.Name));

        game = Play(game, 2, "Ben", ("Anna", 1));
        Assert.False(game.IsFinished);
        Assert.Equal(4, game.Rounds.Count);
        Assert.Equal(350, game.TotalPoints(Id(game, "Anna")));
        Assert.Equal(30, game.TotalPoints(Id(game, "Ben")));
    }

    [Fact]
    public void Ausgestiegene_zaehlen_nur_in_ihren_Runden()
    {
        var game = Play(NewGame("Anna", "Ben", "Cora"), 0, "Anna", ("Ben", 4), ("Cora", 6));
        game = game.SetActive(Id(game, "Cora"), false);
        game = Play(game, 1, "Ben", ("Anna", 2));

        Assert.Equal(["Anna", "Ben"], game.PlayersInRound(1).Select(p => p.Name));
        game = Play(game, 0, "Cora", ("Anna", 1), ("Ben", 1));
        Assert.Equal(35, game.TotalPoints(Id(game, "Cora")));
        Assert.Equal(35, game.TotalPoints(Id(game, "Ben")));
    }

    [Fact]
    public void Mehr_als_sechs_gehen_nicht()
    {
        var game = NewGame("A", "B", "C", "D", "E", "F");

        Assert.Throws<GameRuleException>(() => game.AddPlayer("G"));
        game = game.SetActive(Id(game, "F"), false).AddPlayer("G");
        Assert.Throws<GameRuleException>(() => game.SetActive(Id(game, "F"), true));
    }

    [Fact]
    public void Neues_Spiel_bleibt_bei_Skip_Bo() =>
        Assert.Equal(GameKind.SkipBo, Play(NewGame("Anna", "Ben"), 0, "Anna", ("Ben", 5)).Restart().Kind);
}
