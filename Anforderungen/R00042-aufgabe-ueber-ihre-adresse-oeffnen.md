---
id: R00042
status: Neu
datum: 2026-12-02
---

# R00042: Aufgabe über ihre Adresse öffnen — Aufgabe lesen und als Fenster über dem Board zeigen

## Beschreibung

Wer eine Aufgabe sehen darf, öffnet sie mit einem Klick auf die Karte als Fenster über dem Board; das Fenster hat eine eigene Adresse mit der GUID der Aufgabe und lässt sich als Link weitergeben. Wer dem Link folgt, ohne die Aufgabe sehen zu dürfen, liest „Aufgabe nicht gefunden“ statt der Aufgabe. Das Fenster zeigt in dieser Anforderung nur, was die Aufgabe heute trägt: Nummer, Titel, ihre Boards mit Spalte (nur die, die der Betrachter sehen darf) und die Zuständigen. Dazu liefert `GET /api/aufgaben/{guid}` dieselbe Aufgabe als ein Objekt für Menschen (über die Oberfläche) und später für Agenten.

**Die Oberfläche ist ausdrücklich Teil dieser Anforderung** (Klick auf die Karte, Fenster, Adresse, Schließen, Link kopieren). Sie enthält **keine Migration**. Beschreibung, Klasse, Labels, Fälligkeit, Herkunft, Version und alles Weitere im Fenster kommen mit ihren eigenen Karten (I0100 bis I0113); der Rahmen nimmt sie als Ansichten und Abschnitte auf, ohne sich zu ändern. Die Aufgabe ohne Board öffnet sich erst mit der Aufgabenliste (I0128). Diese Anforderung deckt Karte #99 ab.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 3 (Aufgaben unabhängig von Boards), Leitplanke 3 (Oberfläche spricht nur über die REST-API; Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 11 (nie Inhalte von Aufgaben im Protokoll) und 12 (Mengengerüst, grobe Schranken).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md) und [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md) und [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt (zentrale Hilfe der Testsprache). `mi` („Mira Imhof“) hat `bearbeiten` auf „Entwicklung“ (Adresse `entwicklung`, Spalten „Zu erledigen“ und „In Arbeit“) und kein Recht auf „Personal“ (`personal`); `jb` („Jonas Bauer“) ist auf „Entwicklung“ eingeladen und hat auf „Personal“ kein Recht. Aufgaben auf einem Board legt die Anwendung an (`POST /api/aufgaben`); die zweite Platzierung einer Aufgabe auf „Personal“ stellt die Testumgebung her, bis I0129 den Weg über die Anwendung bietet.

### US-1

**Eine Aufgabe über ihre Kennung lesen — und nur, was ich sehen darf**

Als Mitarbeiterin `mi` möchte ich eine Aufgabe über ihre Kennung als ein Objekt lesen und darin nur Boards finden, die ich sehen darf, damit ein weitergegebener Link nie verrät, was auf einem fremden Board liegt.

**Szenario: Aufgabe auf zwei Boards**
- **Gegeben** `entwicklung#1` „Login reparieren“ in „In Arbeit“ mit Zuständigem `mi`, und `entwicklung#2` „Rechnung prüfen“ ohne Zuständige auf „Entwicklung“ und zusätzlich auf „Personal“
- **Wenn** `mi` beide über ihre Kennung liest
- **Dann** nennt die Antwort zu #1 Nummer `entwicklung#1`, Titel, den Zuständigen `mi` „Mira Imhof“, das Board „Entwicklung“ mit der Spalte „In Arbeit“ und die Ansichten Inhalt, Zeiten, Details, Verlauf
- **Und** die Antwort zu #2 nennt nur das Board „Entwicklung“ und keine Zuständigen; „Personal“ steht nirgends darin, der Superadmin liest dieselbe Aufgabe mit beiden Boards

**Szenario: Nicht sichtbar wie nicht vorhanden**
- **Gegeben** „Gehalt prüfen“ liegt nur auf „Personal“
- **Wenn** `jb` sie liest und danach eine Kennung liest, die es nicht gibt
- **Dann** sind beide Antworten „Aufgabe nicht gefunden“ und nicht zu unterscheiden

### US-2

**Die Aufgabe mit einem Klick öffnen**

Als Mitarbeiterin `mi`, die auf dem Board arbeitet, möchte ich eine Karte anklicken und die Aufgabe über dem Board sehen, damit ich das Board nicht verlasse und nach dem Schließen genau dort weitermache.

