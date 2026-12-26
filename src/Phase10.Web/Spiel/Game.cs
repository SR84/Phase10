using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Phase10.Web.Spiel;

/// <summary>Verstoß gegen eine Spielregel. Die Meldung wird so in der Oberfläche angezeigt.</summary>
public class GameRuleException(string message) : Exception(message);

[JsonConverter(typeof(JsonStringEnumConverter<GameKind>))]
public enum GameKind { Phase10, SkipBo, Uno, MonopolyDeal }

/// <param name="Active">False, wenn jemand ausgestiegen ist. Die Runde wartet dann nicht auf ihn.</param>
public record Player(Guid Id, string Name, bool Active = true);

/// <param name="PhaseDone">Nur Phase 10: ob die Phase ausgelegt wurde.</param>
/// <param name="Points">
/// Bei Spielen mit Rundensiegen hat nur der Sieger mehr als 0. Das passt auch zu alten Skip-Bo-Ständen,
/// die noch echte Punkte enthalten.
/// </param>
public record ScoreEntry(bool PhaseDone, int Points);

/// <param name="DealerId">Wer in dieser Runde die Karten gibt.</param>
public record Round(Guid DealerId, ImmutableDictionary<Guid, ScoreEntry> Entries, bool Closed = false)
{
    public static Round DealtBy(Guid dealerId) => new(dealerId, ImmutableDictionary<Guid, ScoreEntry>.Empty);
}

/// <summary>
/// Unveränderlicher Spielstand: jede Änderung liefert einen neuen Stand. Phasen und Summen werden
/// immer aus den Runden berechnet, deshalb wirkt eine Korrektur in einer alten Runde automatisch
/// bis zum Schluss durch.
/// </summary>
/// <param name="Players">In Sitzreihenfolge, im Uhrzeigersinn. Danach wandert der Kartengeber.</param>
/// <param name="FirstDealerId">Gewählter Geber für die erste Runde, null = der erste Spieler.</param>
/// <param name="Kind">Fehlt in Spielständen aus der Zeit vor Skip-Bo, dann ist es Phase 10.</param>
public record Game(ImmutableList<Player> Players, ImmutableList<Round> Rounds, Guid? FirstDealerId = null, GameKind Kind = GameKind.Phase10)
{
    public const int MinPlayers = 2;
    public const int MaxNameLength = 20;

    public static readonly Game Empty = new([], []);

    public bool CountsWins => Kind.CountsWins();

    public int MaxPlayers => Kind.MaxPlayers();

    public bool IsStarted => Rounds.Count > 0;

    public bool IsFinished => IsStarted && Rounds[^1].Closed && Players.Any(ReachedGoal);

    /// <summary>Index der laufenden (letzten) Runde.</summary>
    public int CurrentRound => Rounds.Count - 1;

    /// <summary>Wer gerade die Karten gibt, vor dem Start: wer die erste Runde gibt.</summary>
    public Player? Dealer =>
        IsStarted ? FindPlayer(Rounds[^1].DealerId) : FindPlayer(FirstDealerId) ?? Players.FirstOrDefault();

    /// <summary>Wer anfängt: die Person links vom Geber.</summary>
    public Player? Starter => Dealer is { } dealer ? NextActive(dealer.Id) : null;

    public Player? FindPlayer(Guid? id) => Players.Find(p => p.Id == id);

    public ScoreEntry? GetEntry(int round, Guid playerId) =>
        round >= 0 && round < Rounds.Count ? Rounds[round].Entries.GetValueOrDefault(playerId) : null;

    /// <summary>Geschaffte Phasen in den ersten <paramref name="rounds"/> Runden (Standard: alle).</summary>
    public int CompletedPhases(Guid playerId, int? rounds = null) =>
        Math.Min(PhaseRules.PhaseCount, EntriesOf(playerId, rounds).Count(e => e.PhaseDone));

    public int TotalPoints(Guid playerId, int? rounds = null) => EntriesOf(playerId, rounds).Sum(e => e.Points);

