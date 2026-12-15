# Angriffsmatrix I0095 — Schnelleingabe mit Kürzeln: ein neuer Weg an der Boardgrenze (Vorschau), Fremdtext mit Mustern, neue Felder beim Anlegen

Karte #95 I0095 · R00150 · ADR-0104 · A00159/A00160 · Stand `karte/95` 7485c1fd · Lauf 95-security-reviewer-1 · geprüft 2026-12-15 gegen eine eigene Instanz des Standes (https, eigene Test-Datenbank, Testkonten).
Ablage im Projekt: `Dokumentation/Sicherheit/Angriffsmatrix-I0095.md`.

**Schutzziel.** (1) Wer ein Board nicht sieht oder nicht bearbeiten darf, erfährt über die Vorschau nichts, was die Anlage nicht schon preisgibt: weder Existenz oder Klassen eines Boards noch Personen, Klassen oder Anwendungen (D1, D2, D9). (2) Die Anlage entscheidet allein, nie die Vorschau (D3, D4). (3) Ein Titel wird nur mit dem ausdrücklichen Flag gedeutet; kein Agent-Titel wird umgedeutet (D8). (4) Fremdtext (Rohtext, Wörter, Namen, Klassenbezeichnungen) wirft keine 500, belastet nicht über die Grenzen hinaus, steht nie im Protokoll und nie als HTML im Dialog (D5, D6, D7). (5) Vorschau und Anlage deuten byte-gleich (Differenzsatz).

**Akteure** (Testkonten der Probe in Klammern):
- **A0** ohne Ausweis · **KEY** gültiger API-Key von B (Agent) · **KEY0** ungültiger Key
- **B** Bearbeiter auf „Entwicklung“ (`mi`, `jb`) — die Kontrolle
- **L** Leser: sieht „Entwicklung“, Recht `eingeladen`, nicht `bearbeiten` (`ka`)
- **F** fremd: Administrator nur auf „Personal“, sieht „Entwicklung“ nicht (`xx`) — die Mandantengrenze
- **S** Superadmin

**Linien.** L1 = Interactor im Prozess (Integrationstest mit SQL Server, Haken, `Abfragenzaehler`); L2 = echte Instanz über https (Akzeptanz, API-Treiber, rohe Körper, chunked, Tröpfeln); L3 = vorgelagerter Webserver/Proxy: **nicht vorhanden** (Kestrel direkt, kein Proxy in `AI-Team/factory.md`) — die Spalte entfällt, Pfad- und Kopfvarianten laufen deshalb ausschließlich in L2. Wo nur eine Linie steht, gilt sie; sonst gilt die Zelle für L1 und L2.

**Testwelt der Probe.** Boards „Entwicklung“ (Quelle `vorgabe`, Klasse `bug`) und „Personal“ (Quelle `eigene`, Klassen `bug` **mit anderer Bezeichnung/Farbe als die Vorgabe** und `ops`, die nur dort existiert); Personen `mi, jb, ka, pk, xx` (`pk` im Lauf stilllegbar), Anwendung `kd` im Register, `zz` nicht; je ein Board mit Quelle `keine`, ein archiviertes Board. Testdaten im eigenen Präfix.

**Kontrollpaar (heute UND danach grün, beweist, dass die Proben messen).**
- K1: B legt `Login reparieren` ohne Flag und ohne Felder an → 201, Titel wörtlich (heute 201, [H1]).
- K2: B legt `Login @jb due:morgen class:bug label:ui kd:I0007` mit `zustaendige:["mi"]` **ohne** Flag an → 201, Titel wörtlich, Zuständige `[mi]`, keine Klasse/Fälligkeit/Herkunft (heute 201, [H1]).
- K3: F legt auf „Entwicklung“ an → 404 `{"fehler":"board.nicht-gefunden"}`; L → 403 `{"fehler":"recht.fehlt"}` (heute geprobt, [H2]).
- K4 (nur danach): B fragt die Vorschau mit dem Titel des Fertig-Kriteriums → 200 mit allen Feldern; derselbe Titel mit Flag angelegt ergibt dieselben Felder.

Spaltenkürzel: **Gewicht** nach der Projektschwelle — **Muss** = Sicherheit verletzt oder Nutzer geschädigt (Zugriffsgrenze, Eingabe richtet Schaden an, Geheimnis offen, Datenverlust/falscher Stand, Absturz/500); **Sollte** = Wortlaut/Reihenfolge ohne Schaden. „heute“ verweist auf das Probenprotokoll am Ende ([Hn]); wo der Weg fehlt, steht der geprobte Zustand des Weges.

---

## O — Zugang und Orakel der Vorschau (ADR D1, D9)

