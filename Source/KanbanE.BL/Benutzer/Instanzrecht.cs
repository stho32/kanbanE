namespace KanbanE.BL.Benutzer;

public static class Instanzrecht
{
    public static bool DarfAblageFestlegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;

    public static bool DarfBenutzerVerwalten(AngemeldeterBenutzer benutzer)
    {
        return benutzer.IstSuperadmin;
    }

    public static bool DarfSignalePflegen(AngemeldeterBenutzer benutzer) =>
        benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    // Die Folgen eines Kürzelwechsels zählen über alle Boards; nur der Superadmin mit Sitzung sieht sie (R00052, PO #202).
    public static bool DarfKuerzelAendern(AngemeldeterBenutzer benutzer) =>
        benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    // Stilllegen und Zurückholen: nur mit Sitzung, nie mit einem Key, auch nicht mit dem des Superadmins (R00054, bis I0031 anders entscheidet).
    public static bool DarfPersonenzustandAendern(AngemeldeterBenutzer benutzer) => benutzer.Zugang == Zugangsart.Sitzung;

    // Einen abgebildeten Menschen legt nur der Superadmin mit Sitzung still (R00054); die Oberfläche fragt es über GET /api/wer.
    public static bool DarfMenschenStilllegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    // Anmeldename, Zustand der Anmeldung, Anlegedatum und das Merkmal Superadmin sieht nur der Superadmin mit Sitzung, nie ein Key, auch nicht der des Superadmins:
    // GET /api/personen ist Key-fähig, die Rolle allein genügt hier also nicht (R00093, ADR-0057, Angriffsmatrix I0233 E1/E4).
    // Ein unbekannter Zugang gilt als Nein; es gibt keinen Zweig, der auf die Sitzung fällt. Wer die Frage stellt, wertet sie einmal je Aufruf aus
    // und nutzt den Wert für Feld, Suche und Abfrage der Anmeldungen gemeinsam.
    public static bool DarfAnmeldungenSehen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    // Eine Anmeldung für einen abgebildeten Menschen richtet nur der Superadmin mit Sitzung ein, nie ein Key, auch nicht der des Superadmins
    // (R00059, Angriffsmatrix I0206 A3). GET /api/wer meldet dasselbe Prädikat als darfBenutzerVerwalten: die Oberfläche bietet nichts an,
    // was der Weg mit 403 abweist. Der Server entscheidet bei jedem Aufruf neu; die Anzeige ist keine Kontrolle.
    public static bool DarfAnmeldungEinrichten(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    public static bool DarfKlassenvorgabePflegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;

    public static bool DarfAnwendungsregisterPflegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;

    // Remotes und Zuordnungen bestimmen, woher Agenten klonen: nur der Superadmin mit Sitzung, nie ein Key, auch nicht der des Superadmins
    // (ADR-0050, Angriffsmatrix I0202 A1). Die Wege tragen kein .AuchMitKey(); diese Frage ist das zweite Schloss.
    public static bool DarfRemotesPflegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    // Die Vorgabe „Transkripte erfassen“ gilt für die ganze Instanz: nur der Superadmin mit Sitzung setzt sie, nie ein Key, auch nicht der des Superadmins
    // (R00098, ADR-0059). Der Weg trägt kein .AuchMitKey(); diese Frage ist das zweite Schloss.
    // Boardübergreifende Nummernkreise anlegen, ansehen und Boards darauf stellen: nur der Superadmin mit Sitzung, nie ein Key, auch nicht der des Superadmins
    // (R00100, ADR-0061 Entscheidung 5, Angriffsmatrix I0025 R13). Die Wege tragen kein .AuchMitKey(); diese Frage ist das zweite Schloss.
    public static bool DarfNummernkreisePflegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    public static bool DarfTranskriptvorgabeSetzen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;
}