    /// <summary>Die Phase, die der Spieler in der angegebenen Runde auslegen muss.</summary>
    public int PhaseInRound(Guid playerId, int round) =>
        Math.Min(PhaseRules.PhaseCount, CompletedPhases(playerId, round) + 1);

    /// <summary>Wer die Runde gewonnen hat, bei Spielen mit Rundensiegen.</summary>
    public Player? RoundWinner(int round) => Players.Find(p => GetEntry(round, p.Id) is { Points: > 0 });

    /// <summary>
    /// Runden bis zur Entscheidung. Weniger als gespielt, wenn nach einer Korrektur schon früher
    /// jemand genug Siege hatte. Was danach kam, zählt nicht mehr.
    /// </summary>
    public int RoundsToWin
    {
        get
        {
            for (var rounds = 1; rounds < Rounds.Count; rounds++)
                if (Players.Any(p => EntriesOf(p.Id, rounds).Count(e => e.Points > 0) >= GameKinds.WinsNeeded)) return rounds;
            return Rounds.Count;
        }
    }

    /// <summary>Gewonnene Runden, nie mehr als nötig.</summary>
    public int Wins(Guid playerId) => EntriesOf(playerId, RoundsToWin).Count(e => e.Points > 0);

    /// <summary>
    /// Platz nach den abgeschlossenen Runden. Phase 10: mehr Phasen zuerst, dann weniger Punkte. Sonst: mehr Siege.
    /// Die laufende Runde zählt nicht mit, solange noch Einträge fehlen.
    /// </summary>
    public int Place(Guid playerId)
    {
        if (CountsWins) return 1 + Players.Count(p => Wins(p.Id) > Wins(playerId));

        var closed = Rounds.Count(r => r.Closed);
        var phases = CompletedPhases(playerId, closed);
        var points = TotalPoints(playerId, closed);

        return 1 + Players.Count(p =>
        {
            var otherPhases = CompletedPhases(p.Id, closed);
            return otherPhases > phases || (otherPhases == phases && TotalPoints(p.Id, closed) < points);
        });
    }

    /// <summary>
    /// Phase 10: wer die letzte Phase geschafft hat, mit den wenigsten Punkten. Mehrere nur bei Punktgleichheit.
    /// Sonst: wer zuerst genug Runden gewonnen hat.
    /// </summary>
    public IReadOnlyList<Player> Winners()
    {
        if (!IsFinished) return [];
        var done = Players.Where(ReachedGoal).ToList();
        if (CountsWins) return done;
        var best = done.Min(p => TotalPoints(p.Id));
        return [.. done.Where(p => TotalPoints(p.Id) == best)];
    }

    /// <summary>Aktive Spieler, deren Eintrag in der laufenden Runde noch fehlt.</summary>
    public IReadOnlyList<Player> MissingPlayers() =>
        IsStarted && !Rounds[^1].Closed
            ? [.. Players.Where(p => p.Active && GetEntry(CurrentRound, p.Id) is null)]
            : [];

    /// <summary>Wer in der Runde mitgespielt hat. Solange nichts eingetragen ist: alle, die gerade dabei sind.</summary>
    public IReadOnlyList<Player> PlayersInRound(int round) =>
        [.. Players.Where(p => Rounds[round].Entries.IsEmpty ? p.Active : GetEntry(round, p.Id) is not null)];

    public bool CanCloseRound =>
        IsStarted && !Rounds[^1].Closed && !Rounds[^1].Entries.IsEmpty && MissingPlayers().Count == 0;

    public Game AddPlayer(string name)
    {
        name = string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (name.Length == 0) throw new GameRuleException("Bitte einen Namen eingeben.");
        if (name.Length > MaxNameLength) throw new GameRuleException($"Der Name darf höchstens {MaxNameLength} Zeichen haben.");
        if (IsFinished) throw new GameRuleException("Das Spiel ist schon zu Ende.");
        RequireSeat();
        if (Players.Any(p => string.Equals(p.Name, name, StringComparison.CurrentCultureIgnoreCase)))
            throw new GameRuleException($"{name} ist schon dabei. Bitte einen anderen Namen wählen.");

        return this with { Players = Players.Add(new Player(Guid.NewGuid(), name)) };
    }

