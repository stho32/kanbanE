using System.Security.Cryptography;
using System.Text;

namespace KanbanE.Datenzugriff.Migrationen;

public sealed class MigrationenAusRessourcen
{
    private const string Ressourcenpraefix = "KanbanE.Datenzugriff.Migrationen.";

    public Migrationen Lesen()
    {
        var assembly = typeof(MigrationenAusRessourcen).Assembly;
        var migrationen = new List<Migration>();

        foreach (var ressourcenname in assembly.GetManifestResourceNames())
        {
            var istMigration = ressourcenname.StartsWith(Ressourcenpraefix, StringComparison.Ordinal)
                && ressourcenname.EndsWith(".sql", StringComparison.Ordinal);
            if (!istMigration)
            {
                continue;
            }

            migrationen.Add(LiesMigration(assembly, ressourcenname));
        }

        migrationen.Sort((links, rechts) => links.Nummer.CompareTo(rechts.Nummer));
        return new Migrationen(migrationen);
    }

    private static Migration LiesMigration(System.Reflection.Assembly assembly, string ressourcenname)
    {
        var dateiname = ressourcenname[Ressourcenpraefix.Length..];
        var nummer = int.Parse(dateiname[..4], System.Globalization.CultureInfo.InvariantCulture);

        using var strom = assembly.GetManifestResourceStream(ressourcenname);
        if (strom is null)
        {
            throw new InvalidOperationException($"Die eingebettete Migration {dateiname} fehlt.");
        }

        using var speicher = new MemoryStream();
        strom.CopyTo(speicher);
        var inhalt = speicher.ToArray();

        var sql = Encoding.UTF8.GetString(inhalt);
        var pruefsumme = Convert.ToHexString(SHA256.HashData(inhalt));
        return new Migration(nummer, dateiname, sql, pruefsumme);
    }
}
