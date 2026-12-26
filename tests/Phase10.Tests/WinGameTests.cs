using Phase10.Web.Spiel;

namespace Phase10.Tests;

/// <summary>Skip-Bo, UNO und Monopoly Deal: Wer zuerst zwei Runden gewinnt, gewinnt das Spiel.</summary>
public class WinGameTests
{
    private static Game NewGame(GameKind kind, params string[] names) =>
        names.Aggregate(Game.Empty with { Kind = kind }, (game, name) => game.AddPlayer(name)).Start();

    private static Guid Id(Game game, string name) => game.Players.Single(p => p.Name == name).Id;

    private static Game Play(Game game, params string[] winners) =>
        winners.Aggregate(game, (g, winner) => g.SetRoundWinner(g.CurrentRound, Id(g, winner)));

    private static int[] Wins(Game game) => [.. game.Players.Select(p => game.Wins(p.Id))];

    [Theory]
    [InlineData(GameKind.SkipBo)]
    [InlineData(GameKind.Uno)]
    [InlineData(GameKind.MonopolyDeal)]
    public void Zwei_Siege_gewinnen_das_Spiel(GameKind kind)
    {
        var game = Play(NewGame(kind, "Anna", "Ben", "Cora"), "Anna");
        Assert.Equal([1, 0, 0], Wins(game));
        Assert.Equal("Ben", game.Dealer!.Name);
        Assert.Equal("Cora", game.Starter!.Name);

        game = Play(game, "Ben", "Cora");
        Assert.False(game.IsFinished);
        Assert.Empty(game.Winners());

        game = Play(game, "Ben");
        Assert.True(game.IsFinished);
        Assert.Equal(4, game.Rounds.Count);
        Assert.Equal(["Ben"], game.Winners().Select(p => p.Name));
        Assert.Equal([2, 1, 2], game.Players.Select(p => game.Place(p.Id)));

        var next = game.Restart();
        Assert.Equal(kind, next.Kind);
        Assert.Equal("Ben", next.Dealer!.Name);
    }

    [Fact]
    public void Korrektur_setzt_ein_beendetes_Spiel_fort()
    {
        var game = Play(NewGame(GameKind.Uno, "Anna", "Ben"), "Anna", "Anna");
        Assert.True(game.IsFinished);

        game = game.SetRoundWinner(1, Id(game, "Ben"));
        Assert.False(game.IsFinished);
        Assert.Equal(2, game.CurrentRound);
        Assert.Equal([1, 1], Wins(game));
        Assert.Equal("Ben", game.RoundWinner(1)!.Name);
    }

    [Fact]
    public void Korrektur_beendet_ein_laufendes_Spiel()
    {
        var game = Play(NewGame(GameKind.Uno, "Anna", "Ben", "Cora"), "Anna", "Ben");

        game = game.SetRoundWinner(1, Id(game, "Anna"));
        Assert.True(game.IsFinished);
        Assert.Equal(2, game.Rounds.Count);
    }

    [Fact]
    public void Nach_einer_Korrektur_gewinnt_wer_zuerst_zwei_Siege_hatte()
    {
        var game = Play(NewGame(GameKind.Uno, "Anna", "Ben", "Cora"), "Anna", "Ben", "Cora", "Anna");

        game = game.SetRoundWinner(2, Id(game, "Ben"));
        Assert.Equal(["Ben"], game.Winners().Select(p => p.Name));
        Assert.Equal(3, game.RoundsToWin);
        Assert.Equal([1, 2, 0], Wins(game));
    }

    [Fact]
    public void Wer_nicht_mitgespielt_hat_kann_die_Runde_nicht_gewinnen()
    {
        var game = Play(NewGame(GameKind.SkipBo, "Anna", "Ben", "Cora"), "Anna");
        game = game.SetActive(Id(game, "Cora"), false);

        Assert.Throws<GameRuleException>(() => Play(game, "Cora"));
        game = Play(game, "Ben");
        Assert.Equal(["Anna", "Ben"], game.PlayersInRound(1).Select(p => p.Name));
        Assert.Equal([1, 0, 1], Wins(game.SetRoundWinner(0, Id(game, "Cora")).SetRoundWinner(1, Id(game, "Anna"))));
    }

    [Theory]
    [InlineData(GameKind.Phase10, 12)]
    [InlineData(GameKind.SkipBo, 6)]
    [InlineData(GameKind.Uno, 10)]
    [InlineData(GameKind.MonopolyDeal, 5)]
    public void Hoechstzahl_der_Spieler(GameKind kind, int max)
    {
        var game = NewGame(kind, [.. Enumerable.Range(1, max).Select(i => $"Spieler {i}")]);

        Assert.Throws<GameRuleException>(() => game.AddPlayer("Zu viel"));
        game = game.SetActive(game.Players[0].Id, false).AddPlayer("Passt");
        Assert.Throws<GameRuleException>(() => game.SetActive(game.Players[0].Id, true));
    }

    [Theory]
    [InlineData(GameKind.SkipBo, 4, 30)]
    [InlineData(GameKind.SkipBo, 5, 20)]
    [InlineData(GameKind.Uno, 10, 7)]
    [InlineData(GameKind.MonopolyDeal, 5, 5)]
    public void Karten_zum_Austeilen(GameKind kind, int players, int cards) => Assert.Equal(cards, kind.CardsToDeal(players));
}