    public Game RemovePlayer(Guid playerId)
    {
        if (IsStarted) throw new GameRuleException("Das Spiel läuft schon. Spieler können jetzt nur noch aussteigen.");
        return this with
        {
            Players = Players.RemoveAll(p => p.Id == playerId),
            FirstDealerId = FirstDealerId == playerId ? null : FirstDealerId,
        };
    }

    public Game SetActive(Guid playerId, bool active)
    {
        var player = RequirePlayer(playerId);
        if (player.Active == active) return this;
        if (!active && Players.Count(p => p.Active) <= MinPlayers)
            throw new GameRuleException($"Es müssen mindestens {MinPlayers} Spieler dabei bleiben.");
        if (active) RequireSeat();

        var game = this with { Players = Players.Replace(player, player with { Active = active }) };
        // Steigt der Geber mitten in der Runde aus, gibt der Nächste.
        return !active && Dealer == player && !IsFinished ? game.SetDealer(game.NextActive(playerId).Id) : game;
    }

    /// <summary>Verschiebt jemanden in der Sitzreihenfolge um einen Platz (-1 nach vorn, +1 nach hinten).</summary>
    public Game MovePlayer(Guid playerId, int offset)
    {
        var player = RequirePlayer(playerId);
        var target = Players.IndexOf(player) + offset;
        if (target < 0 || target >= Players.Count) return this;
        // Der Geber hängt an der Person: Umsortieren macht niemand anderen zum Geber.
        return this with
        {
            Players = Players.Remove(player).Insert(target, player),
            FirstDealerId = FirstDealerId ?? Dealer?.Id,
        };
    }

    /// <summary>Legt den Geber der laufenden (oder vor dem Start der ersten) Runde fest.</summary>
    public Game SetDealer(Guid playerId)
    {
        var player = RequirePlayer(playerId);
        if (!player.Active) throw new GameRuleException($"{player.Name} ist ausgestiegen und kann nicht geben.");
        return IsStarted
            ? this with { Rounds = Rounds.SetItem(CurrentRound, Rounds[^1] with { DealerId = playerId }) }
            : this with { FirstDealerId = playerId };
    }

    public Game Start()
    {
        if (IsStarted) return this;
        if (Players.Count < MinPlayers) throw new GameRuleException($"Zum Start braucht es mindestens {MinPlayers} Spieler.");
        if (Players.Count > MaxPlayers) throw new GameRuleException($"Mehr als {MaxPlayers} Spieler gehen nicht.");
        return this with { Rounds = [Round.DealtBy(Dealer!.Id)] };
    }

    public Game SetEntry(int round, Guid playerId, ScoreEntry entry)
    {
        RequirePlayer(playerId);
        RequireRound(round);
        if (entry.Points is < 0 or > PhaseRules.MaxPoints)
            throw new GameRuleException($"Es gehen nur 0 bis {PhaseRules.MaxPoints} Punkte.");
        if (entry.Points % 5 != 0)
            throw new GameRuleException("Die Punkte müssen durch 5 teilbar sein.");
        if (entry.Points == 0 && !entry.PhaseDone)
            throw new GameRuleException("0 Punkte gibt es nur, wenn die Phase ausgelegt ist.");

        return WithEntries(round, Rounds[round].Entries.SetItem(playerId, entry)).Normalize();
    }

    /// <summary>Spiele mit Rundensiegen: trägt den Sieger ein und schließt die Runde ab, oder korrigiert eine alte.</summary>
    public Game SetRoundWinner(int round, Guid winnerId)
    {
        RequireRound(round);
        var players = PlayersInRound(round);
        if (players.All(p => p.Id != winnerId)) throw new GameRuleException("Wer die Runde gewinnt, muss auch mitgespielt haben.");

        var entries = players.ToImmutableDictionary(p => p.Id, p => new ScoreEntry(false, p.Id == winnerId ? 1 : 0));
        return (this with { Rounds = Rounds.SetItem(round, Rounds[round] with { Entries = entries, Closed = true }) }).Normalize();
    }

