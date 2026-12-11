# ADR-0075: Kontextmenü des Spaltenkopfs — ein Menü-Baustein für alle Menüs, ausgeblendet nach Recht und deaktiviert nach Zustand, „Alle n Karten archivieren“ als ein Weg mit Erwartungszahl, „Rückgängig“ per Lauf-Kennung

**Status**: Vorgeschlagen — Entscheidungen 1, 2 und 6 gelten sofort; die Entscheidungen 3 bis 5 setzen den Zustand „Aufgabe archiviert“ voraus, den erst I0111 entwirft (heute nicht vorhanden), und die Grenze aus Entscheidung 4 hängt an einer Messung; Fragen an den PO unten mit Empfehlung
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #58)
**Kontext-Anforderung**: — (WBS I0058 Kontextmenü des Spaltenkopfs, D0007; Vorgänger-Frage F01, Antwort Betreiber 2026-11-28: übernehmen, „alle archivieren“ als eine Transaktion mit Rückgängig, Spalte verschieben und „Spalten einrichten“ nur für Administratoren)
**Erprobt durch**: — (Bestand am Quelltext von `main` 267e4f2e gelesen; nichts gebaut; die Messung aus Entscheidung 4 ist als Vorschlag für eine Anforderung formuliert)

## Kontext

**Bestand (gelesen, `main` 267e4f2e; höchste Nummern über `main` und alle `karte/*`: ADR-0074, A00122)**

- **Spaltenkopf**: `board-sicht.js` `baueBahn` baut je Spalte `div.bahn-kopf` aus `h2` (Name, Zahl) und dem Knopf „+“ (`bauePlus`, `aria-label` „Neue Aufgabe in <Spalte>“), nur wenn `board.recht !== "eingeladen"`; es gibt kein Menü. „Karte hinzufügen“ ist dieses „+“ (`aufgabe-neu.js`, `oeffne(spalteId)`, ADR-0016 Punkt 8), das Recht steht schon als `board.recht` (`eingeladen | bearbeiten | administrator`) in der Boardsicht, serverseitig `RechteRepository.Darf(…, Boardstufe.Bearbeiten)` in `AufgabeAnlegen`.
- **Menüs im Bestand**: das Popover des Umschalters und das Kontomenü (`board-anlegen.js`, `board-wechsel.js`, `anmeldung.js`) und das Signal-Menü im Aufgabenfenster (`aufgabe-signale.js`: Einstieg `aria-haspopup="menu"`, `aria-expanded`, `aria-controls`, `aria-disabled` statt `disabled`, eigene Tastenbehandlung). **Jedes Menü ist eigens gebaut, es gibt keinen gemeinsamen Baustein.** Geplant sind drei weitere Menüs: Karte (I0057, Rechtsklick, Menütaste, Umschalt+F10, „nur die, die der Benutzer darf“), Zeile der Aufgabenliste (I0131) und dieses.
- **„Archivieren“ heute**: nur für **Boards** (ADR-0069, A00116, I0085, auf `main`, Wege `PUT`/`DELETE /api/boards/{slug}/archivierung`). Für **Aufgaben** gibt es weder Zustand noch Weg: keine Spalte, keine Migration, kein Endpunkt; I0111 „Archivieren und zurückholen“ (D0011, rot, Braucht I0099) legt ihn erst an, ebenso I0064 Mehrfachauswahl (rot, Braucht I0062) und I0036 Sammelanfragen (rot). Kriterium von I0111: eine archivierte Aufgabe „fehlt auf beiden Boards“ ihrer Platzierungen, zurückgeholt liegt sie wieder dort. **I0058 hat nur „Braucht I0050“** — „Alle n Karten archivieren“ ist damit nicht baubar.
- **Spalte verschieben, Spalten einrichten**: gehören I0075 (D0008, rot): Spalten anlegen, umbenennen, ordnen, entfernen mit eigener Seite; „Einrichten“ mit „Allgemein“ steht schon (I0083). Beide Menüeinträge haben bis dahin kein Ziel.
- **„Rückgängig“-Muster**: `archiv.js` (Board archivieren): Hinweis `#hinweis` mit Text und Knopf „Rückgängig“, **ohne Frist**, der Knopf ruft den Gegenweg (`DELETE …/archivierung`), währenddessen `aria-disabled` und „wird zurückgeholt …“, der Zustand liegt nur im Speicher der Sicht.
- **Sperren und Ereignisse**: Karten bewegen sperrt die Boardzeile (`UPDLOCK, ROWLOCK`, ADR-0022), Anlegen liest sie mit `HOLDLOCK` (ADR-0069 Entscheidung 5, am Bau zu prüfen), mehrere Boards aufsteigend nach Id; eine schreibende Aktion ist eine Transaktion, Sammelgrenze 5000 Einträge (X00007, I0036); Historientabellen nur anhängend, Strom nach dem Commit (ADR-0007), `IEreignisverteiler.MeldenAsync`; Fehlerform `{fehler}` an allen Wegen (ADR-0073 auf `karte/34`); Body-Grenze vor dem Puffern (`Jsonanfrage`, `MaxRequestBodySize`).
- **Mengengerüst** (I0061): eine Abschlussspalte mit bis zu 10 000 Karten; die Sicht hält davon nur die erste Seite (50) — „alle“ kann nur der Server auflösen.

