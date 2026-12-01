using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Notweg;

namespace KanbanE.Web.Start;

internal static class Notwegmeldung
{
    public static string Fuer(Notwegstatus status) => status switch
    {
        Notwegstatus.KeineEingabe => "Keine vollständige Eingabe. Zwei Zeilen mit dem neuen Passwort sind nötig.",
        Notwegstatus.EingabenVerschieden => "Die beiden Eingaben stimmen nicht überein.",
        Notwegstatus.PasswortZuKurz => $"Das Passwort muss mindestens {Passwortregel.MindestanzahlZeichen} Zeichen lang sein.",
        Notwegstatus.PasswortZuLang => $"Das Passwort darf höchstens {Passwortregel.HoechstanzahlZeichen} Zeichen lang sein.",
        Notwegstatus.ZeileZuLang => "Die Eingabezeile ist zu lang.",
        Notwegstatus.KeinSuperadmin => "Die Instanz hat noch keinen Superadmin; ihn legt die Einrichtung im Browser an.",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}