**Szenario: Klick, Fenster, Schließen**
- **Gegeben** das Board „Entwicklung“ mit den Karten `#1` „Login reparieren“ und `#2` „Rechnung prüfen“
- **Wenn** `mi` auf `#1` klickt und danach Esc drückt
- **Dann** öffnet über dem Board ein Fenster mit Nummer, Titel, „Entwicklung“ mit „In Arbeit“ und dem Zuständigen `mi`, die Adresse nennt die Kennung von `#1`, und das Board wird dabei nicht neu gelesen
- **Und** nach Esc steht wieder das Board, die Adresse nennt nur das Board, und der Fokus liegt auf `#1`

### US-3

**Den Link weitergeben und Fehler verstehen**

Als Mitarbeiterin `mi` möchte ich den Link zu einer Aufgabe kopieren und weitergeben, und als Kollege `jb`, der ihm folgt, möchte ich dieselbe Aufgabe sehen oder verstehen, warum nicht, damit eine Besprechung nicht an Suchen scheitert.

**Szenario: Link kopieren, folgen, ohne Zugriff**
- **Gegeben** das offene Fenster von `#1` bei `mi`
- **Wenn** `mi` im Kopfmenü „Link kopieren“ wählt und `jb` die kopierte Adresse in einem neuen Browserfenster öffnet
- **Dann** zeigt `jb` das Board „Entwicklung“ mit demselben Fenster
- **Und** öffnet `jb` den Link zu „Gehalt prüfen“, der nur auf „Personal“ liegt, steht im Fenster „Aufgabe nicht gefunden“ und nichts von der Aufgabe

**Szenario: Der Server antwortet nicht**
- **Gegeben** der Server antwortet erst nach 2 s bzw. mit 500
- **Wenn** `mi` `#1` öffnet
- **Dann** steht im Fenster zuerst „lädt“, danach der Inhalt; bei 500 eine Meldung mit „Erneut versuchen“, das gelingt, sobald der Server antwortet

## Funktionale Anforderungen

- `GET /api/aufgaben/{guid}` steht dem Benutzer mit Sitzung offen, der mindestens ein Board der Aufgabe sehen darf (Stufe eingeladen genügt), und dem Superadmin; ein API-Key ist an diesem Weg 403 `anmeldung.sitzung-erforderlich`, bis I0031 die Key-Wege erweitert.
- Die Antwort ist `{id, nummer: {kreis, nummer, anzeige} oder null, titel, zustaendige: [{kuerzel, name}], boards: [{slug, titel, spalte: {id, name}}], ansichten}`; die Boards nennen nur, was der Aufrufer sehen darf, nach Titel und Adresse geordnet; `ansichten` enthält heute immer `inhalt`, `zeiten`, `details`, `verlauf` in dieser Reihenfolge. Weitere Felder (`version`, `beschreibung`, `klasse`, `labels`, `faellig`, `herkunft`, `angelegtAm`) kommen additiv mit ihren Karten; ein Leser ignoriert, was er nicht kennt.
- Die Kennung hat genau die Form 8-4-4-4-12 Hexziffern, Groß- und Kleinschreibung gleich; jede andere Form ist 400 `aufgabe.ungueltig`, schon an der Tür. Im Browser gilt dieselbe Form.
- Eine unbekannte und eine nicht sichtbare Aufgabe antworten gleich: 404 `aufgabe.nicht-gefunden`. Die Antwort trägt `Cache-Control: no-store`; der Weg liest keinen Körper.
- Die Adresse des Fensters ist `#/board/<slug>/aufgabe/<guid>`; das Fenster öffnet immer in „Inhalt“, die Ansicht steht nicht in der Adresse. Wechselt nur die Aufgabe in der Adresse, liest die Sicht das Board nicht neu und der Ereignisstrom bleibt offen.
- Die Rechte hängen an der Aufgabe, nicht am Board der Adresse: liegt die Aufgabe nicht auf dem Board der Adresse, öffnet das Fenster trotzdem, wenn der Betrachter sie sehen darf.
- Ein Klick (Maus unter 5 px Bewegung, Touch ohne Halten) oder Enter auf der fokussierten Karte öffnet das Fenster, auch für `eingeladen`; ein Ziehen öffnet es nicht.
- Öffnen per Klick ist ein Verlaufseintrag; Esc und ✕ gehen mit `history.back()` zurück, wenn der Eintrag von uns stammt, sonst ersetzen sie die Adresse durch das Board; die Zurück-Taste schließt das Fenster.
- Das Fenster ist ein modaler `<dialog>` mit Kopf (Nummer, Titel, ✕) und Kopfmenü, dessen erster Eintrag „Link kopieren“ ist; es nimmt Ansichten und Abschnitte als Module an.
- Jeder fremde Text (Titel, Boardtitel, Spaltenname, Personenname) erscheint nur als Text, nie als Markup.

