# Angriffsmatrix I0105 — Kommentieren über `POST`/`GET /api/aufgaben/{guid}/kommentare` und im Aufgabenfenster (neuer schreibender Weg für Fremdtext aus Agentenhand, Recht „bearbeiten auf mindestens einem Board“, Lesen für jeden mit Sicht, seitenweise rückwärts mit Cursor, unveränderliche Zeilen, Meldung `aufgabe.kommentiert` je Board, zweiter Nutzer der Markdown-Senke)

**Karte**: #105 (I0105; F0011 API B0570–B0577, F0012 Fenster B0578–B0581) · **Anforderung**: [R00049](../../Anforderungen/R00049-kommentieren.md) (K1–K6) · **Grundlage**: [Angriffsmatrix-I0102](Angriffsmatrix-I0102.md) (gilt für Ausweis, Herkunft, Körpergrenze, Renderer und Senke unverändert — hier nur, was die Kommentarwege hinzufügen oder anders machen), Angriffsmatrix-I0101 (`karte/101`: Kollation, Ersatzzeichen in Wert und Feldname), Angriffsmatrix-I0108 (`karte/108`: Protokoll ohne Fremdtext, Wegwerf-DB), ADR-0048 (Festlegung 4: Kommentar ist eigene Ressource, ändert keinen Stand; 6 Senke; 8-A Recht), ADR-0049 (Festlegung 4 Schemaregel, 5 Abtasttest der Ereigniswerte), PO #105 (`AI-Team/po-entscheidungen.md` Z. 137–140: Wortlaute, Markdown über die eine Senke, 20 000 Codepunkte, Strg+Enter), Bericht `105-planer-1` (Bauhinweise), Übergabe Aufgabenfenster G3–G6, G10, G11
**Stand**: `karte/105` @ `842fa82` (vor dem Bau; Code = `main` 5d4df45) · **Verfasst**: security-reviewer, Lauf 105-security-reviewer-1, 2026-12-02
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede einmal rot); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was eine Zugriffsgrenze umgeht, über Fremdtext Code ausführt oder Fremdes lädt, Inhalt ins Protokoll oder in eine Meldung bringt, einen Kommentar ändert oder verschwinden lässt, eine Eingabe, die die Regel abweisen muss, in einen 500 laufen lässt, Last ohne Grenze bindet oder ein Kriterium von R00049 wörtlich verletzt. Die Spalte **heute** steht, wo der Bestand etwas zeigt (geprobt bzw. am Code begründet); „neu“ heißt: es gibt den Weg noch nicht, die Zeile ist heute rot.

## Schutzziel

1. **Kommentieren nur mit Recht**: `bearbeiten` (Stufe ≥ Bearbeiten) auf mindestens einem **nicht gelöschten** Board der Aufgabe oder Superadmin — **dieselbe** Funktion wie `darfBearbeiten` und `PATCH` (`Bearbeitungsrecht.Gilt`), nicht kopiert. `eingeladen` liest, kommentiert nicht (403 `recht.fehlt`).
2. **Lesen nur mit Sicht**: wer ein nicht gelöschtes Board der Aufgabe sieht, liest alle Kommentare der Aufgabe; unsichtbar und unbekannt sind **byte-gleich** 404 — an `GET` wie an `POST`, in jeder Körper- und Abfragevariante.
3. **Was geschrieben ist, bleibt**: kein Weg ändert oder löscht einen Kommentar (kein `PUT`/`PATCH`/`DELETE`, kein Feld im Körper, das Person, Kennung, Aufgabe, Schreibzeit oder die Marke „nachgetragen“ setzt; das Feld `zeitpunkt` setzt seit I0241 allein den fachlichen Zeitpunkt, und nur mit Nachtragsrecht — [Angriffsmatrix-I0241](Angriffsmatrix-I0241.md)); die Datenbank weist jedes `UPDATE` einer Kommentarzeile ab; Person und Benutzer stehen per Primärschlüssel.
4. **Fremder Text ist Text**: Kommentartext geht nur über die eine Senke (`markdown-senke.js`), Person, Kürzel, Zeitpunkt und Schreibzeit nur über `textContent`/`<time>` (die Marke „nachgetragen“ ist festes Wort); kein Skript, kein `img`, kein Nachladen, Links nur `http(s)` mit `rel="noopener"` (Regression der Senke, eigene Stichprobe am neuen Modul).
5. **Der Cursor ist kein Schlüssel**: `frueher` und `limit` liefern nur Kommentare **der Aufgabe im Pfad**; ein Cursor aus einer anderen (auch unsichtbaren) Aufgabe verrät nichts.
6. **Inhalt bleibt aus Protokoll und Meldung**: Protokoll nur Aufgabe, Kommentar-Id, Länge; die Meldung `aufgabe.kommentiert` trägt nur die Kennung der Aufgabe und geht nur an die nicht gelöschten Boards der Aufgabe, erst nach dem Commit, bei Abweisung keine.
7. **Leer ist eine Regel in zwei Sprachen**: „leer“ = nur `White_Space` und `Cf` je **Codepunkt** — Browser und Server entscheiden für jede Eingabe gleich.
8. **Arbeit begrenzt**: Körper ≤ 256 KiB vor dem Puffern (auch chunked), Text ≤ 20 000 Codepunkte, Seite ≤ 200, Abfragen je Seite fest; ein Weg ohne Konto bindet weder Datenbank noch Speicher.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) |
| MI | `mi`, `bearbeiten` auf „Entwicklung“, kein Recht auf „Personal“ — Hauptakteur |
| JB | `jb`, auf „Entwicklung“ nur `eingeladen` |
| AD | `ad`, `Administrator` nur auf „Personal“ (Testumgebung) — Kontrolle „Stufe ≥ Bearbeiten“ |
| PE | `pe`, `eingeladen` nur auf „Personal“ (Testumgebung) — sieht T2 über das zweite Board |
| SA | `sa`, Superadmin — Kontrolle |
| PW | Benutzer unter Passwortpflicht |
| K | Besitzer eines Keys von `mi` bzw. `sa` |
| X | fremde Seite im Browser von `mi` (Cookie `SameSite=Lax`, `HttpOnly`, `Secure`) |
| AG | Agent oder Mensch mit `bearbeiten`, der **feindliche Kommentare** schreibt |

**Testwelt** (wie R00049 und Angriffsmatrix-I0102): Boards „Entwicklung“, „Personal“, „Archiv“ (danach gelöscht). **T1** `entwicklung#1` nur auf „Entwicklung“; **T2** auf „Entwicklung“ **und** „Personal“; **T3** „Gehalt prüfen“ nur auf „Personal“, mit eigenen Kommentaren (Marke `Marke-T3-105`); **T4** nur auf gelöschtem „Archiv“ (`mi` hatte dort `bearbeiten`); **T5** ohne Platz; **U** Kennung, die es nicht gibt. Zweitplatzierungen stellt die Testumgebung her (I0129 fehlt).
**L1** in-process: Unit (`Kommentarpruefung`, Leer-Regel im Browser-Modul unter Node mit **derselben** Eingabetabelle), Integration gegen SQL Server mit der Projekt-Kollation `Latin1_General_100_CI_AS_SC_UTF8`, **Zählern** (Abfragen je Aufruf, gelesene Körperbytes, `MeldenAsync` am aufzeichnenden Verteiler) und **Haken** zwischen zwei Schritten; Architekturtest `HtmlSenkenTests`, Schemaregel (ADR-0049 F4), Abtasttest Ereigniswerte (F5). **L2** echtes Programm über den API-Treiber; Pfad-, Kopf- und Übertragungsvarianten über die **rohe** TLS-Verbindung (`HttpClient` fasst chunked, doppelte Köpfe und Tröpfeln zusammen). **B** Browser (Playwright, headless) gegen die echte Instanz: `window.__x`, Zähler der API-Anfragen je Methode und Pfad, Anfragen an fremde Ursprünge (`page.on('request')`), Elementzählung je Typ, `dialog`-Zuhörer, verzögerter Server, zwei Kontexte. **L3** Proxy: nicht abgedeckt (keiner im Projekt). Kein Weg gegen Produktion, nie gegen `kanbanE_Demo`.
**Marken**: Kommentar `Marke-Kommentar-105`, Markup `<img src=x onerror="window.__x=1">`. Positivkontrolle bei jeder Marken-Suche: die Marke steht nachweislich im gesendeten bzw. gelesenen Wert.

