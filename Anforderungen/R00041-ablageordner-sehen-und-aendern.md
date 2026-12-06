---
id: R00041
status: Neu
datum: 2026-12-02
---

# R00041: Ablageordner sehen und ändern

## Beschreibung

Der Superadmin sieht in den Einstellungen der Instanz, welcher Ordner der Ablageordner ist, ob kanbanE ihn gerade erreicht und beschreiben kann, wann und von wem er festgelegt wurde und welche Ordner früher galten. Er kann den Ablageordner danach auf einen anderen vorhandenen Ordner umstellen: neue Dateien kommen in den neuen Ordner, vorhandene bleiben im alten Ordner liegen und bleiben über kanbanE abrufbar. kanbanE zieht keine Dateien um; jeder Ordner, den die Instanz je hatte, bleibt als eigener Eintrag mit eigenem Schlüssel erhalten, damit spätere Dateien auf ihren Ordner verweisen können, ohne dass ein Pfad an einer Datei steht.

Zahlt ein auf: [Vision](R00000-vision.md) — der Superadmin betreibt die Instanz einschließlich des Ablageordners; Leitplanke 11 (Gesundheit: Zustand des Ablageordners, eindeutiger Zustand) und Speicher (eine Sicherung umfasst Datenbank und Ablageordner). Auftrag des Betreibers 2026-12-02: „nirgends in der UI sehen oder bearbeiten, was der Ablageordner ist“; die PO-Entscheidung 2026-12-01 „in dieser Fassung nicht änderbar“ ist dadurch aufgehoben.

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

## User Stories

„Wegwerf-Ordner“ heißt in dieser Anforderung: ein frischer Ordner `<w>` des Tests außerhalb von Zertifikats- und Log-Ordner der Instanz; „eingerichtete Instanz“ heißt: Superadmin und Ablageordner `<w>/a` festgelegt (zentrale Hilfe der Testsprache, wie in R00028); „frühere Ordner“ sind die Ordner, die vor dem aktuellen galten; `id` ist der Schlüssel eines Ordners in der Instanz — der Pfad ist nur eine Eigenschaft davon.

### US-1

**Pfad und Zustand sehen**

Als Superadmin, der eine Instanz betreibt, möchte ich in den Einstellungen sehen, welcher Ordner der Ablageordner ist und wie es ihm geht, damit ich ihn sichern, überwachen und bei Bedarf wechseln kann.

**Szenario: Alles in Ordnung**
- **Gegeben** eine eingerichtete Instanz mit dem Ablageordner `<w>/a`
- **Wenn** ich den Ablageordner ansehe
- **Dann** nennt die Ansicht den aufgelösten Pfad `<w>/a`, dass er erreichbar und beschreibbar ist mit dem Zeitpunkt der Prüfung, wann und von wem er festgelegt wurde (`sa`) und dass es keine früheren Ordner gibt

### US-2

**Der Pfad bleibt ein Serverdetail**

Als Superadmin möchte ich, dass nur ich den Pfad des Ablageordners zu sehen bekomme, damit das Dateisystem des Servers nicht über die Anwendung ausgespäht werden kann.

**Szenario: Kein Recht, kein Pfad**
- **Gegeben** eine eingerichtete Instanz, der Benutzer `mi` und ein API-Key von `sa`
- **Wenn** `mi`, der Key oder ein Aufruf ohne Sitzung den Ablageordner ansehen will
- **Dann** wird er abgewiesen, und der Pfad kommt in keiner Antwort eines anderen Wegs vor, auch nicht in `GET /api/instanz`

### US-3

**Ein fehlender Ordner ist ein Zustand, kein Ausfall**

Als Superadmin möchte ich sehen, dass der Ablageordner nicht mehr erreichbar ist, ohne dass die Instanz ausfällt, damit ich den Datenträger richten kann, während das Team weiterarbeitet.

**Szenario: Ordner entfernt**
- **Gegeben** eine eingerichtete Instanz, deren Ordner `<w>/a` danach entfernt wird
- **Wenn** ich den Ablageordner ansehe
- **Dann** sehe ich „nicht erreichbar“, Boards und Anmeldung arbeiten weiter, und das Protokoll hat dazu genau eine Warnzeile
- **Und** ist der Ordner wieder da, sehe ich „erreichbar“, und das Protokoll hat genau eine Zeile dazu

### US-4

**Ansicht im Browser**

Als Superadmin möchte ich die Ansicht im Browser in den Einstellungen finden, damit ich dafür weder die Programmschnittstelle noch die Konfiguration brauche.

**Szenario: Abschnitt „Ablageordner“**
- **Gegeben** ich bin als Superadmin in den Einstellungen der Instanz angemeldet
- **Wenn** ich „Ablageordner“ öffne
- **Dann** sehe ich Pfad, Zustand, Festlegung und frühere Ordner; ein gewöhnlicher Benutzer sieht den Eintrag gar nicht

### US-5

**Bestehende Instanz behält ihren Ordner**

Als Superadmin einer Instanz, die schon einen Ablageordner hat, möchte ich nach dem Aktualisieren denselben Ordner mit denselben Angaben sehen, damit nichts neu eingerichtet werden muss.

**Szenario: Aktualisieren**
- **Gegeben** eine Instanz mit festgelegtem Ordner `<w>/a` in der Fassung vor dieser Anforderung
- **Wenn** ich sie mit der neuen Fassung starte und den Ablageordner ansehe
- **Dann** sehe ich `<w>/a` mit `id` 1 und unverändertem Festlegungszeitpunkt und Festleger

### US-6

**Ordner ändern**

Als Superadmin möchte ich den Ablageordner auf einen anderen Ordner umstellen, damit ich einen vollen oder ungeeigneten Datenträger ersetzen kann, ohne die Instanz neu einzurichten.

**Szenario: Wechsel auf einen leeren Ordner**
- **Gegeben** der aktuelle Ablageordner `<w>/a` mit der Datei `x.bin` und der leere, beschreibbare Ordner `<w>/b`
- **Wenn** ich `<w>/b` als Ablageordner nenne
- **Dann** ist `<w>/b` der aktuelle Ordner, `<w>/a` steht unter den früheren Ordnern mit dem Zeitpunkt der Ablösung, beides gilt nach Neuladen und nach einem Neustart, und `x.bin` liegt unverändert in `<w>/a`

### US-7

**Ungeeignetes Ziel wird mit Grund abgewiesen**