## Nicht-funktionale Anforderungen

- Sicherheit: Neue Zugriffsgrenze (Lesen einer Aufgabe über ihre Kennung, Fremdtext im Fenster). 404 für unbekannt und nicht sichtbar ist byte-gleich (Körper, Köpfe außer Datum, Länge); die Antwort nennt nur sichtbare Boards. Die Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0099.md` entsteht vor dem Bau (security-reviewer); Kandidaten aus ADR-0048: Sichtbarkeit je Board und gleiche 404, Adressformen (`../`, `%2e%2e`, Kennung mit Zusatz), Markup in Titel und Namen, Titel nicht im Protokoll, Key an diesem Weg.
- Arbeit begrenzt: Ein Lesen kostet eine feste Zahl von Abfragen, unabhängig von der Zahl der Zuständigen und Boards (gezählt an den Lesestellen) — keine Wanduhrgrenze im Gate; die Antwortzeit (p95 unter 300 ms, Leitplanke 12) wird in der Lastmessung abgenommen.
- Protokoll: je Lesen eine Zeile mit Aufgabe, Benutzer und Ergebnis, nie der Titel (Leitplanke 11).
- Darstellung: vollständig per Tastatur bedienbar, Fokus im Fenster gefangen, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen (bei schmaler Breite füllt das Fenster den Schirm), Zielgrößen und Kontrast nach Querschnitt A0001; Wortlaute und Gestalt stammen aus dem freigegebenen Artboard D0011.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. Wo „Browser“ steht, ist es Hot Path (K3) oder Browser-Eigenes (Fokus, Tastatur, Verlauf, Zwischenablage, Textdarstellung). Ausgangslage vor dem Bau: der Weg und das Fenster fehlen. Wortlaute der Meldungen stammen aus dem vom product-owner freigegebenen Artboard D0011; der entwickler trägt sie von dort in den Test.

### Aufgabe über die API lesen (F0001)

- [x] **K1** Gegeben `mi`, `entwicklung#1` „Login reparieren“ in „In Arbeit“ mit Zuständigem `mi` „Mira Imhof“ und `entwicklung#2` „Rechnung prüfen“ ohne Zuständige auf „Entwicklung“ und „Personal“, wenn `mi` beide über ihre Kennung ruft, dann ist die Antwort zu #1 200 mit `nummer` `{kreis: "entwicklung", nummer: 1, anzeige: "entwicklung#1"}`, dem Titel, `zustaendige` `[{kuerzel: "mi", name: "Mira Imhof"}]`, genau einem Board `{slug: "entwicklung", titel: "Entwicklung", spalte: {name: "In Arbeit"}}` und `ansichten` `["inhalt", "zeiten", "details", "verlauf"]` mit `Cache-Control: no-store`; die Antwort zu #2 nennt nur „Entwicklung“ und `zustaendige: []`, und weder „Personal“ noch `personal` noch die Spalten-Id von „Personal“ stehen irgendwo darin; der Superadmin liest #2 mit beiden Boards (nach Titel: „Entwicklung“, „Personal“); bei 1, 10 und 30 Zuständigen und Boards kostet das Lesen gleich viele Abfragen. (Integrationstest gegen SQL Server und Zähler an den Lesestellen; Akzeptanztest über den API-Treiber)
- [x] **K2** Gegeben `jb` (auf „Entwicklung“ eingeladen), die Aufgabe „Gehalt prüfen“ nur auf „Personal“ und eine Kennung, die es nicht gibt, wenn `jb` beide liest, dann sind beide Antworten 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge; die Kennung von `entwicklung#1` in Großbuchstaben liefert für `mi` dieselbe 200-Antwort wie in Kleinbuchstaben; `abc`, die Kennung ohne Bindestriche und die Kennung mit Klammern sind 400 `aufgabe.ungueltig` und die Datenbank liest nichts (Lesezähler 0); ohne Sitzung ist es 401 `anmeldung.erforderlich`, mit API-Key 403 `anmeldung.sitzung-erforderlich`; das Protokoll nennt Aufgabe, Benutzer und Ergebnis, aber nie den Titel (Markenwort als Titel von „Gehalt prüfen“; Positivkontrolle: die Marke steht im gesendeten Wert). (Akzeptanztest über den API-Treiber; Unit für die Form der Kennung mit allen Grenzen)

