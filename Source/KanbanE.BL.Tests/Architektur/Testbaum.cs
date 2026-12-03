namespace KanbanE.BL.Tests.Architektur;

// Quelltextbaum im Temp-Ordner mit einem Projekt „Projekt“, damit die Heuristik von R6 ohne den echten Code geprobt werden kann.
internal sealed class Testbaum : IDisposable
{
    public const string Projekt = "Projekt";

    private readonly DirectoryInfo _wurzel;

    private Testbaum(DirectoryInfo wurzel)
    {
        _wurzel = wurzel;
    }

    public static Testbaum Anlegen()
    {
        return new Testbaum(Directory.CreateTempSubdirectory("kanbanE-Testbaum-"));
    }

    public Quelltext Quelle => Quelltext.Aus(_wurzel);

    public void Schreibe(string pfadImProjekt, string quelltext)
    {
        var pfad = Path.Combine(_wurzel.FullName, Projekt, pfadImProjekt);
        Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
        File.WriteAllText(pfad, quelltext);
    }

    public void Dispose()
    {
        _wurzel.Delete(recursive: true);
    }
}