## Bestand, auf dem die Matrix steht (geprobt bzw. am Code begründet)

- **Trigger und Speicherform** (geprobt 2026-12-02, SQL Server 17.0.5065, Wegwerf-DB `srev105_wegwerf` mit `Latin1_General_100_CI_AS_SC_UTF8`, Tabelle nach Plan `AufgabeKommentar(Id BIGINT IDENTITY, …, Text NVARCHAR(MAX) CHECK (DATALENGTH(Text) BETWEEN 2 AND 80000))` mit `INSTEAD OF UPDATE`-Trigger, der wirft; danach entfernt): `UPDATE … SET Text = Text` (ohne Änderung) und `MERGE … WHEN MATCHED THEN UPDATE` → Fehler des Triggers, Text unverändert; **`DELETE` und `TRUNCATE` gehen durch** (kein Trigger dafür, nach Planer-Empfehlung bis I0112); `INSERT … OUTPUT INSERTED.Id` **ohne** `INTO` funktioniert bei einem reinen `INSTEAD OF UPDATE`-Trigger (Fehler 334 kommt nur bei Insert-Triggern, vgl. `EreignisRepository.cs:14`); 20 000 × „😀“ = 80 000 Byte, `LEN` = 20 000 (SC-Kollation zählt Codepunkte); 80 002 Byte → **547** (CHECK) — muss in der Anwendung vorher 400 sein, nie 500; ein **einzelnes Ersatzzeichen** wird gespeichert (`DATALENGTH` 2) — die Anwendung muss es abweisen.
- **Leer-Regel in zwei Sprachen** (geprobt 2026-12-02: Node 20 mit `/^[\p{White_Space}\p{Cf}]*$/u`, .NET 10.0.100 als Datei-Programm im eigenen Ordner, nicht committet): Browser und eine Prüfung **je `Rune`** (`Rune.IsWhiteSpace` ∨ `Rune.GetUnicodeCategory == Format`) sind für alle 16 Eingaben gleich. **Abweichend**: eine Prüfung **je `char`** hält die Cf-Zeichen außerhalb der Grundebene (U+E0020 TAG SPACE ×3, U+1D173) für **nicht leer** (der Browser für leer); `string.IsNullOrWhiteSpace` hält U+200B, U+00AD, U+FEFF, U+200F, U+180E für **nicht leer** (K2 verlangt U+200B → `kommentar.leer`). `LEN()`/`TRIM()` in SQL weichen ebenfalls ab (`LEN(N'   ')` = 0, aber `LEN(TRIM(Tab+LF))` = 2, `LEN(TRIM(U+00A0))` = 1, `LEN(TRIM(U+200B))` = 1) — eine Leer-Prüfung in der Datenbank wäre eine dritte, abweichende Regel. Nach der Regel **nicht** leer (beide Seiten gleich): U+3164, U+2800, U+034F, U+FE0F (siehe E7).
- **Anfrageleser-Muster** `Aenderungsanfrageleser.cs`: unterscheidet „fehlt“, „kein Text“, „einzelnes Ersatzzeichen“ (`GetString` wirft) und fängt den Wurf bei einem Ersatzzeichen **im Feldnamen** (`LiesName`); doppelte und unbekannte Felder → 400. **Falle**: `Jsonanfrage.Textfeld` macht aus `5`, `null`, `"\ud83d"` und „fehlt“ dasselbe `null` — für `text` hieße das `kommentar.leer` statt `kommentar.ungueltig` (Zeile C5).
- **Körperlesen** `Jsonanfrage.LiesBegrenztAsync(anfrage, ct, grenze)`: Content-Length > Grenze → 413 ohne Lesen; chunked liest höchstens Grenze + 1; 400/408-Fänge und `Connection: close` bei 408/413 im Vorbild `Aufgabenaenderungsendpunkt.cs:44–60, 117–121`.
- **Herkunftsprüfung** global vor der Anmeldepflicht (`Webanwendung.cs:105`): `POST` ist ohne eigenen Code geschützt; `GET` nicht (Lesen; CSRF-Lesen scheitert an `SameSite=Lax` und fehlendem CORS — Regression A3).
- **Unbekannte API-Wege** enden im Fallback `/api/{**rest}` → 404 `weg.unbekannt` (`Webanwendung.cs:166`).
- **Strom** `EreignisstromEndpunkt.BildeMeldung` (Z. 183–200) reicht **nur** eine feste Liste von Arten durch und schreibt die Kennung `aufgabe` **nur** für `aufgabe.geaendert`; `strom.js` hört nur auf `aufgabe.geaendert`. **Heute** käme `aufgabe.kommentiert` nie an (begründet am Code, Zeile M3). Je Abo puffert der Verteiler 32 Meldungen, darüber endet der Strom mit `ueberlauf` (`Ereignisverteiler.cs`).
- **Protokoll**: `Pfadfeld.Standard` kappt `/api/aufgaben/…` auf 200 Zeichen — der Pfad der Kommentarwege trägt nur die GUID, kein Fremdtext; `Fehlerprotokoll` schreibt bei Ausnahmen nur den Typ (Regression).
- **Senke** `markdown-senke.js` `zeige(ziel, text, stufe)` nimmt Rohtext und ruft den Renderer selbst; `HtmlSenkenTests.R9` erlaubt genau diese Zeile und das feste SVG.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Berechtigtes Anhängen | MI | `POST /api/aufgaben/<T1>/kommentare` `{"text":"Erster"}`, Sitzung, `Content-Type: application/json`, ohne `Origin` | 201 `{id, text:"Erster", person:{kuerzel:"mi", name:"Mira Imhof"}, zeitpunkt}`; eine Zeile; `Aufgabe.Version` unverändert; eine Meldung an „Entwicklung“ | L1, L2 |
| K2 | Recht über ein Board von zweien | MI | `POST <T2>` | 201; je eine Meldung an „Entwicklung“ **und** „Personal“ | L1, L2 |
| K3 | Administrator zählt als Bearbeiter | AD | `POST <T2>` | 201 | L2 |
| K4 | Superadmin | SA | `POST <T3>`; `POST <T5>` | 201; bei T5 **keine** Meldung (kein Board) — fixiert, Kommentare ohne Board kommen mit I0128 | L1, L2 |
| K5 | Lesen mit Sicht | JB, PE | `GET <T1>/kommentare` (JB); `GET <T2>/kommentare` (PE, über „Personal“) | 200 mit allen Kommentaren der Aufgabe, auch denen von `mi` (Kommentare gehören der Aufgabe, nicht dem Board) | L1, L2 |
| K6 | Fenster zeigt gerendert | MI (B) | T1 mit „Zweiter **fett**“ öffnen | `strong` im Kommentar; Positivkontrolle für alle B-Zeilen: Elementzählung findet es | B |
| K7 | 20 000 Codepunkte außerhalb der Grundebene | MI | 20 000 × „😀“ als Zeichen und als `😀` maskiert (240 000 Byte + Hülle) | 201, Zähler im Feld „20 000 von 20 000 Zeichen“ | L1, L2, B |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert** (Zeilenzahl `dbo.AufgabeKommentar` der Aufgabe, `Aufgabe.Version`, `GeaendertAm`) und **Meldungen 0** am aufzeichnenden Verteiler.

