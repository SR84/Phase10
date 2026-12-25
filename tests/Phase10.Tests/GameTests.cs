using Phase10.Web.Spiel;

namespace Phase10.Tests;

public class GameTests
{
    private static Game NewGame(params string[] names) =>
        names.Aggregate(Game.Empty, (game, name) => game.AddPlayer(name)).Start();

    private static Guid Id(Game game, string name) => game.Players.Single(p => p.Name == name).Id;

    /// <summary>Trägt eine ganze Runde ein und schließt sie ab.</summary>
    private static Game Play(Game game, params (string Name, bool Done, int Points)[] entries)
    {
        var round = game.CurrentRound;
        foreach (var (name, done, points) in entries)
            game = game.SetEntry(round, Id(game, name), new ScoreEntry(done, points));
        return game.CloseRound(round);
    }

    /// <summary>Neun Runden, in denen Anna und Ben jede Phase schaffen. Ben sammelt je 5 Punkte.</summary>
    private static Game BeforePhase10()
    {
        var game = NewGame("Anna", "Ben");
        for (var i = 0; i < 9; i++) game = Play(game, ("Anna", true, 0), ("Ben", true, 5));
        return game;
    }

    [Fact]
    public void Phase_steigt_nur_wenn_sie_ausgelegt_wurde()
    {
        var game = Play(NewGame("Anna", "Ben"), ("Anna", true, 0), ("Ben", false, 85));

        Assert.Equal(1, game.CurrentRound);
        Assert.Equal(2, game.PhaseInRound(Id(game, "Anna"), 1));
        Assert.Equal(1, game.PhaseInRound(Id(game, "Ben"), 1));
        Assert.Equal(85, game.TotalPoints(Id(game, "Ben")));
        Assert.Equal(1, game.Place(Id(game, "Anna")));
        Assert.Equal(2, game.Place(Id(game, "Ben")));
    }

    [Fact]
    public void Kartengeber_wandert_im_Uhrzeigersinn_und_der_Naechste_faengt_an()
    {
        var game = NewGame("Anna", "Ben", "Cora");
        var seen = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            seen.Add($"{game.Dealer!.Name}>{game.Starter!.Name}");
            game = Play(game, ("Anna", true, 0), ("Ben", false, 50), ("Cora", false, 50));
        }

