---
id: D00014
name: Anmeldename
status: Aktiv
sprache: de
verwandt: [D00012, D00013, D00041, D00042]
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
- Beim Anlegen: 1 bis 64 Zeichen aus ASCII-Buchstaben, Ziffern, `.`, `_` und `-`; Anfang und Ende sind Buchstabe oder Ziffer.
- Vergleich über die Kollation der Datenbank, also ohne Unterscheidung von Groß- und Kleinschreibung

## Beziehungen

- gehört zu genau einem [Benutzer](D00042-benutzer.md)
- unterscheidet sich vom [Kürzel](D00041-kuerzel.md) und vom Namen der [Person](D00040-person.md)
- der [Superadmin](D00008-superadmin.md) hat den festen Anmeldenamen `superadmin`

## Wechselwirkungen

- unbekannter Anmeldename und falsches Passwort ergeben dieselbe Antwort und dieselbe Antwortzeit (Scheinhash)
- ein leerer Anmeldename gilt als fehlgeschlagene Anmeldung, nicht als Formfehler
- Beim Anlegen muss der Anmeldename eindeutig sein, auch ohne Unterscheidung von Groß- und Kleinschreibung; in dieser Version ist er nicht änderbar.

## Vorkommen in Anforderungen

- [R00003 Superadmin-Passwort festlegen](../../Anforderungen/R00003-superadmin-passwort-festlegen.md)
- [R00005 Anmelden und abmelden](../../Anforderungen/R00005-anmelden-und-abmelden.md)
- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Anmeldung → Benutzer“; [ADR-0012](../../Dokumentation/ADRs/0012-anmelden-und-abmelden.md); R00005, Offene Fragen (Kollation).
- Form und Änderbarkeit: R00012, „Funktionale Anforderungen“; [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Entscheidung 2; [PO-Entscheidung zu Karte #19](../../AI-Team/po-entscheidungen.md).
- Oberfläche (de): „Anmeldename“.
- Nicht verwenden: „Kürzel“ — das ist die kurze Kennung einer Person oder Anwendung, nicht die Anmeldung; „Login“.