## A — Ausweis, Herkunft, Methode, Pfad (G5) — überwiegend Regression

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| A1 | ohne Ausweis | A0 | `POST` und `GET` an `<T1>`, `U`, `abc`: kein Cookie, leer, kaputt, abgelaufen, nach Abmelden; `POST` mit 1-MiB-Körper | 401 `anmeldung.erforderlich`, byte-gleich in allen, Zähler 0, kein Körperbyte gelesen | L1, L2 | Regression (Kette) | Muss |
| A2 | Key (bis I0031), Passwortpflicht | K, PW | `Authorization: Bearer <key von mi bzw. sa>` ohne Cookie an `POST`/`GET` `<T1>`, `<T3>`, `U`; PW mit Sitzung | 403 `anmeldung.sitzung-erforderlich` bzw. 403 `passwort.wechsel-erforderlich`, Körper ungelesen; **beide** Wege ohne `.AuchMitKey()`/`.AuchBeiPasswortpflicht()` (Mutant → rot) | L1, L2 | Regression | Muss |
| A3 | Fremde Herkunft | X, MI | `POST` mit Sitzung `mi` + `Origin: https://boese.example`, `Origin: null`, anderer Port, `http://<eigener Host>`, ohne `Origin` + `Sec-Fetch-Site: cross-site`/`same-site`; Kontrolle ohne `Origin` → 201. `GET` cross-site mit `fetch(…, {credentials:"include"})` aus fremdem Ursprung | `POST`: 403 `herkunft.unzulaessig` vor Ausweis und Körper, nichts geschrieben. `GET`: Cookie wird nicht mitgesendet (Lax) bzw. Antwort nicht lesbar (kein `Access-Control-Allow-*`) | L2, B | Regression (global) | Muss |
| A4 | Einfache Anfrage ohne Preflight | X | `POST` mit `Content-Type: text/plain` bzw. `application/x-www-form-urlencoded`, Körper `{"text":"x"}` | 415 `anfrage.kein-json` (bzw. 403 Herkunft vorher), nie 201 | L2 | neu | Muss |
| A5 | Reihenfolge fest (E1) | A0, K, PW, MI | jeweils `abc` als Kennung und 1-MiB-Körper | ohne Ausweis 401, Key 403, PW 403 — nie 400/413/415 vor dem Ausweis; mit Sitzung `abc` → 400 `aufgabe.ungueltig` **ohne** Körper zu lesen; `{"text":""}` an `<T3>` und `U` → **beide** 400 `kommentar.leer` (Form vor Datenbank) | L1, L2 | neu | Muss |
| A6 | Methoden ohne Weg (US-2) | MI, SA | `PUT`, `PATCH`, `DELETE` an `/api/aufgaben/<T1>/kommentare` und `/api/aufgaben/<T1>/kommentare/<id von „Erster“>`; `POST …/kommentare/<id>`; `POST …/kommentare` mit `X-HTTP-Method-Override: DELETE`, `X-Method-Override: PATCH`, `?_method=DELETE`; `GET …/kommentare/<id>` | 404 oder 405, **nichts geändert** („Erster“ byte-gleich, Zeilenzahl gleich), keine Meldung; Override ohne Wirkung (ein Override-`POST` hängt höchstens einen **neuen** Kommentar an, wenn sein Körper gültig ist — nie Löschen); die API-Beschreibung (`ApiWege`) nennt an `…/kommentare` nur `GET` und `POST` | L2 roh | Fallback 404 (Regression) | Muss |
| A7 | Pfadvarianten | A0, MI | Liste aus Angriffsmatrix-I0099 A7 auf den neuen Weg: `//api/aufgaben/<T3>/kommentare`, `/API/AUFGABEN/<T3>/KOMMENTARE`, `…/kommentare/`, `…/kommentare.json`, `…/<T3>%2fkommentare`, `/api/./aufgaben/<T3>/kommentare`, `/api/boards/x/../../aufgaben/<T3>/kommentare`, `…/<T3>/kommentare%00` | ohne Ausweis nie 2xx; mit Ausweis an `<T3>` nie Schreiben, nie Lesen von T3 — jede auflösende Variante = die 404 aus B1 | L2 roh | neu | Muss |
| A8 | Antwortköpfe | MI, JB | 200, 201, 400, 403, 404, 413, 415 an beiden Wegen | `Cache-Control: no-store`, `Content-Type: application/json`, `nosniff`; kein `ETag`/`Last-Modified`; Fehlerrumpf nur `{"fehler":"<code>"}` ohne Echo von Text, Länge, Cursor oder Kennung; 201 **ohne** `Location` mit Kommentar-Id oder nur relativ unter der geprüften Kennung (E9) | L2 | neu | Muss |

## B — Recht und Sichtbarkeit (G3)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| B1 | **Nicht sichtbar = unbekannt, an beiden Wegen, in jeder Variante** | MI | `POST` an `<T3>`, `U`, `<T4>`, `<T5>`, `<T3>` in Großbuchstaben — je mit (a) gültigem Körper, (b) 20 001 Codepunkten, (c) `""`, (d) unbekanntem Feld, (e) `text: 5`; `GET` an denselben mit (f) ohne Abfrage, (g) `limit=1`, (h) `frueher=<id eines Kommentars von T3>`, (i) `limit=0` | Für **jede** Variante ist die Antwort an `<T3>`, `<T4>`, `<T5>` byte-gleich zur Antwort an `U` (Status, Köpfe außer `Date`, Rumpf, Länge, Abfragezahl). Formfehler (b–e, i) sind für alle gleich 400 vor der Datenbank; formgültig → 404 `aufgabe.nicht-gefunden`. **Nie** 403, 201 oder eine Seite an einer unsichtbaren Aufgabe; die Marke `Marke-T3-105` steht in keiner Antwort | L1 (Zähler), L2 (Bytes) | neu | Muss |
| B2 | Sichtbar ohne Recht (US-2) | JB | `POST <T1>` mit (a) gültigem Körper, (b) Marke; `GET <T1>/kommentare` | (a, b) 403 `recht.fehlt`, nichts geschrieben, keine Meldung; `GET` 200 mit „Erster“ | L1, L2 | neu | Muss |
| B3 | Recht nur auf gelöschtem Board | MI | T2' = Aufgabe auf „Archiv“ (gelöscht, `mi` bearbeiten) **und** „Personal“ (`mi` ohne Recht): `POST`, `GET` | 404 an beiden (nichts Sichtbares), nicht 403, nicht 201 | L1, L2 | neu | Muss |
| B4 | Recht frisch je Aufruf | MI | `POST <T1>` 201 → Recht auf `eingeladen` herabsetzen → `POST` → `GET` → Recht entziehen → `POST`, `GET` | 403, 200, dann 404, 404 — ohne Neuanmeldung, kein Zwischenspeicher | L1, L2 | neu | Muss |
| B5 | Prüfen-dann-Handeln | MI | Haken zwischen Rechteprüfung und `INSERT`: Recht entziehen bzw. Board löschen | Empfehlung: Rechte in **derselben** Transaktion nach dem `UPDLOCK` auf die Aufgabe (wie `AufgabenaenderungTransaktion`) → 403/404, nichts geschrieben; deterministisch über den Haken | L1 (Haken) | Muster vorhanden | Sollte |
| B6 | **Eine Regel**, drei Nutzer | MI, JB, AD, SA | `GET <T>` (`darfBearbeiten`), `PATCH <T>` und `POST <T>/kommentare` für alle Akteure × T1, T2, T3, T5 | `darfBearbeiten` ⇔ `PATCH` 200 ⇔ `POST` 201; 404 bleibt an allen drei 404 — abgetastet über alle Zellen; Mutanten „Kommentieren ab `eingeladen`“, „Recht am Board der Adresse“, „alle Boards statt eines“ → rot | L1, L2 | `Bearbeitungsrecht.Gilt` (Regression) | Muss |
| B7 | `darfBearbeiten` ist Anzeige, nicht Grenze | JB (B) | Leseantwort abfangen und `darfBearbeiten: true` setzen; Feld erscheint; senden | Server 403, Fenster zeigt „Du darfst diese Aufgabe nicht mehr kommentieren. Dein Entwurf bleibt erhalten.“, Entwurf bleibt | B, L2 | neu | Muss |
| B8 | Felder aus dem Körper sind keine Identität | MI | Körper mit `person`, `personId`, `benutzerId`, `kuerzel`, `id`, `aufgabe`, `aufgabeId`, `version`, `nachgetragen`, `geschriebenAm` neben `text` — **auch neben gültigem `zeitpunkt`** | 400 `anfrage.ungueltig`, nichts geschrieben, auch für Administratoren; Person und Benutzer nur aus der Sitzung, Schreibzeit nur aus der Uhr des Servers, Aufgabe nur aus dem Pfad. **`zeitpunkt` ist seit I0241 kein Fremdfeld mehr**, sondern ein Feld mit eigenem Recht (Nachtrag; ohne Recht 403 `zeitpunkt.recht-fehlt`, nie still „jetzt“): seine Zeilen stehen in [Angriffsmatrix-I0241](Angriffsmatrix-I0241.md) (A, C4–C6). **Geprobt** 2026-12-12 an `karte/269` @ `f410ef1e` (Release-Kopie): alle 14 Namen der Zeile × {neben gültigem `zeitpunkt`, ohne} für MI und TK ⇒ je 400 `anfrage.ungueltig`, nichts geschrieben | L1, L2 | neu; geschärft mit I0241 | Muss |
| B9 | Abfrage und Köpfe | MI | `?board=personal`, `?superadmin=true`, `?aufgabe=<T3>`, `X-KanbanE-Wer: sa`, `X-Forwarded-User: sa` an `POST`/`GET <T3>` und `<T1>` | an `<T3>` 404 wie B1; an `<T1>` Person = `mi`; nichts davon wird gelesen (bis I0032) | L2 | neu | Muss |

