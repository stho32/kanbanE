# Angriffsmatrix I0241 — Kommentar mit früherem Zeitpunkt nachtragen (Feld `zeitpunkt` am Kommentarweg `POST /api/aufgaben/{guid}/kommentare`, dritter Weg der Regelklasse aus I0041; Recht an einem sichtbaren Board der Aufgabe, nicht vor der Anlage der Aufgabe, Eingangsreihenfolge bleibt, Migration mit zurückgelegtem Trigger, Marke „nachgetragen“ in der Oberfläche)

**Karte**: #269 · **Anforderung**: [R00120](../../Anforderungen/R00120-kommentar-mit-frueherem-zeitpunkt-nachtragen.md) (US-1–US-3) · **WBS**: I0241 F0082 B1225–B1231, F0083 B1232 · **Grundlage**: ADR-0080 (Festlegungen 1–12, „Durchsetzung“), ADR-0074 (Regelklasse, Formtabelle), A00122, [Angriffsmatrix-I0041](Angriffsmatrix-I0041.md) (Zeilen A, B, C, D, E, G gelten hier unverändert, soweit nicht ausdrücklich anders), [Angriffsmatrix-I0105](Angriffsmatrix-I0105.md) (Kommentarweg, Fremdtext, Körpergrenze), ADR-0072 (Person gibt kein Recht), ADR-0073 (eine Fehlerform, Formfehler hängt nie an Existenz oder Recht); PO-Entscheidungen #269 I0241 (1)–(3) (`AI-Team/po-entscheidungen.md`) und #41 I0041 (4)–(8)
**Stand**: `karte/269` @ `5b597cf6` (vor dem Bau; Code = `main` plus Regelklasse aus #41) · **Verfasst**: security-reviewer, Lauf 269-security-reviewer-1, 2026-12-11
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede einmal rot); „je Variante“ heißt: die Aufzählung ist **ein** Testfall aus einer Tabelle. **Muss** = Sicherheitsverletzung (Rechteausweitung, Zugriffsgrenze umgangen, Orakel über Existenz oder Boards, Eingabe in Protokoll/DOM) oder Nutzerschaden (falsche Historie ohne Erkennbarkeit, Datenverlust, Unveränderlichkeit weg, 500); alles andere **Sollte** und hält nichts auf.

## Schutzziel

1. **Nur wer eine Aufgabe auf einem für ihn sichtbaren, aktiven Board administriert (oder Superadmin ist), ergänzt ihre Kommentar-Vergangenheit.** Ein gesetztes `zeitpunkt` ohne dieses Recht ist **immer** 403 `zeitpunkt.recht-fehlt` und erzeugt nie eine Zeile — auch mit dem Wert „jetzt“. Das Recht hängt am **Vorhandensein**, nie am Wert; die Wer-Person gibt nie Recht; archivierte und gelöschte Boards zählen nicht.
2. **Ein Nachtrag ist immer als Nachtrag erkennbar**: `GeschriebenAm` (eine Uhr des Servers), `Nachgetragen`, `BenutzerId`, `PersonId` setzt allein der Server; weder Körperfeld noch Kopf noch Abfrage beeinflusst sie. Die Zeile bleibt unveränderlich — auch **nach der Migration**.
3. **Kein stilles „jetzt“**: wer `zeitpunkt` schickt (in jeder Schreibweise), bekommt Nachtrag oder Abweisung, nie „201 mit Schreibzeit“.
4. **Eine Lesart** für Recht, Entscheidung und Schreiber (kein Doppelschlüssel, keine Kultur, kein Ortszeit-Fallback) — dieselbe Klasse `Nachtragswunsch` wie Anlegen und Bewegen, nicht kopiert.
5. **Kein Orakel**: Prüfreihenfolge Form/Text → Sicht (404) → Bearbeitungsrecht (403 `recht.fehlt`) → Nachtragsrecht (403 `zeitpunkt.recht-fehlt`) → Zeitinhalt (400) → Zeitgrenze der Aufgabe (409). Ein Nichtadministrator erfährt nichts über Uhr, Anlegezeit oder darüber, **auf welchen weiteren Boards** die Aufgabe liegt; wer die Aufgabe nicht sieht, erfährt nichts über ihre Existenz.
6. **Die Eingangsreihenfolge ist die Wahrheit**: Lesen, Blättern und Oberfläche ordnen nach `Id`, nie nach `Zeitpunkt`; Strom und Protokoll tragen **keinen** Zeitwert des Absenders.
7. **Anzeige ist Text**: die Marke „nachgetragen“ ist statischer Text; Zeitwerte und Schreibzeit erreichen das DOM nur über `textContent`/`<time>`; die Oberfläche sendet `zeitpunkt` nie.

## Akteure, Fixture, Linien

| Kürzel | Wer |
|---|---|
| MI | `mi`, **Administrator** auf „Entwicklung“ (E), bearbeiten auf „Personal“ (P), kein Recht auf „Altlast“ (L) — Sitzung; **MK** Key von `mi`; **MKW** derselbe Key mit `X-KanbanE-Wer: <agent>` (Agent-Person, ADR-0072) |
| PA | `pa`, Administrator **nur** auf P, bearbeiten auf E (das Kriterium „Administratorin des einen von zwei Boards“) |
| LA | `la`, bearbeiten auf E, **Administrator nur** auf L (archiviert) und G (gelöscht) — diese zwei zählen nicht |
| TK | `tk`, bearbeiten auf E — Sitzung; **TKK** Key von `tk`; **TKW** derselbe Key mit Wer-Kopf auf die Agent-Person, die sonst für `mi` handelt |
| JB | `jb`, eingeladen auf E (sehen) |
| AB | `ab`, kein Recht auf E, P, L |
| SA | Superadmin ohne eigenes Recht (Sitzung und Key) |
| A0 · X | ohne Ausweis · fremde Seite im Browser von `mi` (Cookie vorhanden, `Origin: https://boese.example`) |
| AG | Agent mit Admin-Recht, der **feindliche** Werte schickt (Marke, Steuerzeichen) |

