---
id: R00070
status: Neu
datum: 2026-12-03
---

# R00070: Benutzer und Personen akzentunabhängig finden

## Beschreibung

Die Board-Suche findet „Käse“ auch mit „kase“ (R00013, PO #51). Benutzer- und Personensuche unterscheiden dagegen Akzente: „muller“ findet „Jana Müller“ nicht. Künftig vergleichen Benutzerliste, Benutzersuche, Personenliste und Personensuche wie die Board-Suche ohne Unterschied von Groß- und Kleinschreibung und Akzenten; die Reihenfolge der Treffer und der Vorrang des gleichen Kürzels bleiben, wie sie sind.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „Weboberfläche und REST-API gleichberechtigt“ und Leitplanke 6 „Gleichberechtigung“: Agenten und Tastaturen ohne Umlaute finden Personen genauso wie ein Mensch mit deutscher Tastatur.

Entschieden vom product-owner am 2026-12-03 (`AI-Team/po-entscheidungen.md` Zeile 149, [ADR-0053](../Dokumentation/ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md) Frage 3).

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)

## User Stories

### US-1
**Ohne Umlaut finden**

Als Agent der Software Factory möchte ich eine Person mit „muller“ finden, wenn sie „Müller“ heißt, damit ich sie als Zuständige eintragen kann, ohne zu wissen, wie ihr Name mit Akzenten geschrieben ist.

**Szenario: Personensuche ohne Umlaut**
- **Gegeben** die Personen `jm` „Jana Müller“ und `zh` „Zoë Hart“ und der Agent `entw` mit Key
- **Wenn** er `GET /api/personen-suche?q=muller` und `?q=zoe` ruft
- **Dann** nennt die erste Antwort `jm`, die zweite `zh`

**Szenario: Benutzerliste ohne Umlaut**
- **Gegeben** der Benutzer `jm` „Jana Müller“ mit Anmeldename `jmueller`
- **Wenn** der Superadmin in der Benutzerliste nach „MULLER“ sucht
- **Dann** steht `jm` in der Liste

**Szenario: Kürzel zuerst**
- **Gegeben** die Personen `jm` „Jana Müller“ und `mu` „Mia Ulm“
- **Wenn** jemand `GET /api/personen-suche?q=mu` ruft
- **Dann** steht `mu` (gleiches Kürzel) vor `jm`

## Funktionale Anforderungen

- Benutzerliste (Name, Kürzel, Anmeldename), Benutzersuche (Name), Personenliste (Name, Kürzel) und Personensuche (Name) vergleichen den Suchtext ohne Unterschied von Groß- und Kleinschreibung und Akzenten, wie die Board-Suche.
- Der Kürzel-Vorrang der Suchwege (gleiches Kürzel, dann Kürzel beginnt mit dem Suchtext) bleibt binär über das kleingeschriebene Kürzel; die Sortierung der Listen (Name, dann Kürzel) bleibt unverändert.
- `%`, `_` und `[` werden weiter wörtlich gesucht; die Antwortformen bleiben gleich.

## Nicht-funktionale Anforderungen

- Performance: die Suchen bleiben in den Schranken von Leitplanke 12 auf dem Messbestand; die Lesezähler der bestehenden Integrationstests (Abfragen je Aufruf, gelesene Zeilen bei 1, 10, 300) ändern sich nicht.

## Akzeptanzkriterien

Je Kriterium steht in Klammern die vorgeschlagene Testebene. P11 des architekt steht in K1; „heute“ aus `PersonenverzeichnisRepository.cs` und `BenutzerverzeichnisRepository.cs` auf d6ed340 (`CI_AS`), nicht nachgeprobt.

### Personen
- [ ] **K1** Gegeben die Personen `jm` „Jana Müller“ und `zh` „Zoë Hart“, wenn ein Agent mit Key `GET /api/personen-suche?q=muller` bzw. `GET /api/personen?q=zoe` ruft, dann ist `jm` bzw. `zh` unter den Treffern (heute keiner); `q=Müller` und `q=MULLER` finden `jm` ebenso. (Integrationstest gegen SQL Server; API-Akzeptanz für einen Fall)

### Benutzer
- [ ] **K2** Gegeben der Benutzer `jm` „Jana Müller“ mit Anmeldename `jmueller`, wenn der Superadmin `GET /api/benutzer?q=muller` bzw. ein angemeldeter Benutzer `GET /api/benutzer-suche?q=muller` ruft, dann ist `jm` unter den Treffern (heute keiner). (Integrationstest gegen SQL Server; API-Akzeptanz für einen Fall)