### Aufgabe als Fenster über dem Board öffnen (F0002)

- [x] **K3** Gegeben das Board „Entwicklung“ mit den Karten `#1` „Login reparieren“ und `#2`, wenn `mi` auf `#1` klickt (Maus) oder sie fokussiert und Enter drückt, dann öffnet über dem Board ein Fenster unter `#/board/entwicklung/aufgabe/<Kennung von #1>` mit dem Fokus im Fenster, und das Board wird dabei kein zweites Mal gelesen (ein Aufruf an das Board insgesamt; Positivkontrolle: der Wechsel auf ein anderes Board liest neu); Esc oder ✕ schließen es, die Adresse ist wieder `#/board/entwicklung`, der Fokus liegt auf `#1`, und ein zweiter Klick öffnet wieder; die Zurück-Taste schließt das Fenster ebenso und führt danach nie in ein offenes Fenster zurück; ein Ziehen von `#1` um 20 px öffnet kein Fenster; `jb` (eingeladen, Karten ohne Ziehgriff) öffnet es per Klick ebenso. (Browser, Hot Path)
- [x] **K4** Gegeben das offene Fenster von `#1`, wenn `mi` im Kopfmenü „Link kopieren“ wählt, dann liegt die Adresse mit Ursprung und Kennung (`https://<Host>/#/board/entwicklung/aufgabe/<Kennung>`) in der Zwischenablage, und öffnet `jb` sie in einem neuen Browserfenster, steht dort das Board mit demselben Fenster, nach Neuladen ebenso; der Link zu „Gehalt prüfen“ (nur auf „Personal“) zeigt bei `jb` das Fenster mit „Aufgabe nicht gefunden“ und nichts von der Aufgabe; `…/aufgabe/xyz`, dieselbe Kennung ohne Bindestriche und `…/aufgabe/../../api` zeigen „Seite nicht gefunden“ ohne Aufruf an `/api/aufgaben`, ein unbekanntes Board in der Adresse zeigt „Board nicht gefunden“ ohne Fenster; verweigert der Browser die Zwischenablage, steht eine Meldung statt einer stillen Annahme. (Browser; Positivkontrolle: die gültige Kennung ruft genau einmal `GET /api/aufgaben/<Kennung>`)
- [ ] **K5** Gegeben ein Server, der erst nach 2 s antwortet, wenn `mi` `#1` öffnet, dann steht im Fenster zuerst „lädt“ (nie leer, nie eine frühere Aufgabe) und danach der Inhalt; antwortet er mit 500 oder bricht die Verbindung ab, steht eine Meldung mit „Erneut versuchen“, und der Knopf liest erneut und gelingt; antwortet er 401, steht die Anmeldeseite, und nach der Anmeldung öffnet dasselbe Fenster; wechselt die Adresse von `#1` auf `#2` und kommt die Antwort von `#1` zuletzt, zeigt das Fenster `#2`; Neuladen an jeder dieser Positionen führt zum selben Fenster. (Browser mit verzögertem Server)
- [x] **K6** Gegeben `entwicklung#1` mit `mi` „Mira Imhof“ in „In Arbeit“ und eine Aufgabe ohne Zuständige, wenn ihr Fenster öffnet, dann nennt es Nummer, Titel, „Entwicklung“ mit „In Arbeit“ und `mi` „Mira Imhof“ bzw. zeigt, dass niemand zuständig ist; ein Titel `<img src=x onerror="window.__x=1">` und ebenso Boardtitel, Spaltenname und Personenname mit diesem Markup (soweit die Anwendung sie so anlegen lässt) stehen als Text, es gibt kein Element `img` im Fenster und `window.__x` bleibt ungesetzt, abgetastet über alle Felder; ein Titel von 200 Zeichen bricht um und macht das Fenster bei 360 und 320 px nicht waagerecht scrollbar. (Browser; Positivkontrolle: die Marke steht im gelesenen Wert)

## Abschlussnachweis #225

Testquellen auf `main` geprüft (`be40b967`), nicht ausgeführt. **5 von 6 Kriterien belegt.** Ohne vollständigen Beleg bleibt das Kriterium offen. Die ursprünglichen Kriterien bleiben unverändert formuliert.

Die Nummern ohne `K` zählen die Kriterien der jeweiligen Gruppe von oben nach unten.