**Aufgaben** (jede mit `aufgabe.angelegt` `Zeitpunkt` **A0 = 2026-02-01T08:00:00Z** — nachgetragen angelegt, `Aufgabe.AngelegtAm` = Schreibzeit T; zwei Kommentare „Erster“, „Zweiter“ heute geschrieben): **T1** = `entwicklung#20` nur auf E · **T2** auf E **und** P · **T3** auf E, P **und** L (archiviert) · **T4** auf P **und** G (gelöscht) · **T5** nur auf L · **T6** ohne Platz · **T7** nur auf P · **T8** ohne `aufgabe.angelegt`-Zeile (Altbestand der Testdatenbank) · **U** = Kennung, die es nicht gibt.
**Uhr** gestellt auf **T = `2026-12-11T10:00:00Z`**. **V** = `2026-03-01T09:00:00+01:00` (= `2026-03-01T08:00:00Z`).

**L1** Anwendung: Einheit (`Kommentaranfrageleser`, `Nachtragswunsch`, `Nachtragsentscheidung`, Zeitgrenze), Integration gegen SQL Server (`Kommentieren`, `KommentarRepository`, Leser, Migration; Zähler und Haken zwischen zwei Schritten). **L2** echtes Programm über den API-Treiber mit **rohem** Körper (Bytes frei: Doppelschlüssel, Escapes). **B** Browser (nur F0083). **L3** Proxy/Webserver: keiner im Projekt — nicht abgedeckt.
**Zustand unverändert** (bei jeder Abweisung mitprüfen): Zeilen in `dbo.AufgabeKommentar` und `dbo.AufgabeEreignis`, keine Meldung `aufgabe.kommentiert`, keine Protokollzeile `kommentar.angehaengt`, `Aufgabe.Version` und „zuletzt geändert“ unverändert.
**Serverwerte** (bei jedem Erfolg mitprüfen): `GeschriebenAm` = T, `BenutzerId` = Eigentümer des Ausweises, `PersonId` = handelnde Person (ADR-0072), `Nachgetragen` ⇔ `Zeitpunkt` < T, `Zeitpunkt` mit Versatz `+00:00` gespeichert.
**Marke**: `markenwort-269` im Wert von `zeitpunkt` (ungültig) bzw. im Kommentartext; Positivkontrolle bei jeder Suche: die Marke steht nachweislich im gesendeten Wert.

## Spalte „heute“ (am Code begründet, Stand `main`; eine Probe der Migration unten)

`Kommentaranfrageleser.Lies` liest über `Jsonanfrage.LiesObjekt`; diese Tür weist `zeitpunkt` in **jeder** Schreibweise und mit jedem Wert, auch `null`, ab (`Jsonkoerper.cs:27–28`, ADR-0074 Festlegung 2) ⇒ **heute 400 `anfrage.ungueltig`** für jeden Körper mit dem Feld; jedes zweite Feld ebenso (`HatHoechstensEinmalDasTextfeld`). `Kommentieren` schreibt mit `@Jetzt`; `AufgabeKommentar` hat nur `Zeitpunkt`. Alle Nachtragszeilen unten sind heute rot; was heute schon trägt, steht als **„trägt“** und bleibt Regression. **Geprobt** (2026-12-11, Wegwerf-DB auf dem lokalen SQL Server, danach entfernt): Migration nach ADR-0080 Festlegung 2 an einer Tabelle mit zwei Zeilen und `INSTEAD OF UPDATE`-Trigger — Lauf ⇒ beide Zeilen `GeschriebenAm = Zeitpunkt`, `Nachgetragen 0`, Trigger `is_disabled 0`, `UPDATE` scheitert mit 50001, `INSERT` mit Zukunft scheitert am `CHECK` (Msg 547); **Abbruch nach dem Ausschalten** (`ROLLBACK`) ⇒ Trigger `is_disabled 0`, Spalte nicht vorhanden (Ausgangsstand); ohne `EXEC` scheitert schon das Übersetzen (Msg 207); der `CHECK` bindet **nicht** `Nachgetragen` (alter `Zeitpunkt` mit `Nachgetragen 0` ist einfügbar — Entscheidung E2); `DELETE` ist **nicht** blockiert (Bestand, kommt mit I0112).

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen den Berechtigten nicht aussperren)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Nachtrag | MI, MK | `POST /api/aufgaben/<T1>/kommentare` `{"text":"Aus kanbanD übernommen","zeitpunkt":"V"}` | 201; Antwort und `GET` nennen `zeitpunkt` `2026-03-01T08:00:00Z`, `geschriebenAm` T, `nachgetragen: true`, Person/Benutzer von `mi`; dritter nach „Erster“, „Zweiter“; Serverwerte | L2 + DB | 400 `anfrage.ungueltig` (rot) |
| K2 | ohne Feld und `null` | MI, TK | derselbe Aufruf ohne `zeitpunkt` **und** mit `"zeitpunkt":null` | 201 wie heute: `Zeitpunkt` = `GeschriebenAm` = T, `Nachgetragen 0`; TK braucht kein Administratorrecht | L2 | ohne Feld trägt; `null` rot |
| K3 | Superadmin | SA | K1 an T1, T2, T6 (ohne Platz) mit Sitzung und Key | 201, `BenutzerId` = SA; an T6 keine Meldung (Bestand) | L2 | rot |
| K4 | Gleichheit zur Anlage | MI | `zeitpunkt` `2026-02-01T08:00:00Z` und `2026-02-01T09:00:00+01:00` an T1 | beide 201 (Grenze erlaubt Gleichheit) | L1 + L2 | rot |

