# ADR-0115: Flut begrenzen — gleitendes Fenster je Key (höchstens N in jedem Zeitraum von 1 s) nach dem Ausweis und vor Wer-Kopf und Körper, ein byte-gleiches 503, beide Grenzen als Startkonfiguration, Sitzungen ungezählt

**Status**: Akzeptiert — die Fragen 1–4 an den PO sind beantwortet (`AI-Team/po-entscheidungen.md`, Zeilen „#47 I0047 (1)–(4)“; 1–3 nein, 4 **ja, Reserve**, siehe Änderung unten); die Zahlen 20, 10 und 7 bleiben Hypothese bis zur Messreihe (Betreiber 2026-11-28)
**Datum**: 2026-12-15
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #47 I0047, Läufe 47-architekt-1, 47-architekt-2)
**Kontext-Anforderung**: — (WBS I0047; Vision Leitplanke 12 „Flut: jenseits der Grenzen (Anfragen je Key und Sekunde, Ereignisströme je Benutzer) 503 mit `Retry-After`“; WBS „Offene Fragen“ — Grenzen der Flut, Betreiber 2026-11-28: 20 Anfragen je Key und Sekunde, 10 Ströme je Benutzer, beide als Einstellung)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist am Bau je Test prüfbar; die Grenzwerte prüft die Messreihe, nicht eine Wegwerf-Probe)
**Ergänzt**: ADR-0030 Festlegung 6 (die Stromgrenze 10 wird Einstellung, davon höchstens 7 für Keys), ADR-0072 (Reihenfolge nach dem Ausweis), ADR-0073 (503 in der einheitlichen Fehlerform); **ändert keine** Festlegung von ADR-0063 (Vermerk der letzten Nutzung)

## Kontext

Leitplanke 12 nennt die Last (20 Menschen, bis zu 30 Agenten, Spitze rund 50 Anfragen je Sekunde, rund 100 Ströme) und verlangt jenseits der Grenzen 503 mit `Retry-After`. Das Fertig-Kriterium von I0047: ein Key über seiner Grenze an Anfragen je Sekunde oder ein Benutzer über seiner Grenze an offenen Strömen bekommt bei der nächsten Anfrage 503 mit `Retry-After`, und **andere Keys werden weiter bedient**. Der Betreiber hat die Zahlen entschieden (WBS „Offene Fragen“, 2026-11-28).

Belege im Bestand:

1. **Die Stromgrenze steht schon**: `Stromplaetze` (`Source/KanbanE.BL/Ereignisse/Stromplaetze.cs`) hält 10 Plätze je Benutzer-Id als Konstante, atomar unter einer Sperre; `EreignisstromEndpunkt` weist den elften mit 503 `strom.zu-viele` und `Retry-After: 2` ab (`Strom/EreignisstromEndpunkt.cs:49-55`). Neu ist nur die Einstellung.
2. **Eine Rate je Key gibt es nicht.** `Anmeldepflicht` löst den Ausweis auf (`LoeseKeyAufAsync`, eine Indexlesung auf den SHA-256 des Keys), prüft Freigabe und Passwortpflicht, löst dann den Wer-Kopf auf (eine weitere Lesung) und vermerkt die Nutzung (höchstens eine Schreibung je Key und Minute, ADR-0063); erst danach laufen Handler und Körperlesung (`Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`).
3. **Verwandte Grenzen mit eigener Form**: `Infotakt` (je Board höchstens eine Setzung je Sekunde, 503 `info.zu-schnell`, `Retry-After: 1`, ADR-0030 Festlegung 7); `Pruefplatz` (gleichzeitige Hash-Prüfungen, 503 mit `Retry-After: 1`, ADR-0019); die Textlesung aus Karte #66 (höchstens 2 je Benutzer und 4 gesamt gleichzeitig, `lesen.ueberlastet`; ADR-0114, noch auf `karte/66`). Die ersten drei sind **Plätze** (gleichzeitig), `Infotakt` ist ein **Takt** (je Zeit).
4. **Die 503-Form gibt es schon**: `Bremsantwort.Ueberlastet` (`Anmeldung/Bremsantwort.cs`) schreibt 503, `Cache-Control: no-store`, `Retry-After: 1` und den Körper `{fehler}` über `Abweisung.Merke`; `Anfragekontext` schreibt für jede Antwort mit gemerktem Grund genau eine Zeile `anfrage.abgewiesen status grund` (auch für 5xx, `Protokoll/Anfragekontext.cs`, Zeile „Eine 5xx ist nur dann eine Abweisung …“) mit `keyId`.
5. **Ein Benutzer kann bis zu 20 aktive Keys haben** (ADR-0042, R00034): die Grenze je Key begrenzt einen Benutzer nicht auf 20 je Sekunde.
6. **Keys sind nicht erratbar** (Präfix plus 43 Zeichen, nur der Hash in der Datenbank, ADR-0042); eine Zählung nach der Auflösung kennt nur Keys, die es gibt.