**K1 — Belegt: Darstellung und sichtbare Boards, keine fremde Spalten-Id; konstante Abfragezahl bei 1/10/30.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs:15`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs#L15) — `K1_Wenn_mi_zwei_Aufgaben_liest_dann_nennt_die_Antwort_nur_Entwicklung_und_der_Superadmin_liest_beide_Boards`
- [`Source/KanbanE.BL.IntegrationTests/Aufgaben/Lesen/AufgabeLesenTests.cs:101`](../Source/KanbanE.BL.IntegrationTests/Aufgaben/Lesen/AufgabeLesenTests.cs#L101) — `Wenn_die_Aufgabe_viele_Zustaendige_Labels_und_Boards_hat_dann_kostet_das_Lesen_immer_fuenf_Abfragen`

**K2 — Belegt: gleiche 404, Form und Null-Lesung, Großschreibung, Sitzungs-/Key-Grenze, Protokoll ohne Titel.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs:53`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs#L53) — `K2_B1_C2_C3_Wenn_jb_eine_fremde_und_eine_unbekannte_Aufgabe_liest_dann_sind_beide_404_Byte_fuer_Byte_gleich`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs:97`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs#L97) — `K2_C1_Wenn_mi_eine_Kennung_anderer_Form_liest_dann_ist_es_400_ohne_Echo_und_ohne_Lesen`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs:124`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs#L124) — `K2_A1_A3_A5_Wenn_ohne_Sitzung_mit_Key_oder_unter_Passwortpflicht_gelesen_wird_dann_kommt_die_Abweisung_vor_Form_und_Datenbank`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs:148`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeLesenTests.cs#L148) — `E1_E3_Wenn_gelesen_wird_dann_steht_je_Lesen_eine_Zeile_mit_Benutzer_Aufgabe_und_Ergebnis_aber_nie_der_Titel`
- [`Source/KanbanE.BL.IntegrationTests/Aufgaben/Lesen/AufgabeLesenTests.cs:82`](../Source/KanbanE.BL.IntegrationTests/Aufgaben/Lesen/AufgabeLesenTests.cs#L82) — `Wenn_die_Kennung_in_Grossbuchstaben_kommt_dann_ist_das_Bild_dasselbe_und_eine_andere_Form_liest_nichts`

**K3 — Belegt: Klick, Enter, Fokus, Esc, ✕, Zurück, Ziehschwelle, erneutes Öffnen, Eingeladene und Lesezähler mit Positivkontrolle.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:17`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L17) — `K3_D14_Wenn_mi_auf_die_Karte_klickt_dann_oeffnet_das_Fenster_ohne_das_Board_neu_zu_lesen_und_Esc_Schliessen_und_Zurueck_schliessen_es`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:62`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L62) — `K3_Wenn_mi_die_Karte_20_Pixel_zieht_dann_oeffnet_kein_Fenster_und_ein_anderes_Board_wird_neu_gelesen`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:108`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L108) — `K3_UX1_Nur_ein_kurzer_Tipp_ohne_Ziehen_oeffnet_das_Fenster_fuer_Mitglied_und_Eingeladenen`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:171`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L171) — `K3_S2_Nach_Klick_und_Schliessen_fuehrt_Zurueck_aus_dem_Board_heraus_und_nicht_in_einen_Zwischenstand`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:205`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L205) — `K3_K4_D10_D12_Wenn_mi_den_Link_kopiert_dann_oeffnet_jb_als_Eingeladener_dasselbe_Fenster_und_den_fremden_Link_als_nicht_gefunden`

**K4 — Belegt: Zwischenablage einschließlich Verweigerung, Weitergabe, Neuladen, fehlendes Recht, ungültige Adressen und Positivkontrolle des Leseaufrufs.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:190`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L190) — `K4_D10_Der_kopierte_Link_entsteht_aus_Ursprung_Board_und_kleiner_Kennung_auch_bei_Zusatz_und_Grossschreibung_der_Adresse`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:205`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L205) — `K3_K4_D10_D12_Wenn_mi_den_Link_kopiert_dann_oeffnet_jb_als_Eingeladener_dasselbe_Fenster_und_den_fremden_Link_als_nicht_gefunden`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:244`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L244) — `K4_D4_D6_B0477_Wenn_die_Adresse_keine_gueltige_Kennung_oder_ein_fremdes_Board_nennt_dann_ruft_die_Seite_keine_Aufgabe`