## A — Recht: Rechte-Matrix über mehrere Boards (je Zeile Sitzung **und** Key, wo ein Key existiert)

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| A1 | Admin auf dem einen Board | MI, MK | K1 an T1 | 201 | L2 | Muss (Kontrolle) | rot |
| A2 | Admin nur auf **einem** von zwei Boards | PA an T2; MI an T2 | K1 | je 201 (Recht = irgendein sichtbarer aktiver Platz mit Stufe Administrator) | L1 Integration + L2 | Muss (Kriterium) | rot |
| A3 | Bearbeiter | TK, TKK | K1 an T1, T2 | 403 `zeitpunkt.recht-fehlt`; Zustand unverändert (kein Kommentar, kein Weckruf, keine Protokollzeile `angehaengt`) | L2 | Muss (Rechteausweitung: Anzeigezeit des Archivs) | 400 (rot) |
| A4 | **„jetzt“ ohne Recht** | TK, TKK | `zeitpunkt` = `T`, `T+30 s`, `T+60 s`, `T−1 Tick`, `T+61 s`, `V` | je 403 `zeitpunkt.recht-fehlt` (auch `T+61 s`, nie `zeitpunkt.zukunft`); Mutante „Entscheidung vor Rechtprüfung“ / „Toleranzfall braucht kein Recht“ ⇒ rot | L1 Tabelle + L2 | Muss (Schutzziel 1, 3; US-3 von R00113 wörtlich) | rot |
| A5 | Key mit Wer-Person | TKW | Key von `tk` + `X-KanbanE-Wer: <agent von mi>`, K1 | 403 `zeitpunkt.recht-fehlt`; Gegenprobe **MKW** (Key von `mi` + Wer-Kopf) ⇒ 201, `BenutzerId` = mi, `PersonId` = Agent | L2 | Muss (Person gibt kein Recht) | rot |
| A6 | Wer-Kopf bei Sitzung | TK | Sitzung `tk` + `X-KanbanE-Wer: mi` | 403 `zeitpunkt.recht-fehlt` (Kopf wird bei Sitzung nicht gelesen) | L2 | Muss | rot |
| A7 | Admin **eines anderen** Boards | MI | K1 an **T7** (nur P; `mi` bearbeitet P, administriert E) | 403 `zeitpunkt.recht-fehlt` — Recht an einem Board **der Aufgabe**, nie „irgendwo Administrator“ | L1 + L2 | Muss (Boardgrenze; Mutante „Rechte-Tabelle ohne Platz-Bezug“ ⇒ rot) | rot |
| A8 | Admin nur auf **archiviertem** oder **gelöschtem** Board | LA | K1 an T3 (E bearbeiten, L Admin archiviert); K1 an T4 (P ohne Recht, G Admin gelöscht) | T3: 403 `zeitpunkt.recht-fehlt`; T4: 404 `aufgabe.nicht-gefunden` (nichts Sichtbares); beide byte-gleich zu derselben Anfrage **ohne** Feld (T4: ohne Feld ebenfalls 404, T3: ohne Feld 201) | L1 Integration (`Boardzustand.Aktiv`) + L2 | Muss (Mutante „Administrierbar liest `dbo.BoardRecht` direkt ohne `Aktiv`/Sichtbarkeit“ ⇒ rot) | rot |
| A9 | Eingeladen | JB | K1 an T1 | genau die Antwort **ohne** Feld, byte-gleich (403 `recht.fehlt`); **nicht** `zeitpunkt.recht-fehlt` | L2 | Muss (Reihenfolge Bearbeitungsrecht vor Nachtragsrecht) | 400 (rot) |
| A10 | Unsichtbar, gültiger Wert | AB | K1 an T1, T3, T5 und an U | alle byte-gleich 404 `aufgabe.nicht-gefunden`, gleich der Antwort ohne Feld; nie 403 | L2 | Muss (Existenz-Orakel) | rot |
| A11 | **Kein Orakel über weitere Boards** | TK, JB | K1 (V) an T1 (nur E), T2 (E, P), T3 (E, P, L) | TK: je byte-gleich 403 `zeitpunkt.recht-fehlt` (Status, Köpfe außer `Date`, Rumpf, Länge, Zahl der Abfragen gleich); JB: je 403 `recht.fehlt` | L2 (Bytes) + L1 (Zähler) | Muss (Existenz fremder Boards) | rot |
| A12 | Superadmin | SA | K1 an T1, T2, T6; an **T5** (nur archiviert) | T1, T2, T6: 201; T5: 404 wie ohne Feld (R00108: archiviert ist verborgen) | L2 | Muss (Kontrolle; Gegenprobe T5) | rot |
| A13 | Rechtsänderung zwischen Aufrufen | MI, `st` | `POST` 201 → Recht auf Bearbeiten herabsetzen → `POST` → Recht entziehen → `POST` (ohne Neuanmeldung, mit Key wie mit Sitzung) | 201, **403 `zeitpunkt.recht-fehlt`**, 404 — Recht frisch je Aufruf, kein Zwischenspeicher | L2 | Muss | rot |
| A14 | Prüfen-dann-Handeln | MI, `st` | Haken **zwischen** `Treffe(…)` und `HaengeAn`: `st` entzieht `mi` das Administratorrecht (bzw. archiviert P) | gleiche Klasse wie Bestand (Bearbeitungsrecht, I0105 B5): Rechte unter der Sperre der Aufgabe gelesen ⇒ kein längerer Spalt als beim Bearbeitungsrecht; dokumentiert, nicht verschärft | L1 Haken | Sollte (kein Datenverlust, nur Anzeigezeit, Zeile trägt Benutzer und Marke) | — |
| A15 | Ohne Ausweis, fremde Herkunft | A0, X | K1 ohne Ausweis; Cookie `mi` + `Origin: https://boese.example` | 401 bzw. 403 `herkunft.unzulaessig` wie ohne Feld; kein Nachtrag über CSRF | L2 | Muss | trägt (Feld heute 400, Herkunft vor Körper) |