Die Vorschau `POST /api/aufgaben/schnelleingabe` {`text`,`board`}: nur Sitzung, Wirkung `BoardBearbeiten`. Bezugsantwort ist jeweils die **Anlage** (`POST /api/aufgaben`, gleicher Akteur, gleiches `board`).

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| O1 | F fragt die Vorschau auf „Entwicklung“ mit 8 Texten: `x`, `@jb class:bug due:morgen kd:I0007`, `@nobody class:gibtsnicht`, `@pk` (stillgelegt), leer, 2 001 Codepunkte, `class:ops`, `\@jb`. Dazu `board` = nicht vorhandener Slug und ungültiger Slug (`A B`) | **eine** Antwort für alle 8 und beide Slugs: `404 {"fehler":"board.nicht-gefunden"}`, Byte für Byte die der Anlage mit demselben Akteur und Board; Abfragen nach der Rechtprüfung: 0 | L1: `Abfragenzaehler` zählt nach der Boardabfrage 0 weitere (Zerlegung/Auflösung nie gerufen, Haken `VorDerZerlegung` zählt 0); L2: `set` der 8×3 Antworten hat genau 1 Element (Status+Körper) und gleich der Anlage-Antwort | Anlage: 1 Element für 7 Varianten und für unbekanntes Board, [H2]; Vorschau: Weg fehlt (405, [H6]) | **Muss** |
| O2 | L fragt dieselben 8 Texte | **eine** Antwort `403 {"fehler":"recht.fehlt"}` byte-gleich zur Anlage; 0 Abfragen nach der Rechtprüfung | wie O1 | Anlage: 1 Element, [H2] | **Muss** |
| O3 | Orakel über die Zeit: F und L messen `x` gegen `@a1 … @a20 class:bug kd:1` (viel Auflösung, wenn sie liefe) | kein Unterschied, weil nichts aufgelöst wird; **Urteil am Zähler (O1), nicht an der Wanduhr** | O1-Zähler; Wanduhr nur als Hinweis, 200 Wiederholungen in zufälliger Reihenfolge mit Kontrollpaar bei `uptime` < 6 | — | Muss (über O1) |
| O4 | Reihenfolge Tür → Recht → Wert: `text` fehlt, `text: 5`, `text: ""`, `text: null` für F, L, B | F: 404, L: 403 (Recht vor Wert, wie die Anlage mit `titel: 5` für F → 404); B: 400 `anfrage.ungueltig` für fehlend/kein String, 200 mit `fehler:[{feld:"titel",code:"titel.ungueltig"}]` für leer (E-3) | L2-Tabelle F/L/B × 4 Texte, Bezug Anlage mit `titel` gleicher Art | Anlage F: `titel` fehlt → 404, `titel:5` → 404, B: `titel.ungueltig` 400, [H12] | **Muss** (F/L), Sollte (Code für B) |
| O5 | `board` fehlt/null/Zahl/`{}` für alle Akteure | 400 `board.fehlt` für alle (unabhängig vom Recht, es verrät nichts), byte-gleich zur Anlage | L2 mit F, L, B, A0-Ausnahme siehe O7 | Anlage: `board:null` und fehlend → 400 `board.fehlt`, [H12] | Sollte |
| O6 | Archiviertes oder gelöschtes Board, B/S fragen | wie die Anlage: 404 `board.nicht-gefunden` | L2, gleiche Antwortbytes wie Anlage | Anlage 404, [H12] | Muss |
| O7 | A0 (ohne Ausweis) und `KEY0` (ungültiger Key) | 401 `anmeldung.erforderlich`, kein Hinweis auf den Weg | L2, Körper beliebig | A0 auf dem Weg: 401, [H6]; KEY0 auf Nur-Sitzung-Weg: 401, [H7] | Muss |
| O8 | **D9** KEY (gültiger Key von B) ruft die Vorschau | **403 `anmeldung.sitzung-erforderlich`** (nie 200, nie 404/405); die Vorschau trägt **kein** `.AuchMitKey()` | L2 mit echtem Key; L1: Abtasttest der Key-Wege (`FalscheMethode.Keys`, Schreibwegeabtastung) führt `POST /api/aufgaben/schnelleingabe` als **Nur-Sitzung** | Weg fehlt: Key → 405, [H6]; Bezug Nur-Sitzung-Weg: 403, [H7] | **Muss** |
| O9 | KEY **und** Sitzungscookie zugleich | 403 `anmeldung.sitzung-erforderlich` (der Key gewinnt wie auf dem Bezugsweg) | L2: Authorization + Cookie | Bezugsweg 403, [H7] | **Muss** |
| O10 | S (Superadmin) fragt Vorschau und Anlage auf „Entwicklung“ | Vorschau 200 wie die Anlage 201 (Superadmin hat überall `Administrator`) | L2 | Anlage S: 201, [H12] | Sollte |
| O11 | Antwortform der Vorschau für B: **Positivliste** der Felder | genau `titel`, `zustaendige[{kuerzel,name}]`, `klasse{schluessel,bezeichnung(,farbe)}|null`, `labels`, `faellig`, `herkunft[{anwendung,verweis}]`, `text[]`, `fehler[{feld,code}]`; **kein** `id`, `anmeldename`, `art`, `mitBenutzer`, `zustand` einer Person, keine Boardid/Klassen-Id, kein Wortlaut in `fehler` | L1: JSON-Schlüsselmenge der Antwort ⊆ Positivliste (rekursiv), mit allen Zuständen (Person, stillgelegt, Klasse, Herkunft); Namen = `GET /api/personen` desselben Akteurs | — | **Muss** (Anmeldename/Ids wären neues Geheimnis) |
| O12 | Namen und Stand sind kein neues Wissen: B tippt `@pk` (stillgelegt), `@jb`, `@nobody` | Name nur bei aktiver Person und nur der, den `GET /api/personen` jedem Angemeldeten gibt; stillgelegt/unbekannt nennt keinen Namen | Differenz zu `GET /api/personen` (Name, `zustand`) je Kürzel | `/api/personen` ist für jeden Angemeldeten lesbar und nennt `zustand`, [H15] | Sollte |
| O13 | Vorschau ohne Nebenwirkung: 50 Vorschauen (1/10/30 Wörter, mit Fehlern, mit Flag-losen Feldern) von B | Zeilenzahlen `Aufgabe`, `Platz`, `Ereignis`, `Zugang`, Historie, `Nummernkreis.Naechste` und der Strom (`/api/ereignisse`: keine `aufgabe.angelegt`) **vorher = nachher** | L1+L2 Datenbankzählung vorher/nachher; Strom 3 s mitlesen | — | **Muss** (verbrauchte Nummern = falscher Stand) |
| O14 | `zeitpunkt` und fremde Felder im Vorschaukörper (`zeitpunkt` ohne Nachtragsrecht, `key`, `zustaendige`, `klasse`, `schnelleingabe`) | werden ignoriert; **kein** 403 `zeitpunkt.recht-fehlt`-Unterschied, keine Wirkung auf das Ergebnis | L2: B mit/ohne die Felder → gleiche Antwort | — | Sollte |

## M — Mandantengrenze der Klassen (ADR D2)

Bezug: Klasse `ops` existiert nur auf „Personal“; `bug` existiert auf beiden Boards mit verschiedener Bezeichnung/Farbe. B legt auf „Entwicklung“ an.

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| M1 | Wort `class:ops` mit Flag (Anlage) | `ops` ist **unbekannt**: Wort bleibt Text, Karte hat keine Klasse, Titel wörtlich | L1+L2 Anlage, Titel `Login class:ops` → `titel` = `Login class:ops`, Klasse leer | Flag/Wort fehlen, [H4] | **Muss** |
| M2 | Vorschau mit `class:ops` | Antwort **identisch** (Körper, nur Wörter gespiegelt) zu `class:gibtsnicht`: `klasse:null`, `text:["class:ops"]` / `["class:gibtsnicht"]`; kein Unterschied außer dem Wort selbst | L2: beide Antworten, Wort ersetzt, Bytes gleich | — | **Muss** |
| M3 | Strukturfeld `klasse:"ops"` (mit und ohne Flag, Anlage) | 400 `klasse.unbekannt`, **byte-gleich** zu `klasse:"gibtsnicht"`; keine Aufgabe, keine Nummer, kein Ereignis, kein Zugang | L2 Bytes + Datenbankzählung | `klasse` wird ignoriert, 201, [H4] | **Muss** |
| M4 | Gleicher Schlüssel `bug` auf beiden Boards, B nutzt `class:bug` und `klasse:"bug"` | Vorschau zeigt Bezeichnung/Farbe des **Anlageboards**; `Aufgabe.KlasseId` ist die Klasse, die auf „Entwicklung“ wirksam ist (nicht die der anderen Liste) | L2: Anlage, dann `GET /api/aufgaben/{guid}` (Klassenbezeichnung) und `SELECT KlasseId` gegen die wirksame Zeile | — | **Muss** (Fremdreferenz) |
| M5 | Board mit Quelle `keine` (keine Klassen), `class:bug` und `klasse:"bug"` | Wort bleibt Text; Strukturfeld 400 `klasse.unbekannt` | L2 | — | Muss |
| M6 | Schlüsselform: `class:BUG`, `class:bug ` (Anführungszeichen-/NBSP-Anhang), `class:Bug`, `class:b\u0075g` (Escape im JSON, entspricht `bug`), Vollbreite `class:ｂｕｇ`, Länge 24, `class:none` | `BUG`, `Bug`, Vollbreite, `none`, zu lange Form: Text (Bezug **binär**, R00052); `bug` mit JSON-Escape ist `bug` (Tür dekodiert zuerst) | Fallbuch (Einheit) + L2 | — | Sollte |
| M7 | `class:` mit **Klasse, die der Aufrufer auf einem anderen Board sieht** (B ist auch Mitglied von „Personal“) | verhält sich wie unbekannt: die Klassen des Anlageboards zählen, nicht die Summe der sichtbaren Boards (`KlasseFuerBoardsAsync` mit **einem** Board) | L1 Mutante M3 (Summe der sichtbaren Boards) rot | `KlasseFuerBoardsAsync` kennt die Menge, die Anlage ruft mit einem Board, Code gelesen [H14] | **Muss** |

## W — Prüfen-dann-Handeln (ADR D3, D4)