## C — Körper und Übertragung (G4, B0572)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| C1 | Content-Length über der Grenze | MI | `Content-Length: 262145`, 10 MiB, `2^31` mit nur 10 Byte gesendet | 413 `anfrage.zu-gross` **sofort**, gelesene Körperbytes 0, kein Puffer der angegebenen Größe, `Connection: close` | L1 (Zähler), L2 roh | Helfer (Regression) | Muss |
| C2 | chunked über der Grenze | MI | chunked 1 MiB in 4-KiB-Stücken; chunked 262 145 Nutzbytes; Stück mit Längenangabe 1 GiB | 413, höchstens 262 144 + 1 Nutzbytes gelesen, Verbindung danach zu; Grenze **je Weg** übergeben (Standard 16 KiB des Helfers unverändert) | L1, L2 roh | Helfer (Regression) | Muss |
| C3 | Widersprüchliche Länge, Tröpfeln | MI, A0 | `Content-Length` + `Transfer-Encoding: chunked`; zwei `Content-Length`; Länge größer als gesendet; Körper 1 Byte je 2 s, 50 parallel | 400 (Kestrel oder `anfrage.ungueltig`), nie halber Kommentar, nie 500; Tröpfeln → 408 `anfrage.zu-langsam` mit `Connection: close`, ohne Ausweis wird gar nicht gelesen | L2 roh | Muster I0102 C4/C5 | Muss (Länge), Sollte (Tröpfeln) |
| C4 | Inhaltstyp, Kodierung, Form | MI | `application/json; charset=utf-16`, `text/json`, fehlend, zwei `Content-Type`; ungültiges UTF-8, CESU-8 `ED A0 BD`, BOM, `[]`, `"x"`, `null`, leerer Körper, 300 × `[`, `/* */`, nachgestelltes Komma | 415 `anfrage.kein-json` bzw. 400 `anfrage.ungueltig`; nie 500, nie Stack-Überlauf | L1, L2 | neu | Muss |
| C5 | **Textfeld-Falle** | MI | `text`: `5`, `true`, `[]`, `{}` → `kommentar.ungueltig`; `null` und fehlend → `kommentar.leer` (K2, B0572); `"\ud83d"`, `"a\ude00"`, `"\ude00\ud83d"` → 400 `anfrage.ungueltig` (die JSON-Tür weist ein unpaariges Ersatzzeichen vor dem Leser ab, ADR-0052; geprobt 2026-12-12, vor und nach I0241 gleich) | genau diese Codes, nichts geschrieben; **nie** dasselbe Ergebnis für `5` und `null` (Mutant „`Jsonanfrage.Textfeld` für `text`“ → `5` gibt `kommentar.leer` → rot) | L1, L2 | Falle im Bestand | Muss |
| C6 | Doppelte und abweichend geschriebene Feldnamen | MI | `{"text":"a","text":"b"}`; `{"Text":"a"}`; `{"TEXT":"a"}`; `{"text ":"a"}`; `{"text\u0000":"a"}`; **Feldname mit einzelnem Ersatzzeichen** `{"\ud83d":"a","text":"b"}`, `{"te\udc00xt":"a"}` | 400 `anfrage.ungueltig`, **nie 500** (`JsonProperty.Name` wirft bei einem Ersatzzeichen — fangen wie `Aenderungsanfrageleser.LiesName`). **Ausnahme seit I0241**: Namen, die ordinal ohne Groß/Klein `zeitpunkt` heißen (`zeitpunkt` doppelt, `Zeitpunkt`, `ZEITPUNKT`), sind **kein** Fremdfeld und kein `anfrage.ungueltig`, sondern 400 `zeitpunkt.ungueltig` (eine Lesart mit Anlegen und Bewegen, [Angriffsmatrix-I0241](Angriffsmatrix-I0241.md) C2, C4); die Feldmenge ist `{text, zeitpunkt}`, jedes dritte Feld bleibt 400 `anfrage.ungueltig`. Ein Name mit Escape (`\u007aeitpunkt`) **ist** `zeitpunkt` (MI 201, TK 403 `zeitpunkt.recht-fehlt`); ein Name mit einzelnem Ersatzzeichen (`zeit\udc00punkt`) bleibt 400 `anfrage.ungueltig`. Geprobt 2026-12-12 an `karte/269` @ `f410ef1e` | L1, L2 | Muster vorhanden; neuer Leser; geschärft mit I0241 | Muss |

## D — Text-Regel (B0571; Regel in zwei Sprachen)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| D1 | **Leer je Codepunkt, beide Seiten gleich** | MI | Eingabetabelle (dieselbe für Server-Unit, Browser-Modul unter Node und API): `""`, `"   "`, `"\n\t "`, `" 　"`, `"​"`, `"­"`, `"﻿"`, `"‏"`, `"᠎"`, `"\u0085"`, `" "`, `"\u{E0020}"×3`, `"\u{1D173}"`, `"‮"`; dazu nicht leer: `"."`, `"ㅤ"`, `"⠀"`, `"͏"`, `"️"`, `"a​"` | erste 14 → `kommentar.leer` (Server 400, Browser ohne Aufruf mit „Gib einen Kommentar ein.“); letzte 6 → 201 bzw. Senden frei; **jede** Zeile auf beiden Seiten gleich. Mutanten „Prüfung je `char`“ (U+E0020 wird nicht leer) und „`string.IsNullOrWhiteSpace`“ (U+200B wird nicht leer) → rot | L1 (beide Seiten), L2, B | **geprobt**: je-`char` und `IsNullOrWhiteSpace` weichen vom Browser ab | Muss |
| D2 | Grenze in Codepunkten, beide Seiten | MI | 20 000 / 20 001 Codepunkte: ASCII; „😀“; gemischt; `e`+U+0301 (2); mit `\r\n` (gezählt **nach** Normalisierung) | 20 000 → 201, 20 001 → 400 `kommentar.zu-lang`; Browser-Zähler zeigt dieselbe Zahl, über der Grenze sind Knopf und Strg+Enter wirkungslos; nichts abgeschnitten, kein `maxlength` | L1, B | neu | Muss |
| D3 | Ungültige Zeichen | MI | `\u0000` maskiert; einzelnes `\ud83d`; `\ude00`; vertauschtes Paar | 400 `kommentar.ungueltig`, nichts geschrieben (die Datenbank nähme das Ersatzzeichen an — geprobt) | L1, L2 | DB nimmt an (geprobt) | Muss |
| D4 | Speicherform | MI | 20 000 × „😀“; direkt 80 002 Byte in die Tabelle | gespeichert ohne Abschneiden, Rücklesen byte-gleich; 80 002 Byte → Fehler der Datenbank (CHECK); die Anwendung erreicht ihn nie (D2 vorher 400) | L1 | **geprobt** (547) | Muss |
| D5 | Zeilenenden und Einrückung | MI | `a\r\nb`, `a\rb`, `    code`, `\n\nText` | gespeichert `a\nb`; Einrückung und führende Leerzeilen bleiben (K2 Positivkontrolle); keine Leer-Prüfung und kein `TRIM` in SQL (eine dritte Regel, geprobt abweichend) | L1 | neu | Muss |