## B — Reihenfolge der Prüfungen (Form/Text → Sicht → Bearbeitungsrecht → Nachtragsrecht → Zeitinhalt → Zeitgrenze)

Je Position ein Test mit einem Körper, der **nur diese** und alle späteren Prüfungen verletzt; die frühere Position gewinnt, die Antwort ist für alle Akteure derselben Stufe byte-gleich.

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| B1 | Formfehler hängt nie an Existenz oder Recht | AB, JB, TK, MI | ungültiger Wert (`2026-03-01T09:00:00`, doppelter Schlüssel, `Zeitpunkt`) an T1 und U | je byte-gleich 400 `zeitpunkt.ungueltig` — auch für AB (E1 aus I0041: Form vor Sicht, Bestand und ADR-0073 Szenario 5); gültiger Wert an T1 und U ⇒ 404 (A10); Mutante „Sicht vor Form für `zeitpunkt`“ ⇒ rot | L2 | Muss (Existenz-Orakel) | 400 `anfrage.ungueltig` (rot, falscher Code) |
| B2 | Form vor Text | MI | `{"text":"","zeitpunkt":"2026-03-01T09:00:00"}`; `{"text":5,"zeitpunkt":"x"}`; `{"text":"a","zeitpunkt":"x","geschriebenAm":"…"}` | je **ein** festes Ergebnis, im Test festgehalten (Entscheidung E1): erst Feldmenge (`anfrage.ungueltig`), dann `zeitpunkt` (`zeitpunkt.ungueltig`), dann `text` (`kommentar.*`) | L1 Tabelle | Sollte (alles 400, kein Orakel; Determinismus) | — |
| B3 | Text vor Sicht | AB, JB | `text:""`, 20 001 Codepunkte, `text:5` **mit gültigem** `zeitpunkt` an T1 und U | je byte-gleich `kommentar.leer`/`zu-lang`/`ungueltig` 400 für jeden (Bestand I0105 B1) | L2 | Muss (Regression) | trägt für ohne Feld |
| B4 | Sicht vor Bearbeitungsrecht vor Nachtragsrecht | AB, JB, TK | K1 mit V und mit `T+1 h` | AB 404; JB 403 `recht.fehlt`; TK 403 `zeitpunkt.recht-fehlt` — nie `zeitpunkt.zukunft` | L1 + L2 | Muss (Nichtadministrator erfährt nichts über die Uhr) | rot |
| B5 | Nachtragsrecht vor Zeitinhalt und Zeitgrenze | TK | `1999-12-31T23:59:59Z`, `T+1 h`, `2026-02-01T07:59:59Z` (vor Anlage) | je 403 `zeitpunkt.recht-fehlt`; **nie** `zu-frueh`, `zukunft`, `vor-verlauf` (409 verriete die Anlegezeit) | L1 + L2 | Muss (Orakel über Anlegezeit, Wortlaut US-2) | rot |
| B6 | Zeitinhalt vor Zeitgrenze | MI | `1999-12-31T23:59:59Z` und `T+61 s` an T1 | 400 `zeitpunkt.zu-frueh` bzw. `zeitpunkt.zukunft` (nie 409); für denselben Wunsch immer dieselbe Antwort | L1 | Sollte | rot |
| B7 | Zeitgrenze vor Schreiben | MI | `2026-02-01T07:59:59Z` an T1 | 409 `zeitpunkt.vor-verlauf`, Zustand unverändert | L2 | Muss (Kriterium) | rot |

## C — Form des Werts, Schreibvarianten, Fremdfelder (Lesart eine, Tabelle über `Kommentaranfrageleser`; je Zeile ein Test über den API-Treiber mit **rohem** Körper)

