using System.Text;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal enum Ausweisart
{
    Keiner,
    Sitzung,
    Key
}

// Eine Provokation an einem Weg: die Rohanfrage mit eigener Marke, die nirgends in der Antwort vorkommen darf (I5).
internal sealed record Fehlerprobe(Fehlerweg Weg, string Art, string Methode, string Ziel, string? Rumpf, string? Inhaltstyp, Ausweisart Ausweis, string Marke)
{
    public const string Markenkopf = "X-Probe";

    public string Name => $"{Weg.Methode} {Weg.Muster} · {Art}";

    public IReadOnlyList<string> Zusatzkopfzeilen()
    {
        var zeilen = new List<string> { $"{Markenkopf}: {Marke}" };
        if (Inhaltstyp is not null)
        {
            zeilen.Add($"Content-Type: {Inhaltstyp}");
        }

        return zeilen;
    }

    public int Rumpflaenge => Rumpf is null ? 0 : Encoding.UTF8.GetByteCount(Rumpf);
}
