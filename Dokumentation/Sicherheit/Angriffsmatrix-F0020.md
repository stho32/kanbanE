# Angriffsmatrix I0208 F0020 — Hangul-Füller und Braille-Leerzeichen als nicht sichtbar

**Karte**: #222 · **Anforderung**: [R00081](../../Anforderungen/R00081-fuellzeichen-in-einzeiligen-feldern-als-nicht-sichtbar.md) (K1–K7) · **Grundlage**: R00061 (Einzeilerregel, K4 ZWJ/ZWNJ), [ADR-0052](../ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md) Teil 2, [X00014](../Architektur/Aspekte/X00014-texteingaben-an-der-grenze.md), WBS F0020 B0799–B0804, PO-Entscheidungen 2026-12-03 (`AI-Team/po-entscheidungen.md`, Zeilen 165–170), Matrix [I0207](Angriffsmatrix-I0207.md) als Vorbild
**Stand**: `karte/222` @ `6fd05738` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 222-security-reviewer-1, 2026-12-03
**Zweck**: Abnahme für den Bau. Jede Zeile ist ein Test, den der entwickler zuerst baut (Gegeben → Eingabe → Erwartet). Die Zeilen decken die **Klasse** ab („Doppelgänger und leere Werte durch leer dargestellte Zeichen“), nicht nur die fünf genannten Zeichen: Wo eine Zeile „je X“ sagt, ist die ganze Liste ein Testfall mit Aufzählung. Beispielzeichen stehen durchweg als `\uXXXX` (außerhalb der BMP als `U+XXXXX`); echte unsichtbare Zeichen stehen nirgends in dieser Datei.

## Schutzziel und Bedrohungsmodell

1. **Sichtbarkeit**: Kein einzeiliges Feld außer `repository` nimmt einen Wert an, den eine Oberfläche leer zeigt (nur Füllzeichen und Leerraum). Der Fehler ist der Feldcode wie bei leerem Wert.
2. **Kein Doppelgänger**: Ein Wert, der sich von einem vorhandenen nur durch Füllzeichen am Rand unterscheidet, wird nie ein zweiter Eintrag (Klasse, Signal, Anwendung, Key-Name je Benutzer, das eingebaute Signal „Fällig“, Label einer Aufgabe, Boardadresse).
3. **Die Umgehung über ZWJ/ZWNJ bleibt zu** (R00061 K4): Ein Füllzeichen trägt keinen Verbinder; nach dem Trim steht nie ein Verbinder am Rand.
4. **Altwerte** bleiben lesbar und unverändert, blockieren keine fremde Aktion, und jeder Schreibweg prüft neu (nie beim Lesen).
5. **Kein neues Leck, kein 5xx**: Die Abweisung protokolliert Grund und Feldcode, nie den Text; die Regel läuft in einem Durchlauf je Rand.

**Bedrohungsmodell.** Daten sind Namen, Titel und Bezeichnungen, die andere Nutzer sehen und auf deren Eindeutigkeit sie sich verlassen (Klasse, Signal, Anwendung, Key, Label); die Rollen reichen vom Konto der niedrigsten Rolle (`mi` darf Personen, eigenen Key, Boards und Aufgaben mit Recht anlegen, geprobt) bis zum Superadmin, die Grenze ist die Zeichenregel an der API-Tür und der eindeutige Index dahinter. STRIDE: **S** (Doppelgänger gibt sich als „Alpha“ oder als das eingebaute „Fällig“ aus), **T** (Altwert und Rand verändern gespeicherte Werte still), **R** (Historie und Zuständige zeigen leere Namen), **I** (Protokoll darf keinen Text tragen), **D** (Rand-Trim muss linear laufen), **E** nicht berührt (Rechte werden vor der Regel geprüft, F-Gruppe). Mandanten gibt es nicht; die Grenze zwischen Nutzern ist das Recht je Board.

## Akteure, Linien, Kontrollpaar

| Kürzel | Wer |
|---|---|
| N0 | ohne Sitzung: kein einzeiliges Feld an einem anonymen Weg (`POST /api/sitzung`, `/api/einrichtung/*` nehmen nur Form- und Geheimfelder; begründet aus der Beispieltabelle der Beschreibungsprüfung) |
| N1 | `mi`, Konto niedrigster Rolle, Passwort gewechselt; mit Recht `bearbeiten` auf Board `probe`, ohne Recht auf Board `fremd` |
| SA | Superadmin mit Sitzung (Klassen, Signale, Anwendungen, Benutzer; geprobt: `mi` bekommt dort 403 `recht.fehlt`) |

- **L1 Einheit**: `Einzeiler.Pruefe(string?)` (ungültig = `null`), Tests in `KanbanE.BL.Tests/Fremdtext/EinzeilerTests`.
- **L2 Instanz**: HTTPS über den API-Treiber mit **rohem Körper** gegen eine eigene Instanz mit eigener Test-Datenbank (`Latin1_General_100_CI_AS_SC_UTF8`); der echte Einstieg samt Middleware-Kette wird durchlaufen. Alle Wege der Beispieltabelle der Beschreibungsprüfung, die ein einzeiliges Feld tragen.
- **L-DB Integration**: Index und Kollation brauchen die echte Test-Datenbank (eine App-Vorabfrage allein beweist nichts).
- **L-Browser**: nur K7 (Fehler am Feld für einen Altwert); die Masken senden den Rohtext an dieselben Wege (kein `trim()` an diesen Feldern, `aufgabe-felder.js:514` wählt nur die Meldung), alle Eingänge sind damit über L2 abgedeckt.
- **L3 Proxy**: nicht im Projekt (Kestrel direkt), nicht abgedeckt.

**Schreibweise**: `X` steht für ein Zeichen der festen Liste (`\u115F`, `\u1160`, `\u3164`, `\uFFA0`, `\u2800`), `V` für `\u200D` bzw. `\u200C`; Teilstrings wie `"AlXpha"` sind mit eingesetztem `X` zu lesen.