Als Superadmin möchte ich bei einem ungeeigneten Ordner den Grund erfahren und den alten Ordner behalten, damit ein Tippfehler keinen Schaden anrichtet.

**Szenario: Abweisung**
- **Gegeben** der aktuelle Ablageordner `<w>/a`
- **Wenn** ich `<w>/fehlt` nenne, den es nicht gibt
- **Dann** sehe ich, dass der Ordner nicht vorhanden ist, `<w>/a` bleibt der aktuelle Ordner, und nenne ich danach `<w>/b`, wird er angenommen

### US-8

**Ordner zueinander**

Als Superadmin möchte ich, dass kanbanE keine Ordner nimmt, die ineinander liegen, damit niemand beim Aufräumen des alten Ordners den neuen löscht.

**Szenario: Ineinander und zurück**
- **Gegeben** der aktuelle Ablageordner `<w>/a` mit dem vorhandenen Unterordner `<w>/a/x`
- **Wenn** ich `<w>/a/x` nenne
- **Dann** wird das abgewiesen, der vorhandene Ordner `<w>/ab` wird dagegen angenommen, und ein Zurückwechseln auf einen früheren Ordner macht diesen wieder zum aktuellen, ohne einen weiteren Eintrag anzulegen

### US-9

**Recht, veraltet und gleichzeitig**

Als Superadmin möchte ich, dass nur ich ändern kann und dass zwei gleichzeitige Änderungen sich nicht überschreiben, damit immer genau ein Ordner aktuell ist.

**Szenario: Zwei Änderungen**
- **Gegeben** der aktuelle Ablageordner `<w>/a` und zwei Änderungen auf `<w>/b` und `<w>/c`, beide auf dem Stand von `<w>/a` begonnen
- **Wenn** beide abgeschickt werden
- **Dann** gewinnt genau eine, die andere meldet, dass der Stand inzwischen geändert wurde, und es gibt genau einen aktuellen Ordner

### US-10

**Ändern im Browser**

Als Superadmin möchte ich den Ordner im Browser ändern und bei einem Fehler meine Eingabe behalten, damit ich einen Pfad nur korrigieren muss.

**Szenario: Fehler, dann Erfolg**
- **Gegeben** ich bin im Abschnitt „Ablageordner“ der Einstellungen
- **Wenn** ich `<w>/fehlt` nenne und danach `<w>/b`
- **Dann** sehe ich beim ersten Mal den Grund in Worten mit meiner Eingabe, beim zweiten Mal `<w>/b` als aktuellen und `<w>/a` als früheren Ordner, auch nach dem Neuladen

## Funktionale Anforderungen

- Lesen und Ändern darf nur der Superadmin mit Cookie-Sitzung (ein Recht, `Instanzrecht.DarfAblageFestlegen`); ein Key bekommt auch als Key des Superadmin 403, ebenso ein fremder `Origin`.
- Die Ansicht nennt `id`, aufgelösten Pfad, `erreichbar`, `schreibbar`, Zeitpunkt der letzten Schreibprobe (`geprueftAm`), festgelegt am und von (Id und Kürzel) und die früheren Ordner (Id, Pfad, abgelöst am; zuletzt abgelöst zuerst).
- `erreichbar` heißt: Ort vorhanden und Ordner, bei jedem Abruf geprüft. `schreibbar` heißt: die Schreibprobe gelang; sie wird je Ordner höchstens einmal in 60 s wiederholt und hat eine Zeitgrenze von 10 s. Ein nicht erreichbarer Ordner ist eine Antwort 200 mit `erreichbar: false`, kein Fehlerstatus.
- Der Pfad steht nur im Weg des Superadmin; das anonyme `GET /api/instanz` nennt ihn nie (Zustand ohne Pfad ist I0009).
- Ändern trägt `{bisher, pfad}`: `bisher` ist die `id` des aktuellen Ordners, so wie die Ansicht sie zeigte; Verweise auf einen Ordner laufen über die `id`, nie über den Pfad.
- Ändern prüft den neuen Pfad wie das Festlegen (relativ, fehlt, Datei, geschützte Orte vor und nach dem Auflösen der Verweise, Schreibprobe) mit denselben Codes; kanbanE legt einen fehlenden Ordner nicht an.
- Zusätzlich gilt: gleicher Ordner wie der aktuelle → 409 `ablage.unveraendert`; neuer Ordner in oder über dem aktuellen oder einem früheren Ordner (Vergleich ganzer Pfadteile, `/srv/ab` liegt nicht in `/srv/a`) → 400 `ablage.ineinander`; `bisher` nicht mehr der aktuelle Ordner → 409 `ablage.inzwischen-geaendert`; mehr als 50 Ordner → 409 `ablage.zu-viele`.
- Ein früherer Ordner kann wieder aktuell werden; dabei entsteht kein neuer Eintrag. Höchstens ein Ordner ist aktuell, die Datenbank erzwingt es.
- Ändern ist eine Datenbank-Transaktion; kanbanE kopiert, verschiebt und löscht keine Datei. Ein laufender Schreibvorgang (später Anhang oder Transkript) bleibt in dem Ordner, in dem er begann.
- Die Ablösung des alten und die Festlegung des neuen Ordners haben Zeitpunkt und Benutzer; eine eigene Historientabelle gibt es nicht, die Einträge sind die Historie.
- Das Festlegen im Einrichtungsschritt (R00028) bleibt einmalig; Ändern ist ein eigener Weg und erst nach der Einrichtung möglich.

## Nicht-funktionale Anforderungen