### Reihenfolge bleibt
- [ ] **K3** Gegeben die Personen `jm` „Jana Müller“ und `mu` „Mia Ulm“, wenn `GET /api/personen-suche?q=mu` bzw. `?q=MU` gerufen wird, dann steht `mu` vor `jm`; die Personenliste ohne Suchtext ist nach Name, dann Kürzel geordnet wie vorher (Bestandstest grün). (Integrationstest)

## Betroffene Verzeichnisstruktur

- Repositories: `Source/KanbanE.BL/Benutzer/Verzeichnis/BenutzerverzeichnisRepository.cs`, `Source/KanbanE.BL/Personen/Verzeichnis/PersonenverzeichnisRepository.cs`.
- Tests: `KanbanE.BL.IntegrationTests` (Repository- und Suchtests der beiden Verzeichnisse), Akzeptanz `Testfaelle/Personen/`, `Testfaelle/Benutzerverwaltung/`.
- Keine Migration (die Kollation steht im Ausdruck, nicht in der Spalte).

## Technische Überlegungen

### Ablauf

Vorplanung — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. In den Suchbedingungen (`CHARINDEX(@Suchtext, … COLLATE …)`) `Latin1_General_100_CI_AS_SC` durch `Latin1_General_100_CI_AI_SC` ersetzen — wie `BoardsuchRepository.cs:12–16`.
2. `ORDER BY` und die `BIN2`-Zweige des Kürzelvergleichs bleiben.

Datenfluss der WBS (I0217, Vorplanung):

- B0750 Benutzerverzeichnis vergleicht akzentunabhängig (2)
- B0751 Personenverzeichnis vergleicht akzentunabhängig (2)

SQL nach `sql-stil`.

### Änderungen an bestehenden Klassen

- `BenutzerverzeichnisRepository`, `PersonenverzeichnisRepository`: nur die Suchbedingungen.

## Tests

Integrationstests gegen SQL Server (K1–K3), je ein API-Akzeptanzfall (K1, K2). Kein Browser.

**Kandidaten für Unit Tests:** keine — die Regel liegt in der Kollation der Datenbank.
**Integration:** Suchbedingung und Reihenfolge gegen die echte Test-Datenbank.
**E2E:** keine.

## Abhängigkeiten

- Abhängig von: —
- Blockiert: —

## Offene Fragen

- Keine.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Bestandsaufnahme der ADR-0053: die Board-Suche vergleicht akzentunabhängig, Benutzer- und Personensuche nicht, obwohl alle drei dieselbe Aufgabe haben — finden, was gemeint ist. Ein Agent, der „Mueller“ oder „muller“ schreibt, findet „Müller“ heute nicht und trägt die Zuständige nicht ein. Wenn die Suchbedingungen dieselbe Kollation wie die Board-Suche nutzen, findet derselbe Suchtext an allen Wegen dasselbe; weil nur die Bedingung wechselt, bleiben Reihenfolge und Kürzel-Vorrang unberührt. Der Hebel ist die Kollation im Ausdruck, nicht eine Normalisierung im Code, weil die Datenbank den Vergleich ohnehin macht.

## Missing-Docs

- Dass `Latin1_General_100_CI_AI_SC` „ü“ und „u“ gleich wertet, „ü“ und „ue“ aber nicht, ist aus der SQL-Server-Kenntnis übernommen, nicht belegt; „mueller“ findet „Müller“ damit nicht (gewollt: R00013 verhält sich gleich).

## Notizen

- Umfang: Benutzer und Personen akzentunabhängig finden (I0217) = 2 Bubbles: 2 Standard (~2h), 0 unklar. Rest: 4h klar · Richtwerte (ungemessen).
- Verworfene Alternativen: Suchtext und Namen im Code von Akzenten befreien (zweite Lesart neben der Datenbank); Kollation der Spalten ändern (Migration, ändert auch Sortierung und Eindeutigkeit).
- Bewusst außerhalb: „ue“ für „ü“ (Umschrift), Sortierung der Listen.
- Bau: auf `karte/196`, parallel zu R00067–R00069.
- Herkunft: Karte #196, ADR-0053 Schritt 4; Labels `fehlerpfad` nicht berührt (keine neue Abweisung) — Label der Karte bleibt durch R00067/R00068 begründet.