        Assert.Equal(["Anna>Ben", "Ben>Cora", "Cora>Anna", "Anna>Ben"], seen);
    }

    [Fact]
    public void Ausgestiegene_geben_nicht_und_halten_die_Runde_nicht_auf()
    {
        var game = NewGame("Anna", "Ben", "Cora");
        game = game.SetActive(Id(game, "Ben"), false);
        Assert.Equal("Cora", game.Starter!.Name);

        game = Play(game, ("Anna", true, 0), ("Cora", false, 60));
        Assert.Equal("Cora", game.Dealer!.Name);

        game = game.SetActive(Id(game, "Ben"), true).SetActive(Id(game, "Cora"), false);
        Assert.Equal("Anna", game.Dealer!.Name);
        Assert.Equal("Ben", game.Starter!.Name);
        Assert.Throws<GameRuleException>(() => game.SetActive(Id(game, "Ben"), false));
    }

    [Fact]
    public void Geber_bleibt_beim_Umsortieren_dieselbe_Person()
    {
        var game = Game.Empty.AddPlayer("Anna").AddPlayer("Ben").AddPlayer("Cora");
        game = game.MovePlayer(Id(game, "Cora"), -1).MovePlayer(Id(game, "Cora"), -1);

        Assert.Equal(["Cora", "Anna", "Ben"], game.Players.Select(p => p.Name));
        Assert.Equal("Anna", game.Dealer!.Name);
        Assert.Equal("Ben", game.Starter!.Name);
        Assert.Equal("Ben", game.SetDealer(Id(game, "Ben")).Start().Dealer!.Name);
        Assert.Equal("Cora", game.RemovePlayer(Id(game, "Anna")).Dealer!.Name);
    }

    [Fact]
    public void Runde_laesst_sich_erst_mit_allen_Eintraegen_abschliessen()
    {
        var game = NewGame("Anna", "Ben");
        Assert.Throws<GameRuleException>(() => game.CloseRound(0));
        game = game.SetEntry(0, Id(game, "Anna"), new ScoreEntry(true, 0));
        Assert.Equal(["Ben"], game.MissingPlayers().Select(p => p.Name));
        Assert.Throws<GameRuleException>(() => game.CloseRound(0));

        game = game.SetEntry(0, Id(game, "Ben"), new ScoreEntry(true, 20)).CloseRound(0);
        Assert.Same(game, game.CloseRound(0));
    }

    [Theory]
    [InlineData(true, -5)]
    [InlineData(true, 7)]
    [InlineData(true, 255)]
    [InlineData(false, 0)]
    public void Unmoegliche_Punkte_werden_abgelehnt(bool done, int points)
    {
        var game = NewGame("Anna", "Ben");
        Assert.Throws<GameRuleException>(() => game.SetEntry(0, Id(game, "Anna"), new ScoreEntry(done, points)));
    }

    [Fact]
    public void Bei_mehreren_mit_Phase_10_gewinnt_wer_weniger_Punkte_hat()
    {
        var game = Play(BeforePhase10(), ("Anna", true, 50), ("Ben", true, 0));

        Assert.True(game.IsFinished);
        Assert.Equal(["Ben"], game.Winners().Select(p => p.Name)); // 45 gegen 50
        Assert.Equal(10, game.Rounds.Count);
    }

    [Fact]
    public void Wer_Phase_10_nicht_schafft_gewinnt_auch_mit_weniger_Punkten_nicht()
    {
        var game = Play(BeforePhase10(), ("Anna", false, 50), ("Ben", true, 45));

        Assert.Equal(["Ben"], game.Winners().Select(p => p.Name)); // 90 gegen 50
    }

    [Fact]
    public void Gleichstand_hat_mehrere_Sieger()
    {
        var game = Play(BeforePhase10(), ("Anna", true, 45), ("Ben", true, 0));

        Assert.Equal(["Anna", "Ben"], game.Winners().Select(p => p.Name));
    }

    [Fact]
    public void Korrektur_kann_das_Spiel_fortsetzen_und_wieder_beenden()
    {
        var game = Play(BeforePhase10(), ("Anna", true, 0), ("Ben", false, 50));
        Assert.True(game.IsFinished);

        game = game.SetEntry(3, Id(game, "Anna"), new ScoreEntry(false, 60));
        Assert.False(game.IsFinished);
        Assert.Equal(10, game.CurrentRound);
        Assert.Equal(10, game.PhaseInRound(Id(game, "Anna"), 10));

        game = game.SetEntry(3, Id(game, "Anna"), new ScoreEntry(true, 0));
        Assert.True(game.IsFinished);
        Assert.Equal(10, game.Rounds.Count);
    }

    [Fact]
    public void Neues_Spiel_behaelt_Spieler_und_laesst_den_Geber_weiterwandern()
    {
        var game = Play(NewGame("Anna", "Ben", "Cora"), ("Anna", true, 0), ("Ben", true, 5), ("Cora", true, 5)).Restart();

        Assert.False(game.IsStarted);
        Assert.Equal(3, game.Players.Count);
        Assert.Equal("Cora", game.Dealer!.Name);
    }

    [Fact]
    public void Namen_sind_eindeutig_und_nicht_leer()
    {
        var game = Game.Empty.AddPlayer("  Anna   Maria ");
        Assert.Equal("Anna Maria", game.Players[0].Name);
        Assert.Throws<GameRuleException>(() => game.AddPlayer("anna maria"));
        Assert.Throws<GameRuleException>(() => game.AddPlayer("   "));
    }
}