**Kontrollpaar** (heute **und** danach gleich; wer die Regel so baut, dass auch diese Zeilen fallen, misst nichts): SA `POST /api/klassen` `{"schluessel":"beta","bezeichnung":"Beta","farbe":"amber"}` → **201**; N1 `POST /api/aufgaben` `{"titel":"Login reparieren","board":"probe"}` → **201**; Koreanisch und Braille mit sichtbaren Zeichen `"\uAC00\uB098"`, `"\u2801\u2803"` und `"Al\u3164pha"` (Mitte) → **201**, Wert Zeichen für Zeichen gelesen.

**heute** = am 2026-12-03 geprobt: Stand `6fd05738`, eigener Build, eigene Instanz auf freiem Port, eigene Test-Datenbank (wieder gelöscht), nie `kanbanE_Demo`. „begründet“ = aus dem Code gelesen, nicht gefahren.

## A — Zeichenregel (L1, danach je Weg L2 mit dem Code des Felds)

Muss, wo nicht anders genannt. Die fünf Zeichen, die drei Positionen und der gemischte Rand sind je **ein** Testfall mit Aufzählung.

| # | Stufe | Eingabe | erwartet danach | heute (geprobt, L1; L2 siehe E) |
|---|---|---|---|---|
| A1 | Muss | je X: `"X"`, `"XX"`, `" X "`, `"\u3000X\u00A0"` | ungültig | gültig, Wert unverändert (alle fünf, alle Formen) |
| A2 | Muss | alle fünf `"\u115F\u1160\u3164\uFFA0\u2800"`; Mischung `" \u3164 \u2800 \u00A0 \u3000 \u115F "` | ungültig | gültig |
| A3 | Muss | Rand je X: `"AlphaX"`, `"XAlpha"`, `" X Alpha X "`, `"XXAlphaXX"` | `"Alpha"` | unverändert (X bleibt stehen) |
| A4 | Muss | gemischter Rand bis zum Fixpunkt: `" \u3164 \u2800Alpha\uFFA0 \u115F "`, `"\u3000\u3164Alpha\uFFA0\u3000"`, `"\u00A0\u3164Alpha"`, `"\u3164\u3164\u3164x\u3164"` | `"Alpha"`, `"Alpha"`, `"Alpha"`, `"x"` | X bleibt stehen |
| A5 | Muss | Mitte je X: `"AlXpha"`, `"Al X pha"`, `"\u2801\u2800\u2803 Blindenschrift"` | unverändert | unverändert (Regression) |
| A6 | Muss | Kontrollen: `"Alpha"`, `"\uAC00\uB098"`, `"\u1100\u1161"` (Jamo-Paar ohne Füller) | `"Alpha"`, unverändert, `"\uAC00"` (NFC) | gleich |
| A7 | Sollte | Jamo-Folge mit Füller am Rand: `"\u1100\u1160"`, `"\u115F\u1161"` | `"\u1100"`, `"\u1161"` (Trim wortgetreu; kein Sicherheitsthema, Q5) | unverändert |
| A8 | Muss | Der Trim versteckt nichts Verbotenes: `"\u3164\u0007"`, `"\u3164\u202E"`, `"Alpha\u3164\u200B"` | ungültig (Verbotsprüfung über den Rohtext **vor** dem Trim) | ungültig (Regression) |
| A9 | Muss | **Idempotenz und Rundlauf**: für jeden Fall aus A–C gilt `Pruefe(Pruefe(x)) = Pruefe(x)`; der gelesene Wert, unverändert erneut gesendet (PUT, PATCH), ergibt denselben Wert ohne 409 gegen sich selbst | wahr | Referenzskizze im Scratchpad idempotent über 299 592 Folgen (siehe Probenachweis) |
| A10 | Muss | `"\u3164\u0301"` (Füller + Kombinationszeichen) | ungültig (nach dem Trim bleibt nur ein nicht sichtbares Zeichen); L2: 400 mit Feldcode | **gültig**, `"\u3164\u0301"` angenommen (Lücke, die A1 allein nicht schließt) |
| A11 | Muss | `"Cafe\u0301"`, `"\u0915\u093F"` (endet auf Mc), `"\u2764\uFE0F"`, `"1\uFE0F\u20E3"` | `"Caf\u00E9"`, unverändert, unverändert, unverändert (der Trim frisst keine Kombinationszeichen an sichtbaren Zeichen) | gleich |

## B — Verbinder neben Füllzeichen (Umgehung von R00061 K4)

| # | Stufe | Linie | Eingabe | erwartet danach | heute |
|---|---|---|---|---|---|
| B1 | Muss | L1, L2 | je X und je V: `"XVAlpha"`, `"AlphaVX"`, `"AlXVpha"`, `"AlVXpha"`, `"XVX"`, `"xVXVy"`; L2 in N1 `titel` (Aufgabe) und SA `bezeichnung` (Klasse) | ungültig / 400 mit Code des Felds, nichts angelegt | gültig (L1 alle fünf geprobt; L2: Titel `"\u3164\u200D\u3164"` und `"\u3164\u200DAlpha"` je 201, Klasse `"\u3164\u200D\u3164"` 201) |
| B2 | Muss | L1 | **Eigenschaft über alle Folgen** bis Länge 6 aus {`a`, `\u3164`, `\u2800`, Leerzeichen, `\u200D`, `\u200C`, `\u034F`, `\u0301`}: ein angenommener Wert beginnt und endet nie mit `\u200D`/`\u200C`, ist idempotent und trägt ein sichtbares Zeichen | wahr für alle 299 592 Folgen | Referenzskizze: wahr; **Mutant** „Füllzeichen zählt als Träger“: 19 176 Verstöße (`"aaaa\u200D\u3164"` → `"aaaa\u200D"`, danach nicht idempotent) |
| B3 | Muss | L1 | Kontrollen: `"U+1F468 U+200D U+1F469"`, `"\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645"`, `"a\u200Db"`, `"x\u200C\uAC00"` | gültig, unverändert | gleich |
| B4 | Muss | L1 | `"a\u200D b"` (Verbinder neben Leerraum) | ungültig | ungültig (Regression) |

