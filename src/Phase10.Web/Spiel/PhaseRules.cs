namespace Phase10.Web.Spiel;

/// <summary>Farbe einer Beispielkarte: 0 = Rot, 1 = Blau, 2 = Grün, 3 = Gelb.</summary>
public record ExampleCard(int Value, int Color);

public record Phase(int Number, string Description, IReadOnlyList<IReadOnlyList<ExampleCard>> Example);

public record CardKind(string Name, int Points);

/// <summary>Die Originalregeln von Phase 10: Phasen und Kartenwerte.</summary>
public static class PhaseRules
{
    public const int PhaseCount = 10;
    public const int HandSize = 10;

    /// <summary>Zehn Joker auf der Hand.</summary>
    public const int MaxPoints = 250;

    /// <summary>Zehn Karten zu je 5 Punkten: weniger geht ohne ausgelegte Phase nicht.</summary>
    public const int MinPointsWithoutPhase = 50;

    public static readonly IReadOnlyList<CardKind> CardKinds =
    [
        new("1 bis 9", 5),
        new("10 bis 12", 10),
        new("Aussetzer", 15),
        new("Joker", 25),
    ];

    public static readonly IReadOnlyList<Phase> Phases =
    [
        new(1, "Zwei Drillinge", [Set(3, 7), Set(3, 4)]),
        new(2, "Ein Drilling und eine Viererfolge", [Set(3, 9), Run(4, 3)]),
        new(3, "Ein Vierling und eine Viererfolge", [Set(4, 6), Run(4, 1)]),
        new(4, "Eine Siebenerfolge", [Run(7, 3)]),
        new(5, "Eine Achterfolge", [Run(8, 2)]),
        new(6, "Eine Neunerfolge", [Run(9, 1)]),
        new(7, "Zwei Vierlinge", [Set(4, 8), Set(4, 5)]),
        new(8, "Sieben Karten einer Farbe", [SameColor(1, 3, 4, 6, 8, 9, 12)]),
        new(9, "Ein Fünfling und ein Zwilling", [Set(5, 2), Set(2, 11)]),
        new(10, "Ein Fünfling und ein Drilling", [Set(5, 10), Set(3, 6)]),
    ];

    public static Phase Get(int number) => Phases[number - 1];

    private static ExampleCard[] Set(int count, int value) =>
        [.. Enumerable.Range(0, count).Select(i => new ExampleCard(value, i % 4))];

    private static ExampleCard[] Run(int count, int first) =>
        [.. Enumerable.Range(0, count).Select(i => new ExampleCard(first + i, i * 3 % 4))];

    private static ExampleCard[] SameColor(params int[] values) =>
        [.. values.Select(v => new ExampleCard(v, 1))];
}