Qualitätsszenarien (Maß):

- **Nachbarschaft**: ein Key in einer Endlosschleife (1000 Anfragen je Sekunde) bekommt ab der 21. Anfrage je Sekunde 503; ein zweiter Key (auch desselben Benutzers) bekommt in derselben Zeit dieselben Antworten wie ohne Flut (Messreihe: p95 des zweiten Keys < 300 ms, Leitplanke 12).
- **Kein Orakel**: die 503 trägt für jeden Key dieselben Bytes im Körper und im Kopf `Retry-After` (Wert 1); sie entsteht nur für einen gültigen Ausweis und hängt nur von dessen eigenem Zähler ab.
- **Kein Wachstum**: nach 100 000 verschiedenen Keys mit je einer Anfrage und einer Sekunde Ruhe enthält die Zählung nach dem nächsten Prüfen 1 Eintrag (Zähler wie B0148 der Fehlversuchsbremse).
- **Testbar ohne Wanduhr**: jede Grenze und jeder Zeitpunkt prüft ein Test mit gestellter Uhr (`TimeProvider`), Millisekunden-genau an der Fensterkante.

## Optionen

### Frage 1 — Was ist „N Anfragen je Sekunde“?

**A: Festes Fenster (Zähler je Key und Kalendersekunde).** Vorteil: ein Zähler je Key, kleinster Speicher, trivial. Schwäche: Kanteneffekt — 2N Anfragen innerhalb weniger Millisekunden um den Sekundenwechsel; „je Sekunde“ gilt nur zwischen den Sekundenmarken, nicht in jedem Zeitraum von einer Sekunde.

**B: Token-Bucket (Kapazität N, Nachfüllen N je Sekunde).** Vorteil: zwei Zahlen je Key, glatt, ein Burst bis N bleibt erlaubt. Schwäche: erlaubt in einer Sekunde bis **2N** (Kapazität plus Nachfüllung) — das Kriterium „über seiner Grenze an Anfragen je Sekunde“ ist am Rechenbeispiel nicht wörtlich prüfbar („21 Anfragen in 1 s“ ist grün, obwohl N=20).

**C: Gleitendes Fenster mit Zeitstempeln (höchstens N Zeitstempel im Zeitraum der letzten 1 s je Key).** Vorteil: **genau** die Aussage „in jedem Zeitraum von 1 s höchstens N“, ohne Kanteneffekt und ohne 2N; das Kriterium ist als Rechenbeispiel mit gestellter Uhr prüfbar; `Retry-After: 1` ist **wahr** (nach einer Sekunde sind alle Zeitstempel hinausgealtert). Schwäche: Speicher je aktivem Key bis N Zeitstempel (8 B · N, bei N = 20 gut 160 B); eine Sperre über alle Keys (bei 50 Anfragen je Sekunde ohne Belang).