## C — Kombinationszeichen und leer dargestellte Zeichen außerhalb der Liste

Die feste Liste (PO Zeile 165) bleibt. Die Zeilen unterscheiden, was **Teil der Umgehung** ist (Muss, wenn Q1 „ja“) und was **Restrisiko** bleibt (Q2). Geprobt: Der Index (`Latin1_General_100_CI_AS_SC`) setzt U+034F, U+180B–U+180D, U+180F, U+FE00–U+FE0F, U+FFF0–U+FFF8 und U+2065 mit „leer“ gleich (409 neben „Alpha“, ohne Füllzeichen davor), **nicht** aber U+17B4, U+17B5, U+E0100–U+E01EF, Private Use und keines der fünf Füllzeichen.

| # | Stufe | Linie | Eingabe | erwartet danach | heute (geprobt) |
|---|---|---|---|---|---|
| C1 | Muss, wenn Q1 = ja | L1, L2 | ignorierbares Kombinationszeichen **ohne tragendes Zeichen davor** (Anfang, Leerraum, Füllzeichen oder ein anderes solches Zeichen davor); je Zeichen der Liste U+034F, U+17B4, U+180B, U+FE0F, U+E0100: `"Alpha\u3164\u034F"`, `"\u034F\u3164Alpha"`, `"\u034FAlpha"`, `"Alpha \u034F"`, `"Alpha\u034F\u034F"`, `"x\u200D\u034F"` | ungültig / 400 mit Feldcode; in Klasse neben „Alpha“ kein zweiter Eintrag | **gültig**: Klasse `"Zeta\u3164\u034F"` und `"\u034F\u3164Zeta"` neben „Zeta“ je 201 (der Index trennt nur am Füllzeichen); Person `"Alpha\u3164\u034F"` 201 |
| C2 | Muss | L1, L2 | Kontrollen zu C1: `"\u2764\uFE0F"`, `"\u1820\u180B"`, `"Alpha\u034F"` (Zeichen **hinter** einem tragenden Zeichen) | gültig, unverändert | gültig (Regression) |
| C3 | Sollte | L1, L2 | sichtbares Kombinationszeichen hinter Füllzeichen: `"Alpha\u3164\u0301"` | gültig, unverändert gespeichert, in Klasse neben „Alpha“ 201 (der Akzent ist sichtbar, Q3); nie 5xx, nie zu `"Alpha"` gekürzt | gleich (201) |
| C4 | Sollte (Restrisiko, hingenommen) | L2 | ohne Füllzeichen und Leerraum: Klasse `"Alpha\u17B4"`, `"Alpha"` + U+E0100 neben „Alpha“; Label `["ui","ui\u034F"]`; Titel/Person/Boardtitel `"Alpha\u034F"` | 201 bzw. zwei Labels (außerhalb der Liste, Q2) | 201; Labels `["ui2","ui2\u034F"]` bleiben zwei (Faltschlüssel ist `BIN2`); Klasse `"Alpha\u034F"`, `"Alpha\uFE0F"`, `"Alpha\u180B"`, `"Alpha\uFFF0"`, `"Alpha\u2065"` je 409 durch den Index |
| C5 | Sollte | L2 | Private Use `"Alpha\uE000"` | 201 (schriftabhängig dargestellt, Q2) | 201 |

## D — Eindeutigkeit über alle eindeutigen Felder (L2 + L-DB)

Eindeutig sind: Klasse und Signal (`bezeichnung`), Anwendung (`name`), Key-Name je Benutzer (nur aktive Keys), Labels je Aufgabe (Faltschlüssel), Boardadresse (`slug`). Nicht eindeutig sind Person, Benutzer, Boardtitel und Aufgabentitel: dort wirkt nur der Trim, und die Person bleibt über das Kürzel unterscheidbar. Index-Kollation und Spaltenmaße: `UX_Klassenvorgabe_Bezeichnung`, `UX_Signal_Bezeichnung` (60), `UX_Anwendung_Name` (120, Regel 60), alle `Latin1_General_100_CI_AS_SC`; `UX_ApiKey_AktiverName` (64) **ohne eigene Kollation** (Datenbank-Standard, siehe D12).

