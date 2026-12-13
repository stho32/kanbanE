---
id: R00132
status: Neu
datum: 2026-12-12
---

# R00132: Anwendungen binden — Bindung über die API, Reiter „Anwendungen“, Kopf der Board-Sicht, Meldung im Register

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) bindet sein Board an beliebig viele Anwendungen aus dem Register und löst Bindungen wieder; jeder, der das Board sieht, erkennt im Kopf der Board-Sicht, zu welchen Anwendungen es gehört („kd: kanbanD“). Eine Kopie des Boards ist an dieselben Anwendungen gebunden. Solange ein aktives oder archiviertes Board eine Anwendung bindet, kann der Superadmin sie nicht aus dem Register entfernen und erfährt, wie viele Boards sie halten; Bindungen gelöschter Boards halten nicht fest.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 6 („Die Arbeit hinter der Karte als Verweis“: das Board nennt das Repository, zu dem seine Karten gehören) und „Board-Administratoren richten ihre Boards selbst ein“; Zielbild 2 (Agenten ändern keine Board-Einstellungen: kein Weg mit API-Key).

Nicht Umfang (ADR-0083, PO #78): Bindungen mit API-Key ändern; Repository-Text oder Remotes im Kopf; Chips als Link; Liste der haltenden Boards im 409 (nur Zahlen); Weckruf bei Änderungen im Register (Kopf zeigt sie beim nächsten Laden).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Folgenwarnung](../Dokumentation/Domaenenwissen/D00055-folgenwarnung.md) (Kürzelwechsel, I0201)

Die Begriffe „Anwendung“, „Anwendungskürzel“ und „Bindung“ fehlen im Glossar — Eintrag durch den fachspezialist (WBS, Offene Fragen „Begriffe Anwendung …“).

## User Stories

Personen und Daten: Register mit `gw` „gitreviewA“, `kd` „kanbanD“ und `tr` „transcriptreviewA“; Boards „Entwicklung“ (aktiv), „Altprojekt“ (archiviert), „Weg“ (gelöscht), „Betrieb“ (aktiv, ungebunden) und „Geheim“ (nur `mi` sieht es). `mi` Mira Imhof (Administratorin von „Entwicklung“, „Betrieb“ und „Geheim“; hat einen API-Key), `tk` Tom Kraus (bearbeiten auf „Entwicklung“), `jb` Jonas Bauer (eingeladen auf „Entwicklung“), dazu der Superadmin ohne eigenes Recht auf den Boards.

### US-1

**Board über die API an Anwendungen binden und lösen** (F0089)

Als Administratorin eines Boards möchte ich mein Board an die Anwendungen binden, an denen sein Team arbeitet, damit jeder auf dem Board und jeder Agent weiß, zu welchem Repository die Karten gehören.

**Szenario: Binden**
- **Gegeben** „Entwicklung“ ist an keine Anwendung gebunden
- **Wenn** `mi` mit Sitzung „Entwicklung“ an `kd` bindet
- **Dann** antwortet die API mit `kd` „kanbanD“ als einziger gebundener Anwendung
- **Und** das Lesen von „Entwicklung“ nennt für `mi`, `tk`, `jb` und mit dem API-Key von `mi` genau `kd` „kanbanD“, ohne Repository-Text

**Szenario: Zweites Binden ändert nichts**
- **Gegeben** „Entwicklung“ ist an `kd` gebunden
- **Wenn** `mi` „Entwicklung“ noch einmal an `kd` bindet
- **Dann** ist die Antwort dieselbe wie beim ersten Binden
- **Und** der Verlauf von „Entwicklung“ hat keinen neuen Eintrag, und keine offene Sicht wird geweckt

**Szenario: Mehrere Anwendungen**
- **Gegeben** „Entwicklung“ ist an `kd` gebunden
- **Wenn** `mi` zusätzlich `gw` bindet
- **Dann** nennt das Board `gw` „gitreviewA“ und `kd` „kanbanD“ in dieser Reihenfolge

**Szenario: Ungebunden bleibt ungebunden**
- **Gegeben** im Register steht nur `kd`, „Betrieb“ wurde nie gebunden
- **Wenn** `tk` „Betrieb“ liest
- **Dann** nennt das Board keine Anwendung

**Szenario: Nicht registriertes Kürzel**
- **Gegeben** `xx` steht nicht im Register
- **Wenn** `mi` „Entwicklung“ an `xx` bindet oder die Bindung an `xx` löst
- **Dann** antwortet die API in beiden Fällen 400 `bindung.anwendung-unbekannt`, und „Entwicklung“ nennt weiter dieselben Anwendungen wie vorher

**Szenario: Kürzel in Großbuchstaben**
- **Gegeben** `kd` steht im Register, „Entwicklung“ ist an keine Anwendung gebunden
- **Wenn** `mi` „Entwicklung“ an `KD` bindet
- **Dann** antwortet die API 400 `anwendung.kuerzel-ungueltig`, und „Entwicklung“ ist an keine Anwendung gebunden

**Szenario: Kein Recht, kein Key**
- **Gegeben** „Entwicklung“ ist an keine Anwendung gebunden
- **Wenn** `tk` „Entwicklung“ an `kd` bindet, oder `mi` es mit ihrem API-Key versucht, oder `tk` „Geheim“ an `kd` bindet
- **Dann** antwortet die API 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 404 `board.nicht-gefunden`, und kein Board ist danach gebunden

**Szenario: Lösen, auch durch den Superadmin**
- **Gegeben** „Entwicklung“ ist an `gw` und `kd` gebunden
- **Wenn** der Superadmin die Bindung an `gw` löst, ohne Administrator von „Entwicklung“ zu sein
- **Dann** antwortet die API 204, und „Entwicklung“ nennt nur noch `kd`

**Szenario: Kürzel geändert**
- **Gegeben** „Entwicklung“ ist an `kd` gebunden
- **Wenn** der Superadmin `kd` in `kx` ändert (I0201) und `jb` „Entwicklung“ danach liest
- **Dann** nennt das Board `kx` „kanbanD“

### US-2

**Kopie trägt die Bindungen; Entfernen hält an Bindungen fest** (F0089)

Als Superadmin möchte ich eine Anwendung erst entfernen können, wenn kein aktives oder archiviertes Board sie mehr bindet, damit kein Board stillschweigend seinen Verweis verliert und ich weiß, wo ich nachsehen muss.

**Szenario: Kopie trägt die Einstellung**
- **Gegeben** „Entwicklung“ ist an `gw` und `kd` gebunden, „Betrieb“ an keine
- **Wenn** `mi` beide Boards dupliziert
- **Dann** ist die Kopie von „Entwicklung“ an `gw` und `kd` gebunden und die Kopie von „Betrieb“ an keine, und die Originale sind unverändert

**Szenario: Entfernen scheitert mit Zahl**
- **Gegeben** `kd` ist an „Entwicklung“ (aktiv), „Altprojekt“ (archiviert) und „Weg“ (gelöscht) gebunden
- **Wenn** der Superadmin `kd` aus dem Register entfernt
- **Dann** antwortet die API 409 `anwendung.gebunden` mit `boards: 1` und `archiviert: 1` (3 Bindungen, davon 1 an einem gelöschten Board, das nicht hält: 1 aktiv + 1 archiviert)
- **Und** `kd` steht weiter im Register

**Szenario: Gelöschte Boards halten nicht**
- **Gegeben** `kd` ist nur noch an „Weg“ (gelöscht) gebunden
- **Wenn** der Superadmin `kd` entfernt
- **Dann** gelingt es, und keine Bindung zeigt danach mehr auf `kd`

### US-3

**Anwendungen im Reiter „Anwendungen“ ankreuzen** (F0090)

Als Administratorin eines Boards möchte ich die Anwendungen meines Boards in „Einrichten“ ankreuzen, damit ich die Bindung ohne API pflegen kann.

**Szenario: Ankreuzen und abhaken**
- **Gegeben** „Entwicklung“ ist an `kd` gebunden
- **Wenn** `mi` „Einrichten · Anwendungen“ öffnet, `gw` ankreuzt und `kd` abhakt
- **Dann** sah sie vorher `gw`, `kd`, `tr` mit Kürzel und Name, `kd` als gebunden, und danach zeigt die Seite `gw` als gebunden und `kd` nicht, jeweils mit dem Stand, den der Server gemeldet hat
- **Und** ein zweites Fenster mit derselben Seite zeigt diesen Stand ohne Neuladen

**Szenario: Leeres Register**
- **Gegeben** das Register ist leer
- **Wenn** `mi` „Einrichten · Anwendungen“ öffnet
- **Dann** sagt die Seite, dass es keine Anwendungen gibt und der Superadmin das Register pflegt

**Szenario: Inzwischen geändert**
- **Gegeben** `mi` hat die Seite offen, und der Superadmin hat `gw` inzwischen entfernt
- **Wenn** `mi` `gw` ankreuzt
- **Dann** sagt eine Meldung in Worten, dass es die Anwendung nicht mehr gibt, und die Liste zeigt den aktuellen Stand ohne `gw`

**Szenario: Kein Zugang ohne Administratorrecht**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** `tk` „Einrichten“ öffnet oder die Adresse von „Einrichten · Anwendungen“ direkt aufruft
- **Dann** sieht er keinen Zugang „Anwendungen“ bzw. die Meldung „kein Recht“ mit einem Weg zurück zum Board

### US-4

**Gebundene Anwendungen im Kopf der Board-Sicht** (F0091)

Als Eingeladener auf einem Board möchte ich im Kopf der Board-Sicht sehen, zu welchen Anwendungen das Board gehört, damit ich ohne Nachfragen weiß, in welchem Repository die Arbeit hinter den Karten liegt.

**Szenario: Kopf nennt Kürzel und Name**
- **Gegeben** „Entwicklung“ ist an `kd` und `gw` gebunden
- **Wenn** `jb` die Board-Sicht von „Entwicklung“ öffnet
- **Dann** stehen neben dem Titel „gw: gitreviewA“ und „kd: kanbanD“ in dieser Reihenfolge, als Text und nicht als Link

**Szenario: Ungebunden**
- **Gegeben** „Betrieb“ ist an keine Anwendung gebunden
- **Wenn** `tk` die Board-Sicht von „Betrieb“ öffnet
- **Dann** nennt der Kopf keine Anwendung

**Szenario: Live**
- **Gegeben** `jb` hat die Board-Sicht von „Entwicklung“ offen
- **Wenn** `mi` „Entwicklung“ an `tr` bindet
- **Dann** erscheint „tr: transcriptreviewA“ in der Sicht von `jb` ohne Neuladen

**Szenario: Schmaler Bildschirm**
- **Gegeben** „Entwicklung“ ist an 12 Anwendungen gebunden, eine davon mit einem Namen aus 60 Zeichen
- **Wenn** `jb` die Board-Sicht bei 320 px Breite öffnet
- **Dann** stehen die Anwendungen in einer eigenen Zeile unter dem Titel, der Umschalter der Sicht bleibt sichtbar und bedienbar, und der lange Name ist gekürzt, aber als Ganzes zugänglich

### US-5

**Register nennt, wo eine Anwendung gebunden ist** (F0092)

Als Superadmin möchte ich beim Entfernen einer gebundenen Anwendung im Register lesen, wie viele aktive und archivierte Boards sie halten, damit ich weiß, was vor dem Entfernen zu lösen ist.

**Szenario: Aktive und archivierte**
- **Gegeben** `kd` ist an „Entwicklung“ (aktiv) und „Altprojekt“ (archiviert) gebunden
- **Wenn** der Superadmin `kd` im Register entfernt und bestätigt
- **Dann** bleibt der Eintrag, und in seiner Zeile steht, dass kanbanD an 1 aktives Board und 1 archiviertes Board gebunden ist und diese Bindungen zuerst zu lösen sind, und dass ein archiviertes Board dafür zuerst zurückzuholen oder zu löschen ist

**Szenario: Nur archivierte**
- **Gegeben** `kd` ist nur an zwei archivierte Boards gebunden
- **Wenn** der Superadmin `kd` entfernt und bestätigt
- **Dann** nennt die Meldung nur die 2 archivierten Boards und dass sie zuerst zurückzuholen oder zu löschen sind

**Szenario: Eine einzige Bindung**
- **Gegeben** `kd` ist nur an „Entwicklung“ (aktiv) gebunden
- **Wenn** der Superadmin `kd` entfernt und bestätigt
- **Dann** steht in der Zeile, dass kanbanD an 1 aktives Board gebunden ist und diese Bindung (Einzahl) zuerst zu lösen ist

## Funktionale Anforderungen
- Ein Board ist an genau die Anwendungen gebunden, die ein Administrator oder der Superadmin gebunden und nicht wieder gelöst hat; ohne Bindung an keine.
- Binden und Lösen geschehen je Anwendung einzeln; dieselbe Handlung ein zweites Mal ändert nichts und meldet nichts.
- Binden und Lösen sind nur mit Sitzung möglich; ein API-Key bekommt dafür nie Zugang.
- Binden und Lösen nehmen das Kürzel nur in der registrierten Schreibweise an (kein Umschreiben, `KD` ist ungültig); ein gültig geformtes, aber nicht registriertes Kürzel weisen beide gleich ab.
- Bindungen eines archivierten Boards löst niemand, auch der Superadmin nicht; das Board wird dafür zurückgeholt oder gelöscht.
- Die Bindung verweist auf die Anwendung, nicht auf ihr Kürzel; ein geänderter Kürzel erscheint überall ohne Änderung der Bindung.
- Jeder, der ein Board sieht, liest seine Anwendungen mit Kürzel und Name, nie mit Repository-Text.
- Eine Kopie des Boards trägt dieselben Bindungen.
- Eine Anwendung, die ein aktives oder archiviertes Board bindet, ist nicht entfernbar; die Abweisung nennt beide Zahlen; Bindungen gelöschter Boards entfallen beim Entfernen.
- Jede Bindungsänderung ist ein Ereignis im Verlauf des Boards und weckt offene Sichten.

## Nicht-funktionale Anforderungen
- Sicherheit: Abweisungsfolge Sitzung → Pfad → Sichtbarkeit (404) → Recht (403) → Körper → Register (400), keine Abweisung schreibt oder weckt; der Weckruf trägt weder Name noch Kürzel noch Id der Anwendung (Rahmen genau `id, art, board, zeit`); die Abweisung `anwendung.gebunden` trägt genau die Zusatzfelder `boards` und `archiviert` (ganze Zahlen ≥ 0, mindestens eine > 0), nie Titel, Slug oder Liste von Boards; Namen erscheinen in der Oberfläche nur als Text.
- Nebenläufigkeit: Binden, Duplizieren und Entfernen einer Anwendung lassen nie eine Bindung auf eine entfernte Anwendung zurück und verklemmen sich nicht; kein Weg hält eine Sperre, während er auf den Körper einer Anfrage wartet (Körper vor der Sperre geprüft, höchstens 1 Byte gelesen, mit Mindestrate).
- Performance: das Lesen der Anwendungen eines Boards ist eine Abfrage, unabhängig von der Zahl der Bindungen (Abfragezähler 1 bei 0, 1, 10 Bindungen).
- Benutzerfreundlichkeit: Reiter und Kopf bei 360 bzw. 320 px ohne waagrechtes Scrollen, hell und dunkel mit Kontrast 4,5:1, per Tastatur bedienbar.

## Akzeptanzkriterien

### Anwendungen eines Boards über die API binden und lösen (F0089)
- [ ] Gegeben „Entwicklung“ ungebunden, wenn `mi` mit Sitzung an `kd` bindet, dann antwortet die API 200 mit `kd` „kanbanD“, und das Lesen von „Entwicklung“ nennt für `mi`, `tk`, `jb` und mit API-Key genau `kd` „kanbanD“ ohne Repository-Text.
- [ ] Gegeben „Entwicklung“ an `kd`, wenn `mi` noch einmal an `kd` bindet, dann ist die Antwort gleich, und es entsteht kein Ereignis und kein Weckruf; ebenso beim Lösen einer nicht gebundenen Anwendung.
- [ ] Gegeben „Entwicklung“ an `kd`, wenn `mi` `gw` bindet, dann nennt das Board `gw`, `kd` in dieser Reihenfolge.
- [ ] Gegeben im Register nur `kd` und „Betrieb“ nie gebunden, wenn „Betrieb“ gelesen wird, dann nennt es keine Anwendung.
- [ ] Gegeben `xx` nicht registriert, wenn `mi` an `xx` bindet bzw. die Bindung an `xx` löst, dann jeweils 400 `bindung.anwendung-unbekannt` (beim Lösen kein stilles 204), und nichts ändert sich.
- [ ] Gegeben `kd` registriert, wenn `mi` an `KD` bzw. `Kd` bindet, dann 400 `anwendung.kuerzel-ungueltig` ohne Umschreiben auf `kd`, gleich für „Entwicklung“, „Geheim“ und ein Board, das es nicht gibt, und nichts ändert sich.
- [ ] Gegeben „Entwicklung“ ungebunden, wenn `mi` an `kd` mit Körper `{}` bzw. mit 1 Byte `x` bindet, dann 400 `anfrage.ungueltig`, und keine Bindung entsteht.
- [ ] Gegeben `mi` bindet „Entwicklung“ an `kd` und sendet den angekündigten Körper (1 000 000 Byte) mit 1 Byte je Sekunde, nie vollständig, wenn währenddessen ein zweiter Administrator den Titel von „Entwicklung“ ändert und der Superadmin `tr` aus dem Register entfernt, dann antworten beide, ohne auf das Binden zu warten, und das Binden endet als Abweisung ohne Bindung.
- [ ] Gegeben „Entwicklung“ ungebunden, wenn `tk` bindet, `mi` es mit API-Key versucht bzw. `tk` „Geheim“ bindet, dann 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 404 `board.nicht-gefunden`, und keine Bindung entsteht; ein archiviertes oder gelöschtes Board antwortet beim Binden und Lösen 404 für jeden, auch für `mi` und den Superadmin, und seine Bindungen bleiben.
- [ ] Gegeben „Entwicklung“ an `gw` und `kd`, wenn der Superadmin ohne Boardrecht `gw` löst, dann 204, und das Board nennt nur `kd`.
- [ ] Gegeben „Entwicklung“ an `kd`, wenn der Superadmin `kd` in `kx` ändert, dann nennt das Board beim nächsten Lesen `kx` „kanbanD“, und der Verlauf von „Entwicklung“ ist unverändert.
- [ ] Gegeben „Entwicklung“ an `gw` und `kd` und „Betrieb“ ungebunden, wenn `mi` beide dupliziert, dann ist die eine Kopie an `gw` und `kd`, die andere an keine Anwendung gebunden (Kopie trägt die Einstellung).
- [ ] Gegeben `kd` an „Entwicklung“ (aktiv), „Altprojekt“ (archiviert) und „Weg“ (gelöscht), wenn der Superadmin `kd` entfernt, dann 409 `anwendung.gebunden` mit `boards: 1`, `archiviert: 1` (3 − 1 gelöschtes = 2 haltende, getrennt 1 + 1) und keinem weiteren Zusatzfeld (kein Titel, kein Slug, keine Liste), und `kd` bleibt im Register samt allen drei Bindungen, auch der von „Weg“.
- [ ] Gegeben `kd` nur an „Weg“ (gelöscht), wenn der Superadmin `kd` entfernt, dann gelingt es, und keine Bindung zeigt mehr auf `kd`.
- [ ] Gegeben `kd` ist zugleich Herkunft einer Aufgabe und an „Entwicklung“ gebunden, wenn der Superadmin `kd` entfernt, dann antwortet die API wie bisher 409 `anwendung.verwendet`; erst ohne Herkunft folgt `anwendung.gebunden`.
- [ ] Gegeben `mi` bindet „Entwicklung“ an `kd` bzw. dupliziert ein an `kd` gebundenes Board, während der Superadmin `kd` entfernt, wenn beide in beliebiger Reihenfolge abschließen, dann gilt genau eines: die Bindung bzw. Kopie trägt `kd`, oder `kd` ist entfernt und nichts verweist darauf; keine Handlung bricht mit einem Fehler 500 ab.

### Reiter „Anwendungen“ in „Einrichten“ (F0090)
- [ ] Gegeben das Register `gw`, `kd`, `tr` und „Entwicklung“ an `kd`, wenn `mi` „Einrichten · Anwendungen“ öffnet, dann sieht sie die drei Anwendungen mit Kürzel und Name in Kürzelfolge und `kd` als gebunden.
- [ ] Gegeben dieselbe Lage, wenn `mi` `gw` ankreuzt und `kd` abhakt, dann zeigt die Seite nach jeder Antwort den Stand des Servers, und ein zweites Fenster mit derselben Seite zeigt ihn ohne Neuladen.
- [ ] Gegeben ein leeres Register, wenn `mi` die Seite öffnet, dann sagt sie, dass der Superadmin das Register pflegt.
- [ ] Gegeben `gw` inzwischen entfernt, ihr Recht entzogen bzw. „Entwicklung“ archiviert, wenn `mi` ankreuzt, dann erscheint eine Meldung in Worten, und die Seite lädt den Stand neu.
- [ ] Gegeben `tk` (bearbeiten) und `jb` (eingeladen), wenn sie „Einrichten“ öffnen bzw. die Adresse direkt aufrufen, dann gibt es keinen Zugang „Anwendungen“ bzw. „kein Recht“ mit Weg zurück zum Board.
- [ ] Gegeben eine Anwendung mit dem Namen `<b>x</b>`, wenn die Seite sie zeigt, dann erscheint der Name als Text.
- [ ] Gegeben 360 px Breite, hell und dunkel, wenn `mi` die Seite per Tastatur bedient, dann ist alles ohne waagrechtes Scrollen erreichbar und mit Kontrast 4,5:1 lesbar.

### Gebundene Anwendungen im Kopf der Board-Sicht (F0091)
- [ ] Gegeben „Entwicklung“ an `kd` und `gw`, wenn `jb` die Board-Sicht öffnet, dann stehen neben dem Titel „gw: gitreviewA“ und „kd: kanbanD“ in dieser Reihenfolge als Text, nicht als Link.
- [ ] Gegeben „Betrieb“ ungebunden, wenn die Board-Sicht geöffnet wird, dann nennt der Kopf keine Anwendung.
- [ ] Gegeben `jb` hat „Entwicklung“ offen, wenn `mi` `tr` bindet bzw. `kd` löst, dann zeigt seine Sicht „tr: transcriptreviewA“ bzw. `kd` nicht mehr, ohne Neuladen.
- [ ] Gegeben `kd` in `kx` geändert, wenn die Board-Sicht neu geladen wird, dann zeigt der Kopf „kx: kanbanD“.
- [ ] Gegeben eine Anwendung mit dem Namen `<b>x</b>`, wenn der Kopf sie zeigt, dann erscheint der Name als Text.
- [ ] Gegeben 12 gebundene Anwendungen, eine mit einem Namen aus 60 Zeichen, wenn die Board-Sicht bei 320 px geöffnet wird, dann stehen die Anwendungen in einer eigenen Zeile, der Umschalter bleibt sichtbar und per Tastatur bedienbar, und der lange Name ist gekürzt, aber als Ganzes zugänglich.

### Register meldet eine gebundene Anwendung (F0092)
- [ ] Gegeben `kd` an einem aktiven und einem archivierten Board, wenn der Superadmin `kd` im Register entfernt und bestätigt, dann bleibt der Eintrag, und seine Zeile sagt „kanbanD ist an 1 aktives Board und 1 archiviertes Board gebunden. Löse zuerst diese Bindungen.“ und dass ein archiviertes Board dafür zurückzuholen oder zu löschen ist.
- [ ] Gegeben `kd` nur an 2 archivierten Boards, wenn der Superadmin `kd` entfernt, dann nennt die Meldung nur die 2 archivierten Boards („kanbanD ist an 2 archivierte Boards gebunden.“) und dass sie zurückzuholen oder zu löschen sind.
- [ ] Gegeben `kd` an 3 aktiven Boards, wenn der Superadmin `kd` entfernt, dann nennt die Meldung nur die 3 aktiven Boards („kanbanD ist an 3 aktive Boards gebunden. Löse zuerst diese Bindungen.“) und kein Zurückholen oder Löschen.
- [ ] Gegeben `kd` an genau 1 aktiven Board, wenn der Superadmin `kd` entfernt, dann sagt die Meldung „kanbanD ist an 1 aktives Board gebunden. Löse zuerst diese Bindung.“ (Einzahl).

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Boards/Anwendungen/` (A00135: je Handlung ein Interactor, Repository, Lesestelle `Anwendungsbindungen`); Zählen beim Entfernen in `Source/KanbanE.BL/Anwendungsregister/AnwendungRepository.cs`; Kopierschritt in `Boardkopie/Boardteile.cs`; Web-Adapter und Zusammenbau in `Source/KanbanE.Web/Boards/` (`Boardsichtantwort`); Oberfläche in `Source/KanbanE.Web/wwwroot/` (Reiter „Anwendungen“ in der Vorlage `board-einrichten-navigation` von `index.html` — heute deaktiviert zwischen „Klassen“ und „Termine“, Leiste Allgemein · Spalten · Klassen · Anwendungen · Termine · Berichte · Fever · Transkripte · Rechte —, Kopf der Board-Sicht, `anwendungen.js` für das Register); Migration `Source/KanbanE.BL/Migrationen/0044_board_anwendung.sql` (0044 ist am 2026-12-13 über alle Zweige frei: 0040 und 0041 auf `main`, 0042 #81, 0043 #288; ist sie beim Bau vergeben, die nächste freie); Tests spiegeln die Themenordner (Integration, Akzeptanz über API- und Browser-Treiber).

## Technische Überlegungen

### Ablauf
1. **Binden / Lösen** (ADR-0083 Entscheidungen 2, 3, 5)
   - 1.1 Sitzung (Key → 403 in der Middleware, vor Pfad und Board) → Kürzel nach `Anwendungskuerzel` (400 vor jeder Abfrage; keine Normalisierung, `KD` → 400 `anwendung.kuerzel-ungueltig`)
   - 1.2 Sicht und Recht **ohne Sperre** lesen über einen `Anwendungsbindungszugang`, der wie `Terminzugang` und `Berichtsbasiszugang` nur den gemeinsamen `Boardeinstellungszugang` (`Boards/Einstellungen/`, auf `main`, ADR-0082) ruft und dessen Abweisungen abbildet — keine eigene Sperre der Boardzeile, keine Kopie → 404 (nicht sichtbar, archiviert, gelöscht — auch für den Superadmin) / 403
   - 1.3 Körper **vor jeder Sperre** prüfen: höchstens 1 Byte lesen, mit Mindestrate; nicht leer → 400 `anfrage.ungueltig`, Mindestrate unterschritten → Abbruch ohne Wirkung
   - 1.4 Transaktion: Boardzeile `UPDLOCK, ROWLOCK`, Recht und Boardzustand **unter der Sperre erneut** lesen → 404 / 403
   - 1.5 Kürzel → Id unter `UPDLOCK, HOLDLOCK, FORCESEEK` auf dem Primärschlüssel der Anwendung (unbekannt → 400 `bindung.anwendung-unbekannt`, beim Binden und beim Lösen)
   - 1.6 `INSERT … WHERE NOT EXISTS` bzw. `DELETE`; nur bei Änderung ein Ereignis per `anwendungId`, Commit, Weckruf mit Rahmen `id, art, board, zeit` (ohne `anwendungId`, Name, Kürzel)
2. **Lesen** (Entscheidung 4): `Anwendungsbindungen.LiesAsync(boardId)` — eine Anweisung mit Join auf `dbo.Anwendung`, nach Kürzel binär; der Host fügt `anwendungen` in die Boardantwort ein
3. **Duplizieren** (Entscheidung 6): Anwendungen der Vorlage sperren, dann eine `INSERT … SELECT`
4. **Entfernen einer Anwendung** (Entscheidung 5): nach Registersperre und Herkunftszählung die Bindungen zählen (aktiv/archiviert getrennt, Join auf `dbo.Board` ohne Sperrhinweis); > 0 → 409 mit genau `boards`, `archiviert` über `Zusatzfelder` (A00121), nichts gelöscht; sonst Bindungen gelöschter Boards löschen, Anwendung entfernen (eine Transaktion); 547 → 409

### Grobentwurf

**Wichtige Einstiegsstellen:** `PUT|DELETE /api/boards/{slug}/anwendungen/{kuerzel}`; Feld `anwendungen` in `GET /api/boards/{slug}`; `DELETE /api/anwendungen/{kuerzel}` (bestehend, neuer Ausgang); Reiter „Anwendungen“ unter „Einrichten“ (D0008); Kopf der Board-Sicht (D0007); Registerzeile (D0004); Strom-Weckrufe `board.anwendung-gebunden|-geloest`.

**Vorplanung** (Bubbles der WBS, B1282–B1296 — welche es am Ende werden, entscheidet der entwickler):
- F0089: Migration (B1282) · Lesestelle und Boardantwort (B1283) · `AnwendungBinden` (B1284) · `AnwendungLoesen` (B1285) · Ereignisse, Weckruf, Protokoll (B1286) · Endpunkte (B1287) · Duplizieren (B1288) · Entfernen zählt Bindungen (B1289) · Wettlauf mit Haken (B1290)
- F0090: Reiter mit Ankreuzliste (B1291) · Ankreuzen sendet (B1292) · Nachladen bei Weckruf (B1293)
- F0091: Chips im Kopf (B1294) · Nachladen bei Weckruf (B1295)
- F0092: 409 `anwendung.gebunden` in der Registerzeile (B1296)

Klassen nach A00135:
- `AnwendungBinden`, `AnwendungLoesen` (Interactor je Handlung) — Ergebnis als geschlossene Menge `Gebunden | Geloest | Unveraendert | AnwendungUnbekannt | KeinRecht | BoardUnbekannt`.
- `Anwendungsbindungen` (Lesestelle) — `LiesAsync(boardId)` → `Anwendungsbindungsliste` (Kürzel, Name; benannte Collection).
- `BoardAnwendungRepository` (Ressourcenzugriff) — einziger Schreiber von `dbo.BoardAnwendung`; `BindungenKopierenAsync`.

Artboards (Quelle der Darstellung, keine Kriterien): `Dokumentation/Wireframes/D0008.dc.html` — Abschnitt „Einrichten · Anwendungen“ fehlt (bisher nur deaktivierter Reiter); `D0007.dc.html` — Kopf ohne Anwendungen; `D0004.dc.html` `#anwendungen-in-gebrauch` — nur Variante Herkunft. Der gestalter ergänzt alle drei vor dem Bau der jeweiligen Oberfläche (Zustände im Bericht 78-planer-1); Vorlagen `Dokumentation/Auftrag/Wireframes/BoardEinrichten.html` (Ankreuzliste) und `Board.html` (Chips).

### Änderungen an bestehenden Klassen
- `AnwendungRepository.EntferneUnterSperreAsync` (Zählen der Bindungen, Ausgang `Gebunden`, Löschen der Bindungen gelöschter Boards, 547 → 409); `Boardsichtantwort` (`anwendungen`); `Boardteile` (Eintrag `dbo.BoardAnwendung`); `Strommeldung.ZusatzfelderJeArt` (zwei Arten ohne Zusatzfelder); Fehlerform-Zusatzfelder (`boards`, `archiviert` für `anwendung.gebunden`); `anwendungen.js` (Meldung `anwendung.gebunden`); Pfadwertregeln A00130 (`{kuerzel}` unter `/api/boards/{slug}/anwendungen`).

## Tests
Nach Skill `test-pyramide`: Integration gegen SQL Server für Migration, Lesestelle (Abfragezähler), Interactors, Zählen beim Entfernen, Duplizieren mit Wächter und Wettlauf mit Haken (beide Reihenfolgen, Mutanten ohne Sperre); Akzeptanz über den API-Treiber für Wege, Abweisungsfolge, Zugangsgrenze und Fehlerform (alle Kriterien von F0089); Modultests mit verzögert antwortendem Fake für Ankreuzen und Registermeldung; Browser-E2E nur für Darstellung, Recht, Umbruch und Live-Nachladen (F0090, F0091) — Begründung: Browser-Eigenes, kein Hot Path.

## Abhängigkeiten
- Abhängig von: I0024 Register der Anwendungen (grün), I0050 Board ansehen (grün), I0084 Board duplizieren (grün), I0201 Kürzel einer Anwendung ändern (grün, für das Kriterium „Kopf zeigt das neue Kürzel“), I0077 Klassen des Boards (`Boardeinstellungszugang` auf `main`, ADR-0082); innerhalb: F0090, F0091, F0092 brauchen F0089 und sind untereinander unabhängig.
- Vor dem Bau von F0089: Angriffsmatrix (security-reviewer) — liegt vor: `Dokumentation/Sicherheit/Angriffsmatrix-I0078.md` (Commit 0ae57774); ihre Entscheidungen E1–E8 sind hier eingearbeitet.
- Vor dem Bau von F0090, F0091, F0092: Artboards D0008 „Einrichten · Anwendungen“, D0007 Kopf mit Anwendungen, D0004 `#anwendungen-in-gebrauch` Variante gebunden (gestalter, Freigabe product-owner).
- Blockiert: nichts unmittelbar; Agenten, die das Repository eines Boards suchen, lesen künftig `anwendungen` im Boardlesen.

## Offene Fragen
- PO #78 (1) mehrere Anwendungen je Board, (2) aktive und archivierte Boards halten fest, gelöschte nicht — entschieden; die Kriterien folgen ihnen.
- Glossar: „Anwendung“, „Anwendungskürzel“, „Bindung“ — fachspezialist.
- Registermeldung bei archivierten Boards: der Satz „zurückholen oder löschen“ (Angriffsmatrix E4) ist im freigegebenen Artboard D0004 nicht gezeichnet — Wortlaut durch den gestalter, Freigabe product-owner vor B1296; bis dahin prüfen die Kriterien von F0092 nur, dass die Meldung es sagt.
- Eckpunkte für die Angriffsmatrix (security-reviewer, vor dem Bau von F0089), aus A00135: Key an beiden Wegen (403 vor Pfad und Board); Eingeladener, Bearbeiter, Superadmin auf fremdem Board; nicht sichtbares, archiviertes, gelöschtes Board (404 ohne Orakel); Kürzel in Pfad-Randformen; Wettlauf Binden und Duplizieren gegen Entfernen; Name mit Markup in Kopf, Reiter und Registermeldung; Weckruf ohne Name und Kürzel.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute weiß ein Board nicht, zu welcher Anwendung seine Karten gehören: wer „Entwicklung“ öffnet, muss das Repository erfragen, und ein Agent kann es nur aus Herkunftsverweisen einzelner Karten erraten; zugleich lässt sich jede Anwendung aus dem Register entfernen, obwohl ADR-0040 zugesagt hat, dass Bindungen sie festhalten. Weil die Bindung als eigene Zeile je Board und Anwendung über die Id gespeichert wird, nennt jedes Lesen des Boards Kürzel und Name — auch nach einem Kürzelwechsel —, und der Kopf zeigt sie jedem, der das Board sieht. Weil das Entfernen die haltenden Boards zählt und beide Zahlen meldet, verliert kein Board seinen Verweis still, und der Superadmin weiß, wo er lösen muss. Der Hebel liegt an der Bindung selbst und nicht erst an der Anzeige: ohne gespeicherte Bindung gäbe es keine Kopie, keinen Schutz beim Entfernen und keine eine Lesestelle für Kopf, Reiter und Agenten.

## Missing-Docs
- Dass der Join auf `dbo.Board` ohne Sperrhinweis unter RCSI beim Zählen keinen Wartekreis mit dem Binder bildet, ist nicht belegt — die Wettlaufprobe B1290 entscheidet (ADR-0083 „Erprobt durch“).

## Notizen

**Verworfene Alternativen** (ADR-0083 Entscheidungen 1, 2): Spalte `Board.AnwendungId` (nur eine Anwendung, widerspricht Vorlage und PO #78 (1)); Kürzeltext (ADR-0049); Schlüssel/Wert-Einstellung (kein Fremdschlüssel); Mengenersatz per `PUT` (verlorene Änderungen zweier Administratoren); `POST` mit Kürzel im Körper (kein Gewinn gegenüber dem geprüften Pfadwert).

**Schnitt** (planer #78): vier Slices nach „Schnittstellen“ und „Rollen“ — F0089 Kern über die API (erfüllt das Fertig-Kriterium von I0078 ohne Oberfläche), F0090 Reiter (Administrator, D0008), F0091 Kopf (jeder Sehende, D0007), F0092 Registermeldung (Superadmin, D0004). Kopie und Zählen beim Entfernen bleiben in F0089: ohne `Boardteile`-Eintrag ist der Wächter aus ADR-0066 rot, ohne Zählung endet das Entfernen einer gebundenen Anwendung am Fremdschlüssel mit 500. Verworfen: Schnitt „Regeln“ (409 erst ohne Zahl, dann mit) — der Fehlervertrag würde zweimal geändert.

**Review planer #78-2** (2026-12-12): PO-Freigabe D0004 (Wortlaut „1 aktives Board und 1 archiviertes Board“, Einzahl „diese Bindung“) und Angriffsmatrix-Entscheidungen nach Empfehlung eingearbeitet — E1 Körper vor der Sperre, Sicht/Recht erst ohne, dann unter der Sperre (Ablauf 1.2–1.4); E2 Lösen eines nicht registrierten Kürzels 400; E3 Form vor jeder Abfrage (schon 1.1); E4 archivierte Boards löst auch der Superadmin nicht, Registermeldung nennt „zurückholen oder löschen“; E5 409 genau `boards`, `archiviert`; E6 Weckruf `id, art, board, zeit`; E7 gemeinsamer Zugang (schon 1.2); E8 keine Normalisierung.

**Reihenfolge der Abweisungen beim Entfernen** (planer #78, nach Empfehlung): Herkunft (`anwendung.verwendet`) vor Bindung (`anwendung.gebunden`) — der bestehende Vertrag bleibt unverändert, der neue Ausgang kommt dahinter.

Umfang (Zählung aus der WBS, Untergrenze je Bubble 2): F0089 9 Bubbles, F0090 3, F0091 2, F0092 1 — 15 Bubbles, davon 8 mit Aufwand `2`, 7 mit `2-4` (gezählt; Bandbreite 30–44 Einheiten, Hypothese über die Bubble-Größe, kein Urteil).

**Abgleich mit main** (planer #78-3, 2026-12-13, nach Rebase auf main): Kennung R00127 → R00132 (R00127 trägt auf `main` #286); Zugang über den `Boardeinstellungszugang` auf `main` statt `Spaltenzugang`; Reiter „Anwendungen“ steht in der Leiste von `main` zwischen „Klassen“ und „Termine“; Migrationsnummer 0044.
