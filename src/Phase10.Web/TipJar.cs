namespace Phase10.Web;

/// <summary>Freiwilliges Trinkgeld, schaltet nichts frei.</summary>
public static class TipJar
{
    /// <summary>Adresse der Trinkgeld-Seite, z. B. bei PayPal oder Ko-fi. Solange sie leer ist, fehlt der Menüpunkt.</summary>
    public static string Url { get; } = "https://ko-fi.com/rauer";
}