**Kräfte**: das Kriterium ist wörtlich „die 4 sind in einer Transaktion archiviert und ‚rückgängig‘ wird angeboten“; ein Menü, das einmal gebaut vier Mal wiederkehrt, soll seine Tastaturführung (Leitplanke Zugänglichkeit) nur einmal tragen; ein Massenweg mit Recht ist eine neue Angriffsfläche (Leitplanke 12, Rechte an der Quelle).

## Optionen

### Entscheidung 1 — Menü-Baustein

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Jedes Menü eigens (Bestand) | kein Umbau | Tastaturvertrag, Fokusrückgabe, Schließwege und 44-px-Ziele viermal und je leicht anders; I0057 und I0131 bauen sie erneut |
| **B** | **Ein Baustein `menue.js`** nach dem WAI-ARIA-Muster „Menüknopf“; Einträge sind Daten, der Baustein kennt keine Rechte. Gewählt | ein Tastaturvertrag, eine Fokusrückgabe, ein Test; Karte, Zeile und Spalte hängen sich nur ein | `aufgabe-signale.js` und die Popover bleiben vorerst bei ihrem eigenen Code (Umbau wäre eigene Arbeit) |
| C | Natives `popover` mit `<menu>` | Browser macht Schließen und Ebene | kein Menü-Tastaturvertrag (Pfeiltasten, Home/End, Fokus auf dem ersten Eintrag), Fokusrückgabe je Browser verschieden — wir müssten ihn trotzdem bauen |

**Festlegung B.** Vertrag: Knopf mit `aria-haspopup="menu"`, `aria-expanded`, `aria-controls`; Liste `role="menu"`, Einträge `role="menuitem"` (`<button>`), Fokus beim Öffnen auf dem ersten **bedienbaren** Eintrag (bei Öffnen per Pfeil ab: ↓ erster, ↑ letzter); ↓ ↑ bewegen zyklisch, Home/End springen, Enter und Leertaste lösen aus, **Escape schließt und gibt den Fokus an den Knopf zurück**, Tab schließt ohne den Fokus zu stehlen, Klick daneben schließt (Fokus bleibt, wo geklickt wurde); nach dem Auslösen schließt das Menü und der Fokus kehrt an den Knopf zurück (die Folge, z. B. ein Dialog, nimmt ihn danach). Deaktivierte Einträge bleiben fokussierbar (`aria-disabled="true"`, Grund per `aria-describedby` und sichtbar), lösen nichts aus. Ziele mindestens 44 px, das Menü passt in 360 px (rechtsbündig am Knopf, höchstens Breite des Fensters minus 16 px). Schnittstelle: `menue.oeffne({ anker, eintraege: [{ id, text, kuerzel?, grund?, aktion }], beiSchliessen })`; ein Menü zugleich; ein zweiter Auslöser (Rechtsklick auf Karte, Menütaste, Umschalt+F10, Langdruck) benutzt dasselbe `oeffne` mit anderem `anker`. Die Einträge berechnet eine **reine Funktion je Menü** (`spaltenMenueEintraege(recht, spalte, position, anzahlSpalten)`), nicht der Baustein.

### Entscheidung 2 — Rechte-Matrix: ausgeblendet oder deaktiviert

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Alles zeigen, ohne Recht deaktiviert | Benutzer sieht, was es gäbe | zeigt Verwaltungsfunktionen, die er nie bekommt; Menü länger; widerspricht I0057 „nur die, die der Benutzer darf“ |
| **B** | **Recht fehlt → Eintrag fehlt; Zustand verbietet → Eintrag deaktiviert mit Grund.** Gewählt | ein Satz für alle Menüs; ein Eingeladener sieht keinen Knopf, ein Bearbeiter nur „Karte hinzufügen“ | ein Benutzer, der ein Recht eben verloren hat, sieht den Eintrag beim nächsten Öffnen nicht mehr ohne Erklärung |
| C | Alles ausblenden | kürzestes Menü | „Spalte nach links“ in der ersten Spalte verschwindet unerklärt |

**Festlegung B.** Das Menü ist Komfort, **nie Schutz**: jeder Weg prüft das Recht am Server (Entscheidung 3).

