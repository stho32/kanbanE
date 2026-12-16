namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Der Ausgang des einen Stapels unter dem Schloss (ADR-0120 N2). Die Zahl ist der Wert in der Spalte Ausgang des Stapels.
internal enum Stapelausgang
{
    NichtGefunden = 1,
    Unveraendert = 2,
    Gesetzt = 3,
    Entfernt = 4,
    ZuViele = 5,
    ZielVoll = 6,
    Kreis = 7,
    ZuVerzweigt = 8
}

// Besucht, Ebenen und Kanten sind die Zähler der Kreissuche (besuchte Aufgaben ohne B, durchsuchte Ebenen, geholte Kantenzeilen); ohne Suche 0.
internal sealed record Stapelergebnis(Stapelausgang Ausgang, int Besucht, int Ebenen, int Kanten);

// Das Schloss ließ sich nicht in der Frist nehmen (SQL-Fehler 1222) oder der Stapel überschritt die Befehlsfrist: nichts ist geändert, die Transaktion ist zurückgenommen.
internal sealed class AbhaengigkeitenBeschaeftigtException(Exception ursache) : Exception("Die Abhängigkeiten sind gerade beschäftigt.", ursache);
