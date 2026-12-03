---
id: R00013
status: Neu
datum: 2026-11-29
---

# R00013: Board wechseln

## Beschreibung

Ein angemeldeter Benutzer wechselt über den Umschalter in der Kopfzeile das Board. Beim Öffnen zeigt der Umschalter die zuletzt benutzten Boards. Alle übrigen Boards, die der Benutzer sehen darf, findet er über die Suche nach Titel oder Adresse, auch wenn er sie nie geöffnet hat. Ein Board ohne Recht erscheint nie, weder in der Liste noch in der Suche, und keine Antwort verrät, dass es existiert. Bedienen lässt sich der Umschalter ganz mit der Tastatur: tippen, ↓, Enter.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Rechte je Board, nur Sichtbares), Zielbild 7 (flüssig bei 1000 Boards, vollständig per Tastatur, barrierefrei), Leitplanken 3 (Oberfläche nur über die API), 8 und 12 (Mengengerüst 1000 Boards, Suche unter 1 s, API p95 unter 300 ms), 11 (keine Eingaben im Protokoll).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Zuletzt benutztes Board](../Dokumentation/Domaenenwissen/D00020-zuletzt-benutztes-board.md) (liegt auf `karte/50`, löst nach deren Merge auf)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

## User Stories

Als Mitarbeiter `mi`, der zwischen mehreren Boards einer Instanz mit vielen Boards wechselt,
möchte ich im Umschalter meine zuletzt benutzten Boards sehen und jedes andere Board, das ich sehen darf, über die Suche finden,
damit ich mit wenigen Tasten auf das richtige Board komme, ohne Adressen zu kennen und ohne fremde Boards zu Gesicht zu bekommen.

### US-1

**Beim Öffnen stehen die zuletzt benutzten**

- **Gegeben** ich habe als `mi` nacheinander „Entwicklung“, „Gentest“ und „Planung Entwicklung“ angelegt und dabei jedes geöffnet
- **Wenn** ich den Umschalter in der Kopfzeile öffne
- **Dann** steht der Fokus im Suchfeld, und die Liste zeigt „Planung Entwicklung“, „Gentest“, „Entwicklung“ in dieser Reihenfolge

### US-2

**Tippen, Pfeil, Enter**

- **Gegeben** dieselben drei Boards
- **Wenn** ich im Umschalter „ent“ tippe, ↓ und Enter drücke
- **Dann** stehen vorher die Treffer „Entwicklung“, „Gentest“, „Planung Entwicklung“ in dieser Reihenfolge, und danach endet die Adresse auf `#/board/gentest`, und „Gentest“ ist geöffnet

### US-3

**Fremde Boards bleiben verborgen**

- **Gegeben** `jb` hat das Board „Personal“ angelegt, und ich bin `mi` ohne Recht darauf
- **Wenn** ich im Umschalter „Personal“ und danach „personal“ suche
- **Dann** lese ich beide Male „Keine Treffer“, und nichts verrät mir, dass es „Personal“ gibt

### US-4

**Wer noch nichts benutzt hat, sucht**

- **Gegeben** ich bin der Superadmin und habe noch kein Board geöffnet, `mi` hat seine drei Boards und `jb` „Personal“ angelegt
- **Wenn** ich den Umschalter öffne
- **Dann** steht nur der Hinweis „Noch kein Board benutzt. Suche nach einem Namen.“; tippe ich „pers“, finde ich „Personal“, obwohl ich es nie geöffnet habe

### US-5

**Die Suche scheitert ehrlich**

- **Gegeben** ich habe als `mi` den Umschalter geöffnet, und das Programm wird danach beendet
- **Wenn** ich „ent“ tippe
- **Dann** lese ich „Suche fehlgeschlagen“ mit „Erneut versuchen“, der Fokus bleibt im Suchfeld; nach dem Neustart des Programms zeigt „Erneut versuchen“ die drei Treffer

### US-6

**Ein Client sucht über die API**

- **Gegeben** ein Client mit der Sitzung von `mi`, seine drei Boards und „Personal“ von `jb`
- **Wenn** er `GET /api/boards?q=ent` und danach `GET /api/boards?q=Personal` sendet
- **Dann** antwortet kanbanE beide Male 200, zuerst mit `entwicklung`, `gentest`, `planung-entwicklung` in dieser Reihenfolge und `weiter` falsch, danach mit `{"boards":[],"weiter":false}`