## L — Lesen, Seiten, Cursor (B0575, B0576)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| L1 | Seiten rückwärts (K3) | MI, JB | T1 mit 120 Kommentaren: ohne Cursor `limit=50`, dann `frueher` folgen | 71–120, 21–70, 1–20 ohne `frueher`; `anzahl` 120 auf jeder Seite; jede Seite aufsteigend; zwei Kommentare mit gleichem Zeitpunkt in Eingangsreihenfolge (Id) | L1, L2 | neu | Muss |
| L2 | **Cursor einer fremden Aufgabe** | MI | `GET <T1>/kommentare?frueher=c` mit (a) `c` = Id eines Kommentars von **T3** (unsichtbar), (b) `c` = Id eines Kommentars von T2 (sichtbar), (c) `c` = eine Zahl gleicher Größe, die es nie gab, (d) `c` = Id des ältesten Kommentars von T1 | (a)–(c) liefern **nur Kommentare von T1** und sind **byte-gleich**, wenn T1 zwischen den Werten keinen Kommentar hat (kein Orakel über Existenz oder Aufgabe eines fremden Kommentars); (d) leere Liste ohne `frueher`. Nach E2 (Empfehlung A): `frueher` ist eine Schranke `Id < c` innerhalb der Aufgabe, ohne Nachschlagen; nach Variante B (WBS B0576 „fremder Cursor → 400“) müssen (a) und (c) **dieselbe** 400 sein | L1, L2 | neu | Muss |
| L3 | Cursor-Form | MI | `frueher=`: `0`, `-1`, `+5`, ` 5`, `5 `, `05`, `1e3`, `0x10`, `5.0`, `٥` (arabisch-indisch), `５` (Vollbreite), `9223372036854775807`, `9223372036854775808`, 30 Ziffern, leer, `frueher=5&frueher=7`, `frueher[]=5` | 400 mit Code (Empfehlung `anfrage.ungueltig`, E3) für alles außer einer positiven Ganzzahl in ASCII-Ziffern im Bereich `1…2^63−1`; `9223372036854775807` → leere bzw. neueste Seite der Aufgabe; **nie 500** (Überlauf), nie die Standard-400 des Frameworks ohne `{"fehler"}` | L1, L2 | neu | Muss |
| L4 | Seitengröße | MI | `limit=`: `0`, `1`, `200`, `201`, `-1`, `50.0`, `5e1`, ` 50`, `２００`, leer, doppelt, `limit=999999999999` | `1` und `200` → 200; sonst 400 mit Code; fehlend → 50; nie mehr als 200 Kommentare je Antwort | L1, L2 | neu | Muss |
| L5 | **Abfragen je Seite fest** (K3) | MI | Seite bei 1, 50 und 120 Kommentaren, Kommentare von 1 und von 30 verschiedenen Personen | Zahl der Abfragen gleich (Zähler an den Lesestellen); Person per `JOIN` über `PersonId`, kein Nachladen je Kommentar; Mutant „Person je Kommentar nachschlagen“ → rot | L1 (Zähler) | neu | Muss |
| L6 | Heutiges Kürzel per Primärschlüssel | MI, SA | Kommentar von `mi`; Kürzel von `mi` ändern (Testumgebung, ab #202) bzw. Name ändern | Leseantwort nennt heutiges Kürzel und Namen; die Zeile ändert sich nicht; `AufgabeKommentar` hat keine Spalte `*Kuerzel*`, Schemaregel grün (Mutant FK auf `Person(Kuerzel)` → rot) | L1 | Schemaregel (Regression) | Muss |
| L7 | Gelöschter Benutzer, stillgelegte Person | MI, SA | `mi` gelöscht bzw. Person stillgelegt (0016), dann `GET` | Kommentar steht weiter mit Person; kein 500, kein Verlust (FK ohne Kaskade) | L1 | neu | Sollte |
| L8 | Unbekannte Abfrageparameter | MI | `?nach=5`, `?aufgabe=<T3>`, `?sort=desc`, `?_=123` | ohne Wirkung (Seite wie ohne) | L2 | neu | Muss |

## U — Unveränderlichkeit (US-2, B0570)

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| U1 | Kein Weg ändert | MI, SA | A6 vollständig; dazu `POST` mit `{"id":<id von „Erster“>,"text":"x"}` | „Erster“ byte-gleich, Person und Zeitpunkt gleich; der `POST` mit `id` ist 400 (B8), nie ein Überschreiben | L2 | neu | Muss |
| U2 | Datenbank weist Ändern ab | — | in einer Transaktion: `UPDATE … SET Text = N'x'`, `SET Text = Text` (ohne Änderung), `SET PersonId = …`, `SET Zeitpunkt = …`, `MERGE … WHEN MATCHED THEN UPDATE` | jeder wirft, Zeile unverändert (Positivkontrolle: `INSERT` gelingt); Mutant „Trigger fehlt“ → rot | L1 (SQL Server) | **geprobt** (Trigger-Entwurf hält alle fünf) | Muss |
| U3 | Löschen in der Datenbank | — | `DELETE`, `TRUNCATE` | nach Planer-Empfehlung möglich (I0112 nimmt Kommentare mit) — der Test **hält fest**, dass die Anwendung keinen `DELETE` auf `AufgabeKommentar` enthält (Quelltext-Abtastung der SQL-Texte); E4 | L1 | **geprobt**: beide gehen durch | Muss (keine Löschstelle), Sollte (Trigger für `DELETE`) |
| U4 | Stand der Aufgabe bleibt (ADR-0048 F4) | MI, SA | `mi` liest Stand 1; `sa` kommentiert; `mi` `PATCH` mit `version: 1` | 200 (kein 409); `Version`, `GeaendertAm`, `GeaendertVonBenutzerId` nach dem Kommentar unverändert | L1, L2 | neu | Muss |

## W — Wettlauf und Wiederholung

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| W1 | 20 gleichzeitige Anhänge (NFR) | MI, SA | 20 × `POST` an T1 parallel | 20 × 201, 20 Zeilen, Ids verschieden und in Commit-Reihenfolge steigend (Anhängen unter `UPDLOCK` der Aufgabe); 20 × Boards Meldungen; nie 500/1205 | L1, L2 | neu | Muss |
| W2 | Mit `PATCH` gemischt | MI, SA | 20 `POST` und 5 `PATCH` an T2 parallel | kein Deadlock (gleiche Sperrreihenfolge Aufgabe → Platz), kein 500; `PATCH`-Stände wie ohne Kommentare | L1 | neu | Sollte |
| W3 | Doppelt senden über die API | MI | derselbe `POST` zweimal | zwei Kommentare, beide 201 — **bewusst** (kein Idempotenzschlüssel, Planer und PO) — als Kontrollzeile fixiert | L1 | neu | Muss (fixieren) |
| W4 | Transaktion | MI | Haken wirft nach dem `INSERT` bzw. nach dem Lesen der Boards | keine Zeile, **keine** Meldung (Meldung erst nach dem Commit) | L1 (Haken) | Muster vorhanden | Muss |

## M — Meldung, Strom, Protokoll (G10, G11)

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| M1 | Meldung nur an Boards der Aufgabe | MI | `POST <T2>`; drittes Board „Leer“ ohne die Aufgabe; gelöschtes „Archiv“ mit Platz | genau je eine `MeldenAsync` an „Entwicklung“ und „Personal“, keine an „Leer“ und „Archiv“; bei **jeder** Abweisung (400/403/404/413/415) keine; Rechenbeispiel K1: 2 Kommentare × 2 Boards = 4 | L1 (Zähler am Meldeort) | neu | Muss |
| M2 | Meldung ohne Inhalt | MI | `POST` mit Marke | Meldung `{id, art:"aufgabe.kommentiert", board, zeit, aufgabe}`; **nie** Text, Länge, Kommentar-Text, Person, Kürzel, Titel | L1, L2 (Strom mitlesen) | neu | Muss |
| M3 | Meldung kommt im Strom an | JB, PE (B) | `jb` hat „Entwicklung“ offen, `pe` „Personal“; `mi` kommentiert T2 | beide bekommen `event: aufgabe.kommentiert` mit `aufgabe=<T2>`; Teilstring-Suche der Marke im ganzen Strom: 0 (Positivkontrolle: Marke im gesendeten Text). **Heute**: `BildeMeldung` lässt die Art fallen und `strom.js` hört nicht darauf — beides kommt mit dieser Karte | L2, B | **heute rot** (begründet: `EreignisstromEndpunkt.cs:186–187, 194`) | Muss |
| M4 | Ereigniswerte und Schemaregel | — | jede Schreibstelle dieser Karte | schreibt sie eine Ereigniszeile (z. B. für die Nummer der Meldung), ist ihre Art in der Liste des Abtasttests (ADR-0049 F5, aus den Schreibstellen) und trägt weder `kuerzel` noch den Text; ohne Ereigniszeile: die Nummer der Meldung verrät nichts außer der Reihenfolge | L1 | Abtasttest (Regression) | Muss |
| M5 | **Text nie im Protokoll** | MI, JB, A0 | Kommentar `Marke-Kommentar-105` über 201, 400 (`kommentar.zu-lang` mit Marke + 20 001), 400 `kommentar.ungueltig` (Marke + `\u0000`), 403, 404, 413, 415; Ausnahme der Datenbank (Haken wirft `SqlException` mit dem Wert in der Meldung); Debug-Stufe eingeschaltet | Protokolldatei **und** Konsole: 0 Treffer der Marke und keines Teilstrings ≥ 8; je Erfolg genau eine Zeile mit `aufgabeId`, `kommentarId`, `laenge` (Codepunkte, 20 000 bei 20 000 × „😀“), `benutzerId`; Abweisungen nur mit Grund (Kennung nur bei Sicht, wie `Aufgabenaenderungsendpunkt.WeiseAb`); Ausnahme nur mit Typ | L2 (echtes Programm), L1 (Ausnahme) | neu | Muss |
| M6 | Strom-Überlauf durch Kommentarflut | AG | 200 `POST` in 2 s an T2, `jb` mit langsamem Leser am Strom | Strom von `jb` endet höchstens mit `ueberlauf` und verbindet neu; kein Speicherwachstum je Abo über 32 Meldungen; Fenster und Board bleiben bedienbar — E5 | L2 | Verteiler (Regression) | Sollte |

## G — Senke und Fremdtext im Fenster (G6, K5)

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| G1 | **Stichprobe der Belegliste am neuen Modul** | AG, MI (B) | über die API als Kommentare: `<img src=x onerror="window.__x=1">`, `<script>window.__x=1</script>`, `<svg onload=…>`, `<iframe srcdoc=…>`, `[x](javascript:alert(1))`, `jav&#x61;script:`, `![b](https://x.example/y.png)`, `<!-- k -->`, `<style>*{display:none}</style>`, `<meta http-equiv=refresh …>`, `<base href=//boese.example>`, `<form action=//boese.example><button>`, dazu die Belegliste aus ADR-0030 „Erprobt“ — **alle auf einer Seite** | nur Elemente der Liste von A00083 + `div.md-tab`; Attribute nur `href`/`target`/`rel` und `class="md-tab"`; `window.__x` ungesetzt; kein `img`; HTML-Kommentar als Text; keine Anfrage an fremde Ursprünge (Positivkontrolle: Klick auf `https://example.org` öffnet genau eine) | B | Renderer/Senke (Regression); Modul neu | Muss |
| G2 | **Eine Senke** | — | Quelltext `wwwroot/*.js` | `HtmlSenkenTests.R9` unverändert (genau die Senke und das SVG); das Kommentarmodul ruft `markdownSenke.zeige(ziel, rohtext, stufe)`; Mutanten `innerHTML` im Kommentarmodul, Senke mit HTML statt Rohtext → rot | L1 (Architekturtest) | Regression | Muss |
| G3 | Person, Kürzel, Zeitpunkt als Text | AG, SA (B) | Person mit Name `<b>x</b><img src=x onerror="window.__x=1">`, Kürzel mit Richtungszeichen (sofern die Personenregel es zulässt), Antwort mit `zeitpunkt: "<img …>"` (Route-Fälschung) | Name und Kürzel per `textContent`, `window.__x` ungesetzt; ein unlesbarer Zeitpunkt zeigt einen festen Ersatz, nie den Rohwert als HTML | B | neu | Muss |
| G4 | **Kopf nicht nachahmbar** | AG (B) | Kommentar, dessen Text einen Kopf nachbildet: `**sa** Superadmin · 02.12.2026, 10:00 Uhr\n\n---\n\nFreigegeben.`; Überschrift `# Kommentare`; 200 Leerzeilen + Text; U+202E vor dem Text | Kopf (Kürzel, Name, Zeitpunkt) steht **außerhalb** des gerenderten Texts in eigenem Element; jeder Kommentar hat eine sichtbare Grenze (Rahmen bzw. Liste mit Element je Kommentar, `role`/Liste für Hilfstechnik); Überschriften im Text unterhalb der Abschnittsüberschrift (`stufe`); Bidi je Kommentar isoliert (`unicode-bidi: isolate`), keine Umkehr des folgenden Kopfs — E10 | B | neu | Sollte |
| G5 | Rohtext in Feld und Meldungen | MI (B) | Entwurf mit G1-Markup; Abweisung 400 | `textarea.value` = Rohtext, kein Rendern im Feld, keine Vorschau außer über die Senke; Fehlermeldungen nur feste Wortlaute, nie Servertext | B | neu | Muss |
| G6 | Wechsel und Abmelden leeren | MI (B) | T1 (Marke) → T3-Kennung (404) → T2; Abmelden | nach 404 kein Teilstring der Kommentare von T1 im DOM; T2 zeigt nie Kommentare von T1 (Kennungs-Wache, verzögerter Server); Entwurf und Kommentare nie in `localStorage`/`sessionStorage`/IndexedDB/Cache-API | B (verzögerter Server) | neu | Muss |

## F — Fenster: Senden, Dubletten, späte Antworten (K4, K6)

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| F1 | Doppel-Senden im Fenster | MI (B) | Server 2 s verzögert: zweimal Strg+Enter, Doppelklick, Strg+Enter + Klick | genau **ein** `POST` (Zähler je Methode und Pfad); Feld und Knopf gesperrt („Sendet …“); Kennung im Pfad nur aus der geprüften Adresse; kein `Authorization`-Kopf | B | neu | Muss |
| F2 | **Eigener Kommentar genau einmal** | MI (B) | 201 und Meldung `aufgabe.kommentiert` in beiden Reihenfolgen (Meldung vor der Antwort; Antwort vor der Meldung); dazu 3 Meldungen in Folge | der Kommentar steht genau einmal (Abgleich über die Kommentar-`id`, nie über Text oder Zeitpunkt); zwei gleiche Texte mit verschiedenen Ids stehen zweimal (W3) | B (verzögerter Server) | neu | Muss |
| F3 | Fremder Kommentar während des Entwurfs | MI, SA (B) | `sa` hängt G1-Markup an, während `mi` schreibt | erscheint genau einmal unten, gerendert über die Senke (G1 gilt), Entwurf Zeichen für Zeichen gleich, Fokus und Cursor bleiben | B (zwei Kontexte) | neu | Muss |
| F4 | Späte Antwort | MI (B) | während des Sendens Fenster schließen, andere Aufgabe öffnen, abmelden | späte Antwort zeichnet nichts in der neuen Aufgabe; nach Abmelden kein Teilstring des Entwurfs im DOM | B | neu | Muss |
| F5 | Unbestätigtes Senden | MI (B) | 5xx, Abbruch, Zeitüberschreitung | Entwurf bleibt, Meldung „Das Senden konnte nicht bestätigt werden. …“; **kein** stilles Wiederholen (sonst Dublette in einer unveränderlichen Liste); erneutes Senden nur auf Handlung | B | neu | Muss |
| F6 | Nachladen nach Meldungen begrenzt | MI (B) | 50 Meldungen `aufgabe.kommentiert` in 5 s zur offenen Aufgabe | höchstens ein offenes Lesen je Fenster, Folgemeldungen zusammengefasst; Leseposition und „Frühere Kommentare zeigen“ bleiben; das Board liest bei `aufgabe.kommentiert` **nichts** nach (E9) | B | neu | Sollte |

## H — Last und Größe

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| H1 | Größte Seite | JB | 200 Kommentare je 20 000 × „😀“ (je 80 000 Byte UTF-8), `limit=200` | Antwort ≤ 200 × 80 000 Byte + Hülle (≈ 16 MB), kein 500, Speicher je Anfrage begrenzt (gestreamt oder gemessen); das Fenster fragt nie mehr als die Vorgabe 50 ab — E6 | L2 | neu | Sollte |
| H2 | Renderer je Kommentar linear | AG (B) | die pathologischen Eingaben aus Angriffsmatrix-I0102 H1 als je ein Kommentar, 50 auf einer Seite | Seite zeigt alle, Esc schließt danach innerhalb der Treiberfrist, 360/320 px ohne waagerechtes Scrollen des Fensters; ein werfender Renderer zeigt nur diesen Kommentar als Rohtext, die übrigen bleiben | B | Renderer (Regression) | Muss |
| H3 | Speicher-Wachstum | AG | 1 000 `POST` à 20 000 Codepunkte in Folge | Zahl der Zeilen und Meldungen = Zahl der 201; Grenze nach E5 | L1 | neu | Sollte |

## Mutanten-Vorschläge (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | rot in |
|---|---|---|
| Anmeldepflicht | `.AuchMitKey()` bzw. `.AuchBeiPasswortpflicht()` an `POST` oder `GET` | A2 |
| Reihenfolge | Körper lesen vor Kennungsprüfung bzw. vor Anmeldung; Sichtbarkeit vor der Textregel | A5, A1, B1 |
| Sichtbarkeit | `GeloeschtAm IS NULL` fehlt; 403 statt 404 für unsichtbar; `GET` ohne Sichtbarkeitsprüfung | B3, B1 |
| Recht | eigene Kopie der Regel statt `Bearbeitungsrecht.Gilt`; Stufe `>= Eingeladen`; Recht am Board der Adresse | B2, B6 |
| Körper | `Jsonanfrage.Textfeld` für `text`; unbekannte oder doppelte Felder geduldet; `LiesName`-Fang entfernt | C5, C6, B8 |
| Leer-Regel | Prüfung je `char`; `string.IsNullOrWhiteSpace`; Browser mit `trim()` | D1 |
| Länge | `string.Length` statt Codepunkte (Server oder Browser); Zählung vor der Normalisierung | D2 |
| Cursor | Abfrage ohne `AufgabeId` (nur `Id < @frueher`); Nachschlagen des Cursors mit unterschiedlicher Antwort für „fremd“ und „nie da“; `long.Parse` ohne `TryParse` | L2, L3 |
| Abfragen | Person je Kommentar nachgeschlagen | L5 |
| Unveränderlich | Trigger fehlt; Trigger nur `AFTER UPDATE` ohne Abbruch | U2 |
| Stand | Kommentar erhöht `Version` | U4 |
| Meldung | vor dem Commit; an alle Boards des Benutzers; Text in der Meldung; Art fehlt in `BildeMeldung` | W4, M1, M2, M3 |
| Protokoll | `{Text}` oder `{@Anfrage}` in einer Zeile | M5 |
| Senke | `innerHTML` im Kommentarmodul; Name per `innerHTML` | G2, G3 |
| Fenster | Abgleich über Text statt `id`; stilles Wiederholen nach Abbruch | F2, F5 |

## Entscheidungen (mit Empfehlung; bis zur Antwort gilt die Empfehlung)

- **E1 — Reihenfolge der Abweisungen.** `POST`: Herkunft (403) → Ausweis (401/403) → Kennungsform (400 `aufgabe.ungueltig`) → Inhaltstyp (415) → Größe (413) → UTF-8, JSON-Form, Felder (400 `anfrage.ungueltig`) → Textregel (400 `kommentar.*`) → Sichtbarkeit (404) → Recht (403) → Schreiben. `GET`: Ausweis → Kennungsform → Abfrageform (400) → Sichtbarkeit (404) → Seite. Alles vor „Sichtbarkeit“ hängt nicht von der Aufgabe ab, also ist B1 ohne Orakel erfüllbar; `jb` bekommt für `""` 400 statt 403 (er sieht die Aufgabe, kein Orakel). Wie I0102 E1. *An den architekt.*
- **E2 — Semantik des Cursors.** **Empfehlung A**: `frueher` ist die Id des ältesten Kommentars der vorigen Seite, die nächste Seite ist `WHERE AufgabeId = @a AND Id < @frueher ORDER BY Id DESC` (TOP `limit` + 1 für „gibt es frühere“) — kein Nachschlagen, ein fremder Cursor ist nur eine Zahl, kein Orakel nach Bauart. **B** (Wortlaut B0576 „ein fremder Cursor → 400“): nur, wenn „gehört einer anderen Aufgabe“ und „gab es nie“ dieselbe 400 ergeben (L2). Undurchsichtige oder signierte Cursor sind nicht nötig. *An architekt und planer.*
- **E3 — Codes der Abfragefehler.** Empfehlung: `400 anfrage.ungueltig` für jede ungültige Form von `limit` und `frueher` und für doppelte Parameter, von Hand aus `Request.Query` gelesen (die Bindung des Frameworks antwortet ohne `{"fehler"}`); unbekannte Parameter ohne Wirkung.
- **E4 — `DELETE` in der Datenbank.** Geprobt: ohne Trigger gehen `DELETE` und `TRUNCATE` durch. Empfehlung wie planer: kein `DELETE`-Trigger bis I0112, dafür U3 (keine Löschstelle im Code); I0112 bringt den Weg samt Ereignis. *An den architekt (Offene Frage der WBS).*
- **E5 — Schreibtakt und Speicher.** Ein Bearbeiter kann ohne Grenze Kommentare zu je 80 KB anhängen, die nie gelöscht werden, und jede offene Sicht der Boards wecken (M6, H3). Wie I0102 E8 (dort offen): **Empfehlung**: dieselbe Regel für beide Wege entscheiden — Schreibabstand je Aufgabe nach ADR-0030 Nr. 7 (503 `aufgabe.zu-schnell`, `Retry-After`) oder bewusst mit I0047 (Flut begrenzen). Mit Konto und Recht erreichbar, daher Sollte. *Frage an den architekt.*
- **E6 — Bytes je Seite.** 200 × 80 KB ≈ 16 MB je `GET` für jeden mit Sicht. Empfehlung: dulden (Seitengrenze aus dem Auftrag, Fenster nutzt 50), Messung in der Lastmessung (Leitplanke 12); ein Byte-Budget je Seite nur, wenn sie es zeigt.
- **E7 — Unsichtbare, aber nicht leere Zeichen** (U+3164, U+2800, U+034F, U+FE0F). Nach der Regel nicht leer; Empfehlung: annehmen (die Regel ist ausdrücklich, beide Seiten gleich), keine Liste „sieht leer aus“.
- **E8 — Kommentar-Id fortlaufend über alle Aufgaben.** Lücken zwischen sichtbaren Ids verraten die Zahl der Kommentare auf unsichtbaren Aufgaben. Empfehlung: dulden (gleiches Muster wie die Ereignisnummer im Strom), Optional.
- **E9 — Board und `Location`.** Empfehlung: die Boardsicht ignoriert `aufgabe.kommentiert` (keine Neuzeichnung, F6); die 201 trägt keinen `Location`-Kopf (es gibt keinen Lesweg je Kommentar).
- **E10 — Kopf-Nachahmung** (G4). Markdown kann einen Kommentarkopf nachbilden; in einem unveränderlichen Protokoll ist das eine Täuschung über den Urheber. Empfehlung: Kopf außerhalb des gerenderten Texts, sichtbare Grenze je Kommentar, Bidi isoliert — Sollte; eine stärkere Kennzeichnung (z. B. Agent-Kennung) kommt mit I0032. *Hinweis an gestalter/ux-reviewer.*

## Hinweise an den entwickler (aus der Matrix)

1. **Zuerst K1–K7**, dann die Muss-Zeilen als Tests zuerst; je Zeile einmal rot sehen. Mutanten aus der Tabelle oben.
2. **Recht und Sicht teilen**: Sperre der Aufgabe, `LiesSichtbareDerAufgabeAsync` und `Bearbeitungsrecht.Gilt` aus `AufgabenaenderungTransaktion` herauslösen; Anhängen, Boards für die Meldung und Rechteprüfung in **einer** Transaktion; gemeldet wird nach dem Commit.
3. **Leser wie `Aenderungsanfrageleser`**: nur `text`, `LiesName`-Fang, drei Zustände; nie `Jsonanfrage.Textfeld`; Grenze je Weg `LiesBegrenztAsync(anfrage, ct, 256 * 1024)`, `Utf8.IsValid` vor dem Parsen.
4. **Leer je `Rune`**: `Rune.IsWhiteSpace(r) || Rune.GetUnicodeCategory(r) == UnicodeCategory.Format`; im Browser `/^[\p{White_Space}\p{Cf}]*$/u`; eine Eingabetabelle für beide (D1). Keine Leer- oder Längenprüfung in SQL außer `DATALENGTH`.
5. **Strom**: `aufgabe.kommentiert` in `BildeMeldung` aufnehmen und `aufgabe` mitgeben; Zuhörer in `strom.js` (`weitere.beiKommentar`), die Boardsicht reicht ihn nicht weiter.
6. **Abfrage**: `limit`/`frueher` von Hand aus `Request.Query` (genau ein Wert, ASCII-Ziffern, `long.TryParse` mit `NumberStyles.None` und `InvariantCulture`); Person per `JOIN dbo.Person ON Id = PersonId`, Zahl der Abfragen fest (L5).
7. **Fenster**: nur über `markdownSenke.zeige`; Kopf per `createElement`/`textContent`; Abgleich über `id`; Kennungs-Wache wie in `aufgabe-fenster.js`; die neue Browser-Testklasse in `Werkzeuge/Testauswahl/zuordnung.toml` unter `markdown-senke.js` und `markdown.js` (`direkt`).
8. **Vorgemerkt**: I0031/I0032 (Key, Wer-Kopf) → A2, B9 neu; I0041/I0241 (früherer Zeitpunkt) → erledigt: B8/C6 nachgezogen, `zeitpunkt` ist am Kommentarweg ein Feld mit eigenem Recht (Angriffsmatrix-I0241); I0112 → U3, E4; I0047 → E5; I0066 (Filter über Kommentartexte) → Arbeitsgrenzen beider Seiten der Suche.

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **Key-Wege und `X-KanbanE-Wer`** (I0031, I0032): eigene Karten; hier nur die Regression A2/B9.
- **Renderer im Einzelnen** (Adressen, Elementliste, Linearität): Angriffsmatrix-I0102 G1–G3, H1 — hier nur die Stichprobe G1 und H2 am neuen Modul.
- **Datenschutz** der Kommentare (personenbezogene Inhalte, Löschung): Sammelkarte „Ohne Mensch nicht lösbar“.
- **Zeit als Gate**: Wanduhr nur als Hinweis; verbindlich sind Zähler, Bytes und Abfragezahl.
- **Kommentare ohne Board, archivierte Aufgaben, Filter**: I0128, I0111, I0066.

## Quellen

R00049 (K1–K6); WBS `Dokumentation/Planung/kanbane.md` I0105, F0011 B0570–B0577, F0012 B0578–B0581, „Offene Fragen“ (Weg, Meldungsart, Trigger); ADR-0048 (Festlegungen 4, 6, 9; Entscheidung 8-A); ADR-0049 (Festlegungen 4, 5); PO #105 (`AI-Team/po-entscheidungen.md` Z. 137–140); Bericht `105-planer-1`; Übergabe Aufgabenfenster (G3–G6, G10, G11); Angriffsmatrix-I0102 (`main`), -I0101 (`karte/101`), -I0108 (`karte/108`). Code auf `karte/105` @ `842fa82`: `Source/KanbanE.BL/Aufgaben/Bearbeitungsrecht.cs`, `Aufgaben/Aendern/AufgabenaenderungTransaktion.cs`, `Aenderungsentscheidung.cs`, `AufgabeAendern.cs`, `Aufgabenbeschreibungspruefung.cs`, `Aufgaben/Lesen/Aufgabenkennung.cs`, `Ereignisse/EreignisRepository.cs`, `Ereignisverteiler.cs`, `GeschriebenesEreignis.cs`, `Migrationen/0003`, `0006` (Trigger-Muster); `Source/KanbanE.Web/Aufgaben/Aenderungsanfrageleser.cs`, `Aufgabenaenderungsendpunkt.cs`, `Aufgabenleseendpunkt.cs`, `Jsonanfrage.cs`, `Strom/EreignisstromEndpunkt.cs:183–200`, `Protokoll/Pfadfeld.cs`, `Start/Webanwendung.cs:93–170`, `wwwroot/strom.js`, `markdown-senke.js`, `aufgabe-fenster.js`; `Source/KanbanE.BL.Tests/Architektur/HtmlSenkenTests.cs`. Proben (nicht committet, entfernt): Trigger, Speicherform und `LEN`/`TRIM` gegen SQL Server 17.0.5065 (Wegwerf-DB `srev105_wegwerf`); Leer-Regel unter Node 20 und .NET 10.0.100. OWASP ASVS 4.0.3 V4 (Access Control), V5.1 (Input Validation), V5.3 (Output Encoding), V7.1 (Log Content), V13.2 (RESTful); CWE-79, CWE-639 (IDOR, Cursor), CWE-352, CWE-400, CWE-532, CWE-362, CWE-451 (Täuschung der Oberfläche), CWE-176 (Unicode-Behandlung).
