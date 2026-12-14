---
id: R00139
status: Erledigt
datum: 2026-12-14
---

# R00139: Hauptnavigation und Seitenkürzel

## Beschreibung

Ein angemeldeter Mensch erreicht jede gebaute Seite von jeder Seite aus: über das Menü „Mehr“ im Kopf, unter 600 px über den Knopf „≡“, und über Tastenkürzel — `b` öffnet den Board-Umschalter, eine Folge aus `g` und einem Buchstaben öffnet eine Seite (heute `g b` Alle Boards, `g p` Benutzer, `g e` Einrichten). Angeboten wird nur, was gebaut ist und was die Person darf; spätere Seiten bringen ihr Kürzel selbst mit. „Benutzer“ und „Einrichten“ ziehen ins Menü „Mehr“ um, „Rechte“ und „Info“ bleiben im Kopf.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 „vollständig per Tastatur, barrierefrei, auf dem Handy bedienbar“.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Administrator (eines Boards)](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Zuletzt benutztes Board](../Dokumentation/Domaenenwissen/D00020-zuletzt-benutztes-board.md)

## User Stories

### US-1
**Seite per Tastenfolge öffnen**

Als Bearbeiterin `mi` auf dem Board „Entwicklung“ möchte ich mit `g p` zu den Benutzern und mit `g b` zu allen Boards springen, damit ich die Hand nicht von der Tastatur nehme.

**Szenario: Folge öffnet die Seite**
- **Gegeben** `mi` ist angemeldet und sieht das Board „Entwicklung“, der Fokus liegt in keinem Eingabefeld
- **Wenn** sie `g` und danach `p` drückt
- **Dann** zeigt kanbanE die Seite „Benutzer“
- **Und** nach `g`, `b` auf der Seite „Benutzer“ die Boardübersicht

**Szenario: Folge im Eingabefeld oder zu spät**
- **Gegeben** `mi` tippt im Suchfeld der Boardübersicht
- **Wenn** sie `g` und `p` tippt, oder außerhalb des Felds `g` drückt und erst nach zwei Sekunden `p`
- **Dann** bleibt die Seite stehen, im Feld steht „gp“ bzw. nichts geschieht

### US-2
**Nur Erlaubtes im Menü „Mehr“**

Als Bearbeiterin `mi` möchte ich im Menü „Mehr“ nur Ziele sehen, die ich öffnen darf, damit ich nicht auf Sperrseiten lande.

**Szenario: Bearbeiterin und Administrator**
- **Gegeben** `mi` ist Bearbeiterin und `sa` Administrator des Boards „Entwicklung“
- **Wenn** beide auf dem Board das Menü „Mehr“ öffnen
- **Dann** sieht `mi` „Alle Boards g b“ und „Benutzer g p“
- **Und** `sa` zusätzlich „Einrichten g e“; `g e` öffnet bei `sa` die Einrichtung von „Entwicklung“, bei `mi` geschieht nichts

**Szenario: kein Board bekannt**
- **Gegeben** `jb` hat sich frisch angemeldet und noch kein Board geöffnet
- **Wenn** er das Menü „Mehr“ öffnet
- **Dann** stehen dort „Alle Boards“ und „Benutzer“, kein „Einrichten“

### US-3
**Menü auf dem Handy**

Als Administrator `sa` am Handy möchte ich alle Ziele über einen Knopf erreichen, damit der Kopf auf 360 px passt.

**Szenario: Knopf „≡“**
- **Gegeben** `sa` sieht „Entwicklung“ in 360 px Breite
- **Wenn** er „≡“ wählt
- **Dann** öffnet ein Menü mit Board, Rechte, Info, Alle Boards, Benutzer und Einrichten
- **Und** nichts auf der Seite scrollt quer

## Funktionale Anforderungen
- Jede gebaute Seite meldet ihr Ziel (Text, Tastenkürzel, Adresse, Sichtbarkeitsregel) selbst an; Menü, Tastenkürzel und Kürzelhilfe lesen dieselbe Liste.
- Ein Ziel ohne gebaute Seite oder ohne Recht wird nirgends angeboten und löst nichts aus.
- Tastenkürzel gelten nur mit Sitzung, nie in Eingabefeldern, offenen Fenstern oder offenen Menüs; eine Folge verfällt nach 1,5 s.
- „Benutzer“ und „Einrichten“ stehen je genau einmal, im Menü „Mehr“.

## Nicht-funktionale Anforderungen
- Barrierefreiheit: Menü nach WAI-ARIA „Menüknopf“; Tastenkürzel sichtbar und zugänglich genannt („Kürzel g dann p“); keine Ansage beim Drücken von `g`.
- Breite: bei 320 px scrollt nichts quer.

## Akzeptanzkriterien