## Funktionale Anforderungen

- Beim Öffnen zeigt der Umschalter bis zu 10 zuletzt benutzte Boards, das jüngste zuerst. Gibt es mehr, steht der Hinweis „Weitere über die Suche“. Es wird nicht geblättert.
- Hat der Benutzer noch kein sichtbares Board benutzt, steht der Hinweis „Noch kein Board benutzt. Suche nach einem Namen.“. Die Liste wird nicht mit anderen Boards aufgefüllt (PO #51).
- Die Suche findet jedes sichtbare Board, dessen Titel oder Adresse den Suchtext als Teilwort enthält. Groß- und Kleinschreibung und Akzente sind dabei unerheblich, `%`, `_` und `[` sind gewöhnliche Zeichen, und innere Leerzeichen werden nicht zusammengefasst (PO #51).
- Der Suchtext wird an beiden Rändern gekürzt und ist 1–100 Unicode-Codepunkte lang (ab R00068: 1–100 UTF-16-Einheiten wie das Eingabefeld, ohne Steuerzeichen im Inneren; ADR-0053). Ein leerer Suchtext ist keine Suche: dann gilt wieder die Liste der zuletzt benutzten.
- Zuerst kommen Treffer, deren Titel oder Adresse mit dem Suchtext beginnt, danach die übrigen, jeweils nach Titel. Die Treffer kommen in Seiten zu 20 mit „Weitere Treffer“, eine Gesamtzahl gibt es nicht (PO #51: 10 und 20 als Anfangswerte).
- Unter der Liste nennt eine Statusregion die Zahl der gezeigten Treffer („20 Treffer angezeigt“, bei einem „1 Treffer angezeigt“), nie eine Gesamtzahl.
- Die API bietet die Suche als Parameter `q` an der Sammlung `GET /api/boards` an, mit derselben Antwortform wie die zuletzt benutzten (`{boards: [{slug, titel}], weiter}`). `q` zusammen mit `sortierung` ist 400, ebenso ein Suchtext über 100 Codepunkte. Ab R00067/R00068 (ADR-0053): `sortierung` mit einem nach dem Kürzen leeren `q` gilt wie ohne `q` (200); ein zweimal gesendetes `q`, ein Steuerzeichen im Inneren und mehr als 100 UTF-16-Einheiten sind 400 `lesen.suche-ungueltig`; ein ungültiges `q` wird vor `sortierung` und `seite` gemeldet.
- Wählen öffnet das Board unter `#/board/<slug>`. Ist es das schon geöffnete, schließt der Umschalter, und der Fokus geht an den Umschalter zurück.
- Beim Öffnen steht der Fokus im Suchfeld und bleibt dort, bis der Benutzer ihn mit Tab auf „Weitere Treffer“, „Erneut versuchen“ oder „Board anlegen“ bewegt; eine Antwort bewegt ihn nie, außer dass er beim Verschwinden des gedrückten Knopfes ins Suchfeld zurückkehrt. Pfeile bewegen nur die aktive Option, nach jedem Zeichnen ist die erste aktiv. Eine späte Antwort öffnet nichts und setzt keinen Fokus.
- Eine Hervorhebung des Treffers im Titel gibt es nicht, weil ein Treffer allein über die Adresse zustande kommen kann (PO #51).

## Nicht-funktionale Anforderungen

- Sicherheit: Ein Board ohne Recht erscheint nie. Die Antwort auf einen Suchtext, der nur Unsichtbares trifft, ist Byte für Byte dieselbe wie auf einen Suchtext ohne Treffer. Es gibt keinen Zähler, der Unsichtbares mitzählt. Der Suchtext geht nur als Parameter in die Abfrage (ADR-0021 Punkt 1).
- Sicherheit: Titel erscheinen in der Oberfläche nur als Text, nie als HTML.
- Protokoll: Der Suchtext steht nie im Protokoll, auch nicht bei einer Abweisung; die Zeile `boards.gelesen` nennt nur seine Länge `suche_laenge`.
- Leistung: Je Aufruf liefert die Datenbank höchstens `proSeite` + 1 Zeilen. Die Arbeit der Abfrage hängt an den sichtbaren Boards, nicht an der Gesamtzahl (ADR-0021 Punkt 2). Leitplanke 12 gilt: Suche unter 1 s in der Oberfläche, API p95 unter 300 ms auf dem Messbestand. Das ist eine grobe Schranke, kein Gate. Gemessen hat der architekt 7 ms p95 in der Datenbank für den Superadmin bei 1000 Boards.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. `mi` und `jb` sind angemeldete Benutzer ohne Superadmin-Recht. Der Bestand „1000 Boards, `mi` sieht 40“ entsteht über die Testumgebung, weil Rechte an fremden Boards erst I0087 vergibt (WBS, Offene Fragen). Dasselbe gilt für Nutzungen zu gestellten Zeitpunkten.

### Zuletzt benutzt

- [ ] Gegeben `mi` hat 12 seiner sichtbaren Boards benutzt, zuletzt „Planung“, wenn er den Umschalter öffnet, dann steht der Fokus im Suchfeld, und die Liste zeigt 10 Boards, „Planung“ zuerst, mit dem Hinweis „Weitere über die Suche“ (12 > 10). Hat er noch keines benutzt, sieht aber 3 Boards, steht nur der Hinweis „Noch kein Board benutzt. Suche nach einem Namen.“ und kein Board. (Browser-E2E: Darstellung des Popovers)

### Suche

- [ ] Gegeben `mi` sieht „Entwicklung“, „Gentest“ und „Planung Entwicklung“ und kein anderes Board mit „ent“ und hat keines davon benutzt, wenn er „ent“ sucht, dann kommen genau diese drei in der Reihenfolge „Entwicklung“ (Anfangstreffer), „Gentest“, „Planung Entwicklung“ (nach Titel). (Integrationstest gegen den Interactor `BoardsSuchen`)
- [ ] Gegeben 21 sichtbare Treffer für „ent“, wenn je Seite 20 verlangt werden, dann trägt Seite 1 20 Boards mit `weiter` wahr und Seite 2 1 Board mit `weiter` falsch (20 + 1 = 21). Bei genau 20 Treffern trägt Seite 1 alle 20 mit `weiter` falsch. Kein Aufruf lässt die Datenbank mehr als 21 Zeilen liefern. (Integrationstest gegen SQL Server mit Zeilenzähler)
- [ ] Gegeben die sichtbaren Boards „Käse & Öl“ (Adresse `kaese-oel`), „Straße“, „Cœur“, „100% Ziel“ und „[neu] Plan“, wenn `mi` sucht, dann finden „kase“, „KÄSE“ und „kaese“ „Käse & Öl“, „strasse“ und „ss“ finden „Straße“, „oe“ findet „Cœur“ und über die Adresse „Käse & Öl“, „%“ findet nur „100% Ziel“, „[“ nur „[neu] Plan“, und „ ent “ sucht wie „ent“. Ein Suchtext nur aus Leerzeichen liefert die zuletzt benutzten. (Integrationstest, Gitter als Tabelle)
- [ ] Gegeben `mi`, wenn ein Client mit 100 Codepunkten (auch 100 × „🚀“) sucht, dann ist die Antwort 200. Mit 101 Codepunkten ist sie 400 `{"fehler": "lesen.suche-ungueltig"}`, mit `q` und `sortierung` zusammen 400 `{"fehler": "lesen.sortierung-mit-suche"}`, und ohne Sitzung ist sie 401. (Unit für die Regel; Akzeptanztest über den API-Treiber)

### Nur Sichtbares

- [ ] Gegeben 1000 Boards, von denen `mi` 40 sieht, wenn er nach jedem Titel und jeder Adresse der 960 anderen sucht, dann ist jede Antwort Byte für Byte `{"boards":[],"weiter":false}`, wie für den Suchtext „xyz-gibtsnicht“. Derselbe Suchtext findet das Board für den Superadmin ohne Rechtezeile und für einen Benutzer mit Stufe „eingeladen“ darauf. (Akzeptanztest über den API-Treiber, Abtastung aller 1920 Suchtexte, Positivkontrolle)
- [ ] Gegeben `mi` hat je ein Board „Probe …“ mit Stufe eingeladen, bearbeiten und Administrator, ein gelöschtes „Probe …“ mit Stufe Administrator und ein „Probe …“ ohne Recht und hat alle fünf benutzt, wenn er die zuletzt benutzten liest und nach „Probe“ sucht, dann liefern beide Wege dieselben drei Boards. Der Superadmin findet mit „Probe“ vier (5 − 1 gelöschtes). (Integrationstest gegen SQL Server)
- [ ] Gegeben `mi`, wenn er „Zitronenfalter7“ sucht und danach einen Suchtext mit 101 Codepunkten schickt, der „Zitronenfalter7“ enthält, dann steht „Zitronenfalter7“ weder in der Konsole noch in der Protokolldatei. Die Zeile `boards.gelesen` trägt `suche_laenge` 15. (Akzeptanztest mit gelesenem Protokoll)

### Bedienung

- [ ] Gegeben `mi` sieht „Entwicklung“, „Gentest“ und „Planung Entwicklung“, wenn er den Umschalter öffnet, „ent“ tippt, ↓ und Enter drückt, dann ist die Adresse `#/board/gentest`. „ent“ und Enter öffnet `#/board/entwicklung`, und ↑ auf der ersten Option bleibt auf ihr. Ein Board mit dem Titel `<b>x</b>` steht als Text in der Liste. Wählt er das schon geöffnete Board, schließt der Umschalter, die Adresse bleibt, und der Fokus steht am Umschalter. (Browser-E2E: Tastatur und DOM-Sicherheit)
- [ ] Gegeben die Antwort auf „e“ kommt nach der auf „en“, dann zeigt die Liste die Treffer zu „en“. Für jeden Ausgang (Treffer, keine Treffer, 5xx, Netzabbruch, späte Antwort einer älteren Suche, Antwort nach dem Schließen), jeden Schließweg (Tab, Klick daneben, Kontoknopf, Escape, Enter auf einer Option, Klick auf eine Option) und für `mi` wie den Superadmin gilt: Solange der Umschalter offen ist und der Benutzer den Fokus nicht selbst mit Tab bewegt hat, steht der Fokus im Suchfeld. Eine Antwort nach dem Schließen öffnet nichts und setzt keinen Fokus. Das wieder geöffnete Popover zeigt das Suchfeld sichtbar und anklickbar. Ohne Treffer sagt die Liste „Keine Treffer“. Bei 5xx und Netzabbruch steht „Suche fehlgeschlagen“ mit „Erneut versuchen“, und das zeigt bei der nächsten 200 die Treffer. Eine 401 führt zur Anmeldeseite. (Browser-E2E, Kreuzprodukt aus Aufzählungen mit verzögert antwortendem Server)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0021 und ADR-0015:

- Topic `Boards`: `Source/KanbanE.BL/Boards/Suche/` mit `BoardsSuchen` und dem Lese-Repository der Suche (A00053). Die Leseformprüfung in `Boards/Ansicht/` bekommt die Suchform (A00028), `Boards/Rechte/Sichtbarkeitsfilter` die Quelle neben dem Prädikat (A00015).
- Keine Migration, kein neuer Index.
- Host: `Source/KanbanE.Web/Boards/Boardleseendpunkt.cs` (Parameter `q`, Protokollfeld `suche_laenge`).
- Oberfläche: `Source/KanbanE.Web/wwwroot/board-wechsel.js` (neu, A00054) und `board-anlegen.js` als Besitzer des Popovers.
- Tests: `Source/KanbanE.BL.Tests/Boards/` (Suchform), `Source/KanbanE.BL.IntegrationTests/Boards/` (Quelle, Suche, Gitter, Zeilenzähler, Bestand 1000) und `Source/KanbanE.AcceptanceTests/` (Testfälle „Board wechseln“, API- und Browser-Treiber).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0171–B0181). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Öffnen** (B0176, B0177): Der Besitzer des Popovers meldet das Öffnen. Die Liste lädt `GET /api/boards?sortierung=zuletzt&proSeite=10` und zeigt die zuletzt benutzten bzw. den Hinweis. Der Fokus geht ins Suchfeld.
2. **Suchen** (B0178): Der Suchtext wird gekürzt; leer heißt zurück zu 1. Sonst bekommt die Anfrage `GET /api/boards?q=<text>&proSeite=20[&seite=n]` eine Laufnummer, und gezeichnet wird nur, wenn sie die jüngste ist und das Popover seit der Anfrage nicht geschlossen wurde.
   - 2.1 Server: `SichtbareBoardsLesen` → `BoardsSuchen` (B0174) → Suchform prüfen (B0171): ungültig ergibt 400 ohne Datenbankzugriff
   - 2.2 Lesen (B0173) aus der Quelle der Sichtbarkeit (B0172), `CHARINDEX` mit `Latin1_General_100_CI_AI_SC` auf Titel und Slug, `OFFSET … FETCH proSeite + 1`
   - 2.3 Endpunkt (B0175): 200 `{boards, weiter}` bzw. 400 `{fehler}`, Zeile `boards.gelesen` mit `suche_laenge`
3. **Wählen** (B0179): Pfeile bewegen die aktive Option (`aria-activedescendant`). Enter oder Klick setzt `#/board/<slug>` nach der Slug-Prüfung. Bei demselben Board schließt das Popover mit Fokus am Umschalter.
4. **Schließen** (B0176): Alle Schließwege laufen beim Besitzer zusammen; Schließen erhöht die Laufnummer.
5. **Akzeptanztest** (B0180, B0181): Bestand 1000 Boards über die Testumgebung, Testsprache „Board wechseln“, Kreuzprodukt aus Aufzählungen.

Artboard: `Dokumentation/Wireframes/D0007.dc.html` (Dialog D0007 Board). Für diesen Slice gelten die Zustände des Umschalters: zuletzt benutzt, Suche mit Treffern, keine Treffer, lädt, Fehler, leer mit Hinweis, je hell, dunkel und 360 px. Der gestalter zeichnet sie vor dem Bau (Zeichenauftrag der Karte #51). Das Anlegen aus R00006 bleibt in derselben Fläche.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** der Sammlungsweg `GET /api/boards` in `Boardleseendpunkt`; das Popover in `board-anlegen.js`.

- `Suchform` (DTO, immutable): Suchtext (gekürzt), Seite, ProSeite.
- `Leseformpruefung.PruefeBoardauswahl` (Operation, pur, erweitert): Rohwerte mit `q` → `Suchform` | `Boardauswahlform` | `LeseformUngueltig` (neue Gründe `Suche`, `SortierungMitSuche`).
- `Sichtbarkeitsfilter` (Operation, erweitert): neben `BoardBIstSichtbar` die Quelle sichtbarer Boards für Benutzer und Superadmin.
- `BoardsuchRepository` (Operation, Ressourcenzugriff): `Trefferseite SucheAsync(AngemeldeterBenutzer benutzer, Suchform form, CancellationToken ct)`
- `Trefferseite` (DTO, immutable): Zeilen (Slug, Titel), HatWeitere, GelieferteZeilen.
- `BoardsSuchen` (Integration, Interactor der Interaction): `Boardauswahlergebnis AusfuehrenAsync(AngemeldeterBenutzer benutzer, Suchform form, CancellationToken ct)`.
- `board-wechsel.js` (Oberfläche): Combobox, Laufnummer, Liste; meldet sich beim Besitzer des Popovers an.

### Änderungen an bestehenden Klassen

- `SichtbareBoardsLesen` (karte/50): verzweigt bei `Suchform` an `BoardsSuchen`.
- `Leseformgrund`: `Suche`, `SortierungMitSuche`.
- `Boardleseendpunkt`: liest `q`, Protokollfeld `suche_laenge`, Gründe der 400.
- `board-anlegen.js`: wird Besitzer aller Schließwege mit Rückrufen für Öffnen und Schließen; „Board anlegen“ steht hinter der Liste.
- Testsprache und Treiber (B0090, B0100): Bestand 1000 Boards, Suche über API und Browser.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. I0051 ist kein Hot Path. Der Browser kommt nur für Browser-Eigenes zum Einsatz: Tastatur, Fokus, späte Antworten und Text statt HTML.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Leseformpruefung` mit `q`: Kürzung, 100/101 Codepunkte, Emoji, nur Leerzeichen, `q` mit `sortierung`.

**Integration:** Äquivalenz von Quelle und Prädikat, Kollationsgitter, Reihenfolge, Seiten und Zeilenzähler, die 960 Unsichtbaren gegen SQL Server auf eigener Test-Datenbank.
**E2E:** Der API-Treiber prüft Antwortform, 400-Gründe, 401, Byte-Gleichheit und Protokoll. Der Browser-Treiber prüft das Popover beim Öffnen, Tastatur, Wahl und das Kreuzprodukt Ausgang × Schließweg × Rolle mit verzögertem Server.

## Abhängigkeiten

- Abhängig von: R00007 Board ansehen (I0050, rot, im Bau auf `karte/50`): Sammlung `GET /api/boards`, `BoardNutzung`, `Sichtbarkeitsfilter`, Adressrouter. R00006 Board anlegen (I0049): Umschalter und Popover. R00010 Protokoll schreiben (I0006): Protokoll lesen in der Testumgebung. ADR-0021, ADR-0015, ADR-0017, A00053, A00054, A00015.
- Blockiert: keine Interaction mit `Braucht` I0051. Mittelbar betroffen sind I0085 Board archivieren (ergänzt „nicht archiviert“ an beiden Listenabfragen), I0083 Board umbenennen und I0161 Kürzel `b`.

## Offene Fragen

- Keine blockierenden. Es gelten die Entscheidungen des product-owner (Karte #51) und die Empfehlungen des planers (WBS „Offene Fragen“):
  - Ohne benutzte Boards gibt es einen Hinweis und keine Auffüllung. Die Seitengrößen 10 und 20 sind Anfangswerte, doppelte Leerzeichen werden nicht normalisiert, und `<mark>` gibt es nicht (PO #51).
  - Der große Bestand entsteht bis I0087 nur über die Testumgebung (planer).
  - Für den Zeitkanal gibt es kein Kriterium mit Wanduhr. Die gleiche leere Antwort und die Zeilengrenze werden abgenommen, die Zeit steht nur unter den nicht-funktionalen Anforderungen (planer).
  - Wortlaute „Weitere über die Suche“, „Keine Treffer“, „Suche fehlgeschlagen“ stammen aus ADR-0021; der gestalter darf sie im Artboard schärfen.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute erreicht `mi` ein zweites Board nur über die Adresse, und bei 1000 Boards hilft keine vollständige Liste. Der Umschalter zeigt deshalb zuerst die wenigen, an denen er wirklich arbeitet. Für alle übrigen gibt es eine Suche nach einem Wortteil, die mit Umlauten, Groß- und Kleinschreibung und Sonderzeichen so findet, wie ein Mensch tippt. Die Abfrage beginnt bei den Boards, die er sehen darf, nicht bei allen. Darum taucht kein fremdes Board auf, und weder Antwort, Zahl noch Arbeit der Datenbank verraten eines. Weil der Fokus im Suchfeld bleibt und nur die jüngste Antwort zeichnet, reichen „tippen, ↓, Enter“, auch wenn Antworten spät oder in falscher Reihenfolge kommen.

## Missing-Docs

- Die W3C WAI-ARIA Authoring Practices, „Editable Combobox With List Autocomplete“, sind in ADR-0021 nur aus dem Gedächtnis genannt. Die ux-Rollen prüfen gegen die Fassung vom Tag des Baus.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Optionen stehen in ADR-0021):
- Zuletzt benutzte und Suche als zwei Slices: verworfen, weil beide dieselbe Fläche, dieselbe Combobox, dieselbe Laufnummer und denselben Treiber brauchen. Der erste Slice baute den Rahmen, der zweite wäre ein bis zwei Bubbles.
- Liste mit allen sichtbaren Boards statt Suche: verworfen, weil der Superadmin damit 1000 Boards lädt und der Auftrag „sucht nach den übrigen“ verlangt.
- Archiviertes Board in Liste und Suche hier: verworfen, weil Archivieren erst I0085 bringt; dort steht das Kriterium für beide Abfragen.

**Außerhalb dieses Slices:** archivierte Boards (I0085), Umbenennen und Fund unter alter Adresse (I0083), Kürzel `b` (I0161), Rechte vergeben (I0087), Suche in Aufgaben (I0132), Hervorhebung des Treffers, wenn das Artboard sie nicht zeigt.

**Umfang:** I0051: 11 Bubbles, davon 5 Standardmuster (2 h) und 6 unklar (2–4 h). Das ergibt 22–34 h, Richtwerte, ungemessen.
