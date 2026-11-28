---
id: D00014
name: Anmeldename
status: Aktiv
sprache: de
verwandt: [D00012, D00013, D00029, D00030, D00041, D00042]
gebiet: Zugang und Rechte
synonyme: [Benutzername]
code: [Anmeldename, dbo.Benutzer.Anmeldename, Anmeldekandidat, Zaehlschluessel]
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
- [Fehlversuche](D00029-fehlversuch.md) werden je Benutzer gezählt, nicht je getippter Schreibweise: jede Schreibweise, die die Datenbank als denselben Anmeldenamen findet (`mi`, `MI`, `mi␣`), trifft denselben Zählschlüssel; für einen unbekannten Namen ist der Schlüssel der normalisierte Name (am Ende ohne Leerzeichen, Großbuchstaben), `mi` mit U+00A0 ist ein anderer Name
- nach 5 Fehlversuchen in Folge gilt für alle Schreibweisen dieses Namens eine [Wartezeit](D00030-wartezeit.md); die Antwort ist für bekannte und unbekannte Namen gleich

## Vorkommen in Anforderungen

- [R00003 Superadmin-Passwort festlegen](../../Anforderungen/R00003-superadmin-passwort-festlegen.md)
- [R00005 Anmelden und abmelden](../../Anforderungen/R00005-anmelden-und-abmelden.md)
- [R00011 Fehlversuche bremsen](../../Anforderungen/R00011-fehlversuche-bremsen.md)
- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Anmeldung → Benutzer“; [ADR-0012](../../Dokumentation/ADRs/0012-anmelden-und-abmelden.md); R00005, Offene Fragen (Kollation); Zählschlüssel nach R00011, „Funktionale Anforderungen“, und ADR-0019, „Schlüssel des Zählers“ (Probe der Kollation `Latin1_General_100_CI_AS_SC_UTF8` dort unter „Erprobt durch“).
- Form und Änderbarkeit: R00012, „Funktionale Anforderungen“; [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Entscheidung 2; [PO-Entscheidung zu Karte #19](../../AI-Team/po-entscheidungen.md).
- Oberfläche (de): „Anmeldename“.
- Nicht verwenden: „Kürzel“ — das ist die kurze Kennung einer Person oder Anwendung, nicht die Anmeldung; „Login“.
