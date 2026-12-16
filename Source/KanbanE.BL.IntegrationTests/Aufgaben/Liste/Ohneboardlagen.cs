using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// Die Platzlagen der Wahrheitstabelle B der Angriffsmatrix I0128 (c0–c7′) und die fremden Aufgaben ohne Board, je mit der Menge der Benutzer, die sie sehen (Erwartung aus der
// Matrix, nicht aus dem Code gelesen). Wer nicht genannt ist, bekommt „gibt es nicht“.
internal sealed class Ohneboardlagen
{
    private Ohneboardlagen(Ohneboardwelt welt)
    {
        Welt = welt;
    }

    public Ohneboardwelt Welt { get; }

    public Dictionary<string, Guid> Aufgaben { get; } = [];

    // Lage → die Benutzer, die die Aufgabe sehen (Matrix B, Entscheidung Q1 = B).
    public static IReadOnlyDictionary<string, string[]> Sichtbar => new Dictionary<string, string[]>
    {
        ["O1"] = ["sa", "mi"],                  // c0: eigene Aufgabe ohne Board (Zuständige jb sieht nicht)
        ["O2"] = ["sa", "jb"],                  // fremde Aufgabe ohne Board
        ["O3"] = ["sa", "dr"],
        ["O4"] = ["sa", "mq"],                  // Identitätsfalle W1
        ["G1"] = ["sa", "mi"],                  // c1: nur gelöschtes Board, der Anleger hat dort noch ein Recht
        ["G2"] = ["sa"],                        // c1′: Recht vor dem Löschen entzogen (Q1 = B)
        ["G3"] = ["sa", "jb"],                  // Mitglied des gelöschten Boards ist nicht Anleger
        ["R1"] = [],                            // c2: nur archiviert — niemand, auch nicht der Superadmin
        ["R2"] = [],                            // c3: archiviert und gelöscht
        ["R3"] = ["sa", "mi"],                  // c3′: erst archiviert, dann gelöscht
        ["G4"] = ["sa", "mi", "jb", "ke"],      // c4: gelöschtes D und sichtbares E — ganz normal
        ["G5"] = ["sa", "dr"],                  // c5: gelöschtes D und aktives P, das der Anleger nicht sieht
        ["G6"] = ["sa", "mi", "jb", "ke"],      // c6: nur E, der Anleger ex hat dort das Recht verloren
        ["G7"] = ["sa", "mi"],                  // c7: zwei gelöschte, Recht auf einem
        ["G8"] = ["sa"],                        // c7′: zwei gelöschte, Recht auf keinem
        ["S1"] = ["sa", "mi", "jb", "ke"],      // gewöhnlich auf E
        ["SP"] = ["sa", "dr"]                   // gewöhnlich auf P
    };

    public static string[] OhneBoard => ["O1", "O2", "O3", "O4", "G1", "G2", "G3", "R3", "G7", "G8"];