**K5 — Offen: Verzögerung, 500/Netzabbruch, Wiederholung, 401 mit Wiederanmeldung und überholte Antwort sind geprüft; Neuladen an den einzelnen Positionen des Fehlerpfads nicht.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:289`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L289) — `K5_D7_Wenn_der_Server_langsam_antwortet_scheitert_oder_abmeldet_dann_zeigt_das_Fenster_laedt_Fehler_und_nie_eine_fruehere_Aufgabe`

**K6 — Belegt: Nummer/Titel, Position und Zuständige, Leerzustand, alle vier Fremdtextfelder und langer Titel bei 360/320 px.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:17`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L17) — `K3_D14_Wenn_mi_auf_die_Karte_klickt_dann_oeffnet_das_Fenster_ohne_das_Board_neu_zu_lesen_und_Esc_Schliessen_und_Zurueck_schliessen_es`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs:339`](../Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabenfensterImBrowserTests.cs#L339) — `K6_D1_Wenn_Titel_Board_Spalte_und_Name_Markup_tragen_dann_steht_alles_als_Text_und_kein_Skript_laeuft`

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0048, A00098 und A00100:

- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/Lesen/` — `Aufgabenkennung` (Form), Lese-Repository (Kopf, Boards), `Ansichtenliste`, Interactor `AufgabeLesen`; Namen der Zuständigen über die Lesefrage des Topics `Personen`.
- Host: `Source/KanbanE.Web/Aufgaben/` — Endpunkt `GET /api/aufgaben/{guid}` neben dem Anlegeendpunkt (dünner Adapter, eigene Antwortform).
- Oberfläche: `Source/KanbanE.Web/wwwroot/aufgabe-fenster.js` und `.css` (Rahmen), Änderungen in `board-sicht.js` (Adresse, Karte) und `karte-ziehen.js` (Klick nach Zug), Eintrag in `index.html`.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html) (neu; der gestalter zeichnet es, Freigabe durch den product-owner vor dem Bau der Oberfläche); zusätzlich D0007 nachzeichnen (Karte als Link mit Fokusring). Der Umfang für die ganze Gruppe steht in der WBS unter „Offene Fragen“, „Artboard D0011“; für diese Karte genügen Rahmen, die Zustände lädt, nicht gefunden, Fehler und „Link kopiert“ sowie der Inhalt lesend.
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0099.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0001: B0470–B0476, F0002: B0477–B0484); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler. F0001 braucht kein Artboard und kann gebaut werden, während der gestalter zeichnet.

1. **Aufgabe lesen** (F0001)
   - 1.1 Form der Kennung (B0470)
   - 1.2 Lesen des Kopfs mit Kürzeln der Zuständigen (B0471) und der sichtbaren Boards mit Spalte (B0472); Namen zu den Kürzeln aus `Personen`
   - 1.3 Ansichten rechnen (B0473)
   - 1.4 Interactor `AufgabeLesen` mit Sichtbarkeit und Protokoll (B0474)
   - 1.5 Adapter `GET /api/aufgaben/{guid}` (B0475)
   - 1.6 Testsprache, Treiber, Testfälle (B0476)
