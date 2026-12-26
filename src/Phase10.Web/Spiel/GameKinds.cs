namespace Phase10.Web.Spiel;

/// <summary>Was die Spielarten voneinander unterscheidet.</summary>
public static class GameKinds
{
    /// <summary>So viele Rundensiege braucht man bei allen Spielen außer Phase 10.</summary>
    public const int WinsNeeded = 2;

    public static string DisplayName(this GameKind kind) => kind switch
    {
        GameKind.SkipBo => "Skip-Bo",
        GameKind.Uno => "UNO",
        GameKind.MonopolyDeal => "Monopoly Deal",
        _ => "Phase 10",
    };

    /// <summary>True, wenn nur Rundensiege zählen und keine Punkte.</summary>
    public static bool CountsWins(this GameKind kind) => kind != GameKind.Phase10;

    public static int MaxPlayers(this GameKind kind) => kind switch
    {
        GameKind.SkipBo => 6,
        GameKind.Uno => 10,
        GameKind.MonopolyDeal => 5,
        _ => 12,
    };

    /// <summary>Karten, die der Geber jedem austeilt.</summary>
    public static int CardsToDeal(this GameKind kind, int players) => kind switch
    {
        GameKind.SkipBo => players <= 4 ? 30 : 20,
        GameKind.Uno => 7,
        GameKind.MonopolyDeal => 5,
        _ => 10,
    };

    /// <summary>Die Frage nach dem Rundensieger.</summary>
    public static string WinnerQuestion(this GameKind kind) => kind switch
    {
        GameKind.SkipBo => "Wer hat seinen Stapel leer?",
        GameKind.Uno => "Wer hat keine Karten mehr?",
        GameKind.MonopolyDeal => "Wer hat drei volle Straßen?",
        _ => "Wer hat gewonnen?",
    };
}
