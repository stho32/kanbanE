---
id: D00014
name: Anmeldename
status: Aktiv
sprache: de
verwandt: [D00012, D00013]
gebiet: Zugang und Rechte
synonyme: [Benutzername]
code: [Anmeldename, dbo.Benutzer.Anmeldename, Anmeldekandidat]
---

# Anmeldename

## Definition

Der Anmeldename ist die Kennung, mit der sich ein Benutzer anmeldet; verglichen wird ohne Unterscheidung von Groß- und Kleinschreibung, und der Superadmin hat den festen Anmeldenamen `superadmin`.

## ELI14

Der Anmeldename ist der Name, den man in das Anmeldeformular tippt.

## Bestandteile

- Zeichenkette in `dbo.Benutzer.Anmeldename`
- Vergleich über die Kollation der Datenbank, also ohne Unterscheidung von Groß- und Kleinschreibung

## Beziehungen

- gehört zu genau einem Benutzer
- unterscheidet sich von `Person.Kuerzel` (der kurzen Kennung, z. B. `mi`) und `Person.Name`
- der [Superadmin](D00008-superadmin.md) hat den festen Anmeldenamen `superadmin`

## Wechselwirkungen

- unbekannter Anmeldename und falsches Passwort ergeben dieselbe Antwort und dieselbe Antwortzeit (Scheinhash)
- ein leerer Anmeldename gilt als fehlgeschlagene Anmeldung, nicht als Formfehler
- die Form des Anmeldenamens legt I0019 fest

## Vorkommen in Anforderungen

- [R00003 Superadmin-Passwort festlegen](../../Anforderungen/R00003-superadmin-passwort-festlegen.md)
- [R00005 Anmelden und abmelden](../../Anforderungen/R00005-anmelden-und-abmelden.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Anmeldung → Benutzer“; [ADR-0012](../../Dokumentation/ADRs/0012-anmelden-und-abmelden.md); R00005, Offene Fragen (Kollation).
- Oberfläche (de): „Anmeldename“.
- Nicht verwenden: „Kürzel“ — das ist die kurze Kennung einer Person oder Anwendung, nicht die Anmeldung; „Login“.
