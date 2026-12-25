using Phase10.Web.Spiel;

namespace Phase10.Tests;

public class PhaseRulesTests
{
    [Fact]
    public void Beispielkarten_passen_zur_Kartenzahl_jeder_Phase()
    {
        int[] expected = [6, 7, 8, 7, 8, 9, 8, 7, 7, 8];
        Assert.Equal(expected, PhaseRules.Phases.Select(p => p.Example.Sum(g => g.Count)));
        Assert.All(PhaseRules.Phases, p => Assert.All(p.Example.SelectMany(g => g), c => Assert.InRange(c.Value, 1, 12)));
    }
}