| # | Stufe | Gegeben → Anfrage | erwartet danach | heute |
|---|---|---|---|---|
| D1 | Muss | SA, „Alpha“ in Klasse, Signal, Anwendung und eigenem Key; je Feld und je X: `POST` `"AlphaX"`, `"XAlpha"`, `"XAlphaX"` | 409 `klasse.bezeichnung-vergeben`, `signal.bezeichnung-vergeben`, `anwendung.name-vergeben`, `key.name-vergeben`; Anzahl gleich | **201**, zweiter gleich aussehender Eintrag (geprobt: Klasse mit `\u3164`, `\u2800` vorn und hinten, `\uFFA0`, `\u115F`; Signal `"Fällig"` + `\u3164`/`\u2800`; Anwendung `\uFFA0`; Key `\u115F`, `\u2800`) |
| D2 | Muss | Klasse „Beta“ und „Alpha“; `PUT` Beta → `"Alpha\u1160"`; ebenso Signal und Anwendung | 409, „Beta“ heißt weiter „Beta“ | 200 (begründet, gleicher Pfad wie D1) |
| D3 | Muss | Groß/Klein mit Füllzeichen: `"ALPHA\u3164"`, `"alpha\u2800"` | 409 | 201 (begründet: `CI`-Index) |
| D4 | Muss | **eingebautes Signal „Fällig“**: `POST /api/signale` `"Fällig\u3164"`, `"\u2800Fällig"`, `"FÄLLIG\uFFA0"` | 409 `signal.bezeichnung-vergeben` (über `CK_Signal_BezeichnungNichtFaellig`, `SignalRepository.cs:119`); Kontrolle `"Fällig"` → 409 | **201** für `"Fällig\u3164"` und `"Fällig\u2800"` (ein Signal, das dem eingebauten gleicht); Kontrolle 409 |
| D5 | Muss | Selbstkollision: Klasse „Beta“, `PUT` auf sich selbst mit `"Beta\u2800"` | 200, gelesen `"Beta"`, kein 409 gegen sich selbst | 200, `"Beta\u2800"` gespeichert (begründet) |
| D6 | Muss | zwei Anfragen gleichzeitig: `POST` `"Gamma"` und `"Gamma\u3164"` (je 20 Wiederholungen) | genau eine 201 und eine 409, nie zwei 201; die Entscheidung fällt der Index (Test-Datenbank), nicht eine Vorabfrage | **zweimal 201** |
| D7 | Muss | Länge zählt den **gespeicherten** Wert, an beiden Grenzen: Klasse und Signal `"x"×60 + "\u3164"` (60 + 1), `"x"×61 + "\u3164"`; Key 64, Anwendung 60, Label 50 gleich | 60 + Füllzeichen: 201, gespeichert 60; 61 + Füllzeichen: 400 `*.ungueltig` (Q6) | 400 `klasse.bezeichnung-ungueltig` (geprobt, Klasse 60 + 1) |
| D8 | Muss | Mitte: Klasse `"Al\u3164pha"` neben „Alpha“ | beide 201 (PO-Entscheidung); die Probe belegt, dass der Index die Mitte trennt: keines der fünf Zeichen ist in `CI_AS_SC`, `CI_AI_SC` oder `BIN2` am Ende, am Anfang oder in der Mitte gleich „Alpha“ | 201 (geprobt, Index-Scan über 198 624 Skalarwerte) |
| D9 | Muss | Boardadresse: Board „Alpha“, dann Titel `"Alpha\u3164"` bzw. `"Al\u3164pha"` | `"Alpha\u3164"` → 409 `board.adresse-vergeben`; `"Al\u3164pha"` → 201, Adresse `al-pha` | gleich (Regression, geprobt) |
| D10 | Muss | Labels: `["ui","ui\u3164"]`, `["ui","UI\u2800"]` | ein Label `ui` (erstes gewinnt; Faltschlüssel aus dem getrimmten Wert) | zwei Labels `["ui","ui\u3164"]` |
| D11 | Muss | 20 verschiedene Labels plus `"l00\u3164"` (Dublette nach dem Trim); 21 verschiedene Labels | 200 mit 20 Labels; 21 verschiedene → 400 `labels.ungueltig` (LA6 bleibt) | 400 für die erste Liste (Füllzeichen zählt als 21.; geprobt mit `"x\u3164"`), 400 für die zweite |
| D12 | Sollte | Kollation von `ApiKey.Name`: Der Index erbt den Datenbank-Standard. In einer Datenbank mit `Latin1_General_CI_AS` oder `SQL_Latin1_General_CP1_CI_AS` setzt der Index U+2800 mit „leer“ gleich und fasst über 150 000 Nicht-Latin-Zeichen zusammen (geprobt als Skalarvergleich, 154 350 gleich „Alpha“ am Ende). Die Test-Datenbank (`..._CI_AS_SC_UTF8`) zeigt das nicht | Hinweis ohne Test: Spalte mit eigener Kollation wie die Geschwister (eigene Härtung, nicht Teil der Karte) | — |

Mutant **D-M1**: Eindeutigkeit nur über eine App-Vorabfrage statt Index → D6 rot. Mutant **D-M2**: Länge vor dem Trim → D7 rot. Mutant **D-M3**: Faltschlüssel vor dem Trim → D10/D11 rot.

## E — Nur Füllzeichen: jedes einzeilige Feld, jeder Weg (K2, K3)

Muss. Die Abtastung (d) aus R00061 K5 wird um vier Werte erweitert: `"\u3164"`, `"\u2800"`, `"\uFFA0"`, `"\u115F\u1160"`, je einzeln in jedes `einzeilig`-Feld der Beispieltabelle (15 Felder, 13 ohne `repository`, 52 Proben). Danach ist **jede** Antwort 400 mit dem Code des Felds (`*.ungueltig`, nie `anfrage.ungueltig`, nie 2xx, nie 5xx), die Lesesicht ist gleich, und der Zähler „jedes Feld geprobt“ stimmt. Die bestehende Prüfung `code.EndsWith("ungueltig") && code.Contains(feld.Name)` muss für den Boardtitel angepasst oder erfüllt werden (Q4).

| # | Weg und Feld | Akteur | Code danach | heute (geprobt) |
|---|---|---|---|---|
| E1 | `POST /api/personen` `name` | N1, SA | `name.ungueltig` | 201 (N1 `mi` ebenfalls) |
| E2 | `POST /api/benutzer` `name` | SA | `name.ungueltig` | 2xx (begründet; `mi` bekommt 403 `recht.fehlt`) |
| E3 | `POST /api/wer/keys` `name` | N1, SA | `name.ungueltig` | 201 |
| E4 | `POST /api/boards` `titel` | N1, SA | `board.titel-ungueltig` (K2 wörtlich; Q4) | **400 `board.titel-ohne-adresse`** (kein 2xx; K2 „heute je 2xx“ stimmt hier nicht) |
| E5 | `POST /api/aufgaben` `titel`, `PATCH /api/aufgaben/{id}` `titel` | N1 | `titel.ungueltig` | 201 / 200 |
| E6 | `PATCH /api/aufgaben/{id}` `labels` (`["\u115F"]`) | N1 | `labels.ungueltig`, Labels unverändert | 200 |
| E7 | `POST` und `PUT /api/klassen[/{schluessel}]` `bezeichnung` | SA | `klasse.bezeichnung-ungueltig` | 201 / 200 |
| E8 | `POST` und `PUT /api/signale[/{schluessel}]` `bezeichnung` | SA | `signal.bezeichnung-ungueltig` | 201 / 200 |
| E9 | `POST` und `PUT /api/anwendungen[/{kuerzel}]` `name` | SA | `anwendung.name-ungueltig` | 201 / 200 (PUT unverändert 200) |
| E10 | `repository` (POST, PUT) mit den vier Werten | SA | **2xx**, benannte Ausnahme mit Grund in der Abtastung (Verweis, keine Anzeige, PO Zeile 168); `"x\u3164"` bleibt ohne Trim unverändert, Steuerzeichen bleiben `anwendung.repository-ungueltig` | 201, `"\u3164"` gespeichert |
| E11 | Mutant: ein einzeiliges Feld ohne Probe oder ohne benannte Ausnahme | — | Zähler „jedes Feld geprobt“ rot | — |