### Tastenkürzel
- [x] Gegeben `mi` mit Sitzung auf dem Board „Entwicklung“, wenn sie `g` und innerhalb von 1,5 s `p` drückt, dann zeigt kanbanE die Seite „Benutzer“; mit `g`, `b` die Boardübersicht, mit `b` den geöffneten Board-Umschalter — auch auf der Seite „Benutzer“.
- [x] Gegeben dieselbe Lage, wenn zwischen `g` und `p` mehr als 1,5 s vergehen oder eine andere Taste dazwischenliegt, dann bleibt die Seite stehen.
- [x] Gegeben der Fokus in einem Eingabefeld, ein offenes Aufgabenfenster oder ein offenes Menü, wenn `g`, `p` oder `b` gedrückt wird, dann geschieht nichts außer der Eingabe ins Feld.
- [x] Gegeben keine Sitzung (Anmeldeseite) oder die Passwortpflicht, wenn `g`, `p` gedrückt wird, dann geschieht nichts.
- [x] Gegeben `mi` hat `g` gedrückt, wenn sie hinschaut, dann steht im Kopf „g …“, bis die zweite Taste kommt oder 1,5 s vergangen sind.

### Angebot nach Bestand und Recht
- [x] Gegeben Superadmin, Administrator, Bearbeiterin und Eingeladener eines Boards sowie eine Person ohne bekanntes Board, wenn jede das Menü „Mehr“ öffnet und jedes der 13 Tastenkürzel aus ADR-0093 drückt, dann bieten Menü und Kürzel genau die gebauten und erlaubten Ziele an (Superadmin und Administrator `b`, `g b`, `g p`, `g e`; die übrigen ohne `g e`) und jedes angebotene Ziel öffnet seine Seite.
- [x] Gegeben `sa` verliert das Administratorrecht, während „Einrichten“ noch im Menü steht, wenn er „Einrichten“ wählt, dann zeigt kanbanE die bestehende Sperrseite und nichts wird geändert.

### Kopf und Menü
- [x] Gegeben Administrator `sa` auf dem Board in 1120 px Breite, wenn er „Mehr ▾“ öffnet, dann stehen dort „Alle Boards g b“, „Benutzer g p“, „Einrichten g e“, das Kontomenü enthält kein „Benutzer“, der Kopf keinen Link „Einrichten“, und „Rechte“ und „Info“ stehen im Kopf.
- [x] Gegeben `sa` in 360 px Breite, wenn er „≡“ wählt, dann zeigt das Menü Board, Rechte, Info, Alle Boards, Benutzer und Einrichten; Bearbeiterin `mi` sieht dort weder Rechte noch Einrichten; bei 320 px scrollt nichts quer.
- [x] Gegeben das Menü „Mehr“, wenn ein Screenreader den Eintrag „Benutzer“ liest, dann nennt er „Kürzel g dann p“, und das sichtbare Kürzel wird nicht doppelt vorgelesen.

## Betroffene Verzeichnisstruktur
Oberfläche in `Source/KanbanE.Web/wwwroot/` (neues Modul `navigation.js`, Änderungen in `tasten.js`, `menue.js`, `index.html`, `anmeldung.js`, `board-sicht.js` und den Seitenmodulen, die ihr Ziel anmelden); Tests in `Source/KanbanE.AcceptanceTests/Testfaelle/Oberflaeche/` über `Treiber/Tastenprobe.cs` und die Browser-Treiber.

## Technische Überlegungen

### Ablauf
1. **Seite meldet Ziel an** — `navigation.registriereZiel({ id, text, kuerzel, hash | oeffne, rang, sichtbar })` im Modul der Seite
2. **Kontext setzen** — Board-Sicht `navigation.setzeBoard({ slug, recht })` nach jedem Lesen; Anmeldung `aktiviere()` / `sperre()`
3. **Anbieten** — `angebotene(kontext)` beim Öffnen des Menüs und beim Drücken eines Kürzels
   - 3.1 Menü „Mehr“ bzw. „≡“ über `menue.oeffne` mit `kuerzel` je Eintrag
   - 3.2 Tastenregister Ort `*`, Folge `g x` mit Folgezustand 1500 ms; Marke „g …“

### Grobentwurf (Vorplanung, Bubbles B1410–B1419 der WBS; welche es am Ende werden, entscheidet der entwickler)

**Wichtige Einstiegsstellen:** Kopfzeile in `index.html` (Platzhalter `signale-hauptnavigation` entfällt); Tastenregister `tasten.js` (Ort `*`, Folgen); Menü-Baustein `menue.js` (`kuerzel`); Anmeldung und Board-Sicht als Kontextquellen.

