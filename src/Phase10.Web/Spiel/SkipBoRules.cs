namespace Phase10.Web.Spiel;

/// <summary>Die Originalregeln von Skip-Bo, soweit sie für das Zählen wichtig sind.</summary>
public static class SkipBoRules
{
    public const int MaxPlayers = 6;
    public const int TargetPoints = 500;
    public const int PointsForWin = 25;
    public const int PointsPerCard = 5;
    public const int HandSize = 5;

    /// <summary>Karten, die jeder in seinen Spielerstapel bekommt.</summary>
    public static int StockSize(int players) => players <= 4 ? 30 : 20;

    /// <summary>Punkte für den Rundensieger: Grundpunkte plus die Restkarten aller anderen.</summary>
    public static int WinnerPoints(int cardsLeftOfOthers) => PointsForWin + cardsLeftOfOthers * PointsPerCard;
}
