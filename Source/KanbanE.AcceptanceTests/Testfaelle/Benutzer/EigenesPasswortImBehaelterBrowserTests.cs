using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Benutzer.EigenesPasswort;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

// Kreuzprodukt nach der Projektregel „Formular in einem flüchtigen Behälter“: Das Passwortformular hat eine
// eigene Seite, aber der Nutzer kann während der Anfrage das Kontomenü oder das Board-Popover öffnen. Jeder
// Ausgang × jeder Schließweg × jede sichtbare Rolle; ein neuer Weg oder Ausgang in den Enums ist hier rot,
// bis er gedeckt ist.
[TestFixture, Category("Akzeptanz")]
public class EigenesPasswortImBehaelterBrowserTests
{
    private const string Neues = "kanbane-neues-passwort-2026";

    public enum Sichtbar
    {
        Mi,
        Superadmin
    }

    [TestCaseSource(nameof(Faelle))]
    public async Task Wenn_ein_behaelter_waehrend_der_anfrage_offen_ist_dann_bleibt_der_fokus_und_der_ausgang_sichtbar_oder_angesagt(
        Sichtbar rolle, Behaelter behaelter, Behaelterweg weg, Passwortausgang ausgang)
    {
        var anmeldename = "mi";
        var altes = Alt;
        if (rolle == Sichtbar.Superadmin)
        {
            anmeldename = "superadmin";
            altes = SuperadminFestlegen.Beispielpasswort;
        }

        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.Boardumschalter.SetzeSchmalenViewportAsync();
        await seite.MeldeAnAsync(anmeldename, altes);
        await seite.OeffnePasswortaenderungAsync();
        var bisheriges = altes;
        if (ausgang == Passwortausgang.BisherigesFalsch)
        {
            bisheriges = Vertippt;
        }

        await seite.TippePasswoerterAsync(bisheriges, Neues, Neues);

        await seite.SendeUndOeffneDenBehaelterAsync(behaelter, weg, ausgang);

        await PruefeAusgangAsync(seite, behaelter, weg, ausgang, bisheriges);
        await PruefeGueltigesPasswortAsync(instanz, anmeldename, altes, ausgang);
    }

    private static async Task PruefeAusgangAsync(Anmeldeseite seite, Behaelter behaelter, Behaelterweg weg, Passwortausgang ausgang, string bisheriges)
    {
        if (ausgang == Passwortausgang.SitzungAbgelaufen)
        {
            await seite.PruefeAnmeldeseiteOhneKontoAsync();
            return;
        }

        var text = ausgang switch
        {
            Passwortausgang.Geaendert => "Passwort geändert. Andere Geräte wurden abgemeldet.",
            Passwortausgang.BisherigesFalsch => "Das bisherige Passwort stimmt nicht. Bitte prüfe es.",
            Passwortausgang.RegelverstossAmServer => "Das neue Passwort ist zu kurz. Verwende mindestens 12 Zeichen.",
            _ => "Die Passwortänderung hat nicht geklappt. Bitte erneut versuchen."
        };
        var stelle = ausgang switch
        {
            Passwortausgang.Geaendert => "#passwort-erfolg .meldung",
            Passwortausgang.BisherigesFalsch => "#passwort-bisheriges-fehler",
            Passwortausgang.RegelverstossAmServer => "#passwort-neues-fehler",
            _ => "#passwort-ausfall"
        };
        var fokusSollImKopfBleiben = FokusImKopfErwartet(behaelter, weg);
        Assert.That(seite.FokusLagImKopf, Is.EqualTo(fokusSollImKopfBleiben), "Fokus im Kopf, als der Ausgang eintraf");
        if (fokusSollImKopfBleiben)
        {
            await seite.PruefeFokusBleibtAmKopfAsync();
            await seite.PruefeAusgangAngesagtAsync(text);
        }
        else
        {
            await seite.PruefeFokusAufAsync(ausgang == Passwortausgang.Geaendert ? "#passwort-aendern-titel" : FokusstelleBeiFehler(ausgang));
        }

        await seite.SchliesseOffeneBehaelterAsync();
        await seite.PruefeAusgangNichtVerdecktAsync(stelle);
        if (ausgang != Passwortausgang.Geaendert)
        {
            await seite.PruefeEingabenOhneKontoAsync(bisheriges, Neues, Neues);
        }

        await seite.PruefeKontomenueFokuszieleAsync();
    }

    // Bleibt der Fokus nach dem Schließweg im Kopf (Menü, Popover, ihre Schaltflächen), darf der Ausgang ihn nicht holen;
    // nur der Klick ins Leere nimmt ihn aus dem Kopf, dann gehört er dem Ausgang.
    private static bool FokusImKopfErwartet(Behaelter behaelter, Behaelterweg weg)
    {
        return weg != Behaelterweg.KlickDaneben;
    }

    private static string FokusstelleBeiFehler(Passwortausgang ausgang)
    {
        return ausgang switch
        {
            Passwortausgang.BisherigesFalsch => "#passwort-bisheriges",
            Passwortausgang.RegelverstossAmServer => "#passwort-neues",
            _ => "#passwort-ausfall"
        };
    }

    private static async Task PruefeGueltigesPasswortAsync(AnmeldenUndAbmelden instanz, string anmeldename, string altes, Passwortausgang ausgang)
    {
        var mitAltem = await instanz.WennSichEinClientAnmeldetAsync(anmeldename, altes);
        var mitNeuem = await instanz.WennSichEinClientAnmeldetAsync(anmeldename, Neues);
        var erwartet = (Alt: 200, Neu: 401);
        if (ausgang == Passwortausgang.Geaendert)
        {
            erwartet = (Alt: 401, Neu: 200);
        }

        Assert.That((mitAltem.Status, mitNeuem.Status), Is.EqualTo(erwartet), "Anmeldung mit dem alten und mit dem neuen Passwort");
    }

    internal static IEnumerable<TestCaseData> Faelle()
    {
        foreach (var rolle in Enum.GetValues<Sichtbar>())
        {
            foreach (var behaelter in Enum.GetValues<Behaelter>())
            {
                foreach (var weg in Enum.GetValues<Behaelterweg>())
                {
                    foreach (var ausgang in Enum.GetValues<Passwortausgang>())
                    {
                        yield return new TestCaseData(rolle, behaelter, weg, ausgang).SetName($"Wenn_{rolle}_{behaelter}_{weg}_{ausgang}");
                    }
                }
            }
        }
    }
}