- B1410 Tastenregister: Folge aus zwei Tasten — keydown-Folge, Uhr → ausgelöster Eintrag oder nichts
- B1411 Tastenregister: Ort `*` und Konflikte beim Anmelden — Eintrag, geltender Ort → angemeldet oder Fehler
- B1412 Zielliste und Angebot je Kontext — Ziele, Kontext, Sitzung → angebotene Ziele
- B1413 Ziele als Kürzel öffnen — angebotene Ziele, Taste → Adresse oder Aktion
- B1414 Gebaute Seiten melden ihr Ziel an — Seitenmodule, gelesenes Board, Sitzung → Zielliste und Kontext
- B1415 Menü zeigt Kürzel — Menüeintrag mit `kuerzel` → Eintrag mit `<kbd>` und zugänglicher Folge
- B1416 Kopf mit „Board“ und „Mehr ▾“, Einträge verlegt — Zielliste, Kontext → Kopf und Menü
- B1417 Menüknopf „≡“ unter 600 px — Breite, Zielliste → Menüknopf und Menü
- B1418 Folgemarke „g …“ — Folgezustand → Marke
- B1419 Wächter: Angebot über alle Ziele und Rollen — Rollen × Ziele → Abweichungsliste (leer)

Entscheidung und Varianten: [ADR-0093](../Dokumentation/ADRs/0093-hauptnavigation-und-seitenkuerzel-seiten-melden-ihr-ziel-selbst-an-nur-gebautes-und-erlaubtes-wird-angeboten-menue-mehr-und-g-folgen-aus-einer-liste-folgezustand-und-seitenweiter-ort-im-tastenregister-rechte-nur-als-anzeige.md), Baustein [A00148](../Dokumentation/Architektur/A00148-hauptnavigation-der-oberflaeche.md). Artboard: `Dokumentation/Wireframes/D0018.dc.html`, Abschnitte `#nav-kopf`, `#nav-mehr-admin`, `#nav-mehr-bearbeiter`, `#nav-mobil-admin`, `#nav-mobil-bearbeiter`, `#nav-folge` (freigegeben, PO 2026-12-14).

### Änderungen an bestehenden Klassen
- `tasten.js`: Ort `*`, Folgen, Konfliktprüfung in `registriere`
- `menue.js`: Vertragsteil `kuerzel` umsetzen
- `index.html`, `anmeldung.js`: „Benutzer“ aus dem Kontomenü, „Einrichten“ aus dem Kopf und dem Rückfall ins Kontomenü (ADR-0077 C)
- `board-sicht.js`: `setzeBoard` nach jedem Lesen

## Tests
Kein Interactor: die Interaction hat keinen Server-Weg. Alle Kriterien laufen als Browser-Tests, weil sie Browser-Eigenes prüfen (Tastatur, Fokus, Darstellung, Breite). Erster Test ist B1410 in der `Tastenprobe` mit gesteuerter Uhr (Playwright `Clock`), ohne Programm. Die Kriterien unter „Angebot nach Bestand und Recht“ deckt der Wächter B1419 als Abtastung über alle 13 Ziele und alle Rollen ab, mit Positivkontrolle.

## Abhängigkeiten
- Abhängig von: I0050 (Zuletzt benutztes Board, grün)
- Blockiert: I0162 Kürzelhilfe, I0254 Tastenkürzel ein- und ausschalten; das Zusatzkriterium von I0128, I0138, I0140, I0141, I0142, I0143, I0146, I0148, I0154

## Offene Fragen
- keine

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute gibt es keine Hauptnavigation: im Kopf stehen drei Platzhalter, die nur auf der Instanzseite erscheinen, „Benutzer“ hängt als Behelf im Kontomenü und „Einrichten“ als einzelner Link im Kopf. Die Folgen von kanbanD (`g p`, `g b`) wirken nirgends, weil das Tastenregister weder Folgen noch einen Ort für alle Seiten kennt. Wenn jede Seite ihr Ziel selbst anmeldet und Menü, Kürzel und Hilfe dieselbe Liste lesen, dann bietet kanbanE genau das an, was gebaut und erlaubt ist. So erreicht man jede Seite mit Tastatur, Maus und am Handy, wie es Zielbild 7 verlangt. Der Hebel liegt bei der Liste und nicht bei einzelnen Links: jede künftige Seite fügt mit einer Zeile ihr Kürzel hinzu, und ein totes oder verbotenes Ziel lässt den Wächter rot werden.

## Missing-Docs
- keine

## Notizen
- Fertig-Kriterium nach PO 2026-12-14 #161 (1) zugeschnitten: die übrigen neun Kürzel kommen mit ihren Seiten (Zusatzkriterium in der WBS).
- Bis I0162 gilt als „Kürzelhilfe“ die Liste des Tastenregisters (`tasten.liste(ort)`), aus der I0162 die Hilfe baut. Der Wächter prüft diese Liste.
- Der Schalter „Tastenkürzel ein/aus“ (WCAG 2.1.4) ist I0254 und gehört nicht zu dieser Anforderung (PO #161 (2)).
- Verworfene Alternativen (ADR-0093): feste Zieltabelle in `navigation.js`, weil jede spätere Seite sie ändern müsste und ein vergessenes Flag ein totes Ziel ergibt; `accesskey` des Browsers, weil er keine Folgen kennt; Navigationsmodell vom Server, weil der Server dann die Seiten der Oberfläche kennen müsste; Befehlspalette statt Folgen, weil sie F17 nicht erfüllt.