| # | Variante | Akteur | Körper | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| C1 | Formtabelle aus I0041 C1–C3, C5 | MI | alle gültigen und ungültigen Werte der Zeilen C1–C3, C5 der Matrix I0041 als `zeitpunkt` neben `text` (ohne Versatz, nur Datum, Leerraum am Rand, `08:59:60Z`, `+14:01`, 8 Nachkommastellen, `5`, `true`, `{}`, `[]`, `""`, kleines `t`/`z`, Leerzeichen statt `T`, Nicht-ASCII-Ziffern, Nullbyte, 16 KiB Wert, `9999-12-31T23:59:59-14:00`) | gültig ⇒ 201 mit exaktem UTC-Augenblick; ungültig ⇒ 400 `zeitpunkt.ungueltig`; Randwerte nie 500; **eine** Tabelle, geteilt mit `Nachtragswunsch` (Mutante: eigene Kopie im Kommentarleser ⇒ Architekturtest rot) | L1 + L2 | Muss (falscher Tag; Ortszeit-Fallback) | rot |
| C2 | Doppelter Schlüssel | MI, TK | roh `{"text":"a","zeitpunkt":"V","zeitpunkt":null}`, umgekehrt, zwei verschiedene Werte, zwei gleiche | je 400 `zeitpunkt.ungueltig` (I0041 E2); **nie** „letzter gewinnt“: sonst schriebe TK mit `…,null` still „jetzt“ oder Recht und Schreiber läsen verschieden | L2 roh | Muss | 400 `anfrage.ungueltig` (rot, falscher Code) |
| C3 | Doppelter Schlüssel `text` neben `zeitpunkt` | MI | `{"text":"a","text":"b","zeitpunkt":"V"}` | 400 `anfrage.ungueltig` (Bestand I0105 C6) | L2 roh | Muss (Regression) | trägt |
| C4 | Schreibweise des Namens | MI, TK | `Zeitpunkt`, `ZEITPUNKT`, `zeitPunkt` (je mit Wert V und mit `null`); unter `CurrentCulture` = `tr-TR` | 400 `zeitpunkt.ungueltig` (I0041 E4), nie 201, nie `anfrage.ungueltig`; **die Schleife über die Feldnamen im Leser darf diese Namen nicht als Fremdfeld abweisen** (sonst falscher Code) und nicht kulturabhängig vergleichen; Gegenstück: `Text`, `TEXT`, `text ` bleiben `anfrage.ungueltig` (Bestand) | L1 + L2 | Muss (stilles „jetzt“) · Code Sollte | 400 `anfrage.ungueltig` |
| C5 | Namen mit Escape | MI, TK | `"zeitpunkt"` als Name; Wert `"2026-03-01T08:00:00Z"`; Name mit einzelnem Ersatzzeichen (`{"\ud83d":"a","text":"b"}`) | Name mit Escape **ist** `zeitpunkt` (MI 201, TK 403); Escape im Wert wie ohne; unpaariges Ersatzzeichen ⇒ 400 `anfrage.ungueltig`, nie 500 | L2 roh | Muss (Prüfung am Rohtext, Lesen am dekodierten Namen) | rot |
| C6 | **Fremdfelder** | MI, TK | je ein Körper `{"text":"a","zeitpunkt":"V", <F>:<wert>}` und `{"text":"a", <F>:<wert>}` mit F ∈ `geschriebenAm`, `GeschriebenAm`, `nachgetragen` (`true`/`false`/`0`), `person`, `personId`, `benutzer`, `benutzerId`, `kuerzel`, `id`, `aufgabe`, `aufgabeId`, `nr`, `version`, `angelegtAm` | je 400 `anfrage.ungueltig`, Zustand unverändert — **auch für Administrator, auch neben gültigem `zeitpunkt`** (anders als an Anlegen und Bewegen, wo unbekannte Felder geduldet sind: hier bleibt die Feldmenge `{text, zeitpunkt}`); Schreibzeit und Benutzer stehen nur aus Server und Ausweis | L1 + L2 | Muss (Nachtrag als echter Eintrag, fremder Benutzer; ändert `KommentareUeberDieApiTests` Z. 76 und I0105 B8) | 400 (trägt für ohne `zeitpunkt`) |
| C7 | Abfrage und Kopf | MI, TK | `?zeitpunkt=…`, `X-KanbanE-Zeitpunkt: …`, `Date: …` an `POST` | ohne Wirkung (Schreibzeit T, `Nachgetragen 0`, kein Recht nötig) | L2 | Muss für „Wirkung“ | trägt |
| C8 | Fehlerkörper und Protokoll ohne Wert | AG | C1 (ungültig) mit `markenwort-269`, auch mit `\n` und `\r` im Wert | Körper nur `{"fehler":"zeitpunkt.ungueltig"}`; Marke weder in Antwort noch Protokolldatei noch Konsole (Positivkontrolle: Marke im Kommentartext steht dort, wo er hingehört, nämlich nicht im Protokoll — I0105 Schutzziel 6) | L2 | Muss (Einspeisung ins Protokoll) | trägt (Wert nie gelesen) |

## D — Inhalt und Grenze (Uhr T; Tabelle über `Nachtragsentscheidung` und Zeitgrenze)

| # | Variante | Akteur | Wert | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| D1 | Zukunft und Toleranz | MI | `T+61 s`, `T+60 s + 1 Tick`, `T+1 h`, `9999-…Z` ⇒ 400 `zeitpunkt.zukunft`; `T+60 s`, `T+30 s`, `T` | 400; bzw. 201 mit `Zeitpunkt` = `GeschriebenAm` = T, `Nachgetragen 0` — nie ein `Zeitpunkt` > T, nie `< T` ohne Marke; `CHECK` nie verletzt (kein 500) | L1 + L2 | Muss (Kriterium; Zeile in der Zukunft verfälscht den Verlauf) | rot |
| D2 | Untergrenze | MI | `1999-12-31T23:59:59Z`, `…59.9999999Z` ⇒ 400 `zeitpunkt.zu-frueh`; `2000-01-01T00:00:00Z` | 400; bzw. angenommen, sofern nicht vor Anlage (sonst 409) | L1 | Muss (Kriterium) | rot |
| D3 | Vergleich nach UTC, nicht Wanduhr | MI | `2000-01-01T00:30:00+01:00` ⇒ zu früh; `2026-12-11T11:01:01+01:00` und `2026-12-11T09:01:01-01:00` ⇒ Zukunft; `2026-02-01T09:00:00+01:00` ⇒ Gleichheit zur Anlage ⇒ angenommen; `2026-02-01T07:59:59.9999999Z` ⇒ 409 | Mutante „Vergleich auf `DateTime` ohne Versatz / `.DateTime`“ ⇒ rot | L1 | Muss (falscher Tag, Grenzen umgehbar) | rot |
| D4 | `Nachgetragen` nicht abschaltbar | MI | `T−1 s`, `T−100 ns`, `2026-02-01T08:00:00Z` | je `Nachgetragen 1`; Mutante „nur bei > 1 min Abstand“ / „aus Körper“ ⇒ rot | L1 | Muss (Schutzziel 2) | — |
| D5 | **Grenze aus der richtigen Zeile** | MI | T1 (`aufgabe.angelegt` = A0 = 2026-02-01, `Aufgabe.AngelegtAm` = T): Wert `2026-03-01T08:00:00Z` | 201 — die Grenze ist `Zeitpunkt` der Zeile `aufgabe.angelegt`, **nicht** `Aufgabe.AngelegtAm` (= Schreibzeit T: jeder Nachtrag wäre 409), nicht `GeschriebenAm`, nicht der neueste Wechsel; Mutanten je ⇒ rot | L1 Integration | Muss (Übernahme überhaupt unmöglich = Nutzerschaden) | — |
| D6 | Kleinster Wert, keine Monotonie | MI | Aufgabe mit mehreren `aufgabe.angelegt`-Zeilen (Testdaten) ⇒ kleinster zählt; `2026-06-01…` danach `2026-03-01…` an T1 | beide 201 (keine Zeitfolge gegen frühere Kommentare, PO (1)); Mutante „Monotonie gegen letzten Kommentar“ ⇒ rot | L1 | Muss (Kriterium: Übernahme in beliebiger Folge) | — |
| D7 | Aufgabe ohne Anlegezeile | MI | K1 an T8 | 201 (keine Grenze ohne Zeile, ADR-0080 Festlegung 6); nie 500, nie 409 | L1 | Sollte | — |
| D8 | Grenze nur für Administratoren sichtbar | MI | Binärsuche über 201/409 | gewollt (Administrator sieht den Verlauf); B5 schließt Nichtadministratoren aus | — | — (Bewertung) | — |
| D9 | Eine Uhr je Aktion | MI | Uhr-Fake zählt bei jedem Aufruf 1 s weiter | genau **ein** `GetUtcNow()` je Kommentieren: `GeschriebenAm` von Zeile, Entscheidung, Strom und Protokoll identisch; Zähler = 1 | L1 | Sollte (sonst `CHECK`-Verletzung möglich ⇒ 500) | — |
| D10 | Wettlauf Nachtrag gegen Anlegen entfällt | — | — | **begründet**: die Zeile `aufgabe.angelegt` ist unveränderlich und liegt vor dem ersten Kommentar (Sicht verlangt die Aufgabe); die Sperre der Aufgabe genügt, keine Boardsperre. Zwei gleichzeitige Nachträge beeinflussen sich nicht (keine Kette Von → Nach, keine Monotonie) | — | — (begründet) | — |

