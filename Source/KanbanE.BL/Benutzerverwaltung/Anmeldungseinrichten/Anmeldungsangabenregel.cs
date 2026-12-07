using KanbanE.BL.Benutzer.Anlegen;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;

// Form der beiden Felder, der erste Fehler gewinnt: Anmeldename, dann Passwort. Beide Prüfungen sind die von „Benutzer anlegen“ (ein Ort).
public static class Anmeldungsangabenregel
{
    public static Anmeldungsangabenpruefung Pruefe(string anmeldename, string passwort)
    {
        var anmeldenameIstGueltig = Benutzerangabenregel.IstAnmeldenameGueltig(anmeldename);
        if (!anmeldenameIstGueltig)
        {
            return new Anmeldungsangabenpruefung(null, Benutzerangabenregel.AnmeldenameUngueltig);
        }

        var passwortfehler = Benutzerangabenregel.FehlercodeDesPassworts(passwort);
        if (passwortfehler is not null)
        {
            return new Anmeldungsangabenpruefung(null, passwortfehler);
        }

        return new Anmeldungsangabenpruefung(new Anmeldungsangaben(anmeldename, passwort), null);
    }
}