2. **Fenster öffnen** (F0002)
   - 2.1 Adresse mit Aufgabe erkennen (B0477) und Adresswechsel ohne Board-Lesen (B0478)
   - 2.2 Fensterrahmen mit Kopf, Kopfmenü, Schließen (B0479)
   - 2.3 Lesen und Zustände (B0480), Abschnitt „Inhalt“ lesend (B0481)
   - 2.4 Karte öffnet das Fenster (B0482), „Link kopieren“ (B0483)
   - 2.5 Testsprache, Treiber, Testfälle (B0484)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Aufgabenendpunkt.cs` (neuer Weg neben `POST /api/aufgaben`); `bestimmeZiel` und `folgeDerAdresse` in `board-sicht.js`; `baueKarte` in `board-sicht.js` (die Karte trägt die Kennung heute nur ohne `eingeladen`, als Ziehgriff); Tastenregister Ort „Fenster“ (A00034); API-Beschreibung und `/api/endpunkte`.

- `Aufgabenkennung` (DTO, immutable) — geprüfte GUID; `AufgabeUngueltig` bei jeder anderen Form.
- `Aufgabenkopf` (DTO, immutable) — Kennung, Kreis, Nummer, Titel, Kürzel der Zuständigen; `Aufgabenboard` (DTO) — Adresse, Titel, Spalte (Id, Name).
- `Ansichtenliste` (benannte Collection) — Namen in Menüreihenfolge; die eine Rechenregel, die I0119/I0120, I0122 und I0125 erweitern.
- `AufgabeLesen` (Integration, Interactor) — `AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, ct)` → `Gelesen(Aufgabenbild)` oder `NichtGefunden`.
- Lesefragen (Operation, Ressourcenzugriff) im Topic `Aufgaben`: Kopf samt Kürzeln, sichtbare Boards mit Spalte (mit dem `Sichtbarkeitsfilter` aus A00015).
- Oberfläche: `kanbanE.aufgabenfenster` mit `oeffne(slug, guid)`, `schliesse()`, `ansicht({name, zeige})`, `abschnitt({name, reihenfolge, zeige})`.

### Änderungen an bestehenden Klassen

- `board-sicht.js`: `bestimmeZiel` erkennt den Zusatz `/aufgabe/<guid>`; `folgeDerAdresse` liest das Board nicht neu, wenn nur die Aufgabe wechselt; `baueKarte` setzt die Kennung und einen echten Link unabhängig vom Ziehgriff (Empfehlung: Titel der Karte als `<a href>`, siehe WBS „Fokus und Tastatur der Karte“).
- `karte-ziehen.js`: der `click` nach einem Zug öffnet kein Fenster.
- `Aufgabenendpunkt`/neuer Lese-Endpunkt: `MapGet`, nicht anonym, ohne `.AuchMitKey()`; `Beschreibungspruefung` und API-Beschreibung nennen den Weg samt Fehlern.

## Tests

Nach `test-pyramide`: Der Interactor `AufgabeLesen` trägt die Kriterien K1 und K2 als Integrationstests gegen SQL Server; Endpunkt und Fehlerformen sind dünne Adapter und laufen im Akzeptanztest über den API-Treiber. Browser-Tests nur für K3 (Hot Path: Klick auf die Karte, Fenster mit Inhalt) und für Browser-Eigenes (Fokus, Zurück, Zwischenablage, Textdarstellung in K4 bis K6).

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Aufgabenkennung` — Form 8-4-4-4-12 mit allen Grenzen (35, 36, 37 Zeichen, Klammern, ohne Bindestriche, Zusätze).
- `Ansichtenliste` — Reihenfolge, Verlauf zuletzt.
- Adresse mit Aufgabe in `board-sicht.js` (Modul ohne Browser) — dieselben Grenzen wie die Kennung, größter und kleinster zulässiger Wert **beider** Seiten.

**Integration:** Lesen mit Sichtbarkeit (Aufgabe auf zwei Boards, `mi`, `jb`, Superadmin, unbekannte Kennung) und Zähler der Abfragen bei 1, 10 und 30; Protokollzeile ohne Titel mit Positivkontrolle.
**E2E:** K3 bis K6 durch die Oberfläche; ein verzögert antwortender Server nur für K5.

## Abhängigkeiten

- Abhängig von: I0094 Aufgabe im Dialog anlegen (grün, R00009: Aufgabe, Zuständige, Nummer, Karten mit Kennung), I0050 Board ansehen (grün, R00007), I0062 Karte bewegen (grün, R00014: Zugschwelle); F0002 braucht F0001; die Oberfläche braucht das Artboard D0011.
- Blockiert: I0100, I0101, I0102, I0103, I0104, I0105, I0106, I0107, I0108, I0109, I0110, I0111, I0112, I0113 (alle Ansichten und Abschnitte des Fensters), I0114, I0118 bis I0122, I0124, I0125 und I0126 (Zeiten, Kosten, Commits, Läufe im Fenster), I0128 (öffnet das Fenster aus der Liste, auch die Aufgabe ohne Board). Umfang: siehe unten.

**Umfang (Zählung aus der WBS, Richtwerte, ungemessen):** I0099 ist bis Bubble geplant: 15 Bubbles, 22 h klar + 8–16 h unklar. Nicht enthalten: Beschreibung, Felder, Teilaufgaben, Kommentare, Zeiten, Kosten (I0100 bis I0126), die Aufgabenliste mit der Aufgabe ohne Board (I0128), das Artboard D0011 (gestalter) und die Angriffsmatrix (security-reviewer).

## Offene Fragen

- **Aufgabe ohne Board lesen**: bis I0128 nur der Superadmin; die Regel für den Anleger setzt I0128.
- **Begriffe „Aufgabenfenster“ und „Ansicht“** fehlen im Glossar; Frage an den fachspezialist (Eintrag „Aufgabenfenster“ mit Abgrenzung zu „Karte“).
- **Ändern mit `bearbeiten` auf mindestens einem Board der Aufgabe** (ADR-0048, Entscheidung 8, product-owner): ohne Wirkung auf diese Anforderung (nur Lesen); gilt nach Empfehlung, wenn I0101/I0103 schreiben.