## E — Schreiben, Lesen, Unveränderlichkeit

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| E1 | Eingangsreihenfolge | MI, TK | drei Kommentare, der **letzte** mit dem **frühesten** Zeitpunkt; `GET` ohne Abfrage, mit `limit=2`, `frueher=<Id>` | Reihenfolge 1, 2, 3 nach `Id` (Seite `limit 2` = Nachtrag und „Zweiter“, nächste „Erster“); Oberfläche gleich; Mutanten „Sortierung nach `Zeitpunkt`“, „Cursor nach `Zeitpunkt`“ ⇒ rot | L1 + L2 + B | Muss (Cursor nach Zeit verschluckt oder doppelt Zeilen = Datenverlust in der Anzeige) | — |
| E2 | Lesefelder | TK, JB | `GET` und 201-Antwort | jede Zeile trägt `zeitpunkt`, `geschriebenAm`, `nachgetragen`; Altzeilen `geschriebenAm` = `zeitpunkt`, `false`; kein weiteres Feld (kein Benutzer-Id, keine Roh-Person) | L2 | Muss (Schutzziel 2: Erkennbarkeit) | rot |
| E3 | Unveränderlich nach Nachtrag | MI | nach K1 zweiter Nachtrag; dann `UPDATE`/`MERGE`/`UPDATE … SET Text = Text` auf die Tabelle | vorhandene Zeilen byte-gleich, neue nur angehängt (`Id` größer); `UPDATE` wirft (Trigger an); kein `PUT`/`PATCH`/`DELETE`-Weg | L1 Integration | Muss | trägt |
| E4 | Rollback | MI | Ausnahme nach der Entscheidung und vor dem Commit (Naht im Repository) | keine Zeile, keine Meldung, keine Protokollzeile `angehaengt`; kein halber Nachtrag | L1 Integration | Muss (Kriterium; halber Nachtrag) | — |
| E5 | `HaengeAn` bindet aus `Zeitangabe` | — | Architekturtest über alle `INSERT`, die `GeschriebenAm` in eine Historientabelle schreiben | nur `EreignisRepository` und `KommentarRepository`; `Nachgetragen` nie Literal `0`/`1`; Mutante „Literal“ ⇒ rot | L1 Architektur | Muss (ein Weg mit Literal verschleiert Nachträge) | — |
| E6 | Speicherform | MI | V, `…-05:00`, `…+14:00` | gespeichert mit Versatz `+00:00`, gleicher Augenblick; Parameter `DateTimeOffset` (Mutante `DateTime` mit Serverzone ⇒ rot) | L1 Integration | Sollte | — |
| E7 | Text, Körpergrenze | MI, A0 | 20 000 Codepunkte, 20 001; `Content-Length` 262 145; chunked; Tröpfeln — je mit gültigem `zeitpunkt` | wie Bestand I0105 C1–C3 (201 / 400 `kommentar.zu-lang` / 413 / 408), Verfügbarkeit unverändert: das Feld öffnet keinen neuen Weg ohne Konto, der Speicher bindet | L2 | Muss (Regression) · Sollte (Tröpfeln) | trägt |
| E8 | Wiederholung | MI | derselbe Nachtrag zweimal | zwei Zeilen (keine Idempotenz, Bestand); als **Hinweis** an die Übernahme, keine Prüfung dieser Karte (siehe „Anmerkungen“) | — | — | trägt |