    public Game ClearEntry(int round, Guid playerId)
    {
        RequireRound(round);
        if (Rounds[round].Closed) throw new GameRuleException("Die Runde ist schon abgeschlossen. Der Eintrag lässt sich nur noch ändern.");
        return WithEntries(round, Rounds[round].Entries.Remove(playerId));
    }

    /// <summary>Schließt die Runde ab und lässt den Geber weiterwandern. Ein versehentlicher Doppeltipp bewirkt nichts.</summary>
    public Game CloseRound(int round)
    {
        RequireRound(round);
        if (Rounds[round].Closed) return this;
        if (!CanCloseRound) throw new GameRuleException("Es fehlen noch Einträge.");
        return (this with { Rounds = Rounds.SetItem(round, Rounds[round] with { Closed = true }) }).Normalize();
    }

    /// <summary>Neues Spiel mit denselben Spielern. Der Geber wandert auch hier weiter.</summary>
    public Game Restart() =>
        Empty with
        {
            Kind = Kind,
            Players = [.. Players.Where(p => p.Active)],
            FirstDealerId = IsStarted ? NextActive(Rounds[^1].DealerId).Id : FirstDealerId,
        };

    /// <summary>
    /// Sorgt nach Abschluss oder Korrektur dafür, dass genau dann eine offene Runde existiert,
    /// wenn das Spiel weitergeht. Beim Laden wichtig für Skip-Bo-Stände von früher, als es bis 500 Punkte ging.
    /// </summary>
    internal Game Normalize()
    {
        if (!IsStarted) return this;
        if (Rounds[^1].Closed && !IsFinished) return this with { Rounds = Rounds.Add(Round.DealtBy(NextActive(Rounds[^1].DealerId).Id)) };

        if (!Rounds[^1].Closed && Rounds[^1].Entries.IsEmpty && Rounds.Count > 1)
        {
            var withoutLast = this with { Rounds = Rounds.RemoveAt(Rounds.Count - 1) };
            if (withoutLast.IsFinished) return withoutLast;
        }

        return this;
    }

    private Game WithEntries(int round, ImmutableDictionary<Guid, ScoreEntry> entries) =>
        this with { Rounds = Rounds.SetItem(round, Rounds[round] with { Entries = entries }) };

    private IEnumerable<ScoreEntry> EntriesOf(Guid playerId, int? rounds) =>
        Rounds.Take(rounds ?? Rounds.Count).Select(r => r.Entries.GetValueOrDefault(playerId)).OfType<ScoreEntry>();

    /// <summary>Der nächste aktive Spieler im Uhrzeigersinn.</summary>
    private Player NextActive(Guid playerId)
    {
        var start = Players.FindIndex(p => p.Id == playerId);
        return Enumerable.Range(1, Players.Count).Select(i => Players[(start + i) % Players.Count]).FirstOrDefault(p => p.Active)
            ?? Players[start];
    }

    private bool ReachedGoal(Player player) => CountsWins
        ? Wins(player.Id) >= GameKinds.WinsNeeded
        : CompletedPhases(player.Id) >= PhaseRules.PhaseCount;

    private void RequireSeat()
    {
        if (Players.Count(p => p.Active) >= MaxPlayers) throw new GameRuleException($"Mehr als {MaxPlayers} Spieler gehen nicht.");
    }

    private Player RequirePlayer(Guid id) =>
        FindPlayer(id) ?? throw new GameRuleException("Diesen Spieler gibt es nicht mehr.");

    private void RequireRound(int round)
    {
        if (round < 0 || round >= Rounds.Count) throw new GameRuleException("Diese Runde gibt es nicht mehr.");
    }
}