- Sicherheit: Eingabe von außen an der Dateisystemgrenze nach dem Betrieb, nicht nur bei der Einrichtung — jede Antwort nennt nie den Ausnahmetext des Betriebssystems und nie, welcher geschützte Ort getroffen wurde; ein ungültiger Pfad (Steuerzeichen, Überlänge) erscheint nie im Protokoll; der Pfad wird nie in einer anderen Antwort genannt; `Cache-Control: no-store`. Körper von `PUT` höchstens 16 KiB, geprüft vor dem Puffern. Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0195.md` durch den security-reviewer vor dem Bau (alle Pfadvarianten der Matrix I0013, jetzt mit Altbestand; Orakel durch wechselnde Pfade; Wettläufe; Verweis in den alten Ordner).
- Betrieb: je Änderung eine Protokollzeile `ablage.geaendert`, je Abweisung `ablage.abgewiesen` mit Grund; bei Wechsel von erreichbar zu nicht erreichbar genau eine Warnzeile `ablage.nicht-erreichbar`, bei Rückkehr `ablage.wieder-erreichbar`.
- Zeit: Mechanismus und Endzustand sind das Kriterium, nicht die Wanduhr — Prüfung der Schreibprobe, ihres Gedächtnisses von 60 s und der Zeitgrenze von 10 s über eine gestellte Uhr und ein gestelltes Dateisystem.
- Benutzerfreundlichkeit: Fehlertext je Code in Worten, die Eingabe bleibt stehen; der Zustand „nicht erreichbar“ ist ein Zustand der Ansicht und kein Seitenfehler; hell, dunkel, 320 px (Querschnitt A0001).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Je Interaction höchstens sechs Kriterien. Browser-E2E nur dort, wo es um Browser-Eigenes geht (Darstellung, DOM-Sicherheit, Fehlerpfad durch die Oberfläche); Ablageordner ändern ist kein Hot Path.

### Ablageordner sehen (I0194)

- [x] Gegeben eine eingerichtete Instanz mit dem Ablageordner `<w>/a` (bzw. einem Verweis `<w>/link`, der auf `<w>/a` zeigt und festgelegt wurde), wenn der Superadmin mit seiner Sitzung `GET /api/ablage` ruft, dann antwortet kanbanE 200 mit `id` (`1`), `pfad` (der aufgelöste Pfad `<w>/a`), `erreichbar` und `schreibbar` wahr, `geprueftAm`, `festgelegtAm`, `festgelegtVon` (`sa`), `frueher` leer und `Cache-Control: no-store`. (Akzeptanztest über den API-Treiber; Verweis als Integrationstest)
- [ ] Gegeben eine eingerichtete Instanz, wenn `GET /api/ablage` ohne Sitzung, als `mi`, mit einem Key (auch dem von `sa`), mit fremdem `Origin` oder im Einrichtungsschritt `ablage` gerufen wird, dann antwortet kanbanE der Reihe nach 401 `anmeldung.erforderlich`, 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich`, 403 und 409 `einrichtung.ablage-fehlt`; und bei der Abtastung aller registrierten Wege steht der Pfad `<w>/a` nur in der Antwort von `GET /api/ablage` (und in der Erfolgsantwort von `POST /api/einrichtung/ablage`), nicht in `GET /api/instanz`, `GET /api/wer`, einer Fehlerantwort oder einer anderen Antwort; die Abtastung findet den Pfad dort, wo er stehen darf (Positivkontrolle). (Akzeptanztest über den API-Treiber)
- [x] Gegeben eine eingerichtete Instanz, deren Ordner `<w>/a` danach entfernt wird, wenn der Superadmin den Ablageordner dreimal ansieht, dann antwortet kanbanE jedes Mal 200 mit `erreichbar: false` und `schreibbar: false`, `GET /api/boards` antwortet 200, `GET /api/instanz` nennt weiter `einrichtung: "abgeschlossen"`, und das Protokoll hat genau eine Zeile `ablage.nicht-erreichbar`; wird `<w>/a` wieder angelegt, sieht er `erreichbar: true`, und das Protokoll hat genau eine Zeile `ablage.wieder-erreichbar`. (Akzeptanztest über den API-Treiber; Wechsel und Zählen der Zeilen als Integrationstest mit gestelltem Dateisystem)
- [x] Gegeben ein erreichbarer Ordner `<w>/a` und eine gestellte Uhr, wenn die Ansicht fünfmal innerhalb von 60 s gerufen wird, dann prüft kanbanE fünfmal, ob der Ordner erreichbar ist, aber genau einmal die Schreibbarkeit; nach 59 s wird nicht, nach 61 s einmal neu geprüft; hängt die Schreibprobe, antwortet `GET /api/ablage` nach 10 s der gestellten Uhr mit `schreibbar: false`; die Prüfung ist je Ordner gemerkt (siehe „Ablageordner ändern“, Kriterium 1). (Integrationstest mit gestellter Uhr und gestelltem Dateisystem, Zähler; kein Wanduhr-Assert)
- [x] Gegeben eine Instanz, deren Ordner `<w>/a` in der Fassung vor dieser Anforderung festgelegt wurde (Zeile `Id = 1`, `FestgelegtAm` 2026-12-01 10:00, `sa`), wenn sie mit der neuen Fassung startet und der Superadmin den Ablageordner ansieht, dann ist `id` 1, `pfad`, `festgelegtAm` und `festgelegtVon` unverändert und `frueher` leer; eine zweite aktuelle Zeile und ein doppelter Pfad lassen sich per SQL nicht anlegen, `/srv/A` neben `/srv/a` schon. (Integrationstest gegen SQL Server mit gefüllter Bestandszeile und mit leerer Tabelle)
- [ ] Gegeben ein Superadmin in den Einstellungen, wenn er „Ablageordner“ öffnet, dann sieht er den Pfad als Text (ein Ordnername mit `<b>x</b>` bleibt Text), „erreichbar“ und „beschreibbar“ mit Prüfzeit, „festgelegt am … von …“ und „Frühere Ordner: keine“; ist der Ordner entfernt, steht „nicht erreichbar“ im Abschnitt und die übrigen Einstellungen bleiben bedienbar; `mi` sieht den Eintrag nicht. (Browser-Test: Darstellung, DOM-Sicherheit; Test mit verzögert antwortendem Fake)

### Ablageordner ändern (I0195)