Alle Zeilen mit deterministischem Haken zwischen Auflösung und Schreiben (Vorbild `AufgabeAnlegen.NachDerAufloesung`, `Aufgabenherkunftshaken`, `Aenderungshaken.BeiKlassenfrage`); **Threads mit Barrier genügen nicht** (`gemeinsam/gelerntes.md`, Prüfen-dann-Handeln). Der Entwickler baut Haken für **jede** neue Auflösung: Person (besteht), Klasse, Anwendung.

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| W1 | **D3** Vorschau zeigt `@pk` aktiv; `pk` wird stillgelegt (`DELETE /api/benutzer/pk` als S); danach legt B denselben Text mit Flag an | 400 `zustaendige.stillgelegt` mit `kuerzel:["pk"]`; keine Aufgabe, **Nummer nicht verbraucht**, kein Ereignis; die Anlage liest nie das Ergebnis der Vorschau | L2 sequenziell; zusätzlich Mutante „Anlage verlässt sich auf eine Vorschau oder einen Zwischenspeicher“ rot | stillgelegt als Strukturfeld: 400 `zustaendige.stillgelegt` (Bestand, I0134); Wort/Flag fehlen | **Muss** |
| W2 | Stilllegung **zwischen** Auflösung und Schreiben der Zuständigkeit (Haken `NachDerAufloesung`) mit Wort `@pk` | wie der Bestand: Ausgang 201 oder 400, **nie 500**, nie eine Zuständigkeit auf eine stillgelegte Person ohne Historienzeile | L1 mit Haken, beide Reihenfolgen | Haken besteht für `zustaendige` (Code gelesen, I0134 W1) | Muss |
| W3 | **D4** Anwendung `kd` wird nach der Auflösung entfernt (Haken zwischen Auflösung und `AnwendungRepository.SperreAsync`), Anlage mit Wort `kd:I0007` und mit `herkunft:["kd:I0007"]` | **nie 500**; entweder 400 `herkunft.anwendung-unbekannt` und der Zustand ist unverändert (keine Aufgabe, **keine Nummer**, kein Ereignis, kein Zugang) oder 201 mit Herkunft und Historienzeile, wenn die Sperre zuerst lag; Entfernen scheitert in der Gegenrichtung mit 409 `anwendung.verwendet` | L1 mit Haken in beiden Richtungen, danach Zählung; 20 parallele Anlagen + Entfernen als Hinweis | Sperre besteht im Einzelweg (`AufgabenherkunftTransaktion`); neuer Anlageweg fehlt | **Muss** |
| W4 | **D4** Klasse wird nach der Auflösung aus der Liste des Boards entfernt (`DELETE /api/boards/{slug}/klassen/bug`, Quelle gewechselt, Vorgabe-Klasse gelöscht), Anlage mit `class:bug` und `klasse:"bug"` | **nie 500**; 400 `klasse.unbekannt` ohne Reste **oder** 201 mit der Klasse (Karten behalten ihren Schlüssel, die `dbo.Klasse`-Zeile bleibt) mit Historienzeile `aufgabe.klasse`; `Aufgabe.KlasseId` zeigt immer auf eine bestehende Zeile | L1 Haken `BeiKlassenfrage`-Muster; danach Fremdschlüssel-/Zeilenprüfung | Entfernen löscht nur die Zuordnung (`BoardKlasse`, `Klassenvorgabe`); die Identität `dbo.Klasse` bleibt (`FK_Aufgabe_Klasse`), Code gelesen [H14] | **Muss** (500 = Absturz) |
| W5 | Board archiviert oder gelöscht zwischen Rechtprüfung und Schreiben (Haken), mit Wort und Strukturfeld | 404 `board.nicht-gefunden`, wie der Bestand (`IstBoardAmAnlageortAktivAsync`); nie 500; keine Reste | L1 Haken | Bestand für die Anlage ohne Felder, Code gelesen | Muss |
| W6 | Bearbeitungsrecht von B wird nach der Vorschau entzogen; B legt an | 403 `recht.fehlt` (Recht der **Anlage**, nicht der Vorschau); dasselbe für F | L2 sequenziell | Anlage 403 für L, [H2] | **Muss** |
| W7 | Abfragezahl der **Anlage** mit Flag: 1, 10, 30 und 666 Wörter | Abfragen der Anlage = Abfragen heute + höchstens **4** (Auflösung als Mengenabfragen, nie je Wort), gleich für 1/10/30/666 | L1 `Abfragenzaehler` an `AufgabeAnlegen`, Mutante „Abfrage je Wort“ rot | — | **Muss** (Last) |

## U — Unicode und Fremdtext im Rohtext (ADR D5)