**D: das Framework (`System.Threading.RateLimiting`, `PartitionedRateLimiter`, `UseRateLimiter`).** Vorteil: erprobt, Aufräumen der Teilmengen eingebaut, kein eigener Code. Schwächen (nach meinem Wissen, **nicht gebaut**, Vermutung): die Fenster-Varianten sind bei diesem Typ angenähert (Segmente) statt exakt, die Uhr ist nicht der `TimeProvider` des Hauses — ein deterministischer Test an der Fensterkante braucht eine eigene Schnittstelle; `UseRateLimiter` sitzt als eigene Middleware, aber der Schlüssel (die KeyId) entsteht erst in `Anmeldepflicht` — die Stelle bleibt dort, der Gewinn schrumpft auf das Zählen.

**E: davor (Proxy, Firewall).** Strohmann für dieses Projekt: Vision Leitplanke 13 — ein von Hand gestartetes CLI-Programm, kein Proxy; der Schlüssel (Key) ist dort nicht bekannt.

### Frage 2 — Wo in der Kette?

**P1: in `Anmeldepflicht` nach dem aufgelösten Ausweis, vor Freigabe, Passwortpflicht, Wer-Kopf, Agentensperre, Körper und Handler.** Vorteil: die KeyId ist der Schlüssel (stabil, nicht vom Header-Text abhängig: `Bearer`/`bearer`, doppelte Köpfe, Leerräume erzeugen nie einen zweiten Zähler); nur Keys, die es gibt, erzeugen einen Eintrag (kein Wachstum durch erfundene Keys); gespart wird, was teuer ist (Wer-Kopf-Lesung, Rechteprüfung, Körper, Handler, Schreibzugriffe). Schwäche: die Auflösung selbst (eine Indexlesung) läuft auch für die abgewiesene Anfrage, und eine Flut **ungültiger** Keys bleibt unbegrenzt.

**P2: davor, nach dem Hash des Header-Textes.** Vorteil: schützt auch die Auflösung. Schwäche: der Zähler wächst mit jedem erfundenen Token (bis zur Aufräumfrist ein Eintrag je Anfrage — ein Angreifer wählt die Größe), und zwei Schreibweisen desselben Keys zählen getrennt, es sei denn, man normalisiert die Form vorher (zweite Parserstelle).

**P3: im Handler oder der Integration je Weg.** Streuung über jeden Weg, jeder neue kann sie vergessen; das Kriterium „jede Anfrage“ ist nicht an einer Stelle prüfbar.

### Frage 3 — Was zählt?

**Z1: jede Anfrage mit gültigem Key, auch lesende und auch später abgewiesene (400, 403, 404, 409); eine mit 503 abgewiesene zählt nicht.** Vorteil: Flut ist Arbeit — auch eine 404 kostet Auflösung und Rechteprüfung; ein Zähler, der abgewiesene mitzählt, hält einen Client, der pünktlich nach `Retry-After` wiederkommt, für immer gesperrt (Strafkasten). Schwäche: ein Skript, das nur falsche Pfade ruft, zählt wie eines mit richtigen.

**Z2: nur schreibende Anfragen.** Schwäche: die Lese-Flut (`GET /api/boards/<slug>` mit 30 Spalten, Berichte) ist die teurere und bliebe offen.

**Z3: nur zugelassene (200/201).** Schwäche: die Abweisungen sind genau die billige Art, den Server zu beschäftigen.

### Frage 4 — Wer wird gezählt?

**W1: nur Keys.** Vorteil: die Vision nennt Key und Benutzer (Ströme); Sitzungen sind Menschen (20), ein Board-Aufbau im Browser sendet auf einen Schlag 10–20 Anfragen; eine Grenze von 20 träfe den Normalfall. **W2: Keys und Sitzungen mit eigener Grenze.** Schwäche: eine zweite Zahl ohne Beleg im Lastprofil, ein Mensch mit offenem Browser wird zum Ziel eines 503. **W3: Summe je Benutzer.** Schwäche: ohne Beleg im Kriterium; ein Benutzer mit 20 Keys (ADR-0042) hätte 400 je Sekunde — ein Ausbau, kein Fehler (Frage an den PO).

### Frage 5 — Wie zählt die Stromgrenze (Gesamt 10 je Benutzer), wenn ein Key mitzählt? (Zusatz nach PO-Entscheidung 4)