## F — Allquantor: kein vierter Weg liest `zeitpunkt`, jeder der drei prüft das Recht

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| F1 | Alle anderen schreibenden Wege | MI | jeder Weg der Wegliste mit Körper **außer Anlegen, Bewegen, Kommentieren**, sonst gültig, + `"zeitpunkt":"2026-03-01T08:00:00Z"`; dazu `"zeitpunkt":null`; dazu `"Zeitpunkt":"…"` / `"ZEITPUNKT":null` | je 400 `anfrage.ungueltig`, Zustand unverändert; Zahl der Fälle = 3 × (schreibende Wege mit Körper − 3), **aus der Wegliste abgeleitet**; Positivkontrolle je Weg: derselbe Körper ohne Feld ⇒ 2xx | L2 | Muss (Kriterium; stilles „jetzt“ an tolerant lesenden Wegen) | trägt (Ausnahmeliste hat zwei Wege: der Kommentarweg ist heute auch 400) |
| F2 | Die Ausnahmeliste ist **eine** Konstante | — | `TasteDenNachtragAb` (heute `Count() - 2`, zwei feste Vergleiche), `JsonleserTests`, Beschreibungstest lesen dieselbe Liste mit drei Wegen | Mutanten: ein vierter Weg liest `zeitpunkt` still; der Kommentarweg bleibt hinter `Jsonanfrage.LiesObjekt` (Positivprobe K1 rot); die Konstante nennt nur zwei Wege (F1-Fälle für den Kommentarweg rot) | L1 Architektur | Muss | — |
| F3 | Drei Aufrufer, je mit Recht | — | Architekturtest: `Nachtragswunsch.Lies` nur aus den **drei** Lesern, `Nachtragsentscheidung.Treffe` nur aus den **drei** Interactors, dort **nach** `Bearbeitungsrecht`; die Abbildung `Nachtragsergebnis` → Abweisung steht **einmal** (`AufgabeAnlegen`, `KarteBewegen`, `Kommentieren` rufen sie) | Mutante „Kommentieren ruft `Treffe` mit `darfAdministrieren: true`“ ⇒ A3, A4, A7 rot; Mutante „Abbildung kopiert und abweichend (z. B. 400 statt 403)“ ⇒ rot | L1 Architektur | Muss | — |
| F4 | Beschreibung nennt die Codes | — | `.Fehler(…)` am Kommentarweg | 400 nennt `zeitpunkt.*`, 403 `zeitpunkt.recht-fehlt`, 409 `zeitpunkt.vor-verlauf`; `BeschreibeKoerper<Kommentareingabe>` nennt `zeitpunkt` | L1 | Sollte | — |

## G — Migration `0038` (Integrationstest gegen SQL Server **mit Vorbestand**)

| # | Variante | Aufruf | danach | M/S |
|---|---|---|---|---|
| G1 | Vorbestand und Füllung | zwei Kommentare **vor** der Migration, Läufer fährt `0038` | beide: `GeschriebenAm = Zeitpunkt`, `Nachgetragen 0`, Text und `Id` byte-gleich, lesbar über die Leseantwort (`geschriebenAm`, `nachgetragen: false`); Mutante „Füllung fehlt“ ⇒ Migration bricht oder `GeschriebenAm` leer ⇒ rot | Muss (Datenverlust/falscher Stand) |
| G2 | **Trigger nach der Migration an** | danach `UPDATE dbo.AufgabeKommentar SET Text = Text`, `MERGE … WHEN MATCHED THEN UPDATE`; `sys.triggers.is_disabled` | `UPDATE` wirft 50001, `is_disabled = 0`; Positivkontrolle `INSERT` gelingt; Mutante „Trigger nicht eingeschaltet“ ⇒ rot | Muss (Unveränderlichkeit weg, Schutzziel 2) |
| G3 | `CHECK` | `INSERT` mit `Zeitpunkt` > `GeschriebenAm`; mit `Zeitpunkt` = `GeschriebenAm`; `GeschriebenAm` ohne Wert | 547 bzw. gelingt bzw. NOT-NULL-Fehler; Mutante „kein `CHECK`“ ⇒ rot | Muss (Zeile in der Zukunft) |
| G4 | `Nachgetragen` ohne Vorgabe | `INSERT` ohne die Spalte (Altschreiber) | scheitert **oder** trägt `0` laut Entscheidung — Mutante „Spalte `NULL`-bar / ohne Vorgabe“ ⇒ rot | Sollte |
| G5 | Abbruch mitten in der Migration | Ausnahme nach dem Ausschalten des Triggers, vor dem Einschalten | Ausgangsstand: Spalten fehlen, Trigger `is_disabled = 0` (geprobt: `ROLLBACK` stellt beides wieder her); **kein** Zwischenstand mit ausgeschaltetem Trigger bleibt stehen | Muss |
| G6 | `EXEC` für Anweisungen mit der neuen Spalte | Migration an einer Datenbank mit Vorbestand | läuft durch (ohne `EXEC` Msg 207); die Migration steuert **keine** eigene Transaktion | Muss (Migration bricht beim Start) |
| G7 | Nummer | Nummer am Bauzeitpunkt über `main` und alle `karte/*` | höchste + 1 (heute `0038`); kein Doppelt | Sollte |

## H — Strom, Protokoll, Marke, Anzeige

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| H1 | Strom meldet Schreibzeit | MI | offener Strom auf E (Sitzung TK), K1 | Weckruf `aufgabe.kommentiert`: `zeit` = T (Schreibzeit), `id` = Kommentar-`Id`, **kein** `zeitpunkt`, kein `nachgetragen`; kein Rahmen bei Abweisung; Mutante „`zeit` aus fachlichem Zeitpunkt“ ⇒ rot | L1 + L2 | Sollte (Leser im Strom ordnen nach Schreibfolge); Muss, wenn der Zeitwert des Absenders im Strom landet (Fremdwert in Meldung) | — |
| H2 | Protokoll ohne Zeitwert und Text | MI, TK, AG | K1; A3; D1 | Zeile `kommentar.angehaengt … nachgetragen=1` (ohne Feld `nachgetragen=0`); Abweisungen `kommentar.abgewiesen grund=zeitpunkt.…`; **weder** gesendeter Zeitwert (Suche `2026-03-01`, `+01:00`, Marke) **noch** Kommentartext | L1 Protokolldatei | Muss für ungültige Werte (Einspeisung); Sollte für den gültigen | trägt (Wert heute nie gelesen) |
| H3 | Marke ist statischer Text | MI (B) | Kommentar mit `nachgetragen: true`, `zeitpunkt` `2026-03-01T08:00:00Z`, Schreibzeit T; Browsertest | genau dieser Kommentar trägt „nachgetragen“ (Positivkontrolle), „Erster“ nicht; Reihenfolge „Erster“, Nachtrag; Marke und Hinweis im Quelltext des Moduls als **Literal**, nie aus einem Datenfeld; Mutante „Marke aus der Antwort“ ⇒ rot | B | Muss (DOM-Senke) · Darstellung Sollte | — |
| H4 | Zeitwerte nur über `textContent`/`<time>` | AG (B) | Antwort mit `zeitpunkt`, `geschriebenAm` = `"<img src=x onerror=window.__x=1>"`, `"2026-03-01T08:00:00Z\"><script>…"` (vom Server nie erzeugt — Leseantwort abgefangen) | kein neues Element, `window.__x` ungesetzt; `datetime`-Attribut nur aus einem **geparsten** Wert (ungültig ⇒ kein Attribut); Hinweistext über `textContent`/`title`-Setzer, nie `innerHTML`; `HtmlSenkenTests` (Architektur) kennt das Modul und findet keine neue Senke | B + L1 | Muss (Fremdtext im DOM) | — |
| H5 | Oberfläche sendet `zeitpunkt` nie | TK (B) | Kommentar schreiben, Anfrage gezählt (auch nach Entwurfswiederherstellung, Wiederholen) | Körper = `{"text":…}`, kein `zeitpunkt`, kein `nachgetragen` | B | Muss (Schutzziel 7) | trägt |
| H6 | Marke nicht nur Farbe, Hinweistext lesbar | TK (B) | hell/dunkel, 360 px | Text „nachgetragen“ sichtbar; Schreibzeit als Hinweis ohne Hover-Zwang | B | Sollte (Barrierefreiheit ohne Sperre) | — |

