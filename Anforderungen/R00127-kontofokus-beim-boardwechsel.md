---
id: R00127
status: Erledigt
datum: 2026-12-13
ursprung: Bug-Report
ursprungslauf: R00116
---

# R00127: Kontofokus beim Boardwechsel erhalten (#286)

## Beschreibung

Bei 320 px scheiterten zehn Fälle von I0049 schon beim Öffnen des Kontomenüs. Nach Korrektur dieser Erwartung schlossen zwei erfolgreiche Anlagen das Menü entgegen R00082. Zahlt ein auf die [Vision](R00000-vision.md): Bedienung des Boards auf dem Handy.

## User Stories

### US-1: Im Kontomenü weiterarbeiten

Als Administratorin möchte ich während der Anlage im Kontomenü weiterarbeiten, ohne beim Boardwechsel den Fokus zu verlieren.

- **Gegeben** `mi` oder der Superadmin auf „Entwicklung“ bei 320 px, die Anlageanfrage läuft.
- **Wenn** die Person das Popover über den Kontoknopf verlässt, liegt der Fokus auf „Einrichten“ (D0007, `handy-kopf-rueckfall`).
- **Dann** bleibt er bei einer Fehlermeldung dort. Bei Erfolg bleibt das Menü offen und der Fokus geht vor dem Ausblenden der Verwaltungslinks auf „Passwort ändern“, den ersten bleibenden Eintrag.

## Ursachenanalyse und Lösung

`board-sicht.js:115` behandelte den versetzten Verwaltungslink weiterhin wie einen Link außerhalb des Menüs. Die Übergabe an den Umschalter schloss das Menü per Fokusverlust. Die Übergabe richtet sich jetzt nach dem tatsächlichen Ort des aktiven Elements. Eine zweite Breitenprüfung würde die Umbruchregel verdoppeln; erneutes Öffnen nach dem Laden könnte eine weitere Nutzeraktion überschreiben.

## Test-Strategie und Akzeptanzkriterien

- [x] `BoardAnlegenImBrowserTests`: fünf Ausgänge × zwei Rollen über den Kontoknopf grün, einschließlich Fokus nach geladener Sicht. Echten Browser verwenden, weil `focusout` und Sichtbarkeit zusammenwirken.
- [x] Die übrigen Schließwege und die breite Kopfzeile bleiben bedienbar (R00082, R00116).
- [x] Die Auswahl zieht bei Kopf- und Menüänderungen die Popover- und Kopfzeilenklassen auch bei knappem Budget.