## Manuelle Vorbereitungstätigkeiten

- Artboard D0011 und Nachzeichnung D0007 durch den gestalter, Freigabe durch den product-owner, vor dem Bau der Oberfläche (F0002).
- Angriffsmatrix `Angriffsmatrix-I0099.md` durch den security-reviewer vor dem Bau (F0001).

## Manuelle Nachbereitungstätigkeiten

- Nach dem Bau: Eintrag „Aufgabenfenster“ im Glossar (fachspezialist).

## Warum löst diese Anforderung das Problem?

Der Betreiber will kanbanE selbst benutzen, und heute zeigt die Karte nur Nummer, Titel und Zuständige: es gibt keinen Ort, an dem eine einzelne Aufgabe mehr zeigen oder ein Mensch oder Agent sie als Ganzes lesen könnte. Wenn die Karte ein Fenster mit eigener Adresse öffnet und ein Leseweg die Aufgabe als ein Objekt liefert, dann haben alle Folgekarten (Beschreibung, Felder, Teilaufgaben, Kommentare, Zeiten, Kosten) einen Ort, an dem sie sich anmelden, ohne den Rahmen zu ändern, und jede Aufgabe lässt sich als Link weitergeben. Weil Sichtbarkeit und 404 am einen Leseweg entschieden werden, verrät ein Link nie, was auf einem fremden Board liegt, und weil der Rahmen Fremdtext nur als Text zeigt, führt ein Titel eines Agenten im Browser keinen Code aus. Dieser Schritt ist der Hebel, weil alle fünf folgenden Karten der Gruppe I0099 brauchen; ohne ihn ist keine von ihnen prüfbar.

## Missing-Docs

- Zwischenablage im Browser-Treiber (Berechtigung `clipboard-read` und `clipboard-write` bei Playwright in der Umgebung dieses Projekts) ist nicht am laufenden Programm erprobt; der entwickler fährt vor B0483 eine Probe von höchstens einer halben Stunde.

## Notizen

**Entschieden zu Karte #99:** Nummer und Titel bilden je Karte einen nativen Link als einzigen Tab-Stopp. Der Fokus kehrt dorthin zurück, ersatzweise zur Board-Überschrift. Esc und ✕ gehen nach Öffnen per Klick im Verlauf zurück; bei Direkteinstieg ersetzen sie die Adresse durch die Board-Adresse. [PO-Entscheidungen, Z. 125–127](../AI-Team/po-entscheidungen.md#L125).

**Optionen (Schnitt von I0099):**

| Option | Komplexität | Testbarkeit | Risiko | Wahl |
|---|---|---|---|---|
| A zwei Features in I0099: F0001 Lesen über die API, F0002 Fenster | mittel; 7 und 8 Bubbles, je Feature unter der Faustregel | der Leseweg ist ohne Oberfläche und ohne Artboard prüfbar, der Rest im Browser | gering; F0001 läuft, während der gestalter zeichnet | **gewählt** |
| B eine Interaction ohne Feature, 15 Bubbles (Vorbild I0094) | gering | ein Block, Browser und API gemeinsam | größer: Artboard blockiert den ganzen Bau, Rückmeldung spät | verworfen: über der Faustregel, Artboard-Wartezeit ohne Not |
| C zwei Interactions, eine für den Leseweg, eine für das Fenster | mittel | wie A | Karte #99 und das Requirement spalten sich | verworfen: die Karte ist I0099, die Features reichen als Schnitt |

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** aufgenommen: Kennung in Großbuchstaben und Formen ohne Bindestriche (K2, K4), Aufgabe ohne Zuständige (K1, K6), Ziehen öffnet nicht und `eingeladen` öffnet (K3), Zurück nach dem Schließen (K3), späte Antwort einer früheren Aufgabe (K5), unbekanntes Board in der Adresse (K4). Verworfen: Aufgabe ohne Board (kein Weg bis I0128, steht dort), gelöschtes Board (der Sichtbarkeitsfilter schließt es aus, ein eigener Fall zeigte nur den Filter), Aufgabe liegt nicht auf dem Board der Adresse (unter „Funktionale Anforderungen“ festgelegt, die Rechte hängen an der Aufgabe, ADR-0048 Entscheidung 8; kein Kriterium, weil kein Nutzerweg dorthin führt).

**Abweichung von der Übergabe des architekt:** `version` steht noch nicht in der Antwort dieser Anforderung, weil die Spalte `Aufgabe.Version` erst mit der Migration von I0103 entsteht und diese Anforderung keine Migration hat.