**S1: gemeinsam, ungetrennt (Stand dieses ADR vor der Änderung).** Vorteil: ein Zähler, Kriterium wörtlich. Schwäche (d): ein Agent in einer Schleife (Strom öffnen, nie schließen) belegt alle 10 Plätze und nimmt dem Menschen desselben Benutzers die Live-Ansicht; im normalen Betrieb erreichbar, ohne Angreifer.

**S2: Reserve — alle Keys eines Benutzers zusammen höchstens K (Standard 7), Gesamt 10 bleibt; die Sitzung bekommt Platz, solange 10 nicht erreicht ist (mindestens 10 − K für Menschen).** Vorteil: schützt den Menschen, ohne die Gesamtzahl zu ändern; ein Zähler je Benutzer mit zwei Zahlen (gesamt, davon Keys). Schwäche: zweite Einstellung mit einer Zahl ohne Messbeleg (7 ist Hypothese); ein Agent kann die 7 Key-Plätze trotzdem belegen und seinen eigenen Mensch-Tab-Bedarf nicht über den Key decken (gewollt).

**S3: feste Grenze je einzelnem Key (z. B. 5 von 10).** Schwäche: drei Keys à 5 sperren den Menschen trotzdem aus (Benutzer hat bis zu 20 Keys); eine Zahl je Key statt einer Reserve löst das Problem nicht.

**S4: getrennter Zähler je Zugang (10 Sitzung, 10 Key).** Schwäche: Gesamt 20 je Benutzer widerspricht dem Kriterium „10 je Benutzer“ der Vision.

## Entscheidung

**Gewählt: C (gleitendes Fenster), P1 (nach dem Ausweis, vor dem Rest), Z1 (jede Anfrage mit gültigem Key, 503 zählt nicht), W1 (nur Keys; Sitzungen ungezählt), S2 (die Stromgrenze zählt je Benutzer über Sitzung und Key mit Gesamtgrenze 10, darin höchstens 7 Plätze für alle Keys zusammen).**

Festlegungen:

1. **Baustein** `Taktgrenze<TSchluessel>` (Operation in `KanbanE.BL/Flut/`, [A00173](../Architektur/A00173-flutgrenzen.md)): `Pruefe(schluessel) → bool`, Zeit nur über `TimeProvider.GetTimestamp()` und `GetElapsedTime` (monoton: keine Uhrsprünge, keine Zeitzone); je Schlüssel eine Warteschlange der Zeitstempel der **angenommenen** Anfragen; angenommen wird, wenn weniger als N Zeitstempel jünger als 1 s sind (ein Zeitstempel von genau 1 s Alter zählt nicht mehr: `< 1 s` = belegt, wie `Infotakt`); Prüfen und Eintragen **atomar** unter einer Sperre. Der Schlüssel ist ein beliebiger Wert — `Infotakt` (N = 1, Schlüssel Board-Id) ist derselbe Mechanismus und zieht bei Berührung um; in dieser Karte bleibt er unberührt.
2. **Schlüssel** ist die `KeyId` des aufgelösten Ausweises (`AngemeldeterBenutzer.KeyId`), nie der Text des Kopfes. Wege mit Sitzung oder anonyme Wege zählen nicht. Der Superadmin hat **keine Ausnahme** (sein Key zählt wie jeder; sein Notweg ist ein CLI-Lauf ohne HTTP, A00022).
3. **Stelle**: in `Anmeldepflicht` unmittelbar nach `ausweis.Benutzer is not null` und **vor** `PruefeZulassungAsync` (Freigabe, Passwortpflicht, Wer-Kopf, Agentensperre) — also vor jeder zweiten Lesung, vor Handler und Körper (die Körpergrenzen von ADR-0073 und R00075 greifen im Handler). Die Nutzung wird auch für eine so abgewiesene Anfrage vermerkt (`VermerkeNutzungAsync` mit `personId = null`, ADR-0063 „genau ein Vermerk je Aufruf mit gültigem Key“ bleibt); das ist höchstens eine Schreibung je Key und Minute und braucht keine zweite Grenze. Die Prüfung steht in einer eigenen Klasse im Host; in `Anmeldepflicht` kommen nur der Aufruf und die Abweisung hinzu (Merge mit Karte #66, die dieselbe Datei umbaut, bleibt klein).
4. **Antwort**: 503, `Retry-After: 1` (fest, **nicht** die Restzeit — ein fester Wert verrät nichts über den eigenen Zähler hinaus und ist wahr, siehe C), `Cache-Control: no-store`, Körper `{"fehler":"anfrage.zu-viele"}` über dieselbe Funktion wie `Bremsantwort.Ueberlastet` (kein zweiter Bau der Form). Kein Zähler, keine Grenze, keine KeyId im Körper. Die Zeile `anfrage.abgewiesen status=503 grund=anfrage.zu-viele` entsteht über `Abweisung.Merke` wie jede Abweisung.
5. **Die Antwort ist an jedem Weg mit Key-Zugang beschrieben** (OpenAPI, `Wegtransformer.ErgaenzeAbweisungen`, Zweig `nimmtKeyAn`: `503 anfrage.zu-viele`), nicht je Weg von Hand; `SetzeFehler` fügt sie an einen eigenen 503-Code (Strom, Info) mit `|` an.
6. **Einstellungen** (Startkonfiguration, ADR-0004; Vorbild `herzschlag`): `key-anfragen-je-sekunde` (Standard **20**, ganze Zahl 1–1000), `benutzer-stroeme` (Standard **10**, ganze Zahl 1–100) und `benutzer-key-stroeme` (Standard **7**, ganze Zahl von 1 bis zum Wert von `benutzer-stroeme`; ein Wert darüber ist ungültig, gleich `benutzer-stroeme` ist erlaubt = keine Reserve); jeder andere Wert (leer, 0, −1, `20,5`, `1e1`, 1001) verweigert den Start mit dem Exit-Code für Konfiguration und nennt den Schlüssel — kein stilles Ersetzen. Es gibt **keinen Wert „aus“**: Leitplanke 12 verlangt die Grenze. `Stromplaetze` bekommt beide Strom-Grenzen als Parameter statt der Konstante (`AnzahlJeBenutzer`). Die Prüfung gegeneinander (Key-Grenze ≤ Gesamtgrenze) steht an der Startprüfung, nicht im Zähler. Folge, bewusst: wer `benutzer-stroeme` unter 7 senkt, muss `benutzer-key-stroeme` mitsenken, sonst verweigert der Start und nennt beide Schlüssel (kein stilles Anpassen des Standards). Beim Start schreibt der Host eine Zeile `flut.grenzen key_anfragen_je_sekunde=… benutzer_stroeme=… benutzer_key_stroeme=…` (nur Zahlen).
7. **Aufräumen**: höchstens einmal je Minute beim nächsten Prüfen werden Schlüssel entfernt, deren jüngster Zeitstempel älter als 1 s ist (Vorbild `Fehlversuchsbremse.RaeumAufWennEineMinuteVergangenIst`). Zwischen den Läufen enthält die Zählung nur Keys, die in der letzten Minute eine **gültige** Anfrage geschickt haben — höchstens die Zahl der Keys in der Datenbank.
8. **Zahlen und ihre Herkunft**: Lastprofil 50 Anfragen je Sekunde bei 50 Teilnehmern ≈ 1 je Teilnehmer im Mittel; für einen Agenten im Dauerbetrieb nehme ich wenige je Sekunde an (Vermutung, keine Messung); 20 je Key ist das Zehnfache des Mittels und 40 % der Spitze des ganzen Systems — ein einzelner Key kann das System nie allein auslasten. Hypothese, am Messbestand nachzumessen (Betreiber 2026-11-28); wer sie ändert, ändert die Einstellung, nicht den Code.
9. **Strom-Reserve** (PO-Entscheidung 4): `Stromplaetze` zählt je Benutzer **nach Zugang** — `gesamt` und davon `keys` (Zugang `Key` aus `AngemeldeterBenutzer.Zugang`, nicht der Wer-Kopf: ein Key mit Kopf bleibt ein Key). `Belege(benutzerId, zugang, out offen)` weist ab, wenn `gesamt ≥ benutzer-stroeme`, oder wenn `zugang = Key` und `keys ≥ benutzer-key-stroeme`; sonst zählt es `gesamt` und bei Key `keys` hoch — Entscheiden und Eintragen unter **einer** Sperre. `Gib(benutzerId, zugang)` bucht beides zurück und entfernt den Eintrag bei `gesamt = 0` (kein Wachstum). Eine Sitzung bekommt einen Platz, solange 10 nicht erreicht ist, also mindestens 3 neben 7 Key-Strömen; Keys füllen nie die letzten 3. Die Abweisung ist für beide Zugänge dieselbe: 503 `strom.zu-viele`, `Retry-After: 2` (bisheriger Wert des Stroms), gleicher Körper — der Grund unterscheidet nur die Protokollzeile (`grund=strom.zu-viele zugang=key|sitzung offen=…`, nur Zahlen und Kennungen). Keine Grenze je einzelnem Key unterhalb davon (der Agent gehört dem Menschen, der ihn jederzeit widerruft). Geltung: Ereignisstrom, Weg `GET /api/ereignisse`.
10. **Nicht Teil dieser Karte**: Zählung von Sitzungen (W2), Summe je Benutzer (W3), Begrenzung ungültiger Keys (P2), globale Gesamtgrenze; Verdichtung der Zeilen zu Episoden (I0008, siehe Schnittstelle).

**Schnittstelle zu I0008 (Flut protokollieren)**: I0008 verdichtet die Zeile `anfrage.abgewiesen` mit einem Grund aus der Liste `Flutgruende` (`anfrage.zu-viele`, `strom.zu-viele`) zu Episoden (Zahl, Beginn, Dauer je Grund und `keyId`). Diese Karte liefert die Liste als **eine** Konstantenstelle in `KanbanE.BL/Flut/` und die Felder `status`, `grund`, `keyId` in der Zeile; sie schreibt die Verdichtung nicht. Bis I0008 steht je abgewiesener Anfrage eine Zeile (höchstens die Rate der Flut) — bekannte Lage, in I0008 behoben.

**Akzeptierte Schwächen**: (a) die Auflösung des Ausweises läuft auch für die abgewiesene Anfrage (eine Indexlesung je Anfrage, wie jede andere), eine Flut ungültiger Keys bleibt ungezählt (Restrisiko, Frage 3 unten); (b) mehrere gleichzeitig überhitzte Keys (drei mal 20 > Spitze 50) sättigen den Server trotzdem — die Grenze schützt Nachbarn vor **einem** Ausreißer, nicht vor einer Flotte (Ausbau: Summe je Benutzer, Gesamtgrenze); (c) ein Mensch mit Sitzung ist ungezählt; (d) **behoben durch S2** (war: ein Agent mit zehn offenen Strömen sperrt dem Menschen den Live-Strom); es bleibt: die Reserve schützt den Menschen nur bis zur Zahl 7/3 — ein Mensch mit mehr als 3 Strömen (Tabs) verliert den vierten, und die 7 Key-Plätze eines Benutzers kann ein einzelner Agent allein belegen (gewollt: Agenten desselben Benutzers teilen sie); Hypothese 7/3, in der Messreihe zu prüfen.

## Konsequenzen

**Positiv**: das Kriterium ist als Rechenbeispiel prüfbar (21. Anfrage → 503 mit 20, Nachbar-Key 200); ein Mechanismus für Takt in zwei Orten (Key, später Board); Speicher durch die Zahl der Keys begrenzt; keine neue Abhängigkeit; Antwortform einmal gebaut.

**Negativ / in Kauf**: siehe Schwächen; eine Sperre über alle Keys (Prüfen+Eintragen unter einer Sperre, ~Mikrosekunden bei 50 je Sekunde).

**Durchsetzung** (Makro für „jeder Weg mit Key“): (1) ein Test über den echten Programmstart zählt an **allen** Wegen mit Key-Zugang (die Key-Wegabtastung aus ADR-0064 und #46) genau eine Prüfung je Anfrage — Mutant „Prüfung nach `PruefeZulassungAsync`“ und Mutant „Prüfung nur an `GET`“ rot; (2) Architekturtest: kein Handler und keine Integration ruft `Taktgrenze` (die Stelle ist die Anmeldepflicht).

**Abnahme-Ideen (Tests zuerst)**: Taktgrenze mit gestellter Uhr (N = 20: 20 angenommen, die 21. nicht; Uhr +999 ms → weiter belegt, +1000 ms → frei; abgewiesene verlängern nichts: 20 angenommen, 1000 abgewiesene, +1 s → 20 frei; Schlüssel B daneben unberührt; 100 Threads um die letzte Stelle → genau eine angenommen, deterministisch über Haken); Wertespanne als Spanne mit Mutanten „zu groß“, „zu klein“, „fest“; Wachstum (100 000 Keys, Ruhe, ein Prüfen → 1 Eintrag); Orakel (503-Körper und -Kopf byte-gleich für zwei verschiedene Keys, mit und ohne Wer-Kopf, mit ungültigem Wer-Kopf; ein ungültiger Key bekommt auch über N hinaus 401); Reihenfolge (ein 21. Aufruf mit falschem Wer-Kopf bekommt 503, nicht 400/403); Strom (Einstellung 3: der vierte Strom 503 `strom.zu-viele`); **Reserve (PO 4)**: 7 Key-Ströme offen → der 8. Key-Strom 503 `strom.zu-viele` mit `Retry-After`; dann ein Sitzungsstrom → 200 (Platz 8 von 10); weitere zwei Sitzungsströme → 200 (10 gesamt); der 11. gesamt (Sitzung oder Key) → 503; Zählung nach Zugang: ein Key-Strom schließt → ein neuer Key-Strom 200, der 8. weiter 503, kein Drift der Zähler (Mutant „`Gib` bucht den falschen Zugang“ rot); Zugang statt Kopf: Key mit Wer-Kopf zählt als Key; Spanne von `benutzer-key-stroeme` (0, −1, 11 bei Gesamt 10, `7,5`, leer → Start verweigert; 1 und 10 gültig; Mutanten „zu groß“, „zu klein“, „fest 7“, „ignoriert“ rot); Startprüfung gegeneinander (`benutzer-stroeme=5` mit Standard 7 → Start verweigert, beide Schlüssel genannt); **deterministischer Haken für Prüfen-dann-Handeln am letzten Platz**: ein Haken `NachEntscheidung` (nur im Test gesetzt, in der Sperre zwischen Entscheiden und Eintragen), der aus einem zweiten Task `Belege` für denselben Benutzer ruft — der zweite Aufruf muss bis zum Ende des ersten blockieren und danach abgewiesen werden (Zustand 6 Key + 3 Sitzung offen, zwei Key-Anfragen um den 7. Key-Platz und zwei Sitzungsanfragen um den 10. Gesamtplatz: genau eine wird angenommen); Mutant „Sperre zwischen Entscheiden und Eintragen gelöst“ → beide angenommen → rot (kein Barrier-Test mit zufälligem Treffer); Messreihe (kein Gate): ein Key mit 1000 je Sekunde, ein zweiter Key mit 5 je Sekunde, p95 des zweiten < 300 ms.

## Pre-Mortem

| Es ist ein Monat nach dem Start, und die Grenze ist gescheitert, weil … | Früh-Indikator | Gegenmaßnahme vor dem Start |
|---|---|---|
| ein legitimer Agent im Normalbetrieb 503 bekommt (Skript mit parallelen Lesungen, 25 Anfragen in einer Sekunde) | Zeilen `anfrage.abgewiesen grund=anfrage.zu-viele` ohne Flut; Agenten melden 503 | Einstellung statt Konstante (kein Neubau); Wert in der Messreihe an echten Agentenläufen prüfen; PO-Frage 1 benennt den Weg zu Sitzungen |
| ein Benutzer mit mehreren Keys (bis 20) die Last des Systems trotzdem treibt | p95 steigt bei mehreren Keys desselben Benutzers; Zeilen gleicher `benutzerId` mit verschiedenen `keyId` | Schlüssel der Klasse ist beliebig: eine zweite Stufe je Benutzer ist ein Ausbau ohne Umbau (PO-Frage 2) |
| die Prüfung selbst zum Engpass oder Leck wird (eine Sperre, ein Wörterbuch) | Zählung wächst über die Zahl der Keys; Zeit in der Sperre | Aufräumen je Minute; Wachstumstest; 50 Anfragen je Sekunde liegen weit unter dem, was eine einzelne Sperre trägt (Vermutung; der Wachstums- und Gleichzeitigkeitstest belegt es) |
| die Reserve 7/3 trifft einen legitimen Agenten oder einen Menschen (acht Agenten-Ströme, vier Tabs) | Zeilen `strom.zu-viele zugang=key` ohne Schleife; Meldungen „Live-Ansicht fehlt“ bei Menschen | beide Zahlen sind Einstellungen; Messreihe prüft 7/3; die Zeile nennt den Zugang |
| ein Weg zum Strom die Zählung nach Zugang umgeht (zweiter Endpunkt, `Gib` mit anderem Zugang) | Zähler driftet, Reserve „klemmt“ oder wirkt nie | `Gib` bucht mit demselben Zugang wie `Belege` (Wert vom Aufrufer einmal ermittelt und in `finally` verwendet); Drift-Test; Architekturtest: nur `EreignisstromEndpunkt` ruft `Stromplaetze` |
| 503 ein Orakel wird (Retry-After oder Körper verraten den Zähler, die Reihenfolge verrät einen Key) | Bytevergleich zweier Keys rot | fester Wert 1, fester Körper, nur für gültigen Ausweis; Reihenfolgetest |

## Fragen an den product-owner — beantwortet 2026-12-15 (`AI-Team/po-entscheidungen.md`, Zeilen „#47 I0047 (1)–(4)“)

1. Sollen Sitzungen (Menschen im Browser) eine eigene Grenze je Sekunde bekommen? Empfehlung: **nein**; Board-Aufbau sendet Stöße, es gibt kein Lastprofil dafür; die Stromgrenze gilt bereits für sie. Wenn gemessen nötig, W2 mit eigener Zahl.
2. Soll es zusätzlich eine Summe je Benutzer geben (20 Keys · 20 je Sekunde = 400)? Empfehlung: **nein in dieser Karte**; messen, dann Ausbau über denselben Baustein.
3. Soll die Flut ungültiger Keys begrenzt werden? Empfehlung: **nein** — es bräuchte eine Grenze nach Herkunft (IP), die die Vision nicht nennt; Rest steht in der Angriffsmatrix als bekannt.
4. Soll die Stromgrenze (je Benutzer, Sitzung und Key gemeinsam) getrennt zählen, damit ein Agent dem Menschen nicht den Live-Strom nimmt? Empfehlung war: nein; **PO: ja, abweichend** — als Reserve (Festlegung 9), nicht als zweite Gesamtgrenze. Fragen 1–3: PO **nein**, wie empfohlen; die Schwächen (a)–(c) sind damit bewusst getragen. Beleg für 4: Nutzerschaden im normalen Betrieb und die früheren Zeilen #264 I0238 (5) und #31 I0031 (4), die eine Begrenzung je Key mit I0047 verschoben haben.

## Änderung

| Datum | Änderung | Grund |
|---|---|---|
| 2026-12-15 | Frage 5 (S1–S4) und Festlegung 9 (Strom-Reserve: `benutzer-key-stroeme`, `Stromplaetze` zählt nach Zugang, Gesamt 10 bleibt, Keys zusammen höchstens 7) ergänzt; Festlegung 6 um die dritte Einstellung und die Startprüfung gegeneinander erweitert; Schwäche (d) behoben, Pre-Mortem und Abnahme-Ideen erweitert; Fragen 1–4 als beantwortet vermerkt; frühere Festlegung 9 wird 10 | PO-Entscheidung #47 I0047 (4), Lauf 47-architekt-2 (noch nicht gebaut, keine Ablösung nötig) |
