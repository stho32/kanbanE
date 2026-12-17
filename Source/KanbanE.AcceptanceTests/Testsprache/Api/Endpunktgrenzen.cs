using System.Collections.Immutable;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// R00134, ADR-0090 Entscheidung 7, PO #287 (2): die Grenzen der Endpunkte-Beschreibung stehen hier einmal. Keine wird still angehoben:
// Erreichen der Kurzform-Grenze oder der Vollform-Grenze ist eine Frage an den PO, die Schwelle der Kurzform löst die Karte „Kurzform kompakter“ aus.
internal static class Endpunktgrenzen
{
    public const int Kurzform = 24_576;
    public const int Kurzformschwelle = Kurzform * 9 / 10;
    public const int Vollform = 49_152;
    // Größe von openapi.json: eine Zahl für beide Prüfungen. Vor R00059 260 969 Byte; I0074 (R00165) misst mit dem Weg „Reservierungen eines Boards lesen“ 329 101 Byte, die Grenze steht bei 323 KiB.
    public const int OpenapiInByte = 330_752;
    public const int Einzelheiten = 16_384;
    public const int SummeDerEinzelheiten = 1_048_576;
    public const int LaengeDesWegwerts = 256;

    public const string Pfad = "/api/endpunkte";
    public const string Voll = "?format=voll";
    public const string Kurz = "?format=kurz";
    public const string Fehlerwert = "anfrage.ungueltig";
    public const string Unbekannt = "weg.unbekannt";
    public const string UngueltigeAbfrage = """{"fehler":"anfrage.ungueltig"}""";
    public const string UnbekannterWeg = """{"fehler":"weg.unbekannt"}""";

    public static string Einzelheitenabfrage(string pfad) => "?weg=" + pfad;
}

// Positivliste der Kurzform: nur Felder mit endlichem Wertevorrat (R00134, Regel für jedes künftige Feld). Ein neues Feld ist eine bewusste Wahl,
// die hier eine Zeile bekommt; die Felder der Wirkung (I0089, ADR-0088) tragen ihren Wertevorrat unten.
internal static class Kurzformfelder
{
    public static readonly ImmutableArray<string> Pflicht = ["methode", "pfad", "anonym", "zugangsgrenze"];
    public static readonly ImmutableArray<string> RechtNachI0089 = ["wirkung", "mindeststufe", "nachtragsstufe"];
    public static readonly ImmutableArray<string> Methoden = ["GET", "POST", "PUT", "PATCH", "DELETE"];
    public static readonly ImmutableArray<string> Anonymitaet = ["immer", "einrichtung", "nein"];
    public static readonly ImmutableArray<string> Zugangsgrenzen = ["anonym", "sitzung", "auch-key"];
    public static readonly ImmutableArray<string> Wirkungen = ["board", "aufgabe", "sichtbare", "instanz", "eigen", "offen", "anonym"];
    public static readonly ImmutableArray<string> Mindeststufen = ["eingeladen", "bearbeiten", "administrator"];
    public static readonly ImmutableArray<string> Nachtragsstufen = ["administrator"];
    public const int LaengeEinesWerts = 32;

    public static ImmutableArray<string> Vorrat(string feld) => feld switch
    {
        "methode" => Methoden,
        "anonym" => Anonymitaet,
        "zugangsgrenze" => Zugangsgrenzen,
        "wirkung" => Wirkungen,
        "mindeststufe" => Mindeststufen,
        "nachtragsstufe" => Nachtragsstufen,
        _ => []
    };
}