Zusätzlich: Die Zahlen bleiben: nach den Abweisungen gleich viele Personen, Boards, Keys, Klassen, Signale, Anwendungen; `entwicklung#1` heißt weiter „Login reparieren“ (K2).

## F — Eingänge, Rechte, Reihenfolge

| # | Stufe | Gegeben → Anfrage | erwartet danach | heute |
|---|---|---|---|---|
| F1 | Muss | N1 ohne Recht: `POST /api/klassen`, `/api/signale`, `/api/anwendungen`, `/api/benutzer` mit `"\u3164"` | 403 `recht.fehlt` (Recht vor Regel, kein Urteil über den Wert an Unberechtigte) | 403 (geprobt) |
| F2 | Muss | N0 `POST /api/klassen`, `POST /api/aufgaben` mit `"\u3164"` | 401 `anmeldung.erforderlich` | 401 (geprobt) |
| F3 | Muss | N1 ohne Boardrecht und für ein nicht vorhandenes Board: `POST /api/aufgaben` `{"titel":"\u3164","board":"fremd"}` bzw. `"gibt-es-nicht"` | 404 `board.nicht-gefunden`, **byte-gleich** in beiden Fällen und gleich dem Fall mit gültigem Titel (kein Orakel über Board und Wert) | 404 in allen drei Fällen (geprobt) |
| F4 | Muss | Passwortpflicht: `mi` vor dem Wechsel, dieselben Wege | 403 `passwort.wechsel-erforderlich` vor jeder Zeichenprüfung | 403 (geprobt) |
| F5 | Muss | Key (`Authorization: Bearer`) an allen Schreibwegen mit einzeiligem Feld | 403 `anmeldung.sitzung-erforderlich`, nie 400 und nie 2xx; öffnet Karte I0031 Schreibwege für Keys, wächst die Abtastung E mit | 403 (geprobt: Aufgaben, Klassen) |
| F6 | Muss | N1 `mi` darf Personen und eigene Keys anlegen: `"Alpha\u2800"` als Personenname, als Key-Name neben „Alpha“; `"\u3164"` als Boardtitel | Person `"Alpha"`; Key 409 `key.name-vergeben`; Board 400 `board.titel-ungueltig` | 201 / 201 (zweiter Key) / 400 `board.titel-ohne-adresse` |
| F7 | Sollte | Masken (Browser): Person, Benutzer, Klasse, Signal, Anwendung (anlegen und ändern), Key, Board, Aufgabe neu, Titel und Labels ändern: nur Füllzeichen → Fehler am Feld, Eingabe bleibt; Rand → Maske zeigt den gespeicherten Wert gekürzt | die Abbildung der Feldcodes besteht (`personen.js:13`, `klassen.js:17`, `signale.js:17`, `anwendungen.js:14`, `board-anlegen.js:246`, `aufgabe-neu.js:170`, `api-keys.js:262`); Wortlaut bleibt (PO Zeile 169) | begründet |

## G — Altwerte (K7)

Altwerte entstehen heute (geprobt): Klasse `alt` `"Alpha\u3164"`, `leer` `"\u3164"`, `beta` `"Beta\u2800"`; Signal `"Fällig\u3164"`, `"\u3164"`; Anwendung `"Alpha\uFFA0"`; Person `"\u3164"`; Aufgabe mit Titel `"\u3164"`; Key `"Alpha\u115F"`; Label `"\u115F"`. Im Test per SQL in die Test-Datenbank gesetzt (kein Weg schreibt sie mehr).

