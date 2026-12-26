namespace Phase10.Web.Spiel;

public static class GameKinds
{
    public static string DisplayName(this GameKind kind) => kind == GameKind.SkipBo ? "Skip-Bo" : "Phase 10";
}