| Eintrag | Eingeladen | Bearbeiten | Administrator / Superadmin | Zustand, der deaktiviert (mit Grund) |
|---|---|---|---|---|
| Karte hinzufügen | fehlt | bedienbar | bedienbar | — (öffnet den Dialog mit der Spalte, wie „+“) |
| Alle n Karten archivieren | fehlt | fehlt | bedienbar | n = 0 („Die Spalte ist leer“); n über der Grenze aus Entscheidung 4; Anfrage läuft |
| Spalte nach links | fehlt | fehlt | bedienbar | erste Spalte („Schon die erste Spalte“) |
| Spalte nach rechts | fehlt | fehlt | bedienbar | letzte Spalte |
| Spalten einrichten | fehlt | fehlt | bedienbar | — (springt auf die Seite „Einrichten · Spalten“, I0075) |

Knopf des Menüs im Spaltenkopf nur, wenn mindestens ein Eintrag besteht; der Eingeladene sieht den Kopf wie heute. „+“ bleibt als Schnellzugriff neben dem Menüknopf (kein Rückbau, Tastenkürzel `n` und Test aus R00009 bleiben gültig). Das Menü liest `board.recht`, Zahl und Platz der Spalte **beim Öffnen**; ändert eine Meldung das Recht bei offenem Menü (Zweig `sicht.recht !== recht` der Sicht), schließt es mit Fokusrückgabe. Das Superadmin-Recht erscheint in der Sicht als `administrator` (am Bau zu belegen). **Spalte verschieben heißt „nach links“ und „nach rechts“** (kanbanD, F01), nicht Ziehen: tastaturbedienbar und auf dem Handy.

### Entscheidung 3 — „Alle n Karten archivieren“: ein Weg, wer löst die Karten auf

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Die Sicht schickt die Kennungen ihrer geladenen Karten (gemeinsamer Sammelweg von I0064) | ein Weg für Menü und Mehrfachauswahl | die Sicht hält nur 50 von 10 000 Karten: „alle“ wäre falsch; erst alles nachladen wäre 200 Anfragen |
| **B** | **Server löst die Spalte auf**: `POST /api/boards/{slug}/spalten/{id}/archivierung` mit Körper `{ "erwartet": n }`; der dünne Adapter ruft die Operation `SpalteArchivieren`, die unter der Boardsperre die Karten der Spalte liest und an **dieselbe** Sammeloperation `AufgabenArchivieren` gibt, die I0036 und I0064 mit Kennungen füttern. Gewählt | „alle“ ist wahr; eine Transaktion; die Regel für den Zustand sitzt einmal | der Zeitpunkt der Auflösung ist der des Sendens, nicht der des Öffnens (siehe unten) |
| C | Ein Weg `POST /api/aufgaben/archivierung` mit `{ spalte }` statt Kennungen | ein Pfad | vermischt zwei Eingaben in einem Körper; Rechte hängen an Board und Spalte, nicht an der Aufgabe |

**Festlegung B.** Ablauf in einer Transaktion: Benutzer prüfen (aktiv, Sitzung), Boardzeile nach Slug sperren (`UPDLOCK, ROWLOCK`, Muster `SperreBoard`), Sichtbarkeit und Stufe **in** der Sperre lesen, Spalte des Boards prüfen (`SpalteFremd` → 404), die Karten der Spalte lesen, **Zahl mit `erwartet` vergleichen**, Sammeloperation (Zustand der Aufgaben, je Karte ein Ereignis `aufgabe.archiviert` in `AufgabeEreignis`, eine Zeile `spalte.archiviert` in `BoardEreignis` mit Spalte, Zahl und Lauf-Kennung), Commit, Weckruf (Entscheidung 6).

**Welche 4**: die Karten **beim Senden unter der Boardsperre**; ihre Zahl muss `erwartet` entsprechen (die Zahl, die das Menü im Eintrag nannte). Weicht sie ab, antwortet der Weg **409 `spalte.geaendert`** ohne zu schreiben; die Sicht liest die Spalte neu und zeigt „Die Spalte hat sich geändert, jetzt n Karten.“ Damit gilt: **entweder genau die genannte Zahl oder nichts**. Wettlauf: Bewegen und Anlegen laufen über dieselbe Boardzeile und sind vor oder nach dem Archivieren geordnet (eine vorher angelegte Karte zählt mit und löst 409 aus, eine nachher angelegte liegt danach oben in der leeren Spalte); ein Zug, der eine Karte heraus- und eine andere hineinbringt, hält die Zahl und archiviert den Stand beim Senden — benannt, weil „alle Karten der Spalte“ das ohnehin so meint. Antwort `200 { "archiviert": n, "lauf": "<guid>", "aufAnderenBoards": k }`; Wiederholen nach verlorener Antwort ergibt 409 (die Spalte ist leer), nie doppelt archiviert — die Erwartungszahl macht den Weg ohne Schlüssel sicher wiederholbar.