| # | Stufe | Gegeben → Anfrage | erwartet danach | heute |
|---|---|---|---|---|
| G1 | Muss | `GET` der Listen (Klassen, Signale, Anwendungen, Personen, Aufgabe, Keys) mit Altwerten | die Werte kommen **Zeichen für Zeichen unverändert**, nie 5xx, keine Prüfung beim Lesen; in der Oberfläche als Text (`textContent`, kein Markup) | unverändert (geprobt: Personenliste; die übrigen Listen begründet) |
| G2 | Muss | SA `PUT /api/klassen/alt` `{"bezeichnung":"Alpha\u3164","farbe":"blue"}` neben „Alpha“ | 409 `klasse.bezeichnung-vergeben`, Bezeichnung und Farbe (amber) unverändert; mit „Alpha alt“ 200 | 200 |
| G3 | Muss | `PUT /api/klassen/leer` unverändert; `PUT /api/signale` auf `"\u3164"`; auf `"Fällig\u3164"`; `PUT /api/anwendungen` auf `"Alpha\uFFA0"` neben „Alpha“ | 400 `klasse.bezeichnung-ungueltig`; 400 `signal.bezeichnung-ungueltig`; 409 `signal.bezeichnung-vergeben`; 409 `anwendung.name-vergeben`; Werte unverändert, mit neuem Namen 200 | je 200 (geprobt) |
| G4 | Muss | `PUT /api/klassen/beta` `{"bezeichnung":"Beta\u2800","farbe":"blue"}` ohne Kollision | 200, Farbe blue, gelesen `"Beta"` (still gekürzt, PO Zeile 166) | 200, Wert bleibt `"Beta\u2800"` (begründet aus G2) |
| G5 | Muss | Aufgabe mit Altwert-Titel `"\u3164"`: Kommentar anlegen, `PATCH` nur `beschreibung`, Karte bewegen, Herkunft setzen; Person mit Altname: Kürzel wechseln, Recht setzen | 2xx wie heute, Titel und Version des Altwerts **unverändert** (Felder, die nicht gesendet werden, werden nicht geprüft) | 201 / 200 / 200 (geprobt: Kommentar, PATCH, Kürzelwechsel) |
| G6 | Muss | `PATCH` `titel` mit dem Altwert zurück (`"\u3164Login\u3164"`); `PATCH` `titel` `"\u3164"` | gekürzt `"Login"` als Änderung (Version +1, eine Historienzeile); nur Füllzeichen → 400 `titel.ungueltig`, Stand und Version gleich | 200 mit unverändertem Wert |
| G7 | Muss | `PATCH` `labels` mit der ganzen Altliste `["ui","ui\u3164"]`; `["\u115F"]` | `["ui"]`; 400 `labels.ungueltig`, Labels unverändert | 200 mit beiden |
| G8 | Sollte (hingenommen) | `POST` „Alpha“ in einer Instanz, die schon den Altwert `"Alpha\u3164"` trägt | 201: Der Altwert wird nicht migriert und bleibt als Doppelgänger bis zur nächsten Änderung; der Bestand steht in der Zählprobe B0804 | 201 (begründet) |
| G9 | Sollte | Anzeige eines Altwerts, der leer aussieht: Zeile bleibt unterscheidbar | Personenliste, Zuständige, Kommentare und Rechteliste zeigen das Kürzel daneben (begründet: `personen.js`, `aufgabe-fenster.js:403`, `aufgabe-kommentare.js:236`, `board-rechte.js:318`); **Fund aus dem Code**: `anfangsbuchstabe` in `personen.js` kürzt mit JavaScript-`trim()`, das Füllzeichen nicht kennt; der Avatar eines Altwerts `"\u3164Alpha"` zeigt ein leeres Feld statt „A“ (Sollte: Füllzeichen überspringen oder Fallback „?“); **nicht geprüft**: Aufgabenkarte, Historie, Klassen- und Signalliste (Prüfliste Oberfläche, ux-reviewer) | begründet |
| G10 | Muss (B0804) | Zählprobe auf `kanbanE_Demo`, nur `SELECT`, nur Zahlen, vom Director: je Tabelle und Spalte (Person.Name, Benutzer-Name, ApiKey.Name nur aktive je Benutzer, Board.Titel, Aufgabe.Titel, Aufgabenlabel, Klassenvorgabe.Bezeichnung, Signal.Bezeichnung, Anwendung.Name) die Gruppen (a) nur Füllzeichen und Leerraum, (b) Füllzeichen am Rand, (c) nach dem Kürzen gleich einem anderen Eintrag | **(c) wird mit der Kollation des Index gezählt** (parametrisierter `SELECT` mit `WHERE Bezeichnung = @gekuerzt`, der gekürzte Wert aus `Einzeiler.Pruefe`), nicht mit `OrdinalIgnoreCase` in .NET: Der Index setzt auch ignorierbare Zeichen (U+034F, U+FE0F …) und Groß/Klein gleich und würde sonst unterzählt; Labels nach dem Faltschlüssel (`BIN2`, Großform) innerhalb einer Aufgabe; Keys je Benutzer und nur aktive | — |

## H — Protokoll und Arbeit

| # | Stufe | Gegeben → Anfrage | erwartet danach | heute |
|---|---|---|---|---|
| H1 | Muss | N1 `PATCH /api/aufgaben/{id}` `{"titel":"\u3164","beschreibung":"Zwiebelkuchen"}`; SA `POST /api/klassen` `{"schluessel":"zk","bezeichnung":"Zwiebelkuchen\u3164","farbe":"amber"}` neben „Zwiebelkuchen“ (409) | Zeilen `anfrage.abgewiesen status=400 grund="titel.ungueltig"` bzw. `status=409 grund="klasse.bezeichnung-vergeben"` dieser Anfragen vorhanden (**Positivkontrolle**); „Zwiebelkuchen“ und jedes der fünf Füllzeichen stehen **nirgends** im Mitschnitt (Datei und Konsole): `grep -P '[\x{115F}\x{1160}\x{3164}\x{FFA0}\x{2800}]'` leer, denn ein Füllzeichen im Protokoll ist unsichtbar | Abweisungen tragen nur Status, Grund, Methode, Pfad, Pfadlänge; 0 Treffer für das Markenwort bei einer **erfolgreichen** Person `"Zwiebelkuchen\u3164"` (geprobt) |
| H2 | Muss | die ganze Abtastung E | 0 Zeilen `anfrage.fehlgeschlagen`; je Variante eine Zeile `anfrage.abgewiesen` (Positivkontrolle) | — |
| H3 | Muss | jede Abweisung | Körper nur `{"fehler":"<code>"}`, kein Echo des Werts | gleich (409/400 geprobt; `board.adresse-vergeben` nennt zusätzlich die abgeleitete Adresse, unverändert) |
| H4 | Sollte | Arbeit: `"\u3164"×n + "x"` und `"x" + "\u3164"×n` für n = 1 000, 4 000 (Körpergrenze 16 KiB) in Titel und Personenname | ein Durchlauf je Rand (kein `Remove(0,1)` je Zeichen, kein Neuaufbau der Zeichenkette je Zeichen); Antwort 201 mit gekürztem Wert; Zeit bei Verdopplung höchstens etwa verdoppelt (Lastbeobachtung bei `uptime`, kein Gate); Titel mit 4 000 Füllzeichen und 3 Zeichen Rest wird angenommen, weil nach dem Trim gezählt wird (Q6) | 201 mit ungekürztem Wert (begründet) |

