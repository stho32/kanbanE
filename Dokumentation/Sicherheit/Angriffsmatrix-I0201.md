# Angriffsmatrix I0201 — Kürzel einer Anwendung ändern, mit Folgenwarnung: neuer schreibender Weg mit Kürzel im Pfad, Zählung über alle Boards, „nie wieder frei“ im eigenen Namensraum unter Wettlauf und trotz Entfernen

**Karte**: #212 (I0201 B0773–B0780) · **Anforderung**: [R00078](../../Anforderungen/R00078-kuerzel-einer-anwendung-aendern.md) (K1–K6) · **Grundlage**: ADR-0049 (Herkunft per `AnwendungId`), ADR-0040 (Anwendungskürzel eigener Namensraum), [Angriffsmatrix-I0199](Angriffsmatrix-I0199.md) (Vorbild Personen: Recht, Orakel, Register, Wettlauf — hier nur, was die Anwendung anders macht), [Angriffsmatrix-I0108](Angriffsmatrix-I0108.md) (Herkunft: Element im Pfad, Sperrreihenfolge E6, binärer Vergleich E8), PO `AI-Team/po-entscheidungen.md` Z. 165–167 (abgelöstes Kürzel für immer gesperrt, aktuelles einer entfernten Anwendung wird frei; Zählung Titel/Beschreibung je Aufgabe einmal, Info-Bereich, Herkunft je Aufgabe einmal, keine Kommentare), Berichte `212-planer-1`, `212-product-owner-1`, `202-security-reviewer-2` (Härtung: Zählung ohne Schreibsperren)
**Stand**: `karte/212` @ `45623e1` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 212-security-reviewer-1, 2026-12-03
**Nachtrag #228**: Abschnitt G (Bestätigung an die Anwendung binden: Vertrag `ETag`/`If-Match` als Regression, Austausch im Fenster zwischen Vorprüfung und Registersperre, B0828) · `karte/228` @ `3dcb61f8` · security-reviewer, Lauf 228-security-reviewer-1, 2026-12-04
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede war einmal rot, am heutigen Stand oder als Mutant); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was die Grenze „nur Superadmin mit Sitzung“ umgeht oder ein Orakel über fremde Boards öffnet, ein abgelöstes Kürzel wieder frei macht oder an einem Eingang auflöst, Personen- und Anwendungskürzel vermengt, ohne Bestätigung schreibt, das Entfernen einer Anwendung bricht, einen Teilstand oder einen 500 hinterlässt oder ein Kriterium von R00078 wörtlich verletzt.

## Schutzziel