    public static async Task<Ohneboardlagen> BaueAsync()
    {
        var welt = await Ohneboardwelt.AnlegenAsync();
        try
        {
            var lagen = new Ohneboardlagen(welt);
            await lagen.BaueLagenAsync();
            return lagen;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    private async Task BaueLagenAsync()
    {
        var w = Welt;
        Aufgaben["S1"] = await w.LegeAufgabeAnAsync(w.Mi, w.E, "S1");
        Aufgaben["SP"] = await w.LegeAufgabeAnAsync(w.Sa, w.P, "SP");

        Aufgaben["O1"] = await w.LegeAufgabeOhneBoardAnAsync(w.Mi, "O1", "jb");
        Aufgaben["O2"] = await w.LegeAufgabeOhneBoardAnAsync(w.Jb, "O2");
        Aufgaben["O3"] = await w.LegeAufgabeOhneBoardAnAsync(w.Dr, "O3");
        Aufgaben["O4"] = await w.LegeAufgabeOhneBoardAnAsync(w.Mq, "O4");

        var d1 = await w.LegeBoardAnAsync("Altakte 1");
        await w.GewaehreAsync(d1, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["G1"] = await w.LegeAufgabeAnAsync(w.Mi, d1, "G1");
        await w.LoescheBoardAsync(d1);

        var d2 = await w.LegeBoardAnAsync("Altakte 2");
        await w.GewaehreAsync(d2, w.Ex, Boardstufe.Bearbeiten);
        Aufgaben["G2"] = await w.LegeAufgabeAnAsync(w.Ex, d2, "G2");
        await w.EntziehAsync(d2, w.Ex);
        await w.LoescheBoardAsync(d2);

        var d3 = await w.LegeBoardAnAsync("Altakte 3");
        await w.GewaehreAsync(d3, w.Jb, Boardstufe.Bearbeiten);
        await w.GewaehreAsync(d3, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["G3"] = await w.LegeAufgabeAnAsync(w.Jb, d3, "G3");
        await w.LoescheBoardAsync(d3);

        var a1 = await w.LegeBoardAnAsync("Archiv 1");
        await w.GewaehreAsync(a1, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["R1"] = await w.LegeAufgabeAnAsync(w.Mi, a1, "R1");
        await w.ArchiviereBoardAsync(a1);

        var a2 = await w.LegeBoardAnAsync("Archiv 2");
        var d5 = await w.LegeBoardAnAsync("Altakte 5");
        await w.GewaehreAsync(a2, w.Mi, Boardstufe.Bearbeiten);
        await w.GewaehreAsync(d5, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["R2"] = await w.LegeAufgabeAnAsync(w.Mi, a2, "R2");
        await w.LegeAuchAufAsync(d5, Aufgaben["R2"]);
        await w.ArchiviereBoardAsync(a2);
        await w.LoescheBoardAsync(d5);

        var a3 = await w.LegeBoardAnAsync("Archiv 3");
        await w.GewaehreAsync(a3, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["R3"] = await w.LegeAufgabeAnAsync(w.Mi, a3, "R3");
        await w.ArchiviereBoardAsync(a3);
        await w.LoescheBoardAsync(a3);

        var d4 = await w.LegeBoardAnAsync("Altakte 4");
        await w.GewaehreAsync(d4, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["G4"] = await w.LegeAufgabeAnAsync(w.Mi, w.E, "G4");
        await w.LegeAuchAufAsync(d4, Aufgaben["G4"]);
        await w.LoescheBoardAsync(d4);

        var d6 = await w.LegeBoardAnAsync("Altakte 6");
        await w.GewaehreAsync(d6, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["G5"] = await w.LegeAufgabeAnAsync(w.Mi, d6, "G5");
        await w.LegeAuchAufAsync(w.P, Aufgaben["G5"]);
        await w.LoescheBoardAsync(d6);

        Aufgaben["G6"] = await w.LegeAufgabeAnAsync(w.Ex, w.E, "G6");

        var d7a = await w.LegeBoardAnAsync("Altakte 7a");
        var d7b = await w.LegeBoardAnAsync("Altakte 7b");
        await w.GewaehreAsync(d7b, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["G7"] = await w.LegeAufgabeAnAsync(w.Mi, d7b, "G7");
        await w.LegeAuchAufAsync(d7a, Aufgaben["G7"]);
        await w.LoescheBoardAsync(d7a);
        await w.LoescheBoardAsync(d7b);

        var d8a = await w.LegeBoardAnAsync("Altakte 8a");
        var d8b = await w.LegeBoardAnAsync("Altakte 8b");
        await w.GewaehreAsync(d8a, w.Mi, Boardstufe.Bearbeiten);
        Aufgaben["G8"] = await w.LegeAufgabeAnAsync(w.Mi, d8a, "G8");
        await w.LegeAuchAufAsync(d8b, Aufgaben["G8"]);
        await w.EntziehAsync(d8a, w.Mi);
        await w.LoescheBoardAsync(d8a);
        await w.LoescheBoardAsync(d8b);

        // zuletzt: ex verliert sein Recht auf E (G6 bleibt dort liegen)
        await w.EntziehAsync(w.E, w.Ex);
    }

    public bool SiehtErwartet(string lage, string benutzer) => Sichtbar[lage].Contains(benutzer);
}