**Rechte**: nur Administrator des Boards und Superadmin, **nur mit Sitzung**; ein Key bekommt 403 `anmeldung.sitzung-erforderlich` (Pflege des Boards durch Menschen, ADR-0064, wie Board archivieren; I0045: Eigentümer `human` braucht dann keine Sonderregel). Reihenfolge der Antworten: 401, 403 Sitzung, 404 (unbekanntes, unsichtbares Board und fremde Spalte gleiche Rümpfe), 403 `recht.fehlt`, 400/409/200. Ungültiges `erwartet` (fehlt, negativ, keine Ganzzahl, über 2^31−1) → 400 ohne Lesen der Datenbank. **Body-Grenze vor dem Puffern: 1 KiB**, Überschreitung 413 `anfrage.zu-gross`, Grenzprobe für Content-Length **und** chunked im Gate.

### Entscheidung 4 — Grenze der Zahl

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | 5000 (Sammelgrenze I0036) | eine Zahl im System | die Abschlussspalte mit 10 000 Karten, der Hauptanlass des Menüeintrags, ließe sich nicht leeren |
| **B** | **Grenze = Mengengerüst der Spalte (10 000), mit Messung vor der Annahme.** Gewählt, Status der Entscheidung `Vorgeschlagen` | der Hauptanlass geht; die Zahl ist die, die der Messbestand von I0061 ohnehin trägt | eine Transaktion mit 10 000 Aufgaben- und Ereigniszeilen hält die Boardzeile; Bewegen und Anlegen warten so lange |
| C | Blöcke zu 1000 in mehreren Transaktionen | kurze Sperren | bricht „in einer Transaktion“; Teilzustand bei Abbruch |

**Festlegung B** mit Rückfall auf C **nur** für Spalten über dem, was die Messung als vertretbare Sperrzeit zeigt (Vorschlag unten). Über der Grenze: Weg 400 `sammel.zu-gross` ohne Lesen; Menüeintrag deaktiviert mit „Mehr als 10 000 Karten“. Lange Transaktionen über der Schwelle (1000 ms) werden mit Dauer protokolliert (I0008).

### Entscheidung 5 — „Rückgängig“

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Die Sicht holt jede archivierte Karte einzeln zurück | nichts Neues am Server | n Anfragen, nicht atomar; bei Abbruch ist die Hälfte zurück; 10 000 Anfragen |
| B | Sammelweg mit der Liste der Kennungen aus der Antwort (`POST /api/aufgaben/zurueckholung`) | atomar, teilt den Weg mit I0064 | Körper bis 400 kB bei 10 000 Karten (eigene Body-Grenze 512 KiB); „genau diese“ liegt beim Client; Karten, die inzwischen anders archiviert wurden, müssen einzeln unterschieden werden |
| **C** | **Lauf-Kennung**: die Antwort nennt `lauf`; `DELETE /api/boards/{slug}/spalten/{id}/archivierung/{lauf}` holt **genau die Aufgaben zurück, deren Zustand noch von diesem Lauf stammt**. Gewählt | kein Körper; „genau die archivierten Karten“ ist am Server wahr, auch wenn eine davon inzwischen von Hand oder von einem anderen Lauf berührt wurde (sie zählt als `unveraendert`) | die Aufgabe trägt eine zusätzliche nullbare Lauf-Kennung (Zustand aus I0111 muss sie vorsehen) |

**Festlegung C.** Der Zustand „archiviert“ trägt `ArchivierungLaufId` (nullbar, `UNIQUEIDENTIFIER`, gefilterter Index auf nicht NULL); `AufgabenArchivieren` setzt sie, jedes Zurückholen (auch das einzelne aus I0111) löscht sie. Rückgängig: eine Transaktion, Boardzeile sperren, Recht wie beim Archivieren (Administrator, Sitzung), **der Lauf muss zu diesem Board gehören** (`BoardEreignis spalte.archiviert` trägt Board und Lauf; sonst 404 mit demselben Rumpf wie unbekannt), alle Aufgaben mit dieser Lauf-Kennung zurück, je Aufgabe `aufgabe.zurueckgeholt`, eine Zeile `spalte.zurueckgeholt`, Antwort `200 { "zurueckgeholt": n, "unveraendert": m }`; **ohne gelesenen Körper**. Die Karten liegen danach auf **denselben Plätzen**, weil Archivieren die Platzierung nicht löscht (Anforderung an I0111, Annahme dieser ADR). **Frist**: keine am Server (Zurückholen ist immer möglich und bleibt in der Historie sichtbar); die Oberfläche zeigt den Hinweis `role="status"` **ohne Zeitablauf** (Muster `archiv.js`, WCAG 2.2.1) bis zu „Rückgängig“, Schließen, einer neuen Meldung desselben Hinweises oder dem Wechsel des Boards; er überlebt das Neuladen nicht (Schwäche, Frage 5). Während der Anfrage `aria-disabled`, „wird zurückgeholt …“, nur ein Auslöser.

### Entscheidung 6 — Live in anderen Sichten

