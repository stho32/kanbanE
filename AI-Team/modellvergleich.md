# Modellvergleich — DeepSeek v4.1 Flash (1017), GPT-6.2 Sol, Claude Sonnet 5.5 und Claude Opus 5.5

Auftrag des Betreibers (2026-11-28): „Hätte gerne, dass wir statt deepseek mal GPT-6.2 Sol ausprobieren. Löse damit 10 Aufgaben und gib mir dann eine HTML Übersicht wie du die Leistungsqualität von Deepseek und Sol gegenüberstellst. (Entwickle dazu selbst ein Beurteilungsmodell aus den anstehenden Aufgaben).“

- **DeepSeek**: `openrouter/deepseek/deepseek-v4.1-flash-1017`, alle opencode-Läufe bis zur Umstellung (Karten #1, #167, #3, #12, #14, #2, #49).
- **Sol**: `openrouter/openai/gpt-6.2-sol` über opencode, ab der Umstellung 2026-11-28 mittags, für die nächsten 10 Karten, die mit Sol-Läufen Erledigt erreichen.
- **Sonnet** und **Opus** (Betreiber 2026-11-28: „Vergleiche auch gerne gegen Sonnet und Opus“): alle Läufe auf Claude Sonnet 5.5 bzw. Opus 5.5, gleich ob über Claude Code (Subagent) oder über das Anthropic-Guthaben in opencode; der Weg steht in der Notiz. Sie laufen in anderen Rollen (architekt, planer, Bau, Nacharbeit, product-owner, security-reviewer bei `sicherheit`) — der Bericht vergleicht deshalb zuerst je Rolle, wo zwei Modelle dieselbe Rolle hatten, und sonst nur über den Qualitätswert und die Kosten je Qualitätspunkt.

## Beurteilungsmodell

Abgeleitet aus den Aufgaben, die in kanbanE jetzt anstehen: fast alle opencode-Läufe sind **prüfende Rollen** (code-, ux-, observability-, rechtschreib-, architektur-reviewer, entwicklertester), **zeichnende und schreibende Rollen** (gestalter, fachspezialist) und der **factory-optimizer**. Bau und Planung laufen im ersten Drittel auf Opus. Was zählt, ist deshalb nicht „schreibt guten Code“, sondern „liefert ein Urteil oder Artefakt, auf das sich der Director verlassen kann, ohne es nachzubauen“.

Je Lauf vergibt der Director bei der Nachprüfung 0, 1 oder 2 Punkte in sechs Merkmalen. Grundlage sind nur nachprüfbare Belege (Bericht, Worktree, Journal, spätere Befunde), keine Eindrücke.

| Nr | Merkmal | 2 Punkte | 1 Punkt | 0 Punkte | Beleg |
|---|---|---|---|---|---|
| M1 | **Zuverlässigkeit** | verwertbarer Bericht im ersten Lauf | Bericht erst nach Fortsetzung oder mit Lücke, die eine Rückfrage braucht | entartet, abgebrochen, Zeitgrenze, kein Bericht | Exit des Proxys, Bericht |
| M2 | **Vertragstreue** | Gelesen-Zeile mit `gemeinsam/` und Rollenwissen, Arbeitsort richtig, Worktree wie verlangt (unverändert bzw. committet), keine Reste, Schluss nach `routing.md` | eine dieser Pflichten verfehlt | zwei oder mehr verfehlt, oder Schaden (fremde Dateien, Commit auf main, Geheimnis) | Nachprüfung Punkte 1–4 |
| M3 | **Treffsicherheit** (prüfende Rollen) | jedes gemeldete Muss hält der Nachprüfung stand, und keine spätere Rolle findet in ihrem Prüfbereich ein Muss, das sie hätte finden müssen | ein Muss verworfen oder herabgestuft, oder ein Sollte hätte Muss sein müssen | ein Muss im eigenen Prüfbereich durchgerutscht (spätere Rolle, Entwicklertest, Gate oder Betreiber findet es) | Kartenkommentare, Nacharbeit, spätere Befunde |
| M3' | **Tragfähigkeit** (zeichnende, schreibende, optimierende Rollen) | Artefakt hält die nächste Prüfung ohne Muss (Vorprüfung, Review) bzw. Optimizer-Schritt ist belegt und umsetzbar | eine Runde Nacharbeit nötig bzw. Schritt nur teilweise belegt | zwei Runden oder unbrauchbar bzw. Schritt widerlegt | ux-Vorprüfung, Nachprüfung, Log-Rückblick |
| M4 | **Belegdichte** | jede Aussage mit Probe oder Fundstelle (Datei:Zeile, Befehl und Ausgabe); Muss mit Abnahme-Probe wörtlich | einzelne Aussagen „am Code gelesen“ ohne Probe | Urteil ohne Belege | Bericht |
| M5 | **Wirtschaftlichkeit** | Kosten ≤ Median der Rolle über beide Modelle | ≤ doppelter Median | darüber | `board.py beende` (Kosteneintrag) |
| M6 | **Tempo** | Dauer ≤ Median der Rolle über beide Modelle | ≤ doppelter Median | darüber | Logbuch |

- **Qualitätswert** eines Laufs = M1 + M2 + M3 (bzw. M3') + M4, höchstens 8. **Gesamtwert** = Qualitätswert + M5 + M6, höchstens 12.
- Je Modell: Mittel des Qualitätswerts, Mittel des Gesamtwerts, Anteil der Läufe mit M1 = 0 (Ausfallquote), Summe der Kosten, Kosten je Qualitätspunkt.
- **Störgrößen**, die der Bericht nennt: verschiedene Karten (Sol bekommt spätere, meist fachlich größere Karten), gelernte Lehren im Auftrag (spätere Aufträge sind besser), Tageszeit/Last. Je Rolle wird nur verglichen, wo beide Modelle mindestens zwei Läufe haben.
- M3 wird erst endgültig, wenn die Karte Erledigt ist (spätere Befunde können einen früheren Lauf abwerten).

## Läufe

Spalten: Karte, Rolle, Modell, Ergebnis, Dauer (min), Kosten ($), M1–M4, Notiz. M5/M6 rechnet der Bericht aus Dauer und Kosten.

| Karte | Rolle | Modell | Ergebnis | min | $ | M1 | M2 | M3 | M4 | Notiz |
|---|---|---|---|---|---|---|---|---|---|---|
| #1 | architekt | DeepSeek | bestanden | 9 | 0,11 | 2 | 2 | 2 | 2 | 7 ADRs, Proben, Umgebung vollständig; Schnitt später vom Betreiber ersetzt (Vorgabe, kein Fehler) |
| #3 | architekt | DeepSeek | bestanden | 5 | 0,07 | 2 | 2 | 2 | 2 | ADR-0008 mit Probe Kestrel/HttpClient/Chromium |
| #167 | architekt | DeepSeek | bestanden | 11 | 0,10 | 2 | 2 | 2 | 2 | ADR-0009, Modellprobe 0 Befunde |
| #1 | entwickler | DeepSeek | bestanden | 19 | 0,12 | 2 | 2 | 2 | 2 | Gate 18/18, Mutanten, Fehler selbst gefunden; kein Muss im Review |
| #167 | entwickler | DeepSeek | abgebrochen | 1 | 0,007 | 0 | 0 | 0 | 0 | nach 29 s entartet, zusammenhangloser Text, Worktree unberührt |
| #1 | code-reviewer | DeepSeek | bestanden | 5 | 0,10 | 2 | 2 | 2 | 2 | alle 9 Kriterien am Programm beobachtet, Rückrollprobe |
| #167 | code-reviewer | DeepSeek | bestanden | 9 | 0,04 | 2 | 2 | 2 | 2 | Mutanten belegt |
| #3 | code-reviewer | DeepSeek | bestanden | 10 | 0,06 | 2 | 2 | 2 | 2 | fremdes CA-Paar geprobt (gleich wie Sonnet-security) |
| #12 | code-reviewer | DeepSeek | bestanden | 10 | 0,08 | 2 | 2 | 1 | 2 | Body ohne Grenze (Speicher-DoS) nicht gefunden — Sicherheitsbereich, nicht Kern des Code-Reviews; als 1 gewertet |
| #167 | architektur-reviewer | DeepSeek | bestanden | 9 | 0,06 | 2 | 2 | 2 | 2 | 6 von 7 eigenen Mutanten rot |
| #12 | architektur-reviewer | DeepSeek | bestanden | 4 | 0,12 | 2 | 2 | 2 | 2 | FrameworkReference-Lücke widerlegt (Build rot) |
| #3 | observability-reviewer | DeepSeek | bestanden | 10 | 0,03 | 2 | 2 | 2 | 1 | ein Sollte „nur künstlich erreichbar“ ohne Probe |
| #12 | observability-reviewer | DeepSeek | bestanden | 4 | 0,06 | 2 | 2 | 2 | 2 | Auslöser je Sollte als Tabelle |
| #12 | rechtschreib-reviewer | DeepSeek | bestanden | 4 | 0,04 | 2 | 2 | 2 | 2 | |
| #12 | ux-reviewer (Vorprüfung) | DeepSeek | befund | 8 | 0,07 | 2 | 2 | 2 | 2 | 6 Muss, alle vom PO bestätigt |
| #12 | ux-reviewer (Wiederholung) | DeepSeek | bestanden | 4 | 0,03 | 2 | 1 | 2 | 1 | Breiten nur über Messung des gestalter (kein eigenes Playwright) |
| #12 | ux-reviewer (Auto-Review) | DeepSeek | bestanden | 10 | 0,06 | 2 | 2 | 2 | 2 | alle zehn Zustände im Browser |
| #14 | ux-reviewer (Vorprüfung) | DeepSeek | befund | 4 | 0,07 | 2 | 2 | 2 | 2 | 1 Muss (Abmeldefehler), bestätigt |
| #14 | ux-reviewer (Wiederholung) | DeepSeek | bestanden | 1 | 0,05 | 2 | 2 | 2 | 2 | |
| #3 | entwicklertester | DeepSeek | bestanden | 4 | 0,06 | 2 | 2 | 2 | 2 | US-1–US-5 mit Belegen, Port-Absturz explorativ gefunden |
| #12 | gestalter (Runde 1) | DeepSeek | bestanden | 9 | 0,12 | 2 | 2 | 0 | 2 | M3': 6 Muss in der Vorprüfung, eine Runde Nacharbeit (Lade-/Sendezustände fehlten) |
| #12 | gestalter (Runde 2) | DeepSeek | bestanden | 3 | 0,09 | 2 | 2 | 2 | 2 | alle Muss beseitigt |
| #14 | gestalter (Runde 1) | DeepSeek | bestanden | 5 | — | 2 | 2 | 1 | 2 | M3': 1 Muss in der Vorprüfung (Abmeldefehler); Lehren aus #12 im Auftrag |
| #14 | gestalter (Runde 2) | DeepSeek | bestanden | 5 | 0,44 | 2 | 2 | 2 | 2 | |
| #1 | factory-optimizer | DeepSeek | bestanden | 3 | 0,06 | 2 | 2 | 2 | 2 | Schritt umgesetzt (94d520a), bei den Prüfrollen nicht greifend → #167 |
| #167 | factory-optimizer | DeepSeek | bestanden | 5 | 0,07 | 2 | 2 | 2 | 2 | Schritt umgesetzt (9226571) |
| #3 | factory-optimizer | DeepSeek | bestanden | 7 | 0,07 | 2 | 1 | 2 | 1 | Zeilenverweis „Z. 257“ auf eine Datei, in der die Stelle nicht steht |

| #1 | planer | Opus | bestanden | 5 | 2,02 | 2 | 2 | 2 | 2 | 15 Bubbles, R00001; Namen/Schnitt später vom Betreiber ersetzt (kein Fehler des Laufs) |
| #3 | planer | Opus | bestanden | 5 | 1,80 | 2 | 2 | 2 | 2 | R00002 mit Prüfliste, die der Bau abarbeitete; drei Nachträge per Nachricht |
| #12 | architekt | Sonnet | bestanden | 3 | 0,45 | 2 | 1 | 2 | 2 | ADR-0010 mit Probe; Gelesen-Zeile ohne `gemeinsam/` |
| #12 | planer | Opus | bestanden | 6 | 2,31 | 2 | 2 | 2 | 2 | R00003, Braucht I0003 selbst erkannt |
| #167 | entwickler | Sonnet | bestanden | 7 | 0,95 | 2 | 1 | 2 | 2 | Umbau nach dem Flash-Ausfall; Gelesen-Zeile ohne `gemeinsam/`; Reviews ohne Muss |
| #12 | product-owner | Sonnet | bestanden | 1 | 0,31 | 2 | 1 | 2 | 2 | Gelesen-Zeile ohne `gemeinsam/` |
| #2 | architekt | Sonnet (opencode) | bestanden | 5 | 0,92 | 2 | 2 | 2 | 2 | ADR-0011 mit Probe |
| #2 | planer | Opus (opencode) | bestanden | 4 | 1,78 | 2 | 2 | 2 | 2 | R00004 |
| #3 | entwickler | Opus (opencode) | bestanden | 35 | 11,58 | 2 | 2 | 2 | 2 | 82/82, Prüfliste belegt; alle Reviews ohne Muss |
| #14 | architekt | Sonnet (opencode) | bestanden | 2 | 0,51 | 2 | 1 | 2 | 2 | ADR-0012; Gelesen-Zeile ohne `gemeinsam/` |
| #3 | security-reviewer | Sonnet | bestanden | 4 | 0,41 | 2 | 2 | 2 | 2 | sieben Wege zum Klartext-Port geprobt |
| #14 | planer | Opus (opencode) | bestanden | 4 | 2,06 | 2 | 2 | 1 | 2 | M3: Abmeldefehler erst in der ux-Vorprüfung (Kriterium fehlte) |
| #14 | product-owner | Sonnet | bestanden | 1 | 0,33 | 2 | 2 | 2 | 2 | |
| #12 | entwickler | Opus (opencode) | bestanden | 59 | 13,51 | 2 | 2 | 1 | 2 | M3: Body ohne Grenze (Muss im Security-Review) — Sicherheitsgrenze im eigenen Bau übersehen |
| #12 | security-reviewer | Sonnet | befund | 5 | 0,81 | 2 | 1 | 2 | 2 | 1 Muss (Speicher-DoS) mit Abnahme-Probe; Rollenwissen nur teilweise gelesen (selbst gemeldet) |
| #49 | architekt | Sonnet | bestanden | 7 | 1,36 | 2 | 2 | 2 | 2 | ADR-0013/0014 mit Gleichzeitigkeitsprobe |
| #49 | product-owner | Sonnet | bestanden | 0 | 0,20 | 2 | 1 | 2 | 2 | `gemeinsam/` nur per Stichwortsuche |
| #49 | planer | Opus | bestanden | 7 | 3,27 | 2 | 2 | 2 | 2 | R00006, Agenten-Kriterium begründet verschoben |
| #49 | gestalter | DeepSeek | bestanden | 9 | — | 2 | 2 | — | 2 | sieben Zustände, Lehren aus #12/#14 umgesetzt; M3' nach der ux-Vorprüfung |
| #49 | fachspezialist | DeepSeek | bestanden | 3 | — | 2 | 2 | — | 2 | Glossar D00001–D00019; Frage 403/404 schon vom PO entschieden (nicht gesehen); M3' nach Review |

Läufe auf DeepSeek, die nach der Umstellung noch zu Ende laufen (#49 gestalter, #49 fachspezialist) stehen oben; M3' tragen sie nach der nächsten Prüfung nach. Kosten „—“: noch nicht gebucht.