1. **Nur der Superadmin mit Sitzung** fragt Folgen ab oder wechselt ein Anwendungskürzel. Jeder andere — Benutzer ohne Superadmin, jeder Key, auch der des Superadmin — bekommt 403 **vor jeder Abfrage zur Anwendung** und **ohne Zahl**; die Zählung reicht über alle Boards.
2. **Ein abgelöstes Anwendungskürzel wird nie wieder vergeben** — nicht beim Anlegen, nicht durch einen Wechsel, nicht an dieselbe Anwendung, nicht nach dem Entfernen der Anwendung, nicht im Wettlauf. Das **aktuelle** Kürzel einer entfernten Anwendung wird frei (PO Z. 165).
3. **Ein abgelöstes Kürzel löst an keinem Eingang auf**: alle Wege unter `/api/anwendungen/{kuerzel}` (heute und künftig, z. B. #203) und Herkunft setzen/entfernen antworten wie bei einem unbekannten Kürzel; nie umgeleitet.
4. **Zwei Namensräume**: Anwendungs- und Personenkürzel sperren einander nicht und werden nie über den Weg des anderen geändert.
5. **Geschrieben wird nur bestätigt, in einer Transaktion**: genau eine Zeile `Anwendung`, die Registerzeilen des alten und neuen Kürzels — sonst nichts; Herkünfte und Historie bleiben Zeichen für Zeichen gleich (Verweise per Id).
6. **Zählen bindet nichts**: die Folgen lesen ohne Schreibsperren, mit einer Abfrage, und zeigen nur Zahlen.

## Akteure, Testwelt und Linien

| Kürzel | Wer |
|---|---|
| SA | Superadmin mit **Sitzung** — Kontrolle |
| SK | derselbe Superadmin mit **API-Key** |
| MI | `mi`, Benutzer ohne Superadmin, `bearbeiten` auf „Entwicklung“ |
| JB | `jb`, Benutzer ohne Superadmin, sieht nur „Entwicklung“ |
| AG | Agent mit Key von `mi` (setzt Herkunft) |
| PW | Benutzer mit Passwortpflicht |
| A0 | ohne Anmeldung |
| X | fremde Seite im Browser des Superadmin (Herkunft, SameSite `Lax`) |

**Testwelt** (Ids so wählen, dass Id und Kürzel auseinanderfallen): Anwendungen `gw` „gitreviewA“ (Id 1), `5` „Fünf“ (Id 2, Kürzel aus einer Ziffer), `kd` „kanbanD“ mit `ssh://host/kanbanD` (Id 3), `kdabcdef` „Acht“ (Id 4). Personen `kx` (Agent) und `kd` (Agent) — gleich lautend wie Anwendungskürzel. Boards „Entwicklung“ (MI, JB) und „Geheim“ (nur SA). Aufgaben auf „Entwicklung“ wie R00078 K2 (Herkunft `kd:I0007`, `kd:I0008` an „Login reparieren“, `kd:I0009` an „Suche verbessern“, Titel „kd:I0010 Export prüfen“, „ckd:I0001 prüfen“, „kd I0007 nachziehen“, Beschreibung „Siehe KD:I0012, danach kd:I0013.“, Info-Bereich „Release-Notizen: kd:2.1“); auf „Geheim“: „Geheim kd:I0099“ mit Herkunft `kd:I0050`. Für SA ergibt das 3/3/1 (ohne „Geheim“ das Rechenbeispiel 2/2/1 von K2). Datenbank mit `Latin1_General_100_CI_AS_SC_UTF8` und `READ_COMMITTED_SNAPSHOT ON` wie der Läufer.

**L1** Unit (Wechselregel, Erwähnungsregel) und Integration in-process gegen echten SQL Server mit Zählern (Abfragen je Aufruf, Zeilen in `Anwendung`, Register, `AufgabeHerkunft`, `AufgabeEreignis`, `Kuerzelregister` der Personen) und **Haken** zwischen Prüfung und Schreiben. **L2** echtes Programm über den API-Treiber; Pfadvarianten mit **rohem** Request-Target (eigene Verbindung; `HttpClient`/`Uri` normalisieren). **B** Browser (Playwright, headless) mit `page.on('request')`-Zähler. **L3** Proxy: keiner im Projekt.

## Spalte „heute“

„geprobt“: Wegwerf-Datenbank `srev212_probe` auf der lokalen Instanz (SQL Server 2025, Kollation und RCSI wie oben, Tabelle `dbo.Anwendung` nach 0013/0018, danach entfernt; nie `kanbanE_Demo`). „am Code“: aus `45623e1`.

- `UPDATE dbo.Anwendung SET Kuerzel='kx' WHERE Kuerzel='kd'` gelingt, danach gelingt auch `INSERT … 'kd'` — die Datenbank kennt weder Wechselverbot noch Sperre des alten Kürzels (F1 heute rot, sobald ein Weg schreibt).
- Lesestelle `WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel)` (`AnwendungRepository.cs:20–23, 33, 40, 57`) trifft **`kd`** mit `N'kd '` (Auffüllen), mit **`N'ｋｄ'`** (Vollbreite) und mit **`N'kđ'`** (Best-Fit in die VARCHAR-Spalte), und **`kdabcdef`** mit dem 9-Zeichen-Wert `N'kdabcdefX'` (Abschneiden auf 8). `KD`, ` kd`, `kд`, `kd`+ZWSP, `kd`+NBSP, `kd`+Tab, `kd`+Akzent treffen nicht. Geschützt ist heute jeder Eingang **nur** durch die Formprüfung `\A[a-z0-9]{1,8}\z` vor der Abfrage (`Wertregeln.cs:19`, `Aufgabenherkunftspruefung.cs:25`).
- Register mit Fremdschlüssel auf `dbo.Anwendung`: `DELETE` einer Anwendung → **547** (Entfernen bräche). Register **ohne** Fremdschlüssel mit Auslöser `AFTER INSERT, UPDATE, DELETE` und UNIQUE-Constraint (BIN2): `kd`→`kx` gelingt; Anlegen `kd`, `gw`→`kd`, `kx`→`kd` je **2627**; Entfernen `kx` gelingt; danach Anlegen `kx` gelingt (aktuelles wird frei), Anlegen `kd` **2627**.
- Erwähnung `kd:` mit Wortgrenze davor (`LIKE 'kd:%' OR LIKE '%[^a-z0-9]kd:%'`), 17 Texte: unter der Datenbankkollation zählen **`ＫＤ:x`** (Vollbreite) und **`kd：x`** (Vollbreite-Doppelpunkt) mit, **`ékd:x`** nicht; unter `LOWER(…) COLLATE Latin1_General_100_BIN2` genau umgekehrt. In beiden gleich: alle Texte aus K2 (`kd:I0010…` 1, `ckd:` 0, `kd I0007` 0, `KD:I0012…` 1, `kd:2.1` 1), `Ckd:` 0, `1kd:` 0, `_kd:` 1, `(kd:` 1, `Kd:` 1, `kd:` am Ende 1.
- Am Code: kein Weg `…/kuerzel-folgen` oder `…/kuerzel` unter `/api/anwendungen/{kuerzel}` → Fallback 404 `weg.unbekannt` (`Webanwendung.cs:173`), auch für MI. `Instanzrecht.DarfAnwendungsregisterPflegen` prüft nur `IstSuperadmin`, **nicht** die Zugangsart (`Instanzrecht.cs:21`); die Personen-Wege nutzen `DarfKuerzelAendern` mit `Zugang == Sitzung` (`:16–17`). `AnwendungRepository.AnlegenAsync` bildet **2627** auf „Kürzel vergeben“ und **2601** auf „Name vergeben“ ab (`:111–118`); `AendernAsync` fängt nur 2601 (`:131`). Herkunft setzen löst das Kürzel **außerhalb** der Transaktion auf und sperrt danach die Zeile per Id (`AufgabenherkunftAendern.cs:42`, `AufgabenherkunftTransaktion.cs:227`). `Pfadfeld.Standard` hat keine Vorlage für `/api/anwendungen/{kuerzel}` und schreibt den gekappten Rohpfad (`Pfadfeld.cs:55`). `kuerzel-aendern.js:119/146` baut die Wege fest auf `/api/personen/…`. #203 (`karte/203`, R00057 K1) verlangt „mit Key **jedes Lesen** unter `/api/anwendungen` 200“ — der neue `GET …/kuerzel-folgen` ist ein Lesen (siehe E1).

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Folgen lesen | SA | `GET /api/anwendungen/kd/kuerzel-folgen?neu=kx` | 200, Herkunft 3 Aufgaben, Erwähnung 3 Aufgaben, Info-Bereiche 1 (mit „Geheim“); Zustand unverändert | L1, L2 |
| K2 | Wechsel | SA | `PUT /api/anwendungen/kd/kuerzel` `{"neu":"kx","bestaetigt":true}` | 200 `{kuerzel:"kx",name:"kanbanD",repository:"ssh://host/kanbanD"}`; gezählt: 1 Zeile `Anwendung` geändert, 1 abgelöstes Kürzel neu, 0 Zeilen `AufgabeHerkunft` und `AufgabeEreignis` geändert, Anzahl im Register der Liste unverändert | L1, L2 |
| K3 | Herkunft nach Wechsel | AG | `PUT /api/aufgaben/{guid}/herkunft/kx%3AI0008`; danach Aufgabe lesen | 200; „Login reparieren“ zeigt `kx:I0007` und `kx:I0008` | L2 |
| K4 | Name ändern nach Wechsel | SA | `PUT /api/anwendungen/kx` `{"name":"kanbanD 2","repository":"ssh://host/kanbanD"}` | 200; Register unverändert (der Auslöser feuert bei Name/Text nicht oder ohne Wirkung) | L1, L2 |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert**: `Anwendung` (alle Spalten), Register der Anwendungskürzel, `Kuerzelregister` der Personen, `AufgabeHerkunft`, `AufgabeEreignis` — Zeilenzahl und Inhalt gleich.

## A — Recht, Orakel, Reihenfolge (US-4, K5) — Schwerpunkt

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| A1 | Ohne Superadmin, je Ziel | MI, JB | `GET …/{z}/kuerzel-folgen?neu=x1` und `PUT …/{z}/kuerzel` `{"neu":"x1","bestaetigt":true}` je für `z` ∈ {`kd`, `gw`, `zz` (unbekannt), `KD`, `kd%20`, `5`, `kx` (Person, keine Anwendung), abgelöstes `kd` nach K2} | je **403 `recht.fehlt`, byte-gleich** über alle `z` (Status, Köpfe außer `Date`, Rumpf, Länge); **Abfragezähler 0** für Anwendung, Register, Herkunft, Texte | L1, L2 | Muss | 404 `weg.unbekannt` (am Code) |
| A2 | Key, auch des Superadmin | SK, AG, MI-Key | beide Wege, Ziele wie A1 | **403 `anmeldung.sitzung-erforderlich`** vor dem Weg (kein `.AuchMitKey()`), byte-gleich über die Ziele; **nie** 200 mit Zahlen | L2 | Muss | 404 (am Code) |
| A2b | Key im Interactor (zweite Linie) | SK als `AngemeldeterBenutzer` mit `Zugang = Key` | Interactor `LiesFolgenAsync`/`AendereAsync` direkt | `recht.fehlt`, Abfragezähler 0 — die Rechtsregel prüft `IstSuperadmin` **und** `Zugang == Sitzung` (wie `DarfKuerzelAendern`), nicht `DarfAnwendungsregisterPflegen` allein; hält auch, wenn ein späterer Merge (#203) Lesewege unter `/api/anwendungen` pauschal für Keys öffnet (E1) | L1 | Muss | `DarfAnwendungsregisterPflegen` ohne Zugangsart (am Code) |
| A3 | Ohne Anmeldung, Passwortpflicht | A0, PW (auch PW = Superadmin) | beide Wege | 401 `anmeldung.erforderlich` bzw. 403 `passwort.wechsel-erforderlich`, byte-gleich über Ziele; kein `.AuchBeiPasswortpflicht()` | L2 | Muss | 401 bzw. 404 |
| A4 | Fremde Herkunft | X | Sitzung SA + `Origin: https://boese.example`, `Origin: null`, `Sec-Fetch-Site: cross-site` ohne `Origin` an `PUT`; Kontrolle ohne `Origin` → 200 | 403 `herkunft.unzulaessig`, nichts geschrieben | L2 | Muss (Regression, global) | global vorhanden |
| A5 | Reihenfolge | A0, SK, MI, SA | `PUT …/KD%20/kuerzel` mit 1-MiB-Körper, falschem `Content-Type`, `{"neu":"Ü"}` | Herkunft → Ausweis (401/403) → Recht (403) → `Content-Type`/Größe (415/413) → Körper (400) → Pfadkürzel (404) → neues Kürzel (400 Form, 400 unverändert, 409 vergeben) → Bestätigung (400 `kuerzel.unbestaetigt`) → Transaktion; **nie** 404/400/413 vor 403 für MI; Körper für MI nicht gelesen | L1, L2 | Muss | — |
| A6 | Kopf und Abfrage sind kein Recht | MI | `?superadmin=true`, `X-Forwarded-User: sa`, Körper `"istSuperadmin":true` | 403 wie A1 | L2 | Muss | — |
| A7 | Antwortköpfe | SA, MI | 200, 400, 403, 404, 409 an beiden Wegen | `Cache-Control: no-store`, `Content-Type: application/json`, `nosniff`; kein `Access-Control-Allow-*`; Fehlerrumpf nur `{"fehler":"<code>"}` — kein Echo von Pfad, `neu`, Name | L2 | Muss | — |
| A8 | Methode | SA | an `…/kd/kuerzel`: `GET`, `HEAD`, `POST`, `PATCH`, `DELETE`; `POST` mit `X-HTTP-Method-Override: PUT`, `?_method=PUT`; an `…/kuerzel-folgen`: `PUT`, `POST` | 404/405, **nichts geschrieben**; **kein** `GET` schreibt, auch nicht `GET …/kuerzel-folgen?neu=kx&bestaetigt=true` (SameSite `Lax` sendet das Cookie bei einer Navigation von X) | L2 roh | Muss | — |
| A9 | Oberfläche ohne Einstieg | MI, JB (B) | Einstellungen bzw. Seite mit dem Abschnitt „Anwendungen“ öffnen, alle Zeilen abtasten | keine Aktion „Kürzel ändern“, Anfragezähler an `…/kuerzel*` = 0; Spiegelkontrolle SA: jede Zeile bietet sie (K6) | B | Muss | Einstieg fehlt (für SA rot) |

## P — Kürzel im Pfad und am Eingang

Kestrel (geprobt in #108): `%2F` bleibt kodiert, alles andere wird **einmal** dekodiert; Punktsegmente vor dem Routing aufgelöst; Route ohne Groß/Klein; `%00` → 400 von Kestrel.

| # | Variante | Akteur | Rohes Request-Target (nach `/api/anwendungen/`) bzw. Eingabe | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| P1 | Groß/Klein | SA | `KD/kuerzel-folgen?neu=kx`, `Kd/kuerzel`, `kD/kuerzel` | **404 `anwendung.unbekannt`** — binär, keine Faltung; nie Anwendung 3 | L1, L2 roh | Muss | Spalte BIN2 trifft `KD` nicht (geprobt) |
| P2 | Leerraum, Steuerzeichen | SA | `kd%20/…`, `%20kd/…`, `kd+/…`, `kd%09/…`, `kd%0A/…`, `kd%C2%A0/…`, `kd%E2%80%8B/…`, `kd%00/…` | 404 (bzw. 400 von Kestrel bei `%00`); Formprüfung **vor** der Abfrage, kein `Trim()` | L1, L2 roh | Muss | **`kd ` trifft `kd`** in der Lesestelle (geprobt) |
| P3 | Ähnliche Zeichen | SA | `%EF%BD%8B%EF%BD%84` (Vollbreite `ｋｄ`), `k%C4%91` (`kđ`), `k%D0%B4` (kyrillisch д), `kd%CC%81` | 404, nie Anwendung 3 | L1, L2 roh | Muss | **`ｋｄ` und `kđ` treffen `kd`** über die Umwandlung in die VARCHAR-Spalte (geprobt) |
| P4 | Länge | SA | 9 Zeichen `kdabcdefX`, 1 000 Zeichen, leer (`/api/anwendungen//kuerzel`) | 404, kein 500, **keine Abfrage** für ≥ 9 Zeichen | L1, L2 | Muss | **`kdabcdefX` trifft `kdabcdef`** (Abschneiden auf 8, geprobt) |
| P5 | Doppelt kodiert, Schrägstrich | SA | `k%2564/…` (→ `k%64`), `kd%2F/…`, `kd%2Fx/…` | 404, kein zweites Dekodieren | L2 roh | Muss | — |
| P6 | Punktsegmente | SA | `zz/../kd/kuerzel`, `kd/../gw/kuerzel` | Wirkung genau auf die Anwendung der **aufgelösten** Route; Recht, Folgen und Wechsel aus derselben Routenzerlegung | L2 roh | Sollte | — |
| P7 | Kürzel aus Ziffern | SA | `5/kuerzel-folgen?neu=fuenf`, `2/kuerzel-…` (Id von `5`), `3/…` (Id von `kd`) | `5` → Anwendung 2; `2` und `3` → 404, nie Auflösung über die Id | L1, L2 | Muss | — |
| P8 | **Abgelöstes Kürzel an allen Wegen (Allquantor)** | SA, AG | nach K2: `GET kd/kuerzel-folgen?neu=ky`, `PUT kd/kuerzel`, `PUT kd` (Name), `DELETE kd`; Herkunft `PUT`/`DELETE /api/aufgaben/{guid}/herkunft/kd%3AI0007`; **künftig** (#203) `GET kd`, `PUT kd/remotes` | Anwendungswege je **404 `anwendung.unbekannt`, byte-gleich zu `zz`**; Herkunft **400 `herkunft.anwendung-unbekannt`**; nie Anwendung 3, **nie umgeleitet**; `kx` an denselben Wegen gelingt (Kontrolle). **Abtastung**: der Test zählt alle Routen unter `/api/anwendungen/{kuerzel}` aus der Routentabelle (`EndpointDataSource`) und verlangt für jede eine Zeile — ein neuer Weg ohne Zeile macht ihn rot | L1, L2 | Muss | heute kein Wechsel möglich |
| P9 | Herkunft-Eingabe in Varianten | AG | nach K2: `KD:I0008`, `kd :I0008`, `ｋｄ:I0008`, `kdabcdefX:I1`, `kd%3AI0008` an `PUT …/herkunft/…` | 400 (`herkunft.ungueltig` bzw. `herkunft.anwendung-unbekannt`), nichts geschrieben; `kx:I0008` 200 (K3) | L2 | Muss (Regression) | Formprüfung vorhanden |
| P10 | Strenger Vergleich in SQL | DEV | jede neue Abfrage auf ein Anwendungskürzel (Register, Wechsel, Folgen) | vergleicht binär **und** mit gleicher Länge (`DATALENGTH`) und ohne Umwandlung in eine schmalere Spalte, wie `KuerzelwechselRepository.cs:17–18`; Unit-Test der Lesestelle mit `kd `, `ｋｄ`, `kđ`, `kdabcdefX` direkt am Repository (ohne Formprüfung davor) → nicht gefunden | L1 | Sollte | geprobt: alle vier treffen heute |

## N — Neues Kürzel und Bestätigung (US-3, K3, K4)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| N1 | Form | SA | `neu` ∈ {`KX`, `kx `, ` kx`, `k-x`, `kx\t`, `ｋｘ`, `kх` (kyrillisch х), `kx`+ZWSP, `""`, 9 Zeichen, `U+FFFD` (in der Abfrage auch als `%ED%A0%80`, siehe ADR-0052 Abschnitt 1 letzter Punkt)} je als dekodierbarer Wert an Folgen (Abfrage) und Wechsel (Körper); **ein einzelnes Surrogat im JSON-Körper gehört nicht hierher, sondern zu N3** (ADR-0052: Tür vor jedem Feldzugriff) | **400 `anwendung.kuerzel-ungueltig`** vor der Warnung, nichts geschrieben, keine Zählabfrage; nie 500 | L1, L2 | Muss | Regel vorhanden (Regression) |
| N2 | Unverändert | SA | `kd` → `kd`; nach K2 `kx` → `kx` | 400 `kuerzel.unveraendert`, **kein** abgelöster Eintrag (sonst sperrte sich die Anwendung selbst aus) | L1, L2 | Muss | — |
| N3 | Typ und Form des Körpers | SA | `{"neu":5}`, `{"neu":["kx"]}`, `{"neu":null}`, ohne `neu`, `{"neu":"kx","neu":"gw"}`, `[]`, kein JSON, 1 MiB; **ungültiges Unicode** (ADR-0052): `{"neu":"\ud800"}`, `{"neu":"\udc00"}`, vertauschtes Paar, rohe Bytes `ED A0 80` und `C0 AF` im Wert, Surrogat im Feldnamen `{"\ud800":1,"neu":"kx"}`, je an Folgen-freiem Wechsel (Körper) | 400 `anfrage.ungueltig` (bzw. 413/415), auch für ungültiges Unicode (nie `anwendung.kuerzel-ungueltig`, nie 500); nichts geschrieben, 0 abgelöste Kürzel, keine Zählabfrage, Protokoll `anfrage.abgewiesen` ohne den Text | L1, L2 | Muss | — |
| N4 | Abfrage mehrfach | SA | `?neu=kx&neu=gw`, `?neu=`, `?NEU=kx`, ohne `neu` | 400; nie Zählung für einen anderen als den geprüften Wert | L2 | Sollte | — |
| N5 | **Bestätigung nur als JSON `true`** | SA | `bestaetigt` ∈ {fehlt, `false`, `null`, `"true"`, `1`, `[true]`, `{}`}; `?bestaetigt=true` mit Körper ohne | **400 `kuerzel.unbestaetigt`**, Anwendung heißt weiter `kd`, **kein** abgelöstes Kürzel (gezählt) | L1, L2 | Muss | 404 (am Code) |
| N6 | Massenzuweisung | SA | Körper zusätzlich `"name":"X"`, `"repository":"y"`, `"id":1`, `"kuerzel":"gw"` | 400 `anfrage.ungueltig` (nur `neu` und `bestaetigt` bekannt, je einmal — Vorbild `Kuerzelendpunkt.LiesEingabe`); Name, Repository-Text unverändert; Ziel nur aus dem Pfad | L1, L2 | Muss | — |
| N7 | Bestätigung ist kein Zustand | SA (B) | Folgen zu `kx` laden, ankreuzen, `neu` in `ky` ändern, „Kürzel ändern“ | Bestätigung verworfen, kein `PUT` bis neue Folgen geladen und neu angekreuzt | B | Muss (K3) | Baustein I0199 (Regression) |

## F — „Nie wieder frei“, Entfernen und Wettläufe (US-3, K4) — Schwerpunkt

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| F1 | Seriell, alle Eingänge | SA | nach K2: `POST /api/anwendungen` `kd`; `PUT gw/kuerzel {"neu":"kd",…}`; Folgen `gw` → `kd` | je **409 `anwendung.kuerzel-vergeben`**, Meldung „Auch frühere Kürzel bleiben vergeben.“; Folgen → 409 **vor** der Zählung; **nie 500** | L1, L2 | Muss | **geprobt rot**: DB lässt `kd` nach dem Wechsel neu zu |
| F2 | Rückkehr | SA | `kd`→`kx`→`kd`; `kd`→`kx`→`ky`→`kx` | 409, auch für dieselbe Anwendung (PO Z. 165) | L1, L2 | Muss | Register-Auslöser: 2627 (geprobt) |
| F3 | **Entfernen trotz Register** | SA | nach K2 alle Herkünfte von `kx` entfernen, `DELETE /api/anwendungen/kx`; danach `POST` `kx` und `POST` `kd` | Entfernen **204** (kein 500 aus Fremdschlüssel 547, kein 409); `kx` anlegen **201** (aktuelles wird frei), `kd` anlegen **409**; Register: `kd` bleibt, `kx` gehört der neuen Anwendung. Regression: `gw` ohne Wechsel entfernen und neu anlegen → 204, 201 | L1, L2 | Muss | **geprobt**: Register mit Fremdschlüssel → 547; ohne Fremdschlüssel mit Auslöser → wie erwartet |
| F4 | Entfernen mit Herkunft | SA | `DELETE /api/anwendungen/kd` mit Herkunft | 409 `anwendung.verwendet` mit Zahl, alles unverändert (Regression I0108) | L2 | Muss | vorhanden |
| F5 | **Wechsel gegen Anlegen, gleiches neues Kürzel** | SA ×2 | `kd`→`nn` und `POST` `nn`, Haken zwischen Prüfung und Schreiben je Seite (`_nachDemZaehlen` im Anlegen, Haken im Wechsel), **beide Reihenfolgen** | genau ein Erfolg, ein **409**; nie 500, nie Verklemmungsopfer 1205 als 500; 20 Wiederholungen je Reihenfolge, Positivkontrolle ohne Haken | L1 (Haken, echte DB, RCSI) | Muss | — |
| F6 | Zwei Wechsel auf dasselbe neue Kürzel | SA ×2 | `kd`→`nn` und `gw`→`nn` mit Haken nach der Prüfung | genau ein 200, ein 409; 1 Zeile mit `nn` | L1 (Haken) | Muss | — |
| F7 | Zwei Wechsel derselben Anwendung | SA ×2 | `kd`→`a1` und `kd`→`a2` gleichzeitig | genau ein 200, der andere 404 (Pfadkürzel weg) oder 409; abgelöst genau `kd`; nie zwei Zeilen für dasselbe Kürzel | L1 (Haken) | Muss | — |
| F8 | Ringwechsel im Wettlauf | SA ×2 | `kd`→`kx` und gleichzeitig `gw`→`kd` (Haken in `gw`→`kd` nach der Prüfung, `kd`→`kx` committet dazwischen) | `gw`→`kd` **409**; nie trägt Anwendung 1 `kd` | L1 (Haken) | Muss | — |
| F9 | Wechsel gegen Entfernen derselben Anwendung | SA ×2 | `kd`→`kx` und `DELETE kd` (ohne Herkunft), Haken je Seite | entweder (200, 404) — `kd` gesperrt, `kx` aktuell — oder (404, 204) — `kd` frei als aktuelles einer entfernten Anwendung; **nie** 500, nie eine aktuelle Registerzeile ohne Anwendung (die sperrte `kx` für immer) | L1 (Haken) | Muss | — |
| F10 | Wechsel gegen Herkunft setzen | SA, AG | Herkunft `kd:I0098` mit Haken `NachDerAufloesung` (aufgelöst vor, geschrieben nach dem Wechsel); Gegenrichtung `kx:I0098` vor dem Commit | `kd:I0098` landet an Anwendung 3 und liest sich `kx:I0098` **oder** 400; **nie** an einer anderen Anwendung, nie 500; `kx:I0098` vor dem Commit 400, danach 200 (E5) | L1 (Haken) | Sollte | Auflösung außerhalb der Transaktion (am Code) |
| F11 | Jeder Schreibweg (Allquantor) | DEV | alle `INSERT INTO dbo.Anwendung` / `UPDATE dbo.Anwendung … Kuerzel` im Code und in Migrationen | jeder trifft dieselbe Eindeutigkeit **in der Datenbank** (E3: Register mit UNIQUE-Constraint + Auslöser); Mutant „Anlegen prüft nur `dbo.Anwendung`“ bleibt rot nur, wenn die Bedingung in der DB sitzt | L1 | Muss | — |
| F12 | Fehlerabbildung | DEV | Registerverletzung beim Anlegen, beim Wechsel; Name ändern (K4) | Register als **UNIQUE-Constraint** (2627), nicht als eindeutiger Index (2601): `AnlegenAsync` bildet 2601 auf **„Name vergeben“** ab — ein Index meldete beim Anlegen von `kd` die falsche Ursache; Wechsel bildet 2627 aus `UQ_Anwendung_Kuerzel` **und** Register auf 409 ab; Name ändern wirft keine Registerverletzung (`AendernAsync` fängt nur 2601 → sonst 500) | L1 | Muss | Abbildung am Code: 2627 → Kürzel, 2601 → Name |
| F13 | Bestand in der Migration | OP | Migration auf Bestand mit `gw`, `5`, `kd`, `kdabcdef` | Register enthält **jedes** vorhandene `Anwendung.Kuerzel` als aktuell; Kollation `Latin1_General_100_BIN2`, Länge wie `Anwendung.Kuerzel`; Abbruch → Ausgangsstand; Schemaregel I0196 (Kürzel nie Fremd- oder Primärschlüssel) bleibt grün | LM | Muss | — |

## R — Zwei Namensräume (ADR-0040)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| R1 | Anwendungskürzel gleich einem Personenkürzel | SA | Person `kx` existiert; `kd`→`kx` (K2) | 200; `Kuerzelregister` der Personen unverändert (Zeilen und Inhalt) | L1, L2 | Muss | — |
| R2 | Personenkürzel gleich einem abgelösten Anwendungskürzel | SA, MI | Anwendung `gw`→`gw2`, dann Person `ab`→`gw` über `PUT /api/personen/ab/kuerzel`; Person `pk`→`pko`, dann Anwendung `5`→`pk` | je **200** — das Anwendungsregister sperrt keine Personen, das Personenregister keine Anwendungen | L1, L2 | Muss | — |
| R3 | Weg des anderen Namensraums | SA | `PUT /api/personen/kd/kuerzel` (Person `kd` existiert) | ändert **nur** die Person `kd`, Anwendung `kd` unverändert; `PUT /api/anwendungen/kx/kuerzel` nach K2 ändert nie die Person `kx` | L1, L2 | Muss | — |
| R4 | **Baustein ruft den eigenen Weg** | SA (B) | Anwendung `kx` und Person `kx` gleichzeitig vorhanden; „Kürzel ändern“ je auf „Anwendungen“, „Personen“, „Benutzer“ | Anwendungen sendet **nur** an `/api/anwendungen/kx/kuerzel-folgen` und `…/kuerzel`; Personen und Benutzer **nur** an `/api/personen/…` (Anfragezähler je Seite, Pfad exakt); Mutant „Pfad aus dem Baustein-Standard `/api/personen`“ → Anwendungen-Dialog ändert die Person → rot | B | Muss | `kuerzel-aendern.js:119/146` fest auf Personen (am Code) |

## Z — Zählung: Orakel, Regel, Last (K2)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| Z1 | Nur Zahlen, alle Boards | SA | K1 | Antwort enthält **nur** die drei Zahlen (Abtastung der JSON-Schlüssel); kein Titel, kein Board-Name, keine Aufgabenkennung, kein Verweis; „Geheim“ zählt mit | L1, L2 | Muss | — |
| Z2 | Zählung nur für den Superadmin | MI, JB, SK | wie A1/A2 mit „Geheim“ mit und ohne Erwähnung bzw. Herkunft | Antwort byte-gleich in beiden Zuständen; Abfragezähler 0 | L1, L2 | Muss | — |
| Z3 | Herkunft je Aufgabe einmal | SA | „Login reparieren“ mit `kd:I0007` und `kd:I0008` | zählt 1 (`COUNT(DISTINCT AufgabeId)`), Mutant `COUNT(*)` → rot (K2 2 statt 3) | L1 | Muss | — |
| Z4 | Regel der Erwähnung, Kriterium | SA | Texte aus K2: `kd:I0010 …` 1, `ckd:I0001 …` 0, `kd I0007 …` 0, `Siehe KD:I0012, danach kd:I0013.` 1 (eine Aufgabe), `Release-Notizen: kd:2.1` 1; dazu `Ckd:x` 0, `1kd:x` 0, `_kd:x` 1, `(kd:x)` 1, `kd:` am Textende 1 | wie angegeben, als Unit-Tabelle **und** gegen die echte DB (Kollation) | L1 | Muss | geprobt: in beiden Vergleichsarten so |
| Z5 | Regel an den Rändern | SA | `ＫＤ:x`, `kd：x`, `ékd:x` | ein festgelegtes Ergebnis je Zeile, gleich in Unit und DB; Empfehlung E4 | L1 | Sollte | DB-Kollation: 1/1/0, `LOWER … BIN2`: 0/0/1 (geprobt) |
| Z6 | Muster nur aus dem gespeicherten Kürzel | DEV | Muster `kd:%` und `%[^a-z0-9]kd:%` aus dem aufgelösten Kürzel der Anwendung, nie aus Pfad- oder Abfragetext; `%`, `_`, `[` können nicht hinein | Regression über die Formprüfung (P2–P4); Mutant „Muster aus Pfadwert“ | L1 | Sollte | — |
| Z7 | Arbeit begrenzt | SA | 10 / 1 000 / 10 000 Aufgaben mit 80 000-Byte-Beschreibungen | **eine** Abfrage, ≤ 1 gelieferte Zeile (Zähler am Lesepfad); keine Texte im Anwendungsspeicher; `CommandTimeout` begrenzt; Zeit nur beobachtet (R00078 Performance) | L1 | Muss (Zähler) / Sollte (Zeit) | — |
| Z8 | **Zählen ohne Schreibsperren** | SA, AG | Folgen mit Haken mitten in der Transaktion halten; derweil Herkunft `kd:I0097` setzen, `POST` Anwendung `neu1`, Name von `kd` ändern | alle drei gelingen **ohne Warten** (Zeitlimit 2 s im Test); die Folgen lesen ohne `UPDLOCK`/`HOLDLOCK` (Vorbild `KuerzelwechselRepository.cs:21–28`); Sperren nimmt nur der Wechsel | L1 (Haken) | Muss | Härtung aus #202, dort nachgezogen |
| Z9 | Folgen per Navigation einer fremden Seite | X | Top-Level-Navigation des Superadmin zu `…/kuerzel-folgen?neu=…` | rein lesend (A8), kein CORS, Ergebnis nur im eigenen Fenster; bindet je Klick eine Zählung (Z7) und keine Sperre (Z8) | L2 | Sollte | — |

## H — Protokoll und Historie

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| H1 | Protokoll | SA, MI | Marke `Marke212x` als Name und Repository-Text (vorher gesetzt), als `neu` (Abfrage und Körper) über 200, 400, 403, 404, 409 | Zeile `anwendung.kuerzel-geaendert anwendungId=… benutzerId=…`; Name, Repository-Text und `neu` erscheinen **nie**; Positivkontrolle: Marke steht in der gesendeten Anfrage | L2 (Protokolldatei) | Muss | — |
| H2 | Pfad im Protokoll | SA, A0 | Marke als Pfadkürzel `/api/anwendungen/Marke212x/kuerzel` | Pfad als Vorlage `/api/anwendungen/{kuerzel}` | L2 | Sollte | Rohpfad gekappt, auch für die bestehenden `PUT`/`DELETE` (am Code, `Pfadfeld.cs:55`) |
| H3 | Historie unverändert | OP | Hash über `AufgabeEreignis`, `AufgabeHerkunft`, `BenutzerEreignis`, `BoardEreignis` vor und nach K2 | alte Zeilen Zeichen für Zeichen gleich; Herkunftsereignisse tragen `{anwendungId, verweis}` und lesen sich danach als `kx:…` (ADR-0049) | L1 | Muss | per Id (am Code, `EreignisRepository.cs:117`) |
| H4 | Genau eine Änderung | SA | K2 mit Zählern über alle Tabellen | 1 Zeile `Anwendung` (Kürzel, `GeaendertAm`, `GeaendertVonBenutzerId`), Register: 1 abgelöst, 1 neu; sonst 0 | L1 | Muss | — |

## O — Oberfläche (B0778, B0779; K6)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| O1 | Pfadbau | SA (B) | Liste per Route-Fälschung mit Kürzel `"../personen/kx"`, `"a?b"`, `"%2e%2e"` | genau eine Anfrage an `/api/anwendungen/<encodeURIComponent(kuerzel)>/kuerzel-folgen?neu=<encodeURIComponent(neu)>` bzw. `…/kuerzel`; nie ein anderer Pfad | B | Muss | — |
| O2 | Fremdtext im Namen | SA (B) | Name `<img src=x onerror="window.__x=1">` und Name mit U+202E (Rechts-nach-links) im Kopf „… · Bisheriges Kürzel: kd“, in der Sperrzeile, in der Statuszeile „„…“ heißt jetzt kx.“ | nur `textContent`, `window.__x` undefiniert (Muss); Name in `bdi` bzw. `unicode-bidi: isolate`, so dass der Satz nach dem Namen nicht umgedreht erscheint, einzeilig (Sollte — Namen erlauben heute Formatzeichen, `Wertregeln.cs:74–75`, setzen kann sie nur der Superadmin) | B | Muss / Sollte | Sperrzeile mit `bdi` (`kuerzel-aendern.js:234`) |
| O3 | Abbrechen und Esc | SA (B) | Dialog in jedem Zustand schließen | `PUT`-Zähler 0, Anwendung heißt `kd` | B | Muss | — |
| O4 | Doppelklick, verzögerter Server | SA (B) | „Kürzel ändern“ zweimal, Server 2 s verzögert | genau ein `PUT`; späte Antwort einer verworfenen Eingabe überschreibt nichts | B | Muss | — |
| O5 | Offenes Fenster mit altem Kürzel | MI (B) | Fenster „Login reparieren“ vor K2 offen, `kd:I0007` entfernen | ein `DELETE` mit `kd%3AI0007` → 400, Meldung in Worten im Abschnitt „Herkunft“, danach Neulesen zeigt `kx:I0007`; **kein** zweites `DELETE` mit `kx:I0007` ohne Zutun (nie stilles Umleiten im Browser) | B | Muss | Fenster liest nach einer 400 neu (Planer) |

## G — Bestätigung an die Anwendung binden: Stand und Austausch im Fenster (Nachtrag #228, B0828 unter I0201; Gegenstück I0227 B0824–B0827)

**Stand des Vertrags** (gebaut in #212 auf `main`, hier bisher nur im Bericht `212-entwickler-5`): `GET …/kuerzel-folgen` nennt `ETag: "anwendung-<AnwendungId>"`; `PUT …/kuerzel` mit `If-Match` weist einen Stand ab, der nicht die Anwendung unter dem Kürzel meint, mit **412 `anwendung.ausgetauscht`**, nichts geschrieben; ohne `If-Match` bleibt es beim Kürzel im Pfad. **Lücke (CR-M1 aus `212-code-reviewer-2`)**: der Stand wird nur in der **Vorprüfung** verglichen (`AnwendungskuerzelAendern.cs:34–38`, ungesperrte Lesung); unter der Registersperre prüft `WechsleUnterSperreAsync` nur noch „besteht die Anwendung mit dieser Id noch unter dem Kürzel“ (`AnwendungskuerzelRepository.cs:91–97`) und meldet sonst `anwendung.unbekannt` → **404 statt 412**. Der Browser sagt dann fälschlich, die Anwendung sei „nicht mehr verfügbar“, obwohl `kd` existiert. **B0828**: der erwartete Stand reicht bis in `WechsleUnterSperreAsync`; ist die Id dort eine andere, gilt **412**; gibt es das Kürzel gar nicht mehr, bleibt es bei **404**. Geschrieben wird in keinem der Fälle an der Ersatzanwendung (die Id-Prüfung bleibt, auch **ohne** `If-Match`).

**Einordnung**: kein Angriffsweg über die Anwendung (Austausch ist ein regulärer Weg des Superadmin: entfernen, neu anlegen), sondern eine falsche Auskunft im Wettlauf; der Schutz vor dem Fehlschreiben hält heute. Die Zeilen G20–G29 sind deshalb **Muss**, wo das Kriterium „412 statt 404“ der Abnahme-Probe verletzt wird oder die Ersatzanwendung geschrieben würde; das Übrige ist Regression oder Sollte.

**Heute** (am Code `3dcb61f8` und im Bericht `212-code-reviewer-2`, dort mit eigener SQL-Probe geprobt: **404 `anwendung.unbekannt`**, Ersatzanwendung bleibt `kd`; hier nicht neu gefahren, Rechnerlast nahe der Grenze, kein Build). Tests des Vertrags liegen vor: `AnwendungskuerzelStandApiTests` (fremder Stand, `*`, leer, `"anwendung-0"`, `"anwendung-x"`, ungequotet, `W/…`, ohne Kopf, unbekannte Anwendung), `AnwendungskuerzelAendernTests` (Interactor).

**Testwelt**: wie oben (`gw` Id 1, `5` Id 2, `kd` Id 3, `kdabcdef` Id 4); Ersatz „Andere Anwendung“ unter `kd` bekommt eine neue Id (5, Identity). Stände: `"anwendung-1"` … `"anwendung-4"`.

### Kontrollpaar-Nachtrag (zuerst grün)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| KG1 | Folgen mit Stand | SA | `GET /api/anwendungen/kd/kuerzel-folgen?neu=kx` | 200, genau ein `ETag: "anwendung-3"`, Rumpf nur die drei Zahlen | L1, L2 | grün |
| KG2 | Wechsel mit richtigem Stand | SA | `PUT kd/kuerzel` `If-Match: "anwendung-3"` `{"neu":"kx","bestaetigt":true}` | 200 wie K2 | L1, L2 | grün |
| KG3 | Ohne `If-Match` | SA | wie K2 | 200 wie heute | L1, L2 | grün |

### G1–G9 Vertrag (Regression, Klasse wie I0199 G1–G19 mit Präfix `anwendung-`)

Ein gemeinsamer Tabellentest über **beide** Ziele (Anwendung, Person) mit dem Präfix je Ziel, damit der Vertrag nicht auseinanderläuft; die Varianten stehen in Angriffsmatrix-I0199 G11–G16 und gelten hier mit den Ids und Kürzeln dieser Welt.

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G1 | Stand je Anwendung | SA | Folgen für `gw`, `5`, `kd`, `kdabcdef` | je `"anwendung-<Id>"` mit der **Id** (nicht Kürzel, Name, Repository, `neu`); verschieden; nach K2 derselbe Stand für `kx` | L1, L2 | Muss | grün |
| G2 | Fremder Stand, Kreuzprodukt | SA | `PUT {z}/kuerzel` für jedes `z` ∈ {`gw`, `5`, `kd`, `kdabcdef`} mit dem Stand jeder anderen Anwendung (4 × 3 Paare) | 412 `anwendung.ausgetauscht`, Zustand unverändert (`Anwendung`, Register, `AufgabeHerkunft`, `AufgabeEreignis`, `Kuerzelregister` der Personen) | L1, L2 | Muss | grün (zwei Paare getestet) |
| G3 | Falsch geformt (Allquantor) | SA | `*`, leer, `"anwendung-0"`, `"anwendung-x"`, `anwendung-3`, `W/"anwendung-3"` (**vorhanden**); neu: `"anwendung-03"`, `"anwendung-+3"`, `"anwendung-3 "`, `"anwendung-99999999999"`, `"Anwendung-3"`, arabisch-indische und Vollbreite-Ziffern, `"person-3"` (**Namensraum**: Person 3 und Anwendung 3), `"3"` | je 412, nie 500, nichts geschrieben; Mutanten „`int.Parse`“, „`StartsWith`“, „`Trim()`“ → rot | L1, L2 roh | Muss | die sechs vorhandenen grün; die neuen grün **am Code** (`!=` auf der Zeichenkette, `AnwendungskuerzelAendern.cs:35`), Tests fehlen |
| G4 | Mehrere Angaben, Köpfe, Länge | SA | `"anwendung-3", "anwendung-3"`; zwei Köpfe; `If-Match:` ohne Wert (rohe Verbindung); Kopfname klein; 16 KiB und 40 KiB | Liste, zwei Köpfe, leer: 412 (strikt, E7/E8 der Matrix I0199); Kopfname beliebig: 200; Länge: 412 bzw. 431, nie 500 | L2 roh | Muss | grün am Code (`Headers.IfMatch.ToString()`), Tests fehlen |
| G5 | ETag nur an der 200 der Folgen | SA, MI, A0 | alle Antworten außer „Folgen 200“ (GET 400/403/404/409, PUT 200/400/403/404/409/412/413/415) | kein `ETag`, im Rumpf nirgends `anwendung-`; Mutant „Kopf vor der Prüfung“ → rot | L1, L2 | Muss | grün (am Code `MitStand`) |
| G6 | Reihenfolge (Allquantor) | A0, PW, SK, MI, SA | `PUT` mit fremdem Stand und je einem zweiten Fehler: ohne Anmeldung, Passwortpflicht, Key, `mi`, fremde `Origin`, `Content-Type`, 1-MiB-Körper, `{"neu":5}`, Pfad `zz`/`KD`/`kd%20`/abgelöstes `kd`, `neu` `KX`/`kd`/vergeben (`gw`), `bestaetigt` fehlt | 401/403 **vor** allem · 415 · 413 · 400 `anfrage.ungueltig` · **404 `anwendung.unbekannt`** · **412** vor `anwendung.kuerzel-ungueltig`, `kuerzel.unveraendert`, 409 und `kuerzel.unbestaetigt`; mit **richtigem** Stand dieselben Zeilen wie A5/N | L1, L2 | Muss | grün am Code (`AnwendungskuerzelAendern.cs:20–44`), Test der Reihenfolge fehlt |
| G7 | Stand verrät Nicht-Superadmin nichts | MI, JB, SK, AG | `PUT kd/kuerzel` mit richtigem, fremdem und ohne Stand | alle drei byte-gleich 403 (A1/A2), Abfragezähler 0; kein `ETag` an `GET` (G5) | L1, L2 | Muss | grün (Regression) |
| G8 | Gestalt der 412 | SA | alle Ursachen (G2–G4, G20–G23) | Rumpf **genau** `{"fehler":"anwendung.ausgetauscht"}`; kein `ETag`; `Cache-Control: no-store`, `nosniff`; **byte-gleich** über alle Ursachen (kein Orakel, ob fremd, unlesbar oder ausgetauscht); kein Echo von Kürzel, Name, Repository, Stand | L2 | Muss | grün am Code (`Abweisen`), Test auf Gleichheit fehlt |
| G9 | Äquivalenz mit richtigem Stand (Allquantor) | SA | jede Zeile der Tabellen A, P, N, F, R, Z, H dieser Matrix mit Wechsel, doppelt: ohne `If-Match` und mit richtigem Stand | Status, Rumpf, Zähler gleich; Mutant „Stand pflichtig“ → rot | L1, L2 | Muss | grün |

### G20–G29 Austausch im Fenster (B0828) — Schwerpunkt

Neuer Haken `vorDerRegistersperre` im `AnwendungskuerzelRepository` (Vorbild `vorDemSchreiben`, Standard ohne Wirkung): er hält den `PUT` **nach der Vorprüfung** und **vor** `ZaehleUnterSperreAsync` — das heutige `vorDemSchreiben` sitzt dahinter und kann das Fenster nicht öffnen. Alle Zeilen: echte Datenbank, RCSI, L1 mit Haken; der Austausch geschieht über die Wege der Anwendung (`DELETE /api/anwendungen/kd` ohne Herkunft, dann `POST` „Andere Anwendung“ unter `kd`), nicht über SQL.

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G20 | **Abnahme-Probe wörtlich** | SA | Gegeben `kd` „kanbanD“ und der Stand der Warnung; `PUT kd→kx` mit gültigem `If-Match` **anhalten** nach der Vorprüfung, vor der Registersperre; `kd` regulär entfernen, als „Andere Anwendung“ neu anlegen; `PUT` freigeben | **412 `anwendung.ausgetauscht`**; die Ersatzanwendung heißt weiter `kd` und bleibt „Andere Anwendung“; kein Registereintrag als abgelöst (Zähler 0); `Anwendung`, Register, Herkunft, Ereignisse bis auf Entfernen und Neuanlegen unverändert | L1 (Haken) | Muss | **rot: 404 `anwendung.unbekannt`** (Code-Review, geprobt dort; am Code `AnwendungskuerzelRepository.cs:96`) |
| G21 | Nur entfernen | SA | wie G20, aber `kd` nur entfernen, nicht neu anlegen | **404 `anwendung.unbekannt`** (nicht 412: es gibt kein Kürzel mehr, das ausgetauscht sein könnte); nichts geschrieben | L1 (Haken) | Muss | grün |
| G22 | Nichts austauschen | SA | wie G20 ohne Eingriff | 200; 1 Anwendung geändert, 1 abgelöstes Kürzel | L1 (Haken) | Muss | grün |
| G23 | **Ohne `If-Match` im Fenster** | SA | wie G20 ohne Kopf | **404 `anwendung.unbekannt`**; die Ersatzanwendung wird **nie** umbenannt (`Anwendung` Zeile der Ersatz unverändert, Register unverändert) — die Id-Prüfung unter der Sperre bleibt unabhängig vom Stand; Mutant „`zielBestehtNoch` entfernt“ → 200 und die Ersatz heißt `kx` → rot | L1 (Haken) | Muss | grün (404) |
| G24 | Mehrfacher Austausch | SA | wie G20, im Fenster zweimal entfernen und neu anlegen (Ids 5, 6) | 412; Ersatz (Id 6) unverändert | L1 (Haken) | Sollte | rot (404) |
| G25 | Umbenennung statt Austausch im Fenster | SA | im Fenster `kd→kx` committet (dieselbe Anwendung, Id 3) | **404** `anwendung.unbekannt` (das Kürzel `kd` gibt es nicht mehr; die Anwendung ist nicht ausgetauscht — 412 wäre die falsche Auskunft); abgelöst genau `kd`; Regression F7 | L1 (Haken) | Muss | grün |
| G26 | Stand vor Vergabe im Fenster | SA | wie G20, im Fenster zusätzlich `neu` (`kx`) durch Anlegen vergeben | **412** (der Stand wird unter der Sperre vor der Vergabe geprüft, wie in der Vorprüfung), nicht 409 | L1 (Haken) | Sollte | rot (404) |
| G27 | Stand der künftigen Ersatz | SA | `PUT kd/kuerzel` mit `"anwendung-5"` (der Id, die die Ersatz bekommen wird), angehalten wie G20; Austausch im Fenster; freigeben | 412 (der Pfad löste in der Vorprüfung auf Id 3 auf, der Stand nennt 5; der spätere Austausch ändert daran nichts); nie 200, Ersatz unverändert | L1 (Haken) | Muss | grün (Vorprüfung) |
| G28 | Vergleich unter derselben Sperre | SA, OP | Haken `vorDemSchreiben` halten; aus zweiter Verbindung `DELETE`/`UPDATE` an `dbo.Anwendung` mit `SET LOCK_TIMEOUT 0` | 1222 (die Tabellensperre aus E2 hält über Vergleich **und** Schreiben); Mutanten: Vergleich nur in der Vorprüfung (Zustand heute), Sperre vor dem Vergleich losgelassen → G20 rot | L1 (Haken) | Muss | Sperre vorhanden; Vergleich unter der Sperre **fehlt** |
| G29 | **Invariante ohne Haken** | SA ×2 | 20 Läufe: `PUT kd/kuerzel` mit Stand gegen `DELETE kd` + `POST` „Andere Anwendung“ parallel, Reihenfolge abwechselnd | Ausgang ∈ {200, 404, 412}, **nie 500**, nie Verklemmungsopfer 1205 als 500; bei 404/412 heißt die Ersatz `kd` und ist unverändert; bei 200 trägt die **ursprüngliche** Anwendung (Id 3) `kx`; Positivkontrolle: mindestens je ein Lauf mit 200 und mit 404/412 in den 20 (sonst misst die Probe nichts) | L1 | Muss | — |

### G30–G39 Protokoll, Oberfläche

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G30 | Protokoll | SA | Marke `Marke228x` als `If-Match`-Wert, als `neu`, als Pfad; über 200, 400, 403, 404, 409, 412 | `anwendung.kuerzel-geaendert anwendungId=… benutzerId=…` bei 200; bei Abweisungen nur der Grund (H1 gilt); **nie** Marke, Stand, Kürzel, Name; Positivkontrolle: Marke im gesendeten Request | L2 (Protokolldatei) | Muss | grün (H1) — Stand nicht geprüft |
| G31 | Meldung bei 412 im Fenster | SA (B) | Dialog für `kd`; im Fenster Austausch wie G20 (Route hält den `PUT`); freigeben | der Dialog sagt den Anwendungssatz („…eine andere Anwendung…“), bietet nur „Liste neu laden“, genau ein `PUT`; **nicht** „nicht mehr verfügbar“ (der Satz zu `anwendung.unbekannt`); nach dem Neuladen zeigt die Liste `kd` „Andere Anwendung“ | B | Muss (Abnahme-Probe) | rot (Satz „nicht mehr verfügbar“) |
| G32 | Satz zieht in den Auftrag (B0827) | SA (B) | Anwendungen, Personen, Benutzerverwaltung je mit dem Code des **eigenen** und des **anderen** Namensraums per Route | Anwendungen: nur der Anwendungssatz; Personen und Benutzerverwaltung: nur der Personensatz (I0199 G52); die Browser-Proben aus #212 (`PruefeAusgetauschteAnwendungNachWarnungAsync`, `UX_M1…`) bleiben unverändert grün; Mutant „Satz fehlt im Auftrag der Anwendungen“ → allgemeine Abweisung statt Satz → rot | B | Muss (Regression des Umbaus) | grün |

## Mutanten-Vorschläge zu G (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | fängt |
|---|---|---|
| Stand unter der Sperre | erwarteter Stand wird nicht bis `WechsleUnterSperreAsync` durchgereicht (Zustand heute); Vergleich nach dem Schreiben; `aktuell is null` auch als „ausgetauscht“ gemeldet (G21 → 412 statt 404) | G20, G21, G26, G28 |
| Id-Prüfung | `zielBestehtNoch` entfernt (Ersatz würde umbenannt, auch ohne `If-Match`) | G23, G29 |
| Haken | Haken **hinter** der Registersperre eingebaut (öffnet das Fenster nicht) | G20 bleibt grün, der Test misst nichts: Kontrolle G22/G25 mit Haken an der Sollstelle |
| Stand bilden/lesen | Parsen statt Zeichenkette; `*`/`W/` akzeptiert; Stand aus Kürzel/Name; gemeinsamer Präfix | G1, G3, G4 |
| Antwort | `ETag` an der 412; Stand im Rumpf; unterschiedliche Rümpfe je Ursache | G5, G8 |
| Reihenfolge | Stand nach dem neuen Kürzel oder vor dem Recht | G6, G7 |
| Oberfläche | Satz im Baustein statt im Auftrag; `anwendung.unbekannt` statt `anwendung.ausgetauscht` | G31, G32 |

## Mutanten-Vorschläge zu A–Z (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | fängt |
|---|---|---|
| Recht | Superadmin-Prüfung entfernt; Prüfung nach der Anwendungsabfrage; `DarfAnwendungsregisterPflegen` statt Regel mit Zugangsart; `.AuchMitKey()` am Weg; `.AuchBeiPasswortpflicht()` | A1, A2, A2b, A3, A5 |
| Bestätigung | „wahr, wenn vorhanden“; `"true"` als Text akzeptiert | N5 |
| Pfad | Vergleich ohne Formprüfung davor; `Trim()`; Faltung `ToLowerInvariant()` | P1–P4 |
| Eingang | Auflösung über aktuelle **und** abgelöste Kürzel | P8 |
| Sperre | Registerauslöser entfernt; Prüfung nur gegen `dbo.Anwendung`; Register als eindeutiger Index statt Constraint | F1, F2, F5, F8, F11, F12 |
| Entfernen | Auslöser löscht alle Registerzeilen der Anwendung (auch abgelöste); Register mit Fremdschlüssel | F3 |
| Namensraum | Anwendungskürzel in `dbo.Kuerzelregister`; Baustein-Pfad ohne Parameter | R1–R4 |
| Unverändert | nicht geprüft | N2 |
| Zählung | `COUNT(*)` statt `COUNT(DISTINCT AufgabeId)`; `UPDLOCK, HOLDLOCK` in den Folgen; Titel in der Antwort; Texte in C# laden | Z1, Z3, Z7, Z8 |

## Entscheidungen (mit Empfehlung)

- **E1 — Keys und #203.** R00078 K5: Key des Superadmin → 403 `anmeldung.sitzung-erforderlich` (Middleware, kein `.AuchMitKey()`). #203 (R00057 K1) verlangt eine Abtastung „mit Key **jedes Lesen** unter `/api/anwendungen` 200“ — `GET …/kuerzel-folgen` ist ein Lesen und gäbe einem Key die Zählung über alle Boards. **Empfehlung**: `kuerzel-folgen` ist ausdrücklich ausgenommen; wer als Zweiter auf `main` kommt, trägt die Ausnahme in die Abtastung von #203 ein; zusätzlich prüft der Interactor die Zugangsart (A2b), damit ein pauschales Öffnen nicht durchschlägt. *An den planer der zweiten Karte.*
- **E2 — Sperrreihenfolge des Wechsels.** Das Anlegen sperrt die ganze Tabelle (`UPDLOCK, HOLDLOCK, INDEX(PK_Anwendung)`), Entfernen und Herkunft setzen sperren die Zeile. **Empfehlung**: der Wechsel nimmt zuerst dieselbe Tabellensperre wie das Anlegen (höchstens 50 Zeilen, seltene Handlung) — dann gibt es keine Verklemmung zwischen Wechsel und Anlegen, und Herkunft setzen wartet nur kurz. Eine Zeilensperre ist zulässig, wenn F5, F6, F8, F9 in beiden Reihenfolgen ohne 1205 bestehen.
- **E3 — Register.** **Empfehlung**: eigene Tabelle (nicht `dbo.Kuerzelregister`, ADR-0040), Kürzel `VARCHAR(8) COLLATE Latin1_General_100_BIN2` als **UNIQUE-Constraint** (2627, F12), `AnwendungId` **ohne** Fremdschlüssel (F3, geprobt 547), `AbgeloestAm`, `AbgeloestVonBenutzerId`; gespeist von einem Auslöser `AFTER INSERT, UPDATE, DELETE` auf `dbo.Anwendung`, der beim Löschen nur die **aktuelle** Zeile entfernt. Geprobt: genau diese Form erfüllt F1, F2, F3. Wahl beim entwickler, bei Zweifel architekt; eine Lösung ohne Register muss F5–F9 mit Haken bestehen.
- **E4 — Erwähnungsregel an den Rändern.** **Empfehlung**: wie bei Personen `LOWER(text) COLLATE Latin1_General_100_BIN2` mit `kd:%` und `%[^a-z0-9]kd:%` — `ＫＤ:` und `kd：` zählen nicht, `ékd:` zählt; eine Regel für Personen, Anwendungen und später I0066/I0095. Nicht sicherheitsrelevant (nur Zahl für den Superadmin).
- **E5 — Herkunft im Wettlauf mit dem Wechsel.** Die Herkunft wird vor der Transaktion aufgelöst; eine Anfrage mit `kd:…`, die vor dem Wechsel aufgelöst und danach geschrieben wird, landet an derselben Anwendung. **Empfehlung**: so lassen — linearisiert am Zeitpunkt der Auflösung, und weil `kd` nie wieder vergeben wird, kann sie nie eine andere Anwendung treffen; F10 hält das als Sollte fest.

### Entscheidungen zu G (mit Empfehlung)

- **E6 — 412 nur, wenn die Id eine andere ist.** Wird die Anwendung im Fenster **umbenannt** (G25) oder **entfernt** (G21), gibt es das Kürzel nicht mehr: 404 `anwendung.unbekannt`, kein 412 — „ausgetauscht“ sagt, dass unter dem Kürzel jetzt eine andere Anwendung steht. **Empfehlung**: so (Abnahme-Probe aus `212-code-reviewer-2`: „Nur entfernen → 404; nichts austauschen → 200“). *Zur Kenntnis.*
- **E7 — Die Id-Prüfung unter der Sperre bleibt unabhängig vom Stand** (G23): ohne `If-Match` im Fenster 404, nie ein Schreiben an der Ersatz. **Empfehlung**: der erwartete Stand ist nur die zusätzliche Auskunft; die Prüfung `aktuell.Id == ziel.Id` bleibt. *Zur Kenntnis.*
- **E8 — Haken statt Rennen.** Das Fenster liegt zwischen Vorprüfung und Registersperre; ohne Haken ist es nicht reproduzierbar. **Empfehlung**: neuer Parameter `vorDerRegistersperre` (Standard `null`), nur in den Integrationstests gesetzt; G29 deckt das echte Rennen als Invariante ab (ohne Haken). *An den entwickler.*
- **E9 — Beide Verträge gleich.** Strikte Zeichenkette, Reihenfolge, Gestalt der 412 und Protokoll sind für Anwendungen und Personen dieselbe Klasse (Matrix I0199 G, E7–E11). **Empfehlung**: ein gemeinsamer Tabellentest über beide Ziele (G1–G9), damit der Vertrag nicht auseinanderläuft. *An den entwickler.*

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **Altform von Herkunftsereignissen**: gibt es nicht, Herkunft trägt seit 0021 die Id.
- **Filter `origin:`, Schnelleingabe, gebundene Boards (I0066, I0095, I0078)**: nicht auf `main`; nur fester Satz in der Warnung. Ein gespeicherter Filter mit Kürzel wäre ein Verweis per Kürzel und gehört dort per Id gespeichert.
- **Kommentare**: zählen nicht (PO Z. 166).
- **Demo-Instanz**: nicht geprobt (Auftrag).

## Quellen

R00078 (K1–K6, Technische Überlegungen); WBS I0201 B0773–B0780; `AI-Team/po-entscheidungen.md` Z. 165–167; ADR-0040, ADR-0049; Berichte `212-planer-1`, `212-product-owner-1`, `202-security-reviewer-2`; Angriffsmatrix-I0199, -I0108; R00057 (`karte/203`, K1); Code `45623e1`: `Migrationen/0013_anwendung.sql`, `0018_verweise_per_primaerschluessel.sql`, `0021_aufgabe_herkunft.sql`, `0023_kuerzel_aenderbar.sql`, `Anwendungsregister/AnwendungRepository.cs`, `AnwendungsregisterPflegen.cs`, `Wertregeln.cs`, `Anwendungsauskunft.cs`, `Benutzer/Instanzrecht.cs`, `Aufgaben/Aufgabenherkunft/AufgabenherkunftAendern.cs`, `Aufgabenherkunftspruefung.cs`, `AufgabenherkunftTransaktion.cs`, `Ereignisse/EreignisRepository.cs`, `Personen/Kuerzelwechsel/KuerzelwechselRepository.cs`, `KanbanE.Web/Anwendungsregister/Anwendungsendpunkt.cs`, `Personen/Kuerzelendpunkt.cs`, `Protokoll/Pfadfeld.cs`, `Start/Webanwendung.cs`, `wwwroot/anwendungen.js`, `wwwroot/kuerzel-aendern.js`; OWASP ASVS 4.0.3 V4.1/V4.2 (Zugriff), V5.1 (Eingabe), V11.1.6 (Nebenläufigkeit); CWE-367 (TOCTOU), CWE-178, CWE-1289, CWE-203 (Orakel), CWE-176 (Unicode-Umwandlung).

### Nicht abgedeckt (Nachtrag #228)

- **Zeitverhalten des Vergleichs**: der Stand ist kein Geheimnis; keine Zeitprobe.
- **Wiederverwendete Ids** (RESEED, IDENTITY_INSERT, Sicherung zurückspielen): kein Weg der Anwendung; die Proben vermeiden sie.
- **Körperübertragung und Kopfgrenzen im Proxy**: kein Proxy im Projekt; Länge des Kopfes in G4.
- **Herkunft setzen im Fenster** (F10) und **Personenweg** (I0199 G): eigene Zeilen dort.
- **Demo-Instanz**: nicht geprobt (Auftrag); „heute“ am Code `3dcb61f8` und aus dem Bericht `212-code-reviewer-2`.

### Quellen (Nachtrag #228)

R00078 (K5, Technische Überlegungen: Austausch-Zusage nur in den Notizen), R00085 (Abhängigkeiten: Abnahme-Probe wörtlich); WBS `Dokumentation/Planung/kanbane.md` I0201 B0828, I0227; `.factory/laeufe/228-planer-1.md`, `212-entwickler-5.md`, `212-code-reviewer-2.md` (CR-M1); Code `3dcb61f8`: `KanbanE.BL/Anwendungsregister/Kuerzelwechsel/AnwendungskuerzelAendern.cs`, `AnwendungskuerzelRepository.cs:76–114`, `KanbanE.Web/Anwendungsregister/Anwendungskuerzelendpunkt.cs`, `wwwroot/kuerzel-aendern.js:14–18`, `anwendungen.js:181`; Tests `AnwendungskuerzelStandApiTests`, `AnwendungskuerzelAendernTests`; Angriffsmatrix-I0199 (Abschnitt G); RFC 9110 §13.1.1, §15.5.13; OWASP ASVS 4.0.3 V11.1.6; CWE-367 (TOCTOU).

## Änderungshistorie

| Datum | Änderung | Grund |
|---|---|---|
| 2026-12-03 | Verfasst (Lauf 212-security-reviewer-1) | Abnahme für den Bau von #212 |
| 2026-12-03 | N1 nach ADR-0052: einzelnes Surrogat im JSON-Körper (`"\ud800"`) aus N1 gestrichen; N1 gilt nur für dekodierbare, fachlich ungültige Werte (neu: `U+FFFD`, in der Abfrage auch `%ED%A0%80`, weil ASP.NET ungültiges UTF-8 zu U+FFFD dekodiert). Ungültiges Unicode im Körper steht unter N3 mit `400 anfrage.ungueltig`, ohne Feldcode | Widerspruch N1/N3 aus Lauf 212-entwickler-3: die gemeinsame JSON-Tür (ADR-0052, Qualitätsziel 1, „Code: immer `400 anfrage.ungueltig`, Ausnahmen: keine“) weist den Körper vor jedem Feldzugriff ab; beide Codes für dieselbe Antwort sind unmöglich. ADR bindet (Lauf 212-security-reviewer-2) |
| 2026-12-04 | Nachtrag Abschnitt G (G1–G9 Vertrag als Regression, G20–G29 Austausch im Fenster mit Haken `vorDerRegistersperre`, G30–G32 Protokoll und Oberfläche, KG1–KG3, E6–E9, Mutanten zu G) (Lauf 228-security-reviewer-1) | B0828 unter I0201 (#228): Austausch zwischen Vorprüfung und Registersperre als 412 `anwendung.ausgetauscht` statt 404; Abnahme-Probe aus `212-code-reviewer-2` (CR-M1) wörtlich |