- [x] Gegeben ein aktueller Ordner `<w>/a` (`id` 1) mit der Datei `x.bin` und ein leerer, beschreibbarer Ordner `<w>/b`, wenn der Superadmin `PUT /api/ablage` mit `{"bisher": 1, "pfad": "<w>/b"}` ruft, dann antwortet kanbanE 200 mit `id` 2, `pfad` `<w>/b` und `frueher` mit `<w>/a` (`id` 1, `abgeloestAm`); nach Neuladen und Neustart des Programms ist es unverändert, `x.bin` hat dieselbe Prüfsumme in `<w>/a`, `<w>/b` enthält keine Datei, und das Protokoll hat genau eine Zeile `ablage.geaendert`; die nächste Ansicht prüft `<w>/b` frisch und übernimmt kein gemerktes Ergebnis von `<w>/a` (Zähler der Schreibproben). (Akzeptanztest über den API-Treiber; Zähler als Integrationstest)
- [x] Gegeben ein aktueller Ordner `<w>/a`, wenn der Superadmin nacheinander `relativ/ordner`, `<w>/fehlt`, `<w>/datei.txt` (eine Datei), `<w>/nur-lesen` (Modus 0500), den Zertifikatsordner und einen Verweis `<w>/link-zert` auf ihn nennt, dann antwortet kanbanE jeweils 400 mit `ablage.pfad-ungueltig`, `ablage.nicht-vorhanden`, `ablage.kein-ordner`, `ablage.nicht-schreibbar`, `ablage.nicht-erlaubt` und `ablage.nicht-erlaubt`, `<w>/a` bleibt der aktuelle Ordner, die Antworten nennen keinen der Pfade und nie den getroffenen geschützten Ort, je Versuch steht eine Zeile `ablage.abgewiesen` mit dem Grund im Protokoll (beim relativen Pfad ohne den Pfad), und danach wird `<w>/b` angenommen. (Akzeptanztest über den API-Treiber; 0500 übersprungen, wenn der Testprozess Wurzelrechte hat, mit Positivkontrolle im Nachbarordner)
- [x] Gegeben die Ordner `<w>/a` (aktuell, `id` 1) mit dem vorhandenen Unterordner `<w>/a/x` und früher `<w>/b` (`id` 2) mit `<w>/b/y`, dazu ein Verweis `<w>/link-ax` auf `<w>/a/x` und ein Verweis `<w>/link-a` auf `<w>/a`, wenn der Superadmin nacheinander `<w>/a`, `<w>/link-a`, `<w>/a/x`, `<w>/b/y` und `<w>/link-ax` nennt, dann antwortet kanbanE 409 `ablage.unveraendert`, 409 `ablage.unveraendert` (nach dem Auflösen derselbe Ordner), 400 `ablage.ineinander`, 400 `ablage.ineinander` und 400 `ablage.ineinander`, und es besteht weiter kein dritter Ordner; dagegen wird der vorhandene Geschwisterordner `<w>/ab` (ganzer Pfadteil, nicht in `<w>/a`) angenommen; nennt er danach `<w>/b`, ist `<w>/b` wieder aktuell, es gibt weiter genau drei Ordner (`a`, `b`, `ab`), und `<w>/a` und `<w>/ab` stehen unter `frueher`. (Akzeptanztest über den API-Treiber; Vergleich ganzer Pfadteile, Unix- und Windows-Schreibweise als Unit)
- [x] Gegeben ein aktueller Ordner `<w>/a` (`id` 1), wenn `bisher` 7 (nicht mehr aktuell) gesendet wird, dann antwortet kanbanE 409 `ablage.inzwischen-geaendert` ohne Schreibprobe; wenn zwei Änderungen auf `<w>/b` und `<w>/c`, beide mit `bisher` 1, zwischen Prüfung und Schreiben gleichzeitig laufen (Haken), dann antwortet genau eine 200 und die andere 409 `ablage.inzwischen-geaendert`, und es gibt genau einen aktuellen Ordner; bei 50 vorhandenen Ordnern antwortet ein neuer Pfad 409 `ablage.zu-viele`, ein Zurückwechseln auf einen früheren Ordner 200; scheitert die Änderung nach dem Ablösen des alten Ordners, bleibt der alte der aktuelle. (Integrationstest gegen SQL Server mit Haken zwischen Prüfung und Schreiben, nicht mit Threads; Grenze 50 und Atomarität dort)
- [ ] Gegeben ein aktueller Ordner `<w>/a`, wenn `PUT /api/ablage` ohne Sitzung, als `mi`, mit einem Key (auch dem von `sa`), mit fremdem `Origin` oder im Einrichtungsschritt `ablage` gerufen wird, dann antwortet kanbanE der Reihe nach 401 `anmeldung.erforderlich`, 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich`, 403 und 409 `einrichtung.ablage-fehlt`, und `<w>/a` bleibt aktuell; `Content-Length: 16385` und ein 1 MiB großer chunked-Körper werden mit 413 `anfrage.zu-gross` vor dem Puffern abgewiesen, `Content-Length: 16384` wird gelesen; kein JSON → 415; fehlendes oder nicht ganzzahliges `bisher`, fehlender oder nicht textlicher `pfad` → 400 `anfrage.ungueltig`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben ein Superadmin im Abschnitt „Ablageordner“, wenn er `<w>/fehlt` nennt und danach `<w>/b`, dann sieht er vor dem Absenden den Hinweis „Neue Dateien kommen in den neuen Ordner, vorhandene bleiben im alten und bleiben abrufbar“, beim ersten Mal den Grund „nicht vorhanden“ in Worten bei erhaltener Eingabe, beim zweiten Mal `<w>/b` als aktuellen und `<w>/a` unter „Frühere Ordner“ mit Zeitpunkt, auch nach dem Neuladen; hat ein anderer Tab inzwischen geändert, sieht er „Inzwischen geändert — neu laden“, und seine Eingabe bleibt. (Browser-Test: Fehlerpfad durch die Oberfläche, Neuladen an jeder Position; Test mit verzögert antwortendem Fake; je Fehlercode genau ein Text)

## Abschlussnachweis #225

Testquellen auf `main` geprüft (`be40b967`), nicht ausgeführt. **8 von 12 Kriterien belegt.** Ohne vollständigen Beleg bleibt das Kriterium offen. Die ursprünglichen Kriterien bleiben unverändert formuliert.

Die Nummern ohne `K` zählen die Kriterien der jeweiligen Gruppe von oben nach unten.

**I0194.1 — Belegt: `GET` liefert den festgelegten Pfad, Zustand, Prüfzeit, Festleger und leere Liste ohne Cache; die Festlegung speichert beim Verweis den aufgelösten Pfad.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs:11`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs#L11) — `Wenn_der_superadmin_den_ablageordner_ansieht_dann_nennt_die_ansicht_pfad_zustand_festlegung_und_keine_frueheren`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerFestlegenTests.cs:178`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerFestlegenTests.cs#L178) — `NurDerAufgeloesteErlaubteOrdnerWirdBekanntGegeben`
- [`Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs:22`](../Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs#L22) — `Wenn_eine_festgelegte_ablage_migriert_wird_dann_behaelt_sie_id_1_und_alle_werte_und_ist_aktuell`

**I0194.2 — Offen: Zugänge und Einrichtungsphase sind belegt; die Pfad-Abtastung prüft aber nur registrierte `GET`-Wege ohne Pfadparameter und nimmt den Strom aus, nicht den geforderten gesamten Routenbestand.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs:26`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs#L26) — `Wenn_ohne_sitzung_als_mi_mit_key_mit_fremder_herkunft_oder_unter_der_passwortpflicht_gelesen_wird_dann_wird_abgewiesen_ohne_pfad`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs:63`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs#L63) — `Wenn_alle_registrierten_lesewege_abgetastet_werden_dann_steht_der_pfad_nur_in_der_ablageansicht_des_superadmin`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs:123`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs#L123) — `Wenn_die_ablage_im_einrichtungsschritt_gelesen_wird_dann_antwortet_die_sperre_fuer_jeden`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerFestlegenTests.cs:178`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerFestlegenTests.cs#L178) — `NurDerAufgeloesteErlaubteOrdnerWirdBekanntGegeben`

**I0194.3 — Belegt: drei Abrufe bei entferntem Ordner, laufender Betrieb, Wiederkehr und genau eine Logzeile je Zustand.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs:96`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs#L96) — `Wenn_der_ordner_entfernt_wird_dann_ist_er_nicht_erreichbar_der_betrieb_laeuft_und_jeder_wechsel_steht_einmal_im_protokoll`
- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs:131`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs#L131) — `Wenn_der_ordner_wegfaellt_und_wiederkommt_dann_steht_je_wechsel_genau_eine_zeile_im_protokoll`

**I0194.4 — Belegt: Zähler vor/nach 60 s, 10-s-Frist mit gestellter Uhr und neue Schreibprobe je Ordner.**

- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs:14`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs#L14) — `Wenn_die_ansicht_fuenfmal_in_60_sekunden_gerufen_wird_dann_wird_fuenfmal_die_erreichbarkeit_aber_einmal_die_schreibbarkeit_geprueft`
- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs:42`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs#L42) — `Wenn_ein_anderer_ordner_aktuell_ist_dann_wird_er_frisch_geprueft_und_uebernimmt_kein_gemerktes_ergebnis`
- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs:58`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs#L58) — `Wenn_die_schreibprobe_haengt_dann_antwortet_die_ansicht_nach_10_sekunden_mit_nicht_schreibbar_und_startet_keine_zweite_probe`

**I0194.5 — Belegt: Migration mit Bestand und leerer Tabelle, Eindeutigkeit von aktuellem Ordner und Pfad sowie Groß-/Kleinschreibung.**

- [`Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs:22`](../Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs#L22) — `Wenn_eine_festgelegte_ablage_migriert_wird_dann_behaelt_sie_id_1_und_alle_werte_und_ist_aktuell`
- [`Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs:36`](../Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs#L36) — `Wenn_die_tabelle_leer_migriert_wird_dann_bleibt_sie_leer_und_die_erste_zeile_bekommt_id_1`
- [`Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs:49`](../Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs#L49) — `Wenn_eine_zweite_aktuelle_zeile_oder_ein_doppelter_pfad_eingefuegt_wird_dann_scheitert_es`
- [`Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs:61`](../Source/KanbanE.BL.IntegrationTests/Migrationen/AblageMigrationTests.cs#L61) — `Wenn_ein_pfad_sich_nur_in_gross_und_kleinschreibung_unterscheidet_dann_nimmt_die_datenbank_beide`

**I0194.6 — Offen: Pfad als Text, Zustand, Festleger, leere Liste, nicht erreichbarer Ordner und Zugang sind belegt; die Anzeige der Prüf- und Festlegungszeit fehlt in den Assertions des Browser-Treibers.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs:12`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs#L12) — `Wenn_der_superadmin_einen_fehlenden_und_dann_einen_vorhandenen_ordner_nennt_dann_grund_mit_eingabe_und_danach_wechsel_auch_nach_neuladen`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs:38`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs#L38) — `Wenn_der_ordner_fehlt_dann_zeigt_der_abschnitt_nicht_erreichbar_und_die_einstellungen_bleiben_bedienbar`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs:92`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs#L92) — `Wenn_eine_aeltere_ansicht_verzoegert_ankommt_nachdem_der_abschnitt_verlassen_wurde_dann_zeigt_sie_nichts`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs:109`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs#L109) — `Wenn_mi_den_abschnitt_direkt_aufruft_dann_sieht_er_kein_recht_ohne_daten_und_keinen_eintrag`

**I0195.1 — Belegt: Wechsel und Persistenz nach Neuladen und Neustart, unveränderte Prüfsumme, leerer neuer Ordner, Logzeile, frühere Zeile mit Ablösefeld und frische Schreibprobe.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerAendernTests.cs:13`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerAendernTests.cs#L13) — `Wenn_der_superadmin_auf_einen_leeren_ordner_wechselt_dann_gilt_er_nach_neuladen_und_neustart_und_die_alte_datei_bleibt`
- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs:42`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblagezustandTests.cs#L42) — `Wenn_ein_anderer_ordner_aktuell_ist_dann_wird_er_frisch_geprueft_und_uebernimmt_kein_gemerktes_ergebnis`

**I0195.2 — Belegt: alle Pfadvarianten mit exaktem Antwortkörper, Log je Versuch ohne relativen Pfad, alter Ordner bleibt, Nachbarziel akzeptiert.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerAendernTests.cs:38`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerAendernTests.cs#L38) — `Wenn_ungeeignete_ziele_genannt_werden_dann_je_grund_ein_code_ohne_pfad_eine_protokollzeile_und_danach_wird_b_angenommen`

**I0195.3 — Belegt: gleiche und verschachtelte Pfade mit/ohne Verweis, Geschwisterordner und Rückkehr ohne neue Zeile; Vergleich auch für Windows.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerAendernTests.cs:81`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerAendernTests.cs#L81) — `Wenn_gleiche_oder_ineinander_liegende_ordner_genannt_werden_dann_abgewiesen_nachbar_angenommen_und_zurueck_ohne_neue_zeile`
- [`Source/KanbanE.BL.Tests/Ablage/OrdnerbezugTests.cs:20`](../Source/KanbanE.BL.Tests/Ablage/OrdnerbezugTests.cs#L20) — `Wenn_unix_pfade_verglichen_werden_dann_zaehlen_ganze_pfadteile_mit_gross_und_kleinschreibung`
- [`Source/KanbanE.BL.Tests/Ablage/OrdnerbezugTests.cs:34`](../Source/KanbanE.BL.Tests/Ablage/OrdnerbezugTests.cs#L34) — `Wenn_windows_pfade_verglichen_werden_dann_ohne_gross_und_kleinschreibung_und_ganze_pfadteile`

**I0195.4 — Belegt: veralteter Stand vor Dateisystemzugriff, Wettlauf an der vorgesehenen Naht, Rollback und Grenze 50.**

- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblageAendernTests.cs:55`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblageAendernTests.cs#L55) — `Wenn_bisher_nicht_mehr_der_aktuelle_ordner_ist_dann_inzwischen_geaendert_ohne_dateisystem`
- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblageAendernTests.cs:109`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblageAendernTests.cs#L109) — `Wenn_zwei_aenderungen_zwischen_pruefung_und_schreiben_laufen_dann_gewinnt_genau_eine`
- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblageAendernTests.cs:129`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblageAendernTests.cs#L129) — `Wenn_das_einfuegen_nach_dem_abloesen_scheitert_dann_bleibt_der_alte_ordner_aktuell`
- [`Source/KanbanE.BL.IntegrationTests/Ablage/AblageAendernTests.cs:149`](../Source/KanbanE.BL.IntegrationTests/Ablage/AblageAendernTests.cs#L149) — `Wenn_viele_ordner_vermerkt_sind_dann_gilt_die_grenze_50_nur_fuer_neue`

**I0195.5 — Offen: Status/Formgrenze sind belegt (auch mit kleinen segmentierten Körpern), nicht das geforderte 1-MiB-Beispiel und der Nachweis „vor dem Puffern“ in diesem Weg.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerAendernTests.cs:118`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerAendernTests.cs#L118) — `Wenn_ohne_recht_mit_key_fremder_herkunft_oder_falschem_koerper_geaendert_wird_dann_abgewiesen_und_a_bleibt`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs:123`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerSehenTests.cs#L123) — `Wenn_die_ablage_im_einrichtungsschritt_gelesen_wird_dann_antwortet_die_sperre_fuer_jeden`

**I0195.6 — Offen: Fehler, Eingabeerhalt, erfolgreicher Wechsel nach Neuladen und Konflikt sind belegt; es fehlt eine Browser-Abtastung aller Fehlercodes und die Prüfung des sichtbaren Ablösezeitpunkts.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs:12`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs#L12) — `Wenn_der_superadmin_einen_fehlenden_und_dann_einen_vorhandenen_ordner_nennt_dann_grund_mit_eingabe_und_danach_wechsel_auch_nach_neuladen`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs:51`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs#L51) — `Wenn_ein_anderer_tab_inzwischen_geaendert_hat_dann_neu_laden_mit_erhaltenem_entwurf`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs:74`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs#L74) — `Wenn_die_aenderung_unbestaetigt_abbricht_dann_wird_der_stand_nachgeladen_und_fehlgeschlagen_gemeldet`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs:122`](../Source/KanbanE.AcceptanceTests/Testfaelle/Ablage/AblageordnerVerwaltenImBrowserTests.cs#L122) — `Wenn_nach_einem_konflikt_ein_anderer_tab_zurueckwechselt_dann_sendet_enter_nichts_bis_neu_geladen_wurde_und_der_entwurf_bleibt`

## Betroffene Verzeichnisstruktur

- Topic `Ablage`: `Source/KanbanE.BL/Ablage/` — `Ablageordner` (neu `AendernAsync`, `LiesAsync` über die aktuelle Zeile), `AblageRepository` (Zeilen lesen, Wechsel in einer Transaktion), neu `Ablagezustand` (Gedächtnis je Ordner), `Ordnerbezug` (rein), `Ablageauskunft`, `Ablageausgang` um `Ineinander`, `Unveraendert`, `InzwischenGeaendert`, `ZuViele` erweitert; Migration in `Source/KanbanE.BL/Migrationen/` (Tabelle neu bauen).
- Host: `Source/KanbanE.Web/` — Endpunkte `GET` und `PUT /api/ablage` (neben `Einrichtung/Ablageendpunkt.cs`, Sitzungsweg ohne Key); Oberfläche `Source/KanbanE.Web/wwwroot/ablage-einstellungen.js` und `.css` (Name nach dem Bestand `klassen.js`, `anwendungen.js`; `ablage.js` ist der Einrichtungsschritt) im Rahmen der Einstellungen.
- Tests: `Source/KanbanE.BL.Tests/Ablage/` (Unit: `Ordnerbezug`), `Source/KanbanE.BL.IntegrationTests/Ablage/` (Migration, Repository, `Ablagezustand`, `Ablageordner`), `Source/KanbanE.AcceptanceTests/` (Testfälle „Ablageordner sehen“ und „Ablageordner ändern“ mit der Hilfe „eine eingerichtete Instanz“).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0456–B0469) und ADR-0047; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler. Reihenfolge: I0194 zuerst (liefert Tabelle und Zustand), dann I0195.

1. **Sehen** (`GET /api/ablage`, B0461) — Sitzung, Herkunft und Recht am Rand, dann `Ablageauskunft` (B0460)
   - 1.1 Zeilen lesen: aktuelle und frühere (B0457)
   - 1.2 Zustand: erreichbar bei jedem Aufruf, schreibbar gemerkt 60 s je Ordner, Zeitgrenze 10 s (B0458)
   - 1.3 Wechsel des Zustands protokollieren, einmal je Wechsel (B0459)
2. **Ändern** (`PUT /api/ablage`, B0467) — Körper begrenzen, dann `Ablageordner.AendernAsync` (B0466), eine Änderung zugleich im Prozess
   - 2.1 Recht → `bisher` gegen die aktuelle Zeile
   - 2.2 `Ablagepruefung` wie beim Festlegen (billig vor teuer, Verbote vor und nach dem Auflösen, Schreibprobe)
   - 2.3 `Ordnerbezug` gegen alle Zeilen (B0464): gleich → `unveraendert`, ineinander → `ineinander`, früherer Ordner mit gleichem Pfad → reaktivieren
   - 2.4 Grenze 50 Zeilen
   - 2.5 **eine Transaktion** (B0465): aktuelle Zeile ablösen, neue einfügen oder frühere reaktivieren; Indexverletzung → `inzwischen-geaendert`; die Probe liegt vor der Transaktion, nie darin
3. **Oberfläche** nach Artboard D0004, Abschnitt „Ablageordner“ (B0462, B0468)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Ablageordner` (Interactor, Bestand), neue Wege neben `Ablageendpunkt` und der Endpunktliste (`GET /api/endpunkte`), Programmstart (bildet `Ablagezustand` mit Uhr und Dateisystem), Einstellungen der Instanz im Browser.

- `Ablageordner` (Interactor, Integration) — erweitert um
  - `Task<Ablageänderung> AendernAsync(AngemeldeterBenutzer benutzer, int bisher, string pfad)`
  - `Task<Ablageauskunft?> LiesAuskunftAsync(AngemeldeterBenutzer benutzer)`
- `Ablageauskunft` (DTO, immutable) — aktuelle Zeile, Zustand, frühere Zeilen; Ausgänge `RechtFehlt`, `NichtFestgelegt`.
- `Ablagezeile` (DTO, immutable) — `Id`, `Pfad`, `FestgelegtAm`, Festleger, `AbgeloestAm`; `Ablagezeilen` (benannte Collection) — `Aktuelle`, `Fruehere`.
- `Ablagezustand` (Operation mit Gedächtnis) — `Task<Zustand> LiesAsync(Ablagezeile zeile)`; Uhr und `IAblagedateisystem` als Naht.
- `Ordnerbezug` (Operation, pur) — `Ordnerbezug Vergleiche(Ablagepfad neu, Ablagepfad bekannt)` → `Getrennt | Gleich | Ineinander`.
- `AblageRepository` (Ressource) — `Task<Ablagezeilen> LiesZeilenAsync()`, `Task<Ablagewechsel> WechsleAsync(int bisher, Ablageziel ziel, int benutzerId, DateTimeOffset zeitpunkt)`.

### Änderungen an bestehenden Klassen

- `AblageRepository.LiesAsync` und `VermerkeAsync`: statt `Id = 1` die aktuelle Zeile bzw. eine neue Zeile mit erzeugter `Id` (der Primärschlüsselbezug `'PK_Ablage'` in der Fehlerabbildung prüfen — das Festlegen kollidiert jetzt am gefilterten Index `UX_Ablage_Aktuell`).
- `Ablagefestlegung`/`Ablageausgang`: neue Ausgänge.
- `Einrichtungsstand` bleibt: er fragt, ob eine aktuelle Zeile besteht.
- Endpunktliste und Abtastung der Anmeldepflicht (B0388): zwei neue Wege, Sitzung ohne Key.

### Bauhinweise für den entwickler

- **Erst zeichnen, dann bauen**: B0462 und B0468 erst, wenn der gestalter den Abschnitt „Ablageordner“ in Artboard D0004 gezeichnet hat; Texte der Gründe und die Reihenfolge der früheren Ordner kommen aus dem Artboard.
- **Test zuerst** je Bubble, in dieser Reihenfolge: Migration mit gefüllter Bestandszeile (B0456) → Zeilen lesen (B0457) → `Ablagezustand` mit gestellter Uhr (B0458) → Protokoll (B0459) → Auskunft und Endpunkt `GET` (B0460, B0461) → Browser-Anzeige (B0462) → `Ordnerbezug` (B0464) → Wechsel mit Haken (B0465) → `AendernAsync` (B0466) → Endpunkt `PUT` (B0467) → Browser-Ändern (B0468).
- **Migrationsnummer** beim Bau: nächste freie auf dem Stand des Merges (`0008` ist an #10 vergeben, weitere Karten können sie nehmen); Tabelle neu bauen heißt `Id` von `TINYINT` mit `CHECK (Id = 1)` auf `INT IDENTITY` — die Bestandszeile behält `Id = 1` (`IDENTITY_INSERT`).
- **Grenzproben** (Allquantor und Grenze, je mit Positivkontrolle): 16 384 und 16 385 Byte Körper (Content-Length und chunked); 49, 50 und 51 Ordner; Pfade `/srv/a`, `/srv/ab`, `/srv/a/b`, Groß-/Kleinschreibung unter Windows und Unix; 59 s, 60 s und 61 s der gestellten Uhr; Abtastung aller registrierten Wege auf den Pfad.
- **Identität durch das Speicherformat**: `id` und `bisher` gehen als ganze Zahl durch die Anmeldung, die API und zurück; ein Rücklese-Test mit `"1"`, `1.0`, `-1`, `2147483648` und `null` gehört an die Tür (400 `anfrage.ungueltig`), nicht in den Schreibweg (500).
- **Dateizugriffe der Folge-Interactions** (bindend, ADR-0047): I0107, I0125, I0112 und I0027 tragen jetzt ein Kriterium dazu (WBS-Notizen); an keiner Tabelle steht ein Ablagepfad.
- Prüfpunkte für den code-reviewer: Adapter dünn; kein Dateizugriff in einer Transaktion; kein Dateizugriff außerhalb `IAblagedateisystem`; Pfadvergleich nie per Zeichenkettenanfang; keine Datenbankspalte `Pfad` außer in `dbo.Ablage`.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: `Ordnerbezug` ist pure Logik (Unit); Migration, Repository, Zustand und Interactor laufen gegen Wegwerf-Ordner und SQL Server (Integration, Treiber in-process, gestellte Uhr und gestelltes Dateisystem); Sehen und Ändern über den API-Treiber gegen das echte Programm; zwei Browser-Fälle (Anzeige, Ändern mit Fehlerpfad) für Browser-Eigenes.

**Kandidaten für Unit Tests:** `Ordnerbezug`, Formfehler von `bisher`/`pfad` (falls als reine Prüfung geschnitten).
**Integration:** Migration (Bestandszeile, leere Tabelle, Indexe), `AblageRepository` (Wechsel, Atomarität, Wettlauf mit Haken, Grenze 50), `Ablagezustand` (Gedächtnis, Zeitgrenze, Gleichzeitigkeit), Protokollzeilen, `Ablageordner`.
**E2E:** API-Akzeptanz für die Kriterien beider Interactions außer den Browser-Kriterien; Browser für „Ablageordner sehen“ Kriterium 6 und „ändern“ Kriterium 6.

## Abhängigkeiten

- Abhängig von: R00028 Ablageordner festlegen (I0013, Code auf `main`); R00005 Anmelden und abmelden (Sitzung, Herkunftsprüfung); Rahmen der Einstellungen aus R00030 (I0022); ADR-0047, ADR-0036, ADR-0017, ADR-0042; Architektur A00086, A00016.
- Blockiert: I0009 Zustand von Datenbank und Ablageordner melden (Braucht I0194, Operation `Ablagezustand`), I0027 Ablage überblicken, I0107 Anhänge hochladen, laden und entfernen, I0125 Transkript ablegen, I0112 Endgültig löschen (je Braucht I0194).
- Ändert die Bedeutung von R00028: dessen Funktionale Anforderung „ist in dieser Fassung nicht änderbar“ und „Offene Fragen“ sind überholt (Betreiber 2026-12-02); das Festlegen bleibt einmalig und die Kriterien von R00028 gelten unverändert, R00028 selbst bleibt unberührt.

## Offene Fragen

- Der Begriff „Ablageordner“ (mit „frühere Ordner“, „aktuell“) fehlt im Glossar `Dokumentation/Domaenenwissen/`; Frage an den fachspezialist über den Director. Bis dahin nennt die Anforderung ihn in `### US-n` selbst.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- LIESMICH (I0011) und Domänenwissen [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md): „Sicherung = Datenbank und alle Ablageordner, auf die noch Dateien zeigen“; Umziehen eines Ordners mit Betriebsmitteln bleibt möglich, danach „Ordner ist umgezogen“ (I0027).
- Bestehende Instanzen (Entwicklung, Demo `kanbanE_Demo`) zeigen nach dem Ausrollen denselben Ordner wie vorher; nichts ist neu einzurichten (US-5).

## Warum löst diese Anforderung das Problem?

Auslöser: der Betreiber sieht in der Oberfläche nirgends, welcher Ordner der Ablageordner ist, und kann ihn nicht ändern — ein voller oder falsch gewählter Datenträger wäre nur über die Datenbank behebbar. Wenn die Ansicht Pfad, Erreichbarkeit und Schreibbarkeit zeigt, dann merkt der Superadmin einen ausgehängten Datenträger, bevor ein Anhang scheitert; wenn der Ordner umgestellt werden kann, ohne dass kanbanE Dateien kopiert, dann entfallen die Gigabyte-Kopie mit Zwischenzustand und das Journal zur Wiederaufnahme, und der Wechsel ist eine einzige Transaktion, nach der entweder der alte oder der neue Ordner gilt. Weil jeder Ordner einen eigenen Schlüssel hat und spätere Dateien auf diesen Schlüssel statt auf einen Pfad zeigen, wird eine später gebaute Datei durch einen Wechsel nicht unauffindbar, und ein Umzug von Hand (Variante D) ändert genau eine Zelle. Der Hebel liegt jetzt, weil heute noch keine Datei und keine Dateitabelle besteht — der Schnitt kostet nur diese Tabelle und wäre später ein Umbau mit Altdaten.

## Missing-Docs

- Auflösen einer ganzen Verweiskette und Verweise in Elternordnern sind schon bei R00028 als nicht erprobt vermerkt; hier kommt der Vergleich „ineinander“ nach dem Auflösen hinzu (Verweis, der in den alten Ordner zeigt).
- `UPDATE` und `INSERT` in einer Transaktion mit gefiltertem Unique-Index unter `READ COMMITTED` (Fehlernummern 2601 und 2627, Wettlauf zweier Schreiber) ist im Projekt nicht erprobt.

## Notizen

**Entschieden zu Karte #197:** Kein automatisches Umziehen und kein Hintergrundprüfer; die Erreichbarkeit wird beim Abruf geprüft. Frühere Ordner lassen sich erst mit I0027 und nur ohne Einträge entfernen. Die jüngste Ablösung steht zuerst; Darstellung und Wortlaute nach freigegebenem Artboard D0004. [PO-Entscheidungen, Z. 122–124](../AI-Team/po-entscheidungen.md#L122).

**Optionen (aus ADR-0047, Frage „vorhandene Dateien“):**

| Variante | Urteil |
|---|---|
| A: kanbanE zieht Dateien um | verworfen: GB-Kopien auf eine Anfrage, Journal zur Wiederaufnahme, Zwischenzustand „halb umgezogen“, neue Zugriffsgrenze |
| B: neuer Ordner gilt für Neues, jede Datei verweist über den Schlüssel auf ihren Ordner | **gewählt**: kein Kopieren, atomar, Pfad ist änderbare Eigenschaft (Betreiber-Regel 2026-12-02) |
| C: Ändern nur, solange kein Ordner Dateien trägt | verworfen allein (hilft nur heute); als Sonderfall in B enthalten |
| D: „Ordner ist umgezogen“ (Pfad einer Zeile ersetzen, nach Prüfung) | Ergänzung zu B, mit I0027 — nicht Teil dieser Anforderung |

**Schnitt zu I0009:** getrennt — das anonyme `GET /api/instanz` nennt nur „ok“ oder „Fehler“ und nie den Pfad, der Weg des Superadmin nennt ihn; beide nutzen die eine Operation `Ablagezustand`, die hier entsteht. Reihenfolge #197 vor #9.

**Verworfene Alternativen:** Pfad an jedem Dateieintrag (verwaist beim Ändern, Verstoß gegen die Betreiber-Regel); Migration erst mit I0195 (der Fremdschlüssel der Dateieinträge zeigte zuerst auf einen `TINYINT`-Schlüssel, danach Umbau mit Altdaten); „Ändern nur wenn kein Eintrag besteht“ (Sperre kehrt mit der ersten Datei zurück).

**Außerhalb dieses Slices:** Dateizahl, „n fehlen“, Entfernen früherer Ordner und „Ordner ist umgezogen“ (I0027); Zustand früherer Ordner (Sollte, nicht beauftragt); Hintergrundprüfer (siehe offene Fragen).

**Umfang** (`/planung zaehlen`, gezählt aus Bubbles, Untergrenzen, ungemessen): I0194 8 Bubbles, I0195 6 — zusammen 14 Bubbles, davon 8 Standardmuster (2 h) und 6 unklar (2–4 h): 28–40 h (8 × 2 + 6 × 2–4 = 16 + 12–24). Richtwerte, keine gemessene Dauer; I0194 liegt an der Faustregel von 8 Bubbles. Nicht bis Bubble geplant: nichts — beide Interactions sind bis Bubble verfeinert; die Folge-Interactions (Zähler, „Ordner ist umgezogen“) planen sich mit I0027.
