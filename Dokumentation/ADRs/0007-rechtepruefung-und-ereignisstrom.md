# ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom (Richtung)

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanken 3, 6, 12; WBS I0031, I0070, I0090)
**Erprobt durch**: — (Richtungsentscheidung; gebaut mit I0014/I0031/I0070)

## Kontext

Rechte gelten je Board (eingeladen, bearbeiten, Administrator) und je Instanz (Superadmin); ein API-Key erbt die Rechte seines Benutzers, ein Agent unterliegt zusätzlich WIP-Grenze, Menschen-Spalten und dem Verbot, Board-Einstellungen zu ändern; nichts Unsichtbares darf über Umschalter, Suche, Berichte, Ereignisstrom oder API erscheinen (Vision Zielbild 2, WBS I0031–I0047, I0090). Die Oberfläche spricht denselben Weg wie Agenten (Leitplanke 3): **ein** Ort für Rechte, Regeln und Historie. Live-Änderungen erreichen alle betroffenen Sichten in unter 1 s, jede Sicht nur, was sie sehen darf (Leitplanke 12, Auftrag „Live-Ereignisse").

## Optionen

### Option A: Ein Berechtigungskontext an der Systemgrenze, Prüfung in der Integration
Die Anfrage wird an der Grenze zu `(Benutzer, Person aus X-KanbanE-Wer, Key)` aufgelöst; jede Integration fragt innerhalb ihrer Transaktion einen einzigen Baustein `Rechte` (`Darf(benutzer, board, recht)`, `SichtbareBoards(benutzer)`, `Zusatzregeln(agent)`).

- Vorteile: eine Stelle kennt die Regeln; die Endpunkte bleiben dünn; Agentenregeln liegen neben den Benutzerrechten statt in jedem Weg; „nicht Erlaubtes wird nicht angeboten" kommt aus derselben Quelle (`GET /api/wer` liefert die Rechte mit).
- Nachteile: jede Abfrage mit Board-Bezug muss durch den Sichtbarkeitshelfer gehen — vergisst sie es, ist das Leck still.

### Option B: Jeder Endpunkt prüft selbst
- Vorteile: keine gemeinsame Abhängigkeit; lokal sichtbar.
- Nachteile: 166 Interactions, jede mit eigener Prüfung — die Stelle, an der eine Prüfung fehlt, findet niemand; genau das ist der Fehler, den das Zielbild ausschließen will.

### Option C: Sichtbarkeit in der Datenbank erzwingen (Row-Level Security)
Sitzungskontext je Verbindung (`SESSION_CONTEXT('benutzer', …)`), Security Policy auf Boards und Aufgaben.

- Vorteile: ein Leck in einer Abfrage bliebe folgenlos; die Datenbank ist die zweite Linie.
- Nachteile: jede Verbindung muss den Kontext setzen (Pooling!); Fehlersuche wird schwerer; Berichte und Hintergrundrechnungen brauchen Ausnahmen; die Regeln lägen an zwei Orten (Code und Policy) — genau die Uneinheitlichkeit, die der Aspekt Benutzerrechte vermeiden will.

## Entscheidung

**Gewählt: Option A.**

Eine Stelle, die die Regeln kennt, ist die einzige Form, in der 166 Interactions und drei Rechtsstufen (eingeladen, bearbeiten, Administrator) plus Agentenregeln konsistent bleiben. Der Sichtbarkeitshelfer ist Teil derselben Komponente: Datenzugriff bekommt je Abfrage den Filter, nie eine eigene Where-Klausel.

Bewusst in Kauf genommen: Der Schutz hängt an der Disziplin, den Sichtbarkeitshelfer zu benutzen. Row-Level Security (C) bleibt die Rückfallebene, falls ein Leck auftritt — sie jetzt einzubauen kostet mehr, als sie in der ersten Ausbaustufe nützt.

## Konsequenzen

**Positiv:**
- Ein Ort für Benutzerrechte und Agentenregeln; die Oberfläche fragt dieselbe Quelle, statt Rechte zu raten.
- Der Ereignisstrom filtert mit demselben Helfer — Sichtbarkeit gilt auch für Push.

**Negativ / Inkauf zu nehmen:**
- Durchsetzung nötig, sonst ist die Regel ein Wunsch: Architekturtest (kein SQL in `KanbanE.Host`, kein `FromSql`-Freitext an der Grenze), ein Test, der für jede Route mit Board-Bezug die Sichtbarkeitsprüfung erzwingt, und ein Review-Punkt bei neuen Routen.

**Festlegungen, die dazugehören (Richtung):**
- Baustein `Rechte` (Komponente im Kern): `Darf(benutzer, board, recht)` mit den Rechten `eingeladen|bearbeiten|administrator|superadmin`, `SichtbareBoards(benutzer)` (SQL-Filter), `Zusatzregeln(agent)` (WIP, Menschen-Spalte `human`, Board-Einstellungen gesperrt, `X-KanbanE-Wer` nur auf eigene Person). Reihenfolge: Authentifizierung → Benutzerrechte → Agentenregeln; 401 vor 403 vor 409.
- Der Endpunkt liest nie selbst Rechte aus der Datenbank; er übergibt `(benutzer, person, key)` an die Integration.
- Ereignisstrom: `GET /api/ereignisse` als `text/event-stream`; ein Verteiler im Prozess (kein externer Bus, eine Instanz je Datenbank) nimmt Ereignisse **nach dem Commit** an (nie vorher — sonst zeigt eine Sicht, was zurückgerollt wird) und schickt sie an Abonnenten, deren Benutzer das Board/die Aufgabe sehen darf; je Ereignis `id`, `art`, `board`, `aufgabe`, `zeit`, `person`; Herzschlag alle 20 s als Kommentarzeile; höchstens 10 offene Ströme je Benutzer, darüber 503 mit `Retry-After` (Leitplanke 12, I0047).
- Kein Nachspielen verpasster Ereignisse: Nach einem Abriss verbindet die Sicht neu und lädt nach (I0071); damit braucht der Verteiler keinen Puffer. Bewusst in Kauf genommen: zwischen Abriss und Neuladen fehlt der Push — der Nachladevorgang stellt den Stand her.
- Sichtbarkeit der Ereignisse wird beim Senden geprüft, nicht nur beim Abonnieren (Rechte können sich ändern).

## Quellen / Bezuege

- Vision Zielbild 2, Leitplanken 3, 6, 12; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Rechte, Live-Ereignisse); WBS I0031–I0047, I0070, I0071, I0090
- `~/.claude/commands/architektur/_aspekte.md` (Grenzregel, Aspekt Benutzerrechte)
- Verwandt: [ADR-0002](0002-datenzugriff-und-migrationen.md), [ADR-0003](0003-oberflaeche-eingebettet.md), Aspekte [X00002 Benutzerrechte](../Architektur/Aspekte/X00002-benutzerrechte.md), [X00003 Authentifizierung und Sitzung](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md)
