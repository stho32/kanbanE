using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Schreibt die Änderungen eines Sammelaufrufs mengenweise in der Transaktion des Aufrufers (A00153): vier Blöcke — Stände, Labels, Beschreibungen, Verlauf —, je Block
// Anweisungen nur je Scheibe zu höchstens 1000 Zeilen, nie je Eintrag. Nichts davon ist festgeschrieben, bevor der Aufrufer die Transaktion abschließt; nach jedem Block
// kann ein Haken der Probe werfen. Der Verlauf trägt je Aufgabe dieselben Zeilen in derselben Folge wie Feldhistorie am Einzelweg.
internal sealed class Sammelschreiber(AufgabenRepository aufgaben, EreignisRepository ereignisse, Sammelhaken haken)
{
    public async Task SchreibeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, IReadOnlyList<Eintragsentscheidung> geaenderte, DateTimeOffset jetzt, CancellationToken ct)
    {
        var staende = geaenderte.Select(e => new Standschreibung(e.Eintrag.Aufgabe, e.Stand.Version, e.Aenderungen!)).ToList();
        await aufgaben.SchreibeStaendeAsync(tx, staende, benutzer.Id, jetzt, ct);
        await NachBlockAsync(1, ct);

        var labels = geaenderte.Where(e => e.Aenderungen!.Labels is not null).Select(e => (e.Eintrag.Aufgabe, e.Aenderungen!.Labels!.Neu)).ToList();
        if (labels.Count > 0)
        {
            await aufgaben.ErsetzeLabelsAsync(tx, labels, ct);
        }

        await NachBlockAsync(2, ct);

        var beschreibungen = geaenderte.Where(e => e.Aenderungen!.Beschreibung is not null).Select(e => (e.Eintrag.Aufgabe, e.Aenderungen!.Beschreibung!.Text)).ToList();
        if (beschreibungen.Count > 0)
        {
            await aufgaben.SchreibeBeschreibungenAsync(tx, beschreibungen, ct);
        }

        await NachBlockAsync(3, ct);

        await ereignisse.AufgabeFelderMengeAnhaengenAsync(tx, benutzer, Verlauf(geaenderte), jetzt, ct);
        await NachBlockAsync(4, ct);
    }

    // Je geändertem Feld eine Zeile in der Reihenfolge Titel, Klasse, Labels, Fälligkeit, Beschreibung — wie Feldhistorie.HaengeAnAsync.
    internal static List<Feldzeile> Verlauf(IEnumerable<Eintragsentscheidung> geaenderte)
    {
        var zeilen = new List<Feldzeile>();
        foreach (var entscheidung in geaenderte)
        {
            var aufgabe = entscheidung.Eintrag.Aufgabe;
            var aenderungen = entscheidung.Aenderungen!;
            if (aenderungen.Titel is { } titel)
            {
                zeilen.Add(new Feldzeile(aufgabe, "aufgabe.titel", titel.Alt, titel.Neu));
            }

            if (aenderungen.Klasse is { } klasse)
            {
                zeilen.Add(new Feldzeile(aufgabe, "aufgabe.klasse", Historienwerte.Klasse(klasse.Alt), Historienwerte.Klasse(klasse.Neu)));
            }

            if (aenderungen.Labels is { } labels)
            {
                zeilen.Add(new Feldzeile(aufgabe, "aufgabe.labels", Historienwerte.Labels(labels.Alt), Historienwerte.Labels(labels.Neu)));
            }

            if (aenderungen.Faellig is { } faellig)
            {
                zeilen.Add(new Feldzeile(aufgabe, "aufgabe.faellig", Historienwerte.Faelligkeit(faellig.Alt), Historienwerte.Faelligkeit(faellig.Neu)));
            }

            if (aenderungen.Beschreibung is { } beschreibung)
            {
                zeilen.Add(new Feldzeile(aufgabe, "aufgabe.beschreibung", null, beschreibung.Text));
            }
        }

        return zeilen;
    }

    private async Task NachBlockAsync(int block, CancellationToken ct)
    {
        if (haken.NachSchreibblock is { } nachBlock)
        {
            await nachBlock(block, ct);
        }
    }
}