**Festlegung**: nach dem Commit **eine** Strommeldung `spalte.archiviert` (Spalte, Zahl, ohne Karten) bzw. `spalte.zurueckgeholt` über `IEreignisverteiler` an die Sichten dieses Boards (nicht 10 000 Rahmen); jede Sicht liest die betroffene Spalte **neu** (erste Seite und Zahl, Muster „Weckruf, dann nachlesen“, jüngste Lesung gewinnt); die eigene Sicht tut dasselbe nach der Antwort statt auf die Meldung zu warten. Die Meldung ist Teil von I0070 (Strom-Kern aus I0178 vorausgesetzt) und dort um zwei Arten zu ergänzen; ohne Strom bleibt die fremde Sicht bis zum nächsten Lesen alt (Schwäche, wie vor I0070). Liegt eine archivierte Karte auch auf einem **anderen** Board, bekommt dessen Sicht keine Meldung (sie liest erst beim nächsten Öffnen); `aufAnderenBoards` macht das dem Archivierenden sichtbar (Frage 3).

## Entscheidung

1. **Ein Menü-Baustein** `menue.js` mit festem Tastaturvertrag; Einträge sind Daten, eine reine Funktion je Menü berechnet sie (Entscheidung 1).
2. **Recht fehlt → Eintrag fehlt, Zustand verbietet → deaktiviert mit Grund**, Menüknopf nur bei mindestens einem Eintrag; Server prüft immer (Entscheidung 2).
3. **`POST /api/boards/{slug}/spalten/{id}/archivierung` mit `{ erwartet }`**: Server löst die Spalte unter der Boardsperre auf, Zahl muss stimmen (sonst 409 `spalte.geaendert`), eine Transaktion, Ereignis je Karte plus eine Zeile am Board, nur Administrator mit Sitzung, Body-Grenze 1 KiB (Entscheidung 3).
4. **Grenze 10 000 mit Messung**, Rückfall auf Blöcke nur über der gemessenen Grenze (Entscheidung 4).
5. **Rückgängig per Lauf-Kennung** (`DELETE …/archivierung/{lauf}`, ohne Körper), Hinweis ohne Zeitablauf (Entscheidung 5).
6. **Eine Strommeldung je Lauf**, die Sichten lesen die Spalte neu (Entscheidung 6).
7. **Schnitt**: Unterordner `Boards/Spalten/Archivierung/` (`SpalteArchivieren`, `ArchivierungRueckgaengig`; Ausgänge `Archiviert | Unveraendert… | BoardUnbekannt | KeinRecht | ZahlAbweichend | ZuGross`), Adapter in `KanbanE.Web/Boards/`, Oberfläche `menue.js` und `spalten-menue.js` ([A00123](../Architektur/A00123-menue-baustein.md), [A00124](../Architektur/A00124-spaltenkopf-menue.md)). `AufgabenArchivieren` gehört I0111 (Aufgaben-Topic) und wird von hier nur gerufen.

## Konsequenzen

- **Voraussetzungen, die die WBS noch nicht trägt**: I0058 muss `Braucht` um **I0111** (Zustand „Aufgabe archiviert“, Sammeloperation, Lauf-Kennung, Platz bleibt erhalten, `aufgabe.archiviert`/`aufgabe.zurueckgeholt`) und **I0075** (Ziele von „Spalte verschieben“ und „Spalten einrichten“) erweitern oder in drei Features zerfallen (Vorschlag im Bericht); I0111 muss die Lauf-Kennung und das Erhalten der Platzierung in seiner ADR aufnehmen — **Abstimmung vor I0111, nicht danach**.
- **Migration** (Bauzeitpunkt, über alle Zweige prüfen): `Aufgabe.ArchivierungLaufId` (mit dem Zustand aus I0111), `BoardEreignis`-Arten `spalte.archiviert`/`spalte.zurueckgeholt` ohne Alt-/Neuwert.
- **Durchsetzung**: (a) Integrationstest „Spalte mit 4 Karten: Archivieren → 4 Aufgaben archiviert, 4 `aufgabe.archiviert`, 1 `spalte.archiviert`; ein Abbruch in der dritten Karte (Mutant: Fehler nach der zweiten) → 0 archiviert“; (b) „`erwartet` 3 bei 4 Karten → 409, nichts geschrieben“, „gleichzeitiges Anlegen und Archivieren: nie eine Karte ohne Ereignis, nie `archiviert` ≠ Zahl der Ereigniszeilen“ (20 Läufe, Muster `atomar-pruefen-und-schreiben`); (c) Rechtetest je Stufe und Key (Positivkontrolle Administrator → 200), 404-Rümpfe Byte für Byte gleich; (d) Rückgängig: „nach Archivieren und einem Einzel-Zurückholen einer Karte holt Rückgängig 3 zurück und meldet `unveraendert` 1“; derselbe Lauf zweimal → zweites Mal `zurueckgeholt` 0; (e) Menütest (Browser, Treiber in-process): Tastaturvertrag aus Entscheidung 1, Fokusrückgabe, deaktivierter Eintrag fokussierbar, 360 px, Eintragsmatrix je Stufe (Tabelle aus Entscheidung 2 als Testdaten); (f) Grenzprobe Content-Length und chunked am Archivierweg; (g) Messung aus Entscheidung 4.
- **Zukunft erbt**: Karte (I0057), Zeile (I0131) und Mehrfachauswahl (I0064) benutzen `menue.js` und `AufgabenArchivieren`; die Einträge der Spalte kommen mit jedem Ziel (I0075, I0111) dazu, ohne den Baustein zu ändern.
- **Schwächen, bewusst in Kauf genommen**: das Menü zeigt die Zahl vom Öffnen, archiviert wird der Stand beim Senden (409 fängt die Abweichung); eine Transaktion mit bis zu 10 000 Aufgaben hält die Boardzeile (Messung); „Rückgängig“ gibt es nur im Hinweis der Sicht (nach Neuladen nur über das einzelne Zurückholen aus I0111); Boards, auf denen eine archivierte Karte ebenfalls liegt, ändern sich erst beim nächsten Lesen; „+“ und der erste Menüeintrag „Karte hinzufügen“ sind zwei Wege zum Selben.
- **Begriff**: „archiviert“ meint hier die **Aufgabe** (nicht das Board, ADR-0069; nicht die Historie der Vision, Leitplanke 4); der fachspezialist bekommt die Glossarfrage (Bericht).