## I — Die Regel steht an einer Stelle (R00081 „an genau einer Stelle“)

| # | Stufe | Gegeben → Prüfung | erwartet danach | heute |
|---|---|---|---|---|
| I1 | Muss | `ZeichenklassenTests` (R11): ein Füllzeichen-Literal außerhalb von `KanbanE.BL/Fremdtext/`: `'\u3164'`, `"\u2800"`, `0x115F`, `0xFFA0`, `\u1160` in einem Feldregel- oder Repository-Quelltext | R11 meldet die Fundstelle (Datei:Zeile); je Zeichen der Liste ein `TestCase` in `R11_die_Pruefung_erkennt_eine_eigene_Zeichenklasse` | **R11 erkennt sie nicht**: das Muster kennt nur `IsControl`, `GetUnicodeCategory`, `UnicodeCategory.`, U+2028/2029, U+202A–202E, U+2066–2069 und `\p{C…}`, `\p{Zl}`, `\p{Zp}` (begründet aus dem Muster `Zeichenklassenpruefung` in `ZeichenklassenTests.cs`) |
| I2 | Sollte | zweiter Trim im Browser | kein `trim()`-Vorfilter an den einzeiligen Feldern der Masken (geprüft: keiner; `aufgabe-felder.js:514` wählt nur die Meldung nach der Serverantwort) | gleich |

## Mutanten (das Gate muss rot werden)

| Mutant | wird rot in |
|---|---|
| M1 Füllzeichen wieder sichtbar (`IstSichtbar` ohne Liste) | A1, A2, E (alle 13 Felder), K1 „allein“ |
| M2 Trim nur `string.Trim` | A3, A4, D1, D4, D10, G4 |
| M3 Trim nur am Ende oder nur am Anfang | A3, A4 (je ein Rand) |
| M4 Trim je Füllzeichen nur einmal, kein Fixpunkt | A4 (gemischter Rand), D1 mit `"XXAlphaXX"` |
| M5 `IstTraeger` zählt Füllzeichen als Träger | B1, B2 (19 176 Verstöße), A9 |
| M6 Trim frisst Kombinationszeichen am Rand | A11, C2 |
| M7 Verbotsprüfung **nach** dem Trim statt über den Rohtext | A8 |
| M8 Länge vor dem Trim gezählt | D7, D11 |
| M9 Faltschlüssel der Labels aus dem ungetrimmten Wert | D10, D11 |
| M10 Eindeutigkeit per App-Vorabfrage statt Index | D6 |
| M11 Füllzeichen nur in einem Feld (z. B. nur `Titelregel`) | E (die übrigen Felder), D1 |
| M12 Regel auch für `repository` | E10 |
| M13 Altwert beim Lesen geprüft oder beim Schreiben ohne neue Prüfung durchgelassen | G1, G2, G3 |
| M14 Fehlercode für „nur Füllzeichen“ ist `anfrage.ungueltig` oder ein neuer Code | E (Codeprüfung) |
| M15 Protokoll nennt den Wert oder den Feldnamen | H1 |
| M16 Füllzeichen-Literal in einer Feldregel (zweite Liste) | I1 |
| M17 (Q1 = ja) Verbotsregel für ignorierbare Kombinationszeichen entfernt | C1 |
| Kontrolle: Kontrollpaar und A5, A6, B3, C2, D8 bleiben grün bei jedem Mutanten | — |

## Entscheidungen offen (Empfehlung gilt bis zur Antwort)

- **Q1 Ignorierbare Kombinationszeichen ohne tragendes Zeichen davor (C1)**. Ein Zeichen mehr hinter oder vor einem Füllzeichen umgeht K4 von R00081: `"Zeta\u3164\u034F"` und `"\u034F\u3164Zeta"` sind neben „Zeta“ 201, geprobt; der Index trennt am Füllzeichen, und der Trim hält am Kombinationszeichen an (wörtlich erfüllt, aber der Zweck ist verfehlt). **Empfehlung: ja**, als schmale Verbotsregel parallel zur Verbinder-Ausnahme: ein Zeichen aus der festen Liste ignorierbarer Kombinationszeichen (U+034F, U+17B4, U+17B5, U+180B–U+180D, U+180F, U+FE00–U+FE0F, U+E0100–U+E01EF) ist verboten, wenn davor kein tragendes Zeichen steht (Anfang, Leerraum, Füllzeichen oder ein anderes solches Zeichen). Kein neuer Code, kein neuer Wortlaut. Eine Referenzskizze erfüllt A–C und die Eigenschaft B2 für alle 299 592 Folgen. Das ist **keine** allgemeine Default_Ignorable-Regel (PO Zeile 165): Emoji-Selektoren, Mongolisch und alle Zeichen hinter einem tragenden Zeichen bleiben. Antwortet der PO „nein“, wird C1 zur Restrisiko-Zeile C4 und der Bericht nennt es. → product-owner.
- **Q2 Restrisiko außerhalb (C4, C5)**: Zeichen aus der Liste ohne Füllzeichen und Leerraum (`"Alpha\u17B4"`, U+E0100, Private Use) bleiben außerhalb; im Index schützen U+034F, U+FE00–U+FE0F, U+180B–U+180D/F, U+FFF0–U+FFF8 und U+2065 schon, die Labels (`BIN2`) und die nicht eindeutigen Felder nicht. **Empfehlung: hinnehmen**, keine Karte (Sollte); Grund: ohne Füllzeichen gibt es keinen Grund zu raten, was Autoren schreiben, und eine Liste aller leer dargestellten Zeichen wäre eine zweite Unicode-Tabelle.
- **Q3 Sichtbares Kombinationszeichen hinter Füllzeichen (`"Alpha\u3164\u0301"`, C3)**: **Empfehlung: hinnehmen**; der Akzent ist sichtbar, der Wert ist kein Doppelgänger.
- **Q4 Boardtitel nur Füllzeichen**: Heute 400 `board.titel-ohne-adresse` (geprobt), ein leerer Titel gibt `board.titel-leer`, Steuerzeichen `board.titel-ungueltig`. K2 nennt `board.titel-ungueltig`. **Empfehlung: K2 wörtlich** (`board.titel-ungueltig`, die Maske hat den Text, `board-anlegen.js:246`); der Einzeiler liefert `null`, das mappt schon auf `Ungueltig`. Gilt K2 „Feldcode wie bei leerem Wert“ als `board.titel-leer`, ändert sich nur der Code in den Zeilen E4 und F6. → planer/product-owner.
- **Q5 Jamo-Folgen am Rand (A7)**: `"\u1100\u1160"` wird `"\u1100"`. **Empfehlung: hinnehmen** (PO Zeile 165: Trim am Rand, Mitte bleibt); kein Sicherheitsthema.
- **Q6 Länge nach dem Trim**: **Empfehlung: ja**, wie bei Leerraum heute (`Einzeiler.IstLaenger` auf der Speicherform); D7 prüft beide Grenzen.