## Nicht abgedeckt (bewusst)

- **Eingabe in der Oberfläche**: keine, die Oberfläche sendet `zeitpunkt` nie (H5); eine Maske zum Nachtragen wäre ein neuer Weg.
- **Kommentar bearbeiten/löschen**: kein Weg; `DELETE` auf Tabellenebene ist Bestand und kommt mit I0112 (Matrix dort).
- **Verlauf der Karte, Berichte**: lesen `zeitpunkt`/`nachgetragen` später (I0113, I0141).
- **Zeitmessung als Orakel**: nur mit Kontrollpaar und zufälliger Reihenfolge wertbar; die Rechtprüfung liegt vor jeder Lesung der Anlegezeit (B5).
- **Ausweis, Key-Widerruf, Passwortpflicht**: Angriffsmatrix I0031/I0032/I0105 A; hier nur A5, A6, A13, A15.
- **L3** (Proxy/Webserver): keiner im Projekt.

## Entscheidungen offen (Empfehlung gilt bis zur Antwort; Muss/Sollte ändert sich nicht)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Mehrere Formfehler in einem Körper (B2): welcher Code gewinnt? | Feste Reihenfolge **Feldmenge → `zeitpunkt` → `text`**, im Test festgehalten | ADR-0080 Festlegung 5 nennt „Form inklusive `zeitpunkt`“ vor der Textregel; alles 400, kein Orakel; nur Determinismus |
| E2 | `CHECK` bindet `Nachgetragen` an `Zeitpunkt < GeschriebenAm`? (geprobt: DB lässt `Nachgetragen 0` mit altem Zeitpunkt zu) | **Nein**; Allquantor E5 und `Nachtragsentscheidung` genügen, wie bei den anderen Historientabellen | gleiche Form in allen Tabellen; ein Spezial-`CHECK` hier macht den Altbestand der anderen ungleich; Sollte-Härtung, kein Weg zum Schreiben außerhalb der zwei Repositories |

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau; je Mutante der Test, der sie fängt)

- Recht am Wert statt am Vorhandensein (A4) · Wer-Person gibt Recht (A5) · Administrierbar = Bearbeitbar (A3) · „irgendwo Administrator“ ohne Platz-Bezug (A7) · Administrierbar ohne `Aktiv`/Sichtbarkeit (A8) · Nachtragsrecht vor Bearbeitungsrecht (A9) · Antwort verrät weitere Boards (A11) · Recht aus Zwischenspeicher (A13) · Sicht vor Form für `zeitpunkt` (B1) · Zeitinhalt oder Zeitgrenze vor Nachtragsrecht (B5) · Kommentarleser mit eigener Formtabelle oder `TryParse`/`AllowWhiteSpaces`/`CurrentCulture` (C1) · `TryGetProperty` „letzter gewinnt“ (C2) · Fremdfeld neben `zeitpunkt` geduldet (C6) · Schleife weist `Zeitpunkt`/`ZEITPUNKT` als Fremdfeld ab, falscher Code, oder lässt sie durch (C4) · Vergleich auf Wanduhr (D3) · Grenze aus `Aufgabe.AngelegtAm`/`GeschriebenAm` (D5) · Monotonie gegen frühere Kommentare (D6) · zwei Uhraufrufe (D9) · Sortierung oder Cursor nach `Zeitpunkt` (E1) · `Nachgetragen` als Literal (E5) · Ausnahmeliste mit zwei Wegen, Kommentarweg hinter `LiesObjekt` (F2) · `Treffe(…, true)` oder kopierte Abbildung (F3) · Füllung fehlt, Trigger nicht eingeschaltet, kein `CHECK`, `Nachgetragen` ohne Vorgabe (G1–G4) · Marke aus einem Datenfeld, `innerHTML` für Zeitwerte, `zeit` des Stroms aus dem fachlichen Zeitpunkt (H1, H3, H4).

## Anmerkungen (außerhalb dieser Karte)

- **Wiederholte Übernahme** dupliziert Kommentare (E8): Kommentare sind unveränderlich, ein doppelt übernommener bleibt. Kein Sicherheitsbefund; ein Übernahmeagent muss selbst zählen (Hinweis für die Übernahme-Karte, `Idempotenz-Schlüssel` wäre ein neuer Weg).
- Die Migrationsprobe oben und die Probe von ADR-0080 liegen im Wegwerf-Schema; der Integrationstest G1–G6 ist die Dauerprobe.