## Pre-Mortem

1. **Ein Menüeintrag verwirrt, weil „archivieren“ nach „löschen“ klingt** — der Hinweis nennt Zahl und „Rückgängig“; nichts wird gelöscht, die Historie zeigt Wer und Wann.
2. **Der Administrator leert die Abschlussspalte mit 10 000 Karten, das Board steht 3 Sekunden** — Messung vor der Annahme (Entscheidung 4), Rückfall auf Blöcke; die Zeit steht im Protokoll.
3. **Zwei Administratoren archivieren gleichzeitig dieselbe Spalte** — die Boardsperre ordnet; der zweite sieht 409 (Spalte jetzt leer), nie doppelt.
4. **Jemand holt über „Rückgängig“ Karten zurück, die ein anderer bewusst einzeln archiviert hat** — die Lauf-Kennung trennt: nur Karten dieses Laufs kommen zurück.
5. **Die Menüeinträge zeigen Rechte, die inzwischen entzogen sind** — der Server antwortet 403, die Sicht liest neu und schließt das Menü; Rechtewechsel bei offenem Menü schließt es.
6. **Ein Skript (Key) ruft den Archivierweg** — 403 an der Sitzungsprüfung vor jeder Wirkung; Probe im Gate.
7. **Eine archivierte Karte lag auch auf einem anderen Board und verschwindet dort unerwartet** — `aufAnderenBoards` im Hinweis; Frage 3 an den PO.
8. **Das Menü ist ohne Maus unbedienbar** — der Tastaturvertrag ist Testdaten (Entscheidung 1), nicht Absicht; ux-reviewer prüft Tastatur und Fokusrückgabe am gezeichneten Zustand.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. Wer darf „Alle n Karten archivieren“? Empfehlung: nur Administrator des Boards und Superadmin, nur mit Sitzung (nicht Bearbeiter: ein Klick wirkt auf bis zu 10 000 Karten, auch anderer Personen).
2. Rückfrage vor dem Archivieren? Empfehlung: keine; das Kriterium nennt „Wählen, dann archiviert, ‚rückgängig‘ wird angeboten“, und Rückgängig ist die Absicherung.
3. Liegt eine Karte auch auf einem anderen Board: archiviert sie dort ebenfalls (Kriterium von I0111) und der Hinweis nennt „davon k auch auf anderen Boards“? Empfehlung: ja, so; die Alternative „nur von diesem Board nehmen“ ist „Von Board nehmen“ (I0131) und gehört nicht in dieses Menü.
4. Obergrenze 10 000 Karten je Archivieren, mit Messung vor der Annahme? Empfehlung: ja; ein Zielwert für die Sperrzeit folgt aus der Messung, nicht aus einer geratenen Zahl.
5. „Rückgängig“ nur im Hinweis, nach Neuladen weg? Empfehlung: ja für I0058; der Weg danach ist das Zurückholen je Aufgabe (I0111).
6. „Spalte nach links“ und „Spalte nach rechts“ statt „Spalte verschieben“ (kanbanD, F01)? Empfehlung: ja, tastatur- und handytauglich; Ziehen von Spalten nicht.
7. Abschlusswechsel beim Verschieben aus dem Menü: Hinweis danach (Empfehlung; umkehrbar) oder Rückfrage davor wie auf der Seite „Einrichten · Spalten“? Ohne Antwort gilt die Empfehlung. (Karte #271)

## Ergänzung Karte #271 (I0243) — „Spalte nach links/rechts“ und „Spalten einrichten“ im Menü

**Datum**: 2026-12-11 · **Stand**: Entscheidungen 1 und 2 gelten, hier nur ausgeführt; keine neue tragende Entscheidung (kein neuer Server-Weg, Matrix und Ordnungsweg sind entschieden), darum keine eigene ADR. Bestand am Quelltext von `karte/271` (= `main` mit #75) gelesen, nichts gebaut.

**Bestand, der trägt**: `PUT /api/boards/{slug}/spalten/{id}/stelle` mit `{index}` (ADR-0078 Entscheidung 3), Seite `#/board/<slug>/spalten` (`board-spalten.js`, `kanbanE.boardSpalten.istRoute`), Weckruf `spalte.geordnet` → `liesSpaltenstrukturNach` in `board-sicht.js` (schließt das Menü ohne Fokus, zeichnet **alle** Bahnen neu), Superadmin erscheint in der Sicht als `administrator` (belegt am Kommentar `board-sicht.js` bei `zeigeRechteeintrag`, `Stufenregel`).

1. **Matrix** (Entscheidung 2 unverändert): Bearbeiter und Eingeladener sehen weder „nach links“, „nach rechts“ noch „Spalten einrichten“ (Bearbeiter: nur „Karte hinzufügen“, Eingeladener: kein Knopf); Administrator und Superadmin sehen sie. Reihenfolge im Menü: Karte hinzufügen, (Alle n Karten archivieren, I0242), Spalte nach links, Spalte nach rechts, Spalten einrichten. Deaktiviert mit Grund: erste Spalte → „Spalte nach links“, Grund **„Schon die erste Spalte“**; letzte → „Spalte nach rechts“, Grund **„Schon die letzte Spalte“**; Board mit einer Spalte → beide; solange eine Ordnungsanfrage dieser Sicht läuft → beide, Grund **„Eine Änderung läuft“**. „Spalten einrichten“ hat keinen Zustand, der verbietet.
2. **Ziel aus der Sicht**: `spaltenMenueEintraege(recht, spalte, position, anzahlSpalten, laeuft)` rechnet beim Öffnen; die Aktion sendet `index = position ∓ 1` aus `sicht.spalten` **beim Klick** (Index zählt ohne die bewegte, 0-basiert, ADR-0078). Ein Weckruf, der die Folge ändert, schließt das Menü schon (`liesSpaltenstrukturNach`), die gezeigte Folge ist also die gesendete; die Lücke bis zum Weckruf bleibt die in ADR-0078 Schwäche 2 bewusst hingenommene (kein Datenverlust, Weckruf korrigiert).
3. **Antworten**: 200 → Sicht liest nach (jüngste Lesung gewinnt), Ansage „<Name> an Stelle n von m“ (wie die Seite); 401 → Anmeldeseite; 403 `recht.fehlt` → Meldung „Dazu fehlt das Recht.“, Sicht neu lesen (Recht kann sich geändert haben); 404 `spalte.nicht-gefunden` → „Die Spalte gibt es nicht mehr. Die Sicht wurde aktualisiert.“ und neu lesen; 404 `board.nicht-gefunden` → bestehender Weg `zeigeZugriffVerloren`; Netz, Zeitüberschreitung, 5xx → „Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem erfolgt sein; die Sicht wird neu gelesen.“ (kein selbsttätiges Wiederholen: dieselbe Stelle noch einmal ist 200 ohne Schreiben, die Wiederholung durch den Menschen ist ungefährlich). Fehler stehen in `role="alert"` der Sicht, nie nur als Farbe; Namen nur per `textContent` (X00013).
4. **Fokus** (Lücke im Bestand): das Menü gibt den Fokus vor der Aktion an den Menüknopf zurück, die Neuzeichnung ersetzt ihn — der Fokus fiele auf `body`. Regel: `liesSpaltenstrukturNach` merkt vor dem Ersetzen die Spalten-Id des fokussierten Menüknopfs (oder des Ankers eines offenen Menüs) und stellt den Fokus danach auf den Menüknopf **derselben Spalte** (Fallback: Titel des Boards, wenn die Spalte fehlt). Das gilt für eigene und fremde Änderungen. Die Ansage steht im bestehenden `role="status"` der Sicht und ersetzt „Die Spalten wurden geändert.“ für die eigene Handlung (ein Weckruf, der nur die eigene Handlung spiegelt, überschreibt sie nicht).
5. **Abschlussspalte** (ADR-0078 Entscheidung 7, Frage 4): wechselt sie durch das Verschieben (letzte Spalte nach links oder vorletzte nach rechts), wird **nicht gesperrt und nicht vorab gefragt**, sondern danach gesagt — sichtbarer Hinweis an der Sicht und in der Ansage: „Abschlussspalte ist jetzt „<Name>“.“ Grund: umkehrbar durch ein Zurückverschieben, kein Datenverlust, der Wechsel ist gerade der Zweck des Zuges auf kurzen Boards; die Seite fragt vorab, weil dort das Ordnen mehrere Schritte hat. Frage 7 an den PO.
6. **„Spalten einrichten“**: setzt `window.location.hash = "#/board/" + encodeURIComponent(slug) + "/spalten"` (kein eigener Weg; die Sicht folgt der Adresse, Fokus landet auf der Überschrift der Seite, „Zurück zum Board“ und die Browser-Rückwärtstaste führen zurück). Das Menü schließt vorher mit Fokusrückgabe wie bei jedem Eintrag.
7. **360 px**: die fünf Einträge je mindestens 44 px hoch (Touch 48), Menü ganz im Fenster (Entscheidung 1, B1154); Grund unter dem deaktivierten Eintrag bricht um, kein waagerechtes Scrollen; Menü höchstens 5 Einträge + Gründe, bei kleiner Fensterhöhe scrollt die Liste im Menü.
8. **Angriffsfläche**: **keine Angriffsmatrix nötig** — kein neuer Server-Weg, kein neues Eingabefeld; der Weg `PUT …/stelle` hat seine Matrix in ADR-0078 (nur Administrator oder Superadmin, nur Sitzung, 403 an der Zugangsgrenze). Das Menü bleibt Komfort, nie Schutz (Entscheidung 2); neue Oberfläche trägt nur `textContent` und eine feste Adresse.

**Durchsetzung**: (a) reine Funktion `spaltenMenueEintraege`: je Stufe (eingeladen → leer; bearbeiten → [Karte hinzufügen]; administrator → fünf bzw. vier Einträge) und je Position (erste, mittlere, letzte, einzige, läuft) als Testtabelle mit Positivkontrolle; (b) Browser: Administratorin wählt in „In Arbeit“ (Offen, In Arbeit, Erledigt) „Spalte nach links“ → Folge In Arbeit, Offen, Erledigt, **Fokus am Menüknopf von „In Arbeit“**, Ansage „In Arbeit an Stelle 1 von 3“, ein zweites Fenster von `tk` zeigt dieselbe Folge ohne Neuladen; erste Spalte: Eintrag `aria-disabled`, Grund per `aria-describedby`, Enter löst nichts aus (Zähler 0, Positivkontrolle „nach rechts“ 1); „Erledigt nach links“ nennt „Abschlussspalte ist jetzt „Erledigt“ → „In Arbeit““; „Spalten einrichten“ → Adresse `…/spalten`, Fokus auf der Überschrift; `tk` sieht keinen der drei Einträge, `jb` keinen Knopf; 403 (Recht zwischen Öffnen und Wählen entzogen) und 404 (Spalte inzwischen entfernt) zeigen ihre Meldung und lesen neu; 360 px; (c) der bestehende Test „Administratorin → nur Karte hinzufügen“ (`SpaltenmenueImBrowserTests`) wird ersetzt, nicht ergänzt; `ZeigtNurKarteHinzufuegenAsync` bleibt für `tk`.

**Schwäche, bewusst hingenommen**: auf einem Board mit zwei Spalten wechselt jeder Zug die Abschlussspalte (Hinweis jedes Mal); wer vom Menü aus mehrere Schritte ordnen will, nimmt „Spalten einrichten“.

## Quellen / Bezüge

- `Source/KanbanE.Web/wwwroot/board-sicht.js` (`baueBahn`, `bauePlus`, `baueKopf`, `darfAnlegen`), `aufgabe-neu.js:40`, `aufgabe-signale.js:257–300` (Menüeinstieg), `archiv.js:175–215` (Rückgängig), `board-anlegen.js` (Popover)
- `Source/KanbanE.BL/Boards/Rechte/Boardstufe.cs`, `Boards/Bewegen/KarteBewegen.cs:42`, `Aufgaben/AufgabeAnlegen.cs:40`, `Aufgaben/Bearbeitungsrecht.cs`, `Source/KanbanE.Web/Jsonanfrage.cs:122` (Body-Grenze)
- WBS `Dokumentation/Planung/kanbane.md` I0058, I0111, I0064, I0036, I0057, I0131, I0075, I0045, I0061, I0070; `Dokumentation/Vorgaenger/kanband/offene-fragen.md` F01; Vorlage kanbanD `web/menue.js:48 spaltenMenue` (H114)
- [ADR-0069](0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md), ADR-0022, ADR-0016, ADR-0007, ADR-0064, ADR-0073 (`karte/34`)
- Modell: [A00123](../Architektur/A00123-menue-baustein.md), [A00124](../Architektur/A00124-spaltenkopf-menue.md), [A00030](../Architektur/A00030-board-sicht-der-oberflaeche.md), [A00116](../Architektur/A00116-board-archivieren.md), [A00055](../Architektur/A00055-karte-bewegen.md), [A00015](../Architektur/A00015-rechte.md), X00002, X00007