## Nicht abgedeckt

- **L3**: kein Proxy.
- **Mehrzeilige Felder** (Kommentar, Beschreibung, Info-Text): bleiben außerhalb (R00081 Funktionale Anforderungen). Geprobt: Kommentar `"\u3164"` 201 und Info-Text `"\u3164"` 200; das verschleiert keine Person, denn der Autor steht mit Kürzel daneben; die Leerprüfung `Kommentarpruefung` kennt nur Leerraum und Formatzeichen (Sollte: später dieselbe Liste).
- **Suchtexte der `GET`-Parameter** (`Suchtextregel`, `Personensuchtext`): kein Schreibweg, benannte Ausnahme von R11.
- **`repository`**, **Herkunft-Verweis** (`{kürzel}:{verweis}`, geprobt `gh:\u3164` 200, Vergleich binär), **Ablagepfad**: Verweise, keine Anzeigenamen (R00061).
- **Kürzel, Schlüssel, Slug, Anmeldename**: Formregeln in ASCII (`\A[a-z0-9]…`), ein Füllzeichen passt nicht hinein.
- **Passwörter**: Geheimfeld, keine Zeichenregel.
- **Homoglyphen** (kyrillisches `\u0430`, Vollbreite): die Klasse „sieht gleich aus“ im weiten Sinn; R00081 schließt nur leer dargestellte Zeichen. Kein Befund dieser Karte, ein Skeleton-Vergleich wäre eine eigene Entscheidung.
- **Key-Schreibwege**: heute 403 (F5).
- **Tröpfeln, Abbruch, Größe**: die Tür ändert nichts am Lesen; Matrix I0207.

## Hinweise an den planer und den entwickler (aus der Probe)

- **K2 „heute je 2xx“** stimmt für den Boardtitel nicht (400 `board.titel-ohne-adresse`); der Test dort ist rot durch den Code, nicht durch den Status.
- **R11 fehlt in B0799–B0804** (Zeile I1): Das Muster in `ZeichenklassenTests` kennt die fünf Zeichen nicht; „an genau einer Stelle“ ist damit ohne Wächter. Eine Bubble oder ein Schritt in B0799.
- **D4**: das eingebaute Signal „Fällig“ ist nach K4 (nur „Signal `\u2800Alpha`“) nicht genannt; die Zeile gehört in B0801.
- **A10 und B2**: `"\u3164\u0301"` ist heute gültig, und nach dem Trim steht dort nur ein Kombinationszeichen; die Sichtbarkeitsprüfung muss auf dem **getrimmten** Wert laufen (Reihenfolge wie gebaut: Verbotsprüfung roh, NFC, Trim, Sichtbarkeit).
- **B0804 (c)**: mit der Kollation des Index zählen (G10), sonst Untererfassung.
- Die Referenzskizze der Regel liegt nicht im Repository; sie diente nur, die erwarteten Zellen zu prüfen.

## Probenachweis

- Stand `6fd05738` per `git archive` in die eigene Ablage, eigener Build (`--artifacts-path` im eigenen Ziel), eigene Instanz auf freiem Port mit eigener Test-Datenbank (`kanbanE_Test_srev222_…`, danach gelöscht), keine Demo, kein eigener SQL-Container.
- L1: `Einzeiler`/`Zeichenklasse` des Standes in einem Wegwerf-Programm (alle 25 Zellen der Zeichentabelle, Verbinder, Randfälle). L2: Python-Skripte mit rohem JSON gegen die Instanz (Personen, Benutzer, Keys, Boards, Aufgaben, Labels, Klassen, Signale, Anwendungen, Herkunft, Kommentar, Info, Recht und Reihenfolge, Altwerte ändern, Parallelität).
- Kollation: Skalarvergleich `N'Alpha' + NCHAR(cp) = N'Alpha'` (und Anfang, Mitte, allein gegen leer) über 198 624 Skalarwerte in `Latin1_General_100_CI_AS_SC`, `CI_AI_SC`, `BIN2`, `Latin1_General_CI_AS`, `SQL_Latin1_General_CP1_CI_AS`.
- Referenzskizze der erwarteten Regel (Trim als Fixpunkt, Verbinderprüfung ohne Füllzeichen als Träger, Q1) über alle Folgen bis Länge 6 aus acht Zeichen (299 592 Folgen, beide Fassungen): kein Verbinder am Rand, idempotent, immer ein sichtbares Zeichen; der Mutant „Füllzeichen als Träger“ verletzt es 19 176-mal.