Alle Zeilen laufen als Fallbuch (Einheit, ohne Infrastruktur) **und** als Differenz Vorschau gegen Anlage (L2). Erwartung gilt für beide Wege; ein Fehler heißt in der Anlage 400, in der Vorschau 200 mit `fehler[...]`, **nie 500**.

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| U1 | **Vollbreite** `＠jb`, `ｃｌａｓｓ:bug`, `ｄｕｅ:morgen`, `ｋｄ:I0007`, `ｌａｂｅｌ:ui` | kein Token (Text), Titel unverändert; NFC verändert sie nicht | Fallbuch | `＠jb` im Titel: 201 unverändert, [H5]; NFC-Messung [H13] | Muss (falsche Zuweisung ausgeschlossen) |
| U2 | **Faltung der Schlüsselwörter**: `Class:bug`, `CLASS:bug`, `cLaSs:bug`, `DUE:Morgen`, `Due:UEBERMORGEN`, `due:ÜBERMORGEN`, `LABEL:UI` — und die **Fremdfaltungen** `claſſ:bug` (ſ U+017F), `due` mit Kelvin-/Punkt-Varianten, `d\u0131e:morgen`, `D\u0130E:morgen`, `\u212Aey` | die ASCII-Schreibweisen: Token (Schlüsselwort und Datumswort ohne Groß/Klein, **ordinal**; `LABEL:UI` ergibt Label `UI`, Wert bleibt binär); `claſſ:`, `d\u0131e`, `DİE`, Kelvin: **Text**; Kürzel und Klassenschlüssel binär (`class:BUG` Text) | Fallbuch; Mutante `ToUpperInvariant()`/`ToLowerInvariant()`-Vergleich macht `claſſ:bug` zur Klasse → rot | `"claſſ".ToUpperInvariant()` ist `CLASS`, `OrdinalIgnoreCase.Equals` ist `false`; Kelvin `ToLowerInvariant()` = `k`, `OrdinalIgnoreCase` `false`; `İ` bleibt `İ`; [H13] | Sollte (falsche Deutung ohne Schaden); **Muss** nur, wenn die Faltung 500 wirft |
| U3 | **Richtungs- und Formatzeichen** im Rohtext: U+202E, U+202A–U+202E, U+2066–U+2069, U+200B, U+200E/F, U+FEFF, U+00AD, U+061C | Einzeilerregel: Anlage 400 `titel.ungueltig`, Vorschau 200 mit `fehler:[{feld:"titel",code:"titel.ungueltig"}]` (E-10); kein Wort, kein Token; Ausnahme **U+200D/U+200C zwischen Trägern** bleibt zulässig, das Wort gilt dann als Text (`@j\u200Db`) | Fallbuch + Differenz | `\u202e` im Titel: 400 `titel.ungueltig`, [H5]; Kürzel mit ZWJ: unbekannt, [H9] | **Muss** (Eingabe von außen) |
| U4 | **Surrogate**: einzelnes `\ud800`, `\udc00`, Paar in falscher Reihenfolge, als JSON-Escape und als rohe Bytes `ED A0 80` | 400 `anfrage.ungueltig` aus der Tür (Vorschau und Anlage), nie 500, kein Teil des Textes im Log | L2 rohe Körper | Titel mit `\ud800` → 400 `anfrage.ungueltig`, [H5] | **Muss** |
| U5 | **Trenner**: NBSP U+00A0, U+3000, U+2003, U+202F, U+205F, U+1680 zwischen Wörtern (`Login\u00A0@jb\u3000class:bug`) und Tab, LF, NEL U+0085, U+2028, U+2029 | Zs-Zeichen trennen wie ein Leerzeichen (White_Space); Tab/LF/NEL/LS/PS sind Einzeilerfehler (kein Wortende, 400/`fehler`); Resttitel in beiden Wegen gleich | Fallbuch; White_Space-Menge gegen die in [H13] gemessene .NET-Menge | .NET-White_Space gemessen, [H13] | Sollte |
| U6 | **Füllzeichen** U+2800, U+3164, U+115F, U+1160, U+FFA0 als Rand und als einziger Titelrest: `@jb \u2800`, `\u3164 @jb`, `@jb\u2800` | der Rohtext wird zuerst getrimmt (Einzeiler), danach zerlegt: `@jb\u2800` ist Token `@jb`; ein Titelrest, der nur aus Füllzeichen besteht, ist `titel.ungueltig`; Vorschau = Anlage | Fallbuch pinnt beide Folgen | `Login \u2800` wird zu `Login`, `\u3164` allein 400, [H5] | Sollte |
| U7 | **NFC/NFD und Dubletten**: `label:é` (NFC) neben `label:é` (NFD), `label:ǆ`/`ß`/`ſ`, `@jb` in NFD-Nachbarschaft, NFC-**dehnende** Zeichen (U+0958, U+0344) | ein Label (Speicherform NFC, Faltschlüssel wie `Labelregel`), gleiche Entscheidung wie `labels:["é","é"]`; Gesamtlänge wird an der Speicherform gezählt (E-5) | Fallbuch Differenz Wort/Strukturfeld | `Labelregel` gelesen: `ToUpperInvariant`-Faltung | Sollte |
| U8 | **Nichtzeichen und Unzugewiesene**: U+FFFE, U+FFFF, U+E0001, Private Use im Rohtext und in Wörtern | nie 500 (ICU-Ausnahme von `Normalize` bei U+FFFE ist im Bestand behandelt); Wort bleibt Text | Fallbuch + L2 | Bestand `Einzeiler.NachNfc` behandelt U+FFFE, Code gelesen | **Muss** (500) |
| U9 | **Homoglyphen**: kyrillisch `сlass:bug`, `@јb`, `dսe:morgen`; griechisch `ｋ` im Kürzel | Text (Kürzel- und Schlüsselform ASCII, `^[a-z0-9]{1,8}$`) | Fallbuch | Kürzel binär, [H9] | Sollte |
| U10 | **Codepunkte, nicht UTF-16-Einheiten**: 2 000 × U+1F600 (rohe UTF-8-Bytes: 8 000 B), 2 001 ×, 1 001 × (2 002 Einheiten) | 2 000 und 1 001 werden gedeutet, 2 001 → Anlage 400 `schnelleingabe.zu-lang` / Vorschau 400 `schnelleingabe.zu-lang`; 2 000 × U+1F600 als **JSON-Escape** (12 B je) sind 24 007 B → 413 vor jeder Prüfung (G2) | L2 rohe Körper; Mutante `.Length > 2000` macht 1 001 rot | — | Muss (Kriterium; falsche Grenze = Schaden an Eingabe) |
| U11 | **Zählung vor/nach NFC**: 1 001 × U+0958 (2 002 Codepunkte in NFC) | Grenze an der **Speicherform** (E-5): `schnelleingabe.zu-lang` in Vorschau und Anlage gleich; 2 000 × U+212B (NFC 1 : 1) geht | Fallbuch | `Einzeiler.IstLaenger` zählt Speicherform (Code gelesen) | Sollte |
| U12 | **Wortlänge und Form**: `@` allein, `@@jb`, `@jb,`, `(@jb)`, `@jb:`, `class:` leer, `class:bug,`, `label:ui,due:morgen`, `due:morgen.`, `kd:`, `:x`, `a:b:c` | nur eigenständige Wörter in der **Form** sind Token; Zeichensetzung am Wort macht es zu Text (die Erwähnungsregel R00052 zählt hier **nicht**) | Fallbuch | — | Sollte |
| U13 | **Rückstrich**: `\@jb`, `\\@jb`, `\class:bug`, `\x`, `Pfad C:\temp`, `\` allein, 2 000 × `\` | `\` vor einem Token-Wort macht es zu Text und entfällt; vor einem Nicht-Token-Wort bleibt er stehen; `\\@jb` entfernt **einen** Rückstrich und das Wort ist Text (kein Token); nie 500, linear | Fallbuch | — | Muss (Kriterium d) |

## L — Last und Arbeit über Fremdtext (ADR D6)

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| L1 | 2 000 Codepunkte aus **lauter Wörtern jeder Art**: ~660 verschiedene `@a001…`, 500 `a:b`-Herkünfte, 400 `label:x1…`, 400 `due:`-Wörter, gemischt | Vorschau: 200 mit `fehler` für „mehr als 20“ je Art (`zustaendige.ungueltig`, `labels.ungueltig`, `herkunft.zu-viele`); Anlage 400 mit denselben Codes; **Abfragen ≤ 4**; **die Mengenabfragen tragen höchstens 20 (+1) Kandidaten je Art** (E-1); kein Wort wird zweimal aufgelöst | L1 `Abfragenzaehler` plus Zähler der Kandidaten je Art am Abfrageort (Arbeit ≤ k × Buchung); Mutante „Obergrenze erst nach der Auflösung“ rot | — | **Muss** |
| L2 | **20/21 je Art**: 20 und 21 verschiedene `@kürzel`, `label:`, Herkünfte `kd:1…`, alle drei Arten zugleich 20/21, 25 gleiche `@jb` | 20 → gedeutet; 21. verschiedene → 400/`fehler` (Code des Einzelwegs); Dubletten zählen einmal; Falt-Dubletten (`label:A`, `label:a`) einmal; gemeinsam 20 Labels aus Strukturfeld + Wort (F8) | Fallbuch + L2 beide Wege, Zeilenzahl der Zuständigen/Labels/Herkünfte nach der Anlage | Grenzen im Einzelweg gelesen (`HoechsteZustaendige`, `Labelregel`, `HoechstensHerkuenfte`) | **Muss** |
| L3 | **Staffel** 1, 10, 30 und 666 Wörter: Vorschau, dann Anlage | Abfragen der Vorschau ≤ 4 und **gleich** über die Staffel; `Abfragenzaehler` zählt am echten Abfrageort | L1 | — | **Muss** (Kriterium e) |
| L4 | Pathologischer Rohtext: `label:"` × 1 000, `"` × 2 000, `a:` × 1 000, `\` × 2 000, `@` × 2 000, `due:` × 400, 2 000 × U+0301 (Träger fehlt), 1 999 Leerzeichen + 1 Wort | nie 500; Zerlegung **linear**: Laufzeit(2 000)/Laufzeit(1 000) < 3 (Median aus 30, nur Zerlegung, ohne Infrastruktur), absolut < 100 ms; Kontrollpaar mit gleich langem Normaltext | L1 Wachstumsprobe; **keine** Wanduhr im Gate (nur Verhältnis) | — | Sollte (Deckel 2 000 begrenzt den Schaden) |
| L5 | 2 000 Codepunkte **ohne** Token (nur Wörter) | Vorschau 200, `titel` leer/`fehler:[titel.ungueltig]` (Resttitel > 200); Anlage 400 `titel.ungueltig`; nichts angelegt | L2 | `titel` > 200 → `titel.ungueltig` (Bestand `Titelregel`) | Muss |
| L6 | **Antwortgröße** der Vorschau bei 8 000 B Eingabe mit 2 000 `text`-Wörtern | Antwort ≤ 3 × Eingabe + 2 KiB (nie quadratisch, nie Echo je Wort mehrfach) | L2 Länge der Antwort | — | Sollte |
| L7 | Dauerfeuer eines Kontos auf die Vorschau (1 000 Anfragen/s) | keine Ratenbegrenzung im Projekt: **Optional**, Härtung in der Vision „20 Menschen, LAN“, keine Karte; die Last bleibt durch ≤ 4 Abfragen und Sitzungspflicht begrenzt | Hinweis, keine Probe | kein Rate-Limiter im Code (`grep AddRateLimiter` leer) | Optional |

## P — Protokoll ohne Wortlaut (ADR D7)

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| P1 | Markenwort `MARKE-ZQX7` in Rohtext/Titel bei Vorschau und Anlage (Erfolg, 404 für F, 403 für L, 400 `zu-lang`, Einzeilerfehler, 413, ungültiges JSON mit abgeschnittenem Markenwort) | **0 Treffer** im Konsolen- und im Logdatei-Stand (Stufen Information und Debug); die Zeile `schnelleingabe.vorschau` nennt `benutzerId boardId woerter erkannt text` als Zahlen | L2: Markenwort senden, Konsole + `log/*.json` mit `grep -c` | Anlage: 0 Treffer bei Erfolg, 404, 403, 400, 400, [H10] | **Muss** (Vision Leitplanke 11) |
| P2 | Markenwort als `@MARKE`, `class:MARKE`, `label:MARKE`, `MARKE:v`, `due:MARKE`, als `zustaendige:["MARKE"]`, `klasse:"MARKE"`, `labels:["MARKE"]`, `herkunft:["MARKE:v"]` | 0 Treffer (auch nicht in `anfrage.abgewiesen`/`aufgabe.abgewiesen`, in Fehlermeldungen oder Ausnahmetexten) | wie P1 | Zuständige: 0 Treffer, [H10] | **Muss** |
| P3 | Ausnahmepfad: Haken wirft in der Auflösung, SQL-Fehler mit Wortparameter | 500 mit Zeile ohne Wortlaut (keine Parameterwerte in der Meldung) | L1 Haken wirft `InvalidOperationException("MARKE")`-Mutant: Meldung darf das Markenwort nicht aus eigenen Texten nennen | — | Sollte |
| P4 | Zeilen der Anlage bei Flag | `aufgabe.angelegt` unverändert (Benutzer, Aufgabe, Board, Spalte, Nummer) + höchstens `woerter`, `erkannt`, `text` als Zahlen | Zeilenvergleich vorher/nachher | Zeile besteht, [H10] | Sollte |

## F — Flag und Felder an `POST /api/aufgaben` (ADR D8, Agenten)

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| F1 | **D8** `schnelleingabe` nicht-boolsch: `"ja"`, `"true"`, `"false"`, `1`, `0`, `[]`, `[true]`, `{}`, `""` (B, Titel `Login @jb due:morgen`) | 400 `anfrage.ungueltig`, nichts angelegt (Nummer nicht verbraucht), **nie** gedeutet (`0` und `"false"` sind nicht `true`); Tür kommt vor dem Recht oder danach gleichermaßen: F und L erhalten 404/403, B 400 | L2: 9 Werte × B/F/L, Datenbankzählung; Mutant „truthy“ (`ToString()=="true"`, `GetBoolean` ohne Typprüfung, `!= false`) rot | `"ja"`, `1` werden ignoriert, 201, [H4] | **Muss** |
| F2 | `schnelleingabe: null` | wie fehlend: Titel wörtlich (E-2); B 201 | L2 | — | Sollte |
| F3 | `schnelleingabe: false` + Titel mit Mustern + Strukturfelder | Titel wörtlich, Strukturfelder gelten | L2 | — | Muss |
| F4 | **Agent** KEY legt `Login @jb due:morgen class:bug label:ui kd:I0007` **ohne** Flag an, mit und ohne `zustaendige` | Titel wörtlich, Zuständige nur die gesendeten (leer, wenn keine), keine Klasse/Fälligkeit/Herkunft | L2 mit Key | K2 grün, [H1]; 201 mit Key, [H7] | **Muss** |
| F5 | Strukturfelder ohne Flag (US-2): `klasse`, `labels`, `faellig`, `herkunft` | Aufgabe trägt genau diese Felder in **Stand 1**, je gesetztem Feld **eine** Historienzeile (`aufgabe.klasse`, `aufgabe.labels`, `aufgabe.faellig`, `aufgabe.herkunft`), `aufgabe.angelegt` unverändert, Titel wörtlich | L2: `GET /api/aufgaben/{guid}`, Historie lesen | Felder werden ignoriert, [H4] | Muss |
| F6 | Typfehler: `klasse:5`, `labels:"x"`, `labels:[1]`, `labels:[null]`, `faellig:20261216`, `faellig:"2026-13-01"`, `"2026-12-16T00:00"`, `"2026-02-29"`, `herkunft:"kd:1"`, `herkunft:[5]`, `herkunft:[{"a":1}]` | B: 400 mit dem Code des Einzelwegs (`anfrage.ungueltig`, `labels.ungueltig`, `faellig.ungueltig`/Einzelwegcode, `herkunft.ungueltig`), nichts angelegt; **F: 404, L: 403** (Recht vor Wert, E-11) | L2 Tabelle B/F/L × 11 | alle ignoriert → 201, [H4] | **Muss** (500/Ausgang) |
| F7 | Wert-Grenzen der Strukturfelder gleich dem Einzelweg: 20/21 Labels, Label 50/51 cp, Herkunft 20/21, Verweis 100/101 cp, Klasse unbekannt | gleiche Codes wie `PATCH`/`PUT herkunft`: `labels.ungueltig`, `herkunft.zu-viele`, `herkunft.ungueltig`, `klasse.unbekannt` | Differenz zu den Einzelwegen (gleicher Wert, gleicher Code) | — | Muss |
| F8 | Zusammenführung mit Flag: `zustaendige:["mi","ka"]` + `@jb` im Titel; `klasse:"bug"` + `class:bug`; `faellig` + `due:`; `labels:["a"]` + `label:b`; `herkunft` + Wort; 20 Labels gesendet + 1 Wort | `@` ersetzt die gesendeten Zuständigen **ganz**; `class:`/`due:` ersetzen den Einzelwert; Labels und Herkünfte **ergänzen** sich (Dubletten einmal); über 20 insgesamt → 400 | L1 Fallbuch Zusammenführung | — | Muss |
| F9 | **Doppelte JSON-Schlüssel** und Feldnamen: `{"schnelleingabe":false,"schnelleingabe":true}` und umgekehrt, doppeltes `text`/`board`, `Schnelleingabe`/`TITEL` | gleiche Regel wie der Bestand (letzter Schlüssel gewinnt, Feldnamen klein und genau); **Vorschau und Anlage entscheiden gleich** (kein Weg, bei dem das Recht für `board₁` und die Auflösung für `board₂` läuft) | L2: je Doppelung Anlage und Vorschau; Board-Doppelung mit F | Bestand: letzter gewinnt, `TITEL` wird nicht gelesen, [H11] | **Muss** (Board-Doppelung = Grenze) |
| F10 | `klasse`, `labels`, `faellig`, `herkunft`, `zustaendige` je `null` und `[]` | wie fehlend; `klasse:""` ist 400 `klasse.unbekannt` (byte-gleich `"gibtsnicht"`) | L2 | Zuständige `null` = fehlt, [H11] | Sollte |
| F11 | **Fehler in einem Feld** (z. B. 21. Label, `klasse:"x"`, `herkunft:["zz:1"]`, `@pk` stillgelegt) nach schon geschriebenen anderen Feldern | **eine** Transaktion: weder Aufgabe noch Platz noch Zuständige noch Nummer noch Historie; `Nummernkreis.Naechste` unverändert | L1/L2: Zählung vorher/nachher je Fehlerart | — | **Muss** (halber Stand) |
| F12 | Nachtrag + Flag (`zeitpunkt` als Administrator, `due:heute`) | `heute` ist der Kalendertag des **Servers jetzt** (E-8); `zeitpunkt` ändert nur die Historienzeit; ohne Nachtragsrecht 403 `zeitpunkt.recht-fehlt` wie der Bestand | L2 | Bestand Nachtrag gelesen | Sollte |

## S — Wiederholung mit Schlüssel (ADR D10, bedingt auf #39)

Bedingung: die Zeilen gelten ab dem Tag, an dem `karte/39` (ADR-0100, `key`) und `karte/95` beide auf `main` stehen; wer **als Zweiter** auf `main` kommt, führt sie aus. Heute steht #39 nur auf dem eigenen Zweig (`git show karte/39`, [H14]); die Zeilen sind dort **nicht probbar**.

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| S1 | `key:"k4"` + `schnelleingabe:true` + Titel `Login @jb class:bug`; dann Wiederholung mit anderem Titel `@pk`, anderen Feldern, anderem Flag-Wert | erster Aufruf 201; Wiederholung **200 mit dem gespeicherten Stand** (Titel „Login“, `jb`, `bug`), keine zweite Aufgabe, keine Nummer, kein Ereignis, kein Strom | L2 Zählung | `key` ist unbekannt, [H4] | **Muss** (doppelte Karten) |
| S2 | Wiederholung nach Stilllegung von `jb`, Entfernen der Klasse `bug`, Entfernen der Anwendung | 200 (nicht 400): **die Wiederholung liest nur**, die Auflösung läuft nicht (Haken/Zähler: 0 Auflösungsabfragen); die rein formale Zerlegung darf laufen | L1 Haken `NachDerSchluesselsuche` + Zähler | — | **Muss** |
| S3 | Erstaufruf mit `key` und Feldfehler (`klasse:"gibtsnicht"`, `@pk`) → 400, danach der korrigierte Aufruf mit demselben `key` | der 400 hinterlässt **keinen** Schlüsseleintrag (Rollback); der korrigierte Aufruf ist 201, nicht 200 | L2 + Zählung `AufgabeSchluessel` | — | Muss |
| S4 | Form der Tür gilt auch für die Wiederholung: `schnelleingabe:"ja"` mit bekanntem `key` | 400 `anfrage.ungueltig` (Tür) — nur Form und Recht gelten, kein Wertfehler | L2 | — | Sollte |
| S5 | 20 gleichzeitige Aufrufe mit **einem** `key` und Flag (Agent mit KEY) | genau eine 201, 19 × 200 mit derselben `id`, **eine** Nummer, kein 500 | L2 parallel + deterministischer Haken (kein Barrier allein) | — | Muss |

## G — Körper, Übertragung, Wege (beide Wege: `POST /api/aufgaben` und `POST /api/aufgaben/schnelleingabe`)

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| G1 | Content-Length **16 384** B (mit gültigem JSON) | nicht 413; geht bis zur Prüfung des Inhalts | L2 beide Wege | Anlage 201, [H3] | Muss (Gegenprobe) |
| G2 | Content-Length **16 385** B; `Content-Length: 16385` ohne Körper (Abbruch); JSON-Escape-Last (2 000 × U+1F600 als `\ud83d\ude00` = 24 007 B) | **413 `anfrage.zu-gross`** vor dem Puffern, Antwort schließt die Verbindung; Warnung im Log (kein Wortlaut) | L2 beide Wege; Zähler: höchstens 16 KiB + 1 im Puffer | Anlage 413, [H3] | **Muss** |
| G3 | **chunked** 16 385 B und 1 MiB, sowie 100 MiB langsam geliefert | 413 `anfrage.zu-gross` nach höchstens 16 KiB + Rahmen gelesen, Verbindung geschlossen, Worker frei | L2 beide Wege, Zeit bis zur Antwort < 2 s, Server liest nicht den ganzen Körper | Anlage chunked 16 385 und 1 MiB: 413, chunked 16 384 201, [H3] | **Muss** |
| G4 | Content-Length kleiner/größer als der gesendete Körper (CL 10 bei 5 000 B; CL 5 000 bei 10 B und Verbindung offen) | 400 `anfrage.ungueltig` bzw. 408 `anfrage.zu-langsam`, **nie 500**, Verbindung wird geschlossen | L2 rohe Sockets | Bestand `Koerperlesefehler` (Code gelesen, [H14]) | Muss |
| G5 | **Tröpfeln**: CL 600, 1 B alle 0,5 s; und CL 16 000 mit 1 B/s über 30 s | 408 `anfrage.zu-langsam` bei Unterschreiten der Mindestrate **vor** der Fachlogik; Kontrollpaar: derselbe Körper schnell → Erfolg; kein Arbeiter bleibt; **kein eigenes Limit am Weg** (`KoerperlesefehlerTests` bleibt grün) | L2 beide Wege mit echtem Socket, 3 Wiederholungen | Anlage 408 nach 6,5 s, [H8] | **Muss** (Verfügbarkeit) |
| G6 | `Content-Type`: `text/plain`, fehlend, `application/json; charset=utf-16`, `application/jsonp`, `multipart/form-data` | 415 `anfrage.kein-json` nach Ausweis/Recht-Wirkung, vor dem Lesen des Körpers | L2 beide Wege | Anlage `text/plain` und fehlend: 415, [H12] | Muss |
| G7 | Methoden und Pfadvarianten **auf dem neuen Pfad**: `GET`, `HEAD`, `PUT`, `PATCH`, `DELETE`, `OPTIONS`, `X-HTTP-Method-Override: POST` auf `GET`, `/api/aufgaben/Schnelleingabe`, `/api/aufgaben/schnelleingabe/`, `/api/aufgaben//schnelleingabe`, `/api/aufgaben/%73chnelleingabe`, `/api/aufgaben/schnelleingabe/..%2f..`, `/api/aufgaben/schnelleingabe.json` | nur `POST` erreicht die Vorschau; alle anderen Methoden 405 `methode.nicht-erlaubt`, Pfadvarianten 404/400 `weg.unbekannt`/`pfad.ungueltig` und **nie** ein anderer Weg (insbesondere nicht `PATCH/GET /api/aufgaben/{guid}` mit `schnelleingabe` als Kennung); der Überschreibungs-Kopf wirkt nicht | L2 Tabelle; `FalscheMethode`-Abtastung führt den Weg | `GET` fällt heute auf `/api/aufgaben/{guid}` (400 `aufgabe.ungueltig`), `POST` 405, [H6] | Sollte |
| G8 | Neuer Weg in den Abtastungen und der Beschreibung | die Wege-Listen der Abtastungen (Superadmin-Schreibwege, `FalscheMethode.Keys`, Wirkungsprüfung) führen den Weg; Endpunkte-Beschreibung Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, `BeschreibungspruefungTests` mit Beispiel; kein Feld des Wegs mit unbegrenztem Wertevorrat in der Kurzform | Test-Pyramide, Messzeilen vorher/nachher im Bericht | — | Sollte |

## H — Felder und Wörter: Format gleich dem Einzelweg (Differenz)

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| H1 | **Herkunft**: `kd:I0007`, `kd:a:b`, `kd:` (leer), `kd:` + 101 cp, `kd:x y` (Leerraum trennt), `kd:x\u0007`, `kd:x\u200B`, `KD:x`, `:x`, `zz:1` (nicht im Register), `http://x`, `Fehler:Login`, `C:\x` | Token nur bei Form und **registrierter** Anwendung; bekannt + Verweis ungültig → **400 `herkunft.ungueltig`**; unbekannte Anwendung → Text (Wort) bzw. 400 `herkunft.anwendung-unbekannt` (Strukturfeld); Entscheidung je Wort/Feld **gleich** der von `PUT /api/aufgaben/{guid}/herkunft/{element}` für denselben Wert | L2 Differenz zum Einzelweg über alle Werte; Fallbuch | — | **Muss** (Format = Grenze) |
| H2 | Markup und Schema im Verweis: `kd:<script>`, `kd:">`, `kd:javascript:alert(1)`, `kd:'--`, `kd:%00`, `kd:../../x` | wie jeder zulässige Verweis gespeichert (kein Erfolg einer Injektion), Anzeige nur als Text (X1); kein SQL-Fehler 500 | L2 + Zeile aus `dbo.Aufgabenherkunft` | — | Muss |
| H3 | **Fälligkeit**: `due:2026-12-16`, `0000-01-01`, `9999-12-31`, `10000-01-01`, `2026-02-29`, `+3650`, `+3651`, `+0`, `+-1`, `+007`, `+1e3`, `+ 5`, `+99999999999`, `+٣` (arabisch-indisch), `+０５` (Vollbreite), `29.02.` (2026), `30.02.2028`, `31.04.`, `1.1.2027`, `due:2026-12-16T00:00`, `due:morgen,` | ASCII-Ziffern und Pflichtform, sonst **Text**; `+3650` ergibt 12.12.2036 (15.12.2026), `+3651` und `+0` Text; Überlauf (`+99999999999`) Text, **nie 500** (`OverflowException`); `29.02.` im Nichtschaltjahr Text, ab 15.12.2027 → 29.02.2028 | Fallbuch Einheit mit festem `Kalendertag`; Differenz zu `Faelligkeitsregel` für die absoluten Formen | `Faelligkeitsregel` invariant ASCII (Code gelesen) | **Muss** (500) / Sollte (Deutung) |
| H4 | **Labels**: `label:` (leer), `label:"` (offen), `label:"a"b"`, `label:"a  b"`, `label:"a\nb"`, 50 und 51 cp, `label:ui` doppelt, `label:UI` | leer/offen → Text; 51 cp → 400 `labels.ungueltig`; Einzeilerregel und Faltung wie `labels:[…]`; Anführungszeichen im Text nur über das Strukturfeld (akzeptierte Schwäche 6) | Fallbuch + Differenz zu `labels` | — | Sollte |
| H5 | **Zuständige**: `@jb` zweimal, `@JB`, `@jb,`, `@j\u200Db`, `@pk` (stillgelegt), `@zz` | `JB`, `jb,` Text; unbekannt Text; stillgelegt → 400 `zustaendige.stillgelegt`; Dubletten einmal; **binär** (kein SQL-Vergleich mit Faltung/Leerraum-Padding: `jb\u0020` ist kein Wort) | L2 | Strukturfeld: `JB`, `jb `, NBSP, Vollbreite, NUL, ZWJ unbekannt (binär), [H9] | Muss |
| H6 | **Titelrest**: nur Token, Rest > 200 cp, Rest nur aus Leerraum/Füllzeichen, Rest beginnt/endet mit Rückstrich | 400 `titel.ungueltig` (Anlage) / `fehler` (Vorschau); nichts angelegt | Fallbuch | Bestand `Titelregel` | Muss |

## X — Fremdtext in der Oberfläche (Vorschau, `aufgabe-neu-vorschau.js`)

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| X1 | Wörter, Resttitel, Personenname (Superadmin pflegt `Name` = `<img src=x onerror=…>`), Klassenbezeichnung (`<svg onload=…>`), Herkunftsverweis, Fehlermeldung | alles **nur über `textContent`/`createTextNode`**; im Container der Vorschau 0 Elemente `img`, `svg`, `script`, kein Ereignisattribut, kein Skript läuft | E2E (Browser-Eigenes, erlaubt): Fremdtext anlegen, tippen, `querySelectorAll` zählt 0; Positivkontrolle: das Markenwort steht als Text da | — | **Muss** |
| X2 | Statische Senkenprüfung | `HtmlSenkenTests.R9` bleibt **unverändert** (die exakte Menge der `innerHTML`/`href`/`location`-Zeilen); `aufgabe-neu-vorschau.js` fügt keine hinzu; Mutant `innerHTML = …` oder `href = verweis` macht R9 rot | Mutante auf committetem Stand | R9 besteht (exakte Menge gelesen, [H14]) | **Muss** |
| X3 | Herkunfts-Plakette als Link | kein `href` aus dem Verweis (kein `javascript:`-Schema möglich); die Plakette ist Text | R9 + E2E: `a`-Elemente im Container = 0 | — | Muss |
| X4 | Klassenfarbe in `style` | nur Palette oder `#rrggbb` aus der Antwort (der Server prüft beim Anlegen der Klasse); der Browser setzt den Wert über eine Eigenschaft (`style.setProperty('--farbe', …)`), nie über `cssText`/Attribut-String | Mutante `cssText` rot | Server prüft `Klassenfarbe` (Code gelesen) | Sollte |
| X5 | Fehlerantworten der Vorschau (404/403/401/413/415/5xx) | der Dialog zeigt eine feste Meldung („Vorschau nicht verfügbar“), **nie** den Antwortkörper; Strg+Enter legt trotzdem an | Modultest mit verzögert antwortendem Fake (`gemeinsam/gelerntes.md`) + E2E | — | Sollte |

## Z — Vorschau gleich Anlage (Klasse der Zeilen U, H, F, L)

| # | Angriff | Erwartung danach | Abnahme-Probe | heute | Gewicht |
|---|---|---|---|---|---|
| Z1 | **Differenzsatz** über das Fallbuch (mindestens: alle Titel des R00150, jede Zeile aus U, H, L, F8 und die 12 Muster `a@b.de`, `Fehler:Login`, `Review due:Freitag`, `x:y`, `http://x`, `12:30`, `C:\x`) | je Fall: Vorschau.`titel` = Titel der Aufgabe, Felder gleich (Zuständige, Klasse, Labels, Fälligkeit, Herkunft), `text` = was nicht gedeutet wurde, `fehler[0].code` = Code des 400 der Anlage; gelesen über `GET /api/aufgaben/{guid}` | L1 Differenzprobe mit demselben Fallbuch; Mutante „NFC nach der Zerlegung nur in der Vorschau“ und „Vorschau mit anderer Zerlegung/Reihenfolge“ rot | — | **Muss** |
| Z2 | Zeit: `heute` über Mitternacht und Sommerzeitwechsel (Provider fest) | `morgen` = heute + 1 Kalendertag, `+N` in Kalendertagen (nicht Stunden), `TT.MM.` nächstes Vorkommen; Vorschau und Anlage rechnen mit **demselben** Provider-Aufruf pro Anfrage | L1 mit festem `Kalendertag`: 28.03.2027 (Zeitumstellung), 31.12.2026 23:59:59, 29.02.2028 | `Faelligkeitsregel` ist kalendertagbasiert | Sollte |

---

## Mutanten (der Entwickler legt sie als Proben neben die Tests; jeder Mutant muss mindestens eine Zeile rot machen)

| Mutant | macht rot |
|---|---|
| Auflösung (Personen/Klassen/Anwendungen) **vor** der Rechtprüfung der Vorschau | O1, O2, O3, O13 |
| Vorschau antwortet 404/403 mit anderem Körper als die Anlage | O1, O2 |
| Vorschau mit `.AuchMitKey()` | O8, O9, G8 |
| Klasse gegen die **Summe der sichtbaren Boards** statt gegen das Anlageboard | M2, M3, M4, M7 |
| Anlage verlässt sich auf Ergebnis/Zwischenspeicher der Vorschau | W1 |
| Auflösung außerhalb der Transaktion / ohne Anwendungssperre | W3, W4 |
| Abfrage **je Wort** statt Mengenabfrage | L1, L3, W7 |
| Obergrenze 20 erst **nach** der Auflösung | L1 |
| Schlüsselwort per `ToUpperInvariant()`/`ToLowerInvariant()` verglichen | U2 |
| Länge in UTF-16-Einheiten (`.Length`) | U10 |
| Flag „truthy“ gelesen (`ToString()=="true"`, `GetBoolean` ohne Typprüfung) | F1 |
| Titel immer gedeutet (Flag ignoriert) | F4, F3 |
| Protokollzeile mit `text`/Wort im Wortlaut | P1, P2 |
| `innerHTML`/`href`/`cssText` in `aufgabe-neu-vorschau.js` | X1, X2, X3, X4 |
| Vorschau schreibt (Nummer verbraucht, Ereignis) | O13 |
| Eigenes Größenlimit/`ReadFromJsonAsync` am neuen Weg | G2, G3, G5 |
| Feldprüfung weicht vom Einzelweg ab (kein Einzeiler, andere Faltung, Ziffern kulturabhängig) | F7, H1, H3, H4, Z1 |
| `key`-Treffer parst/löst auf vor dem Schlüsselabgleich | S1, S2 |
| `int.Parse` ohne Überlaufschutz bei `due:+N` | H3 |

## Entscheidungen (offen, mit Empfehlung — der Director entscheidet oder reicht an den PO)

- **E-1 Kandidatengrenze vor der Auflösung.** Mehr als 20 verschiedene Zuständige/Labels/Herkünfte werden **vor** der Mengenabfrage erkannt (400/`fehler`), die Abfrage trägt höchstens 20 (+1). Empfehlung: ja — sonst trägt eine 2-KiB-Eingabe ~660 Kandidaten in die Abfrage und „Arbeit ≤ k × Buchung“ gilt nur am Zähler der Abfragen, nicht an der Größe (L1).
- **E-2 `schnelleingabe: null`** wie fehlend. Empfehlung: ja (Hausregel `zustaendige`/`spalte`).
- **E-3 `text` fehlt/kein String/leer**: Wert, nach dem Recht (wie `titel` heute: `titel:5` für F → 404); B bekommt 400 `anfrage.ungueltig` (fehlt, Typ), Leere → `fehler[titel.ungueltig]`. Empfehlung: so.
- **E-4 `schnelleingabe.zu-lang` nach dem Recht**, vor der Zerlegung (ADR sagt „vor jeder Abfrage“, die Rechtprüfung ist selbst eine Abfrage). Empfehlung: Reihenfolge Tür → Recht → Länge → Zerlegung → Auflösung; die Länge verrät kein Geheimnis, es geht um Gleichheit mit der Anlage (Sollte).
- **E-5 Zählung der 2 000** an der **Speicherform** (nach Einzeiler und NFC, in Codepunkten) wie `Titelregel`/`Labelregel` („eine Zählung für alle Feldregeln“). Empfehlung: ja.
- **E-6 Doppelte JSON-Schlüssel** bleiben „letzter gewinnt“ wie der Bestand; keine neue Tür. Empfehlung: ja, mit Zeile F9.
- **E-7 Antwort der Vorschau enthält die Klassenfarbe**: ja, nur aus der Liste des Anlageboards (Gestalter zeigt sie).
- **E-8 `heute` bei Nachtrag** = Kalendertag des Servers **jetzt**; `zeitpunkt` wirkt nur auf die Historie. Empfehlung: ja (Sollte).
- **E-9 Ratenbegrenzung der Vorschau**: keine (Optional, LAN, ≤ 4 Abfragen, Sitzungspflicht). Empfehlung: nein, keine Karte.
- **E-10 Einzeilerfehler des Rohtexts in der Vorschau**: Status 200 mit `fehler:[{feld:"titel",code:"titel.ungueltig"}]`, in der Anlage 400 `titel.ungueltig` (ADR: „Statuscodes nur für Tür, Recht, Größe“). Empfehlung: so (Zeile U3).
- **E-11 Typ- und Wertfehler neuer Strukturfelder** werden **nach** dem Recht gemeldet (Typfehler wie `titel:5` heute); nur die JSON-Tür (ungültiges JSON, Surrogate) steht davor. Empfehlung: ja, orakelfrei und einfach (Zeile F6).
- **E-12 Keine Ausnahme für `S`-Zeilen** vor dem Tag, an dem #39 auf `main` steht: Probe nach Merge des Zweiten.

## Nicht abgedeckt

- **L3 (Webserver/Proxy)**: nicht vorhanden; Kestrel ist die Linie.
- **Wanduhr-Ziele** (p95 < 300 ms bei 20 tippenden Menschen): bewusst Abnahme-Probe der Messung im Bau, nicht Gate (`zeitkriterien.md`).
- **Browser-Zustandsfragen** der Vorschau (entprellen, veraltete Antworten, Strg+Enter ohne Warten, Barrierefreiheit): UX-Review, keine Sicherheitsgrenze.
- **Domänenfragen der Grammatik** ohne Sicherheitsfolge (Reihenfolge der Wörter, Resttitel-Leerzeichen): Fallbuch des Entwicklers.
- **#97/#96/#98** (Duplizieren, Liste, Nummer): eigene Matrizen, sobald sie die Zerlegung je Zeile/den Schreibkern nutzen.

## Probenprotokoll „heute“ ([Hn])

Stand `karte/95` 7485c1fd, gebaut in eigener Kopie (`git archive` + `touch`, Ziel `target-95-srev`), gestartet gegen eigene Test-Datenbank auf freiem Port über https; Konten `mi`, `jb`, `ka`, `pk`, `xx`; Boards „Entwicklung“ und „Personal“.

- **H1** Anlage K1/K2: 201, `Titel` und `zustaendige` unverändert, keine Felder.
- **H2** F (`xx`): 7 Körpervarianten (gültig, mit Flag, `titel:""`, 5 000 Zeichen, unbekannter Zuständiger, alle neuen Felder, Spalte 99) und `board` unbekannt/`A B` → **eine** Antwort `404 {"fehler":"board.nicht-gefunden"}`; L (`ka`): **eine** Antwort `403 {"fehler":"recht.fehlt"}`.
- **H3** CL 16 384 B: 201; CL 16 385 B: 413; chunked 16 384: 201; chunked 16 385 und 1 MiB: 413; Körper `{"fehler":"anfrage.zu-gross"}`.
- **H4** `schnelleingabe` `"ja"`/`1`/`true`, `klasse` `"ops"`/`5`, `labels:"x"`, `faellig`, `herkunft`: alle **201**, Felder verworfen, Titel unverändert (rot für F1, F5, F6, M3).
- **H5** Titel mit U+202E: 400 `titel.ungueltig`; `＠jb`: 201 unverändert; `DİE:morgen`: 201; `Login`+U+2800: 201 `Login`; U+3164 allein: 400; `\ud800`: 400 `anfrage.ungueltig`.
- **H6** `POST /api/aufgaben/schnelleingabe`: B 405 `methode.nicht-erlaubt`, anonym 401, Key 405, `GET` 400 `aufgabe.ungueltig` (fällt auf `/api/aufgaben/{guid}`).
- **H7** Nur-Sitzung-Weg `POST /api/wer/keys`: Key 403 `anmeldung.sitzung-erforderlich`; Key + Cookie 403; ungültiger Key 401 `anmeldung.erforderlich`; ohne Ausweis 401. `POST /api/aufgaben` mit Key: 201 (Key-Weg).
- **H8** Tröpfeln CL 600, 1 B/0,5 s: Antwort 408 `anfrage.zu-langsam` nach 6,5 s.
- **H9** Strukturfeld `zustaendige`: `JB`, `jb `, `jb`+NBSP, Vollbreite `ｊｂ`, NUL, ZWJ → 400 `zustaendige.unbekannt`; `jb` → 201 (binär).
- **H10** Markenwort `MARKE-ZQX7` in Titel/Zuständige bei 201, 404, 403, 400, 400: 0 Treffer in Konsole und Logdatei.
- **H11** Doppelte Schlüssel: der letzte gewinnt (`titel`, `board`: F mit `board` zuerst „personal“, zuletzt „entwicklung“ → 404, umgekehrt → 201 auf „Personal“); `zustaendige:null` = fehlt; `TITEL`/`Titel` werden nicht gelesen (400).
- **H12** Archiviertes Board: 404; `board:"A B"`: 404; `board:null`/fehlend: 400 `board.fehlt`; `titel` fehlt für B 400 `titel.ungueltig`, für F 404; `titel:5` für F 404; `text/plain` und fehlender Typ: 415 `anfrage.kein-json`; S legt an: 201.
- **H13** .NET 10 Faltung: `"ſ".ToUpperInvariant()` = `S` (also `claſſ`→`CLASS`), `string.Equals("claſſ","class",OrdinalIgnoreCase)` = `false`; Kelvin `K`.ToLowerInvariant() = `k`, `OrdinalIgnoreCase` gegen `k` `false`; `İ` bleibt `İ`; `ı` ≠ `i`; White_Space: U+0009–000D, 0020, 0085, 00A0, 1680, 2000–200A, 2028, 2029, 202F, 205F, 3000 (davon Cc/Zl/Zp verwirft der Einzeiler); NFC lässt `＠` unverändert.
- **H14** Code gelesen: `Aufgabenendpunkt` (Reihenfolge Tür → `AufgabeAnlegen`), `AufgabeAnlegen` (Recht vor Wert, Haken `NachDerAufloesung`, `IstBoardAmAnlageortAktivAsync`), `Aufgabenanlegeschritt`, `AufgabenherkunftTransaktion` (Sperre Anwendung), `KlassenwahlRepository`, `Keyfreigabe`/`Anmeldepflicht` (Standard Nur-Sitzung, 403 `anmeldung.sitzung-erforderlich`), `Jsonanfrage.LiesBegrenztAsync` (16 KiB vor dem Puffern, chunked +112 KiB Rahmen), `HtmlSenkenTests.R9` (exakte Menge), `KoerperlesefehlerTests` (verbietet eigene Kestrel-Limits); `git show karte/39` für ADR-0100 (Wiederholung liest nur).
- **H15** `GET /api/personen` als `xx`: alle Personen mit `name`, `zustand`, `art`, `mitBenutzer` — für jeden Angemeldeten.

Die Probeninstanz, ihre Test-Datenbank und alle Probedateien wurden nach dem Lauf entfernt; nichts davon ist committet.
