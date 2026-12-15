---
id: R00040
status: Neu
datum: 2026-12-02
---

# R00040: Rechte eines Boards vergeben und entziehen

## Beschreibung

Ein Administrator eines Boards (und der Superadmin) sieht auf der Rechte-Seite des Boards, wer welche Stufe hat, sucht einen Kollegen, gibt ihm ein Recht („eingeladen“, „bearbeiten“ oder „Administrator“), ändert die Stufe und entzieht das Recht wieder. Der Entzug wirkt auf der nächsten Anfrage, ein offenes Board des Entzogenen endet sofort mit der Meldung „Du hast keinen Zugriff mehr auf dieses Board.“, und jede Vergabe, Änderung und jeder Entzug steht als Ereignis in der Historie des Boards. Ein Board behält immer mindestens einen Administrator: der letzte kann sich das Recht weder nehmen noch durch eine Herabstufung verlieren.

Diese Anforderung deckt Karte #87 (I0087) und die **Operation** von I0088 „Letzter Administrator bleibt“ ab (Kriterium 4); I0089 (Durchsetzung „eingeladen heißt nur sehen“ an jedem Schreibweg) und I0090 (Berichte, Portfolio, Suche über Aufgaben) bleiben bei ihren Karten, der Entzug wirkt dort, weil jeder bestehende Weg die Rechte je Anfrage frisch liest.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer mit Rechten je Board: eingeladen, bearbeiten, Administrator; Board-Administratoren vergeben die Rechte; Agenten ändern keine Board-Einstellungen), Nutzer und Nutzen („Board-Administratoren richten ihre Boards selbst ein und vergeben die Rechte darauf“), Leitplanke 3 (Oberfläche spricht nur über die REST-API und den Ereignisstrom; Gestaltung vor dem Bau freigegeben), 6 (ein Agent darf nie mehr als sein Benutzer), 7 (jede Aktion eine Transaktion, die Historie wird nie geändert) und 11 (nie persönliche Eingaben im Protokoll); dazu der Auftrag des Betreibers „vollständige und nutzbare GUI“.

### Domänenbezug
- [Administrator (eines Boards)](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt (zentrale Hilfe der Testsprache). Das Board „Entwicklung“ legt `mi` „Mira Imhof“ an und ist damit seine Administratorin (R00006); weitere Benutzer entstehen über `POST /api/benutzer`: `jb` „Jonas Bauer“, `tk` „Tom Kraus“, `ab` „Anna Berg“, `fr` „Frank Rau“. Bestände wie „300 Berechtigte“ stellt die Testumgebung her.

### US-1

**Eine Administratorin gibt Rechte**

Als Administratorin des Boards „Entwicklung“ (`mi`) möchte ich Kollegen eine der drei Stufen geben, damit sie das Board sehen, daran arbeiten oder es mit mir verwalten, ohne dass ich die Datenbank öffne.

**Szenario: Drei Kollegen einladen, einem das Recht wieder nehmen**
- **Gegeben** `mi` ist als Administratorin von „Entwicklung“ angemeldet; `jb`, `tk` und `ab` haben kein Recht auf das Board
- **Wenn** `mi` `jb` „eingeladen“, `tk` „bearbeiten“ und `ab` „Administrator“ gibt und danach `tk` das Recht entzieht
- **Dann** sieht `jb` das Board (mit der Stufe „eingeladen“), `ab` kann seinerseits Rechte vergeben und entziehen, und `tk` bekommt auf das Board 404 und findet es nicht mehr im Umschalter
- **Und** die Ereignisse des Boards nennen in dieser Reihenfolge `recht.gewaehrt` für `jb` „eingeladen“, `tk` „bearbeiten“ und `ab` „Administrator“ und `recht.entzogen` für `tk` „bearbeiten“, je mit Benutzer-Id und Stufe (die Anzeige löst Kürzel und Name beim Lesen auf) und nie mit einem Anmeldenamen

### US-2

**Wer das Recht verliert, erfährt es**

Als Benutzer `tk`, der „Entwicklung“ gerade offen hat, möchte ich eine klare Meldung, wenn mir das Recht entzogen wird, damit ich nicht vor einem leeren oder eingefrorenen Board sitze.

**Szenario: Entzug bei offenem Board**
- **Gegeben** `tk` (bearbeiten) und `jb` (eingeladen) haben „Entwicklung“ offen
- **Wenn** `mi` `tk` das Recht entzieht
- **Dann** zeigt die Boardsicht von `tk` statt der Spalten „Du hast keinen Zugriff mehr auf dieses Board.“ mit einem Weg zurück zur Boardauswahl und ohne Aufgaben des Boards, und kein weiteres Ereignis des Boards erreicht ihn
- **Und** `jb` sieht weiter alles, und eine Herabstufung von `tk` auf „eingeladen“ zeigt keine Meldung und beendet nichts

### US-3

**Das Board bleibt verwaltbar**

Als Administratorin, die allein ein Board verwaltet, möchte ich mich nicht versehentlich aussperren, damit das Board nie ohne Administrator bleibt.

**Szenario: Der einzige Administrator nimmt sich das Recht**
- **Gegeben** `mi` ist die einzige Administratorin von „Entwicklung“, `tk` hat „bearbeiten“
- **Wenn** `mi` sich das Recht entzieht oder sich auf „bearbeiten“ herabstuft
- **Dann** wird das mit 409 `recht.letzter-administrator` abgewiesen, und `mi` bleibt Administratorin
- **Und** macht `mi` zuerst `tk` zum Administrator, gelingt dasselbe

### US-4

**Wer kein Administrator ist, sieht und ändert nichts**

Als Benutzer `tk` mit der Stufe „bearbeiten“ möchte ich keine Rechteverwaltung angeboten bekommen, und als Betreiber möchte ich, dass kein Agent — auch nicht mit dem Key eines Administrators — Zugänge anlegt, damit ein Programm keinen zweiten Zugang für Fremde schafft; handelt der Key als sein Benutzer selbst, gelten dessen Rechte.

**Szenario: Kein Recht, Key, fremdes Board**
- **Gegeben** `tk` (bearbeiten), `jb` (eingeladen), `fr` (ohne Recht auf „Entwicklung“) und ein API-Key von `mi`, einmal vom Agenten `entw` benutzt (Kopf `X-KanbanE-Wer: entw`), einmal von `mi` selbst (ohne Kopf)
- **Wenn** jeder von ihnen die Rechte von „Entwicklung“ lesen und ändern will
- **Dann** bekommt `tk` und `jb` 403 `recht.fehlt` (auch beim Lesen), `fr` dieselbe 404-Antwort wie bei einem Board, das es nicht gibt, der Key von `mi` als Agent `entw` beim Ändern 403 `agent.einstellung-gesperrt`, als `mi` selbst gelingt das Ändern (200 bzw. 204), und das Lesen bekommt mit dem Key in beiden Fällen 403 `anmeldung.sitzung-erforderlich`
- **Und** in der Oberfläche fehlt der Eintrag „Rechte“ für `tk` und `jb`

### US-5

**Die Rechte-Seite macht alles ohne API-Aufruf**

Als Administratorin möchte ich auf einer Seite suchen, geben, ändern und entziehen und bei jedem Fehler lesen, was nicht geht, damit ich nichts von Hand bauen muss.

**Szenario: Suchen und geben, dann sich selbst entziehen**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“, `jb` „Jonas Bauer“ und `jk` „Julia Kern“ haben kein Recht, `ab` ist zweiter Administrator
- **Wenn** `mi` in der Kopfzeile „Rechte“ wählt, „j“ sucht, `jb` wählt (die vorgewählte Stufe ist „eingeladen“) und „Recht geben“ wählt
- **Dann** steht „Jonas Bauer“ mit „eingeladen“ und dem Datum seit dieser Stufe in der Liste, und die Suche ist leer
- **Und** entzieht `mi` danach ihre eigene Zeile, fragt die Seite zuerst („Du verlierst den Zugriff auf dieses Board.“); nach der Bestätigung gilt der Entzug und `mi` landet mit einem Hinweis auf der Startseite, weil `ab` Administrator bleibt

## Funktionale Anforderungen

- `GET /api/boards/{slug}/rechte`, `PUT /api/boards/{slug}/rechte/{kuerzel}` mit `{"stufe": "eingeladen"|"bearbeiten"|"administrator"}` und `DELETE /api/boards/{slug}/rechte/{kuerzel}` stehen nur dem Administrator des Boards und dem Superadmin offen. Das Lesen geht **nur mit Sitzung** (ein API-Key bekommt 403 `anmeldung.sitzung-erforderlich`); `PUT` und `DELETE` gehen auch mit dem Key, wenn er als sein Benutzer selbst handelt (ohne Kopf `X-KanbanE-Wer` oder mit dem eigenen Kürzel); handelt der Key als Agent, bekommt er 403 `agent.einstellung-gesperrt` vor dem Lesen des Körpers, auch mit dem Key eines Administrators (PO 2026-12-02; mit dem Wer-Kopf neu bewertet: PO 2026-12-15 #46 (1), R00147, ADR-0101).
- Wer das Board nicht sehen darf, bekommt 404 `board.nicht-gefunden` mit demselben Rumpf wie bei einem unbekannten Board; wer es sieht, aber kein Administrator ist (`eingeladen`, `bearbeiten`), 403 `recht.fehlt` — auch beim Lesen (PO 2026-12-02).
- Reihenfolge der Abweisungen: Herkunftsprüfung → 401 `anmeldung.erforderlich` → Key am Lesen 403 `anmeldung.sitzung-erforderlich` → Kopf `wer.*` → Key als Agent beim Ändern 403 `agent.einstellung-gesperrt` → Board 404 → 403 `recht.fehlt` → `PUT`: 415 `anfrage.kein-json` → 413 `anfrage.zu-gross` → 400 (`anfrage.ungueltig`: kein Objekt, unbekanntes, fehlendes oder doppeltes Feld; `stufe.ungueltig`: keine der drei Zeichenketten, kein Zahlwert, kein `null`, keine andere Schreibweise) → 404 `benutzer.unbekannt` → 409 `recht.superadmin` → 409 `recht.letzter-administrator`.
- Körper des `PUT`: höchstens 1 KiB, 413 vor dem Puffern, auch mit `Transfer-Encoding: chunked` ohne `Content-Length`; `GET` und `DELETE` lesen keinen Körper.
- Ziel ist ein Benutzer mit Person, genannt über sein Kürzel (`^[a-z0-9]{1,8}$`); ein unbekanntes, nicht existierendes Kürzel oder eines von falscher Form ergibt immer dieselbe Antwort 404 `benutzer.unbekannt`. Der Superadmin ist nie Ziel (409), der Aufrufer selbst schon.
- `GET` antwortet `{board, rechte: [{kuerzel, name, stufe, seit, ich}]}`: Administratoren zuerst, dann nach Name, dann Kürzel; `ich` ist wahr für den Aufrufer; der Superadmin steht nie in der Liste; kein Anmeldename; `seit` heißt „seit dieser Stufe“. `PUT` antwortet 200 `{kuerzel, name, stufe, seit, vorher}` (`vorher` ist `null` bei neuer Vergabe), `DELETE` 204.
- Gleiche Stufe beim `PUT` ändert nichts (`seit` bleibt, kein Ereignis); ein `DELETE` ohne Zeile ist 204 ohne Ereignis; jede wirksame Aktion schreibt genau ein Ereignis in derselben Transaktion: `recht.gewaehrt` (neue Zeile), `recht.geaendert` (andere Stufe, auch Herabstufung), `recht.entzogen`; Wert `{"benutzerId", "stufe"}` (nie das Kürzel, Betreiber-Regel 2026-12-02), nie ein Anmeldename, nie ein Titel.
- Ein Board behält mindestens einen Administrator: die Zahl der Administrator-Zeilen wird unter der Sperre der Board-Zeile gelesen, ist sie 1, wird eine Herabstufung oder ein Entzug dieser Zeile mit 409 abgewiesen — für jeden Aufrufer, auch den Superadmin; sie gilt nicht für das Löschen eines Benutzers (I0021). Der Aufrufer wird unter der Sperre erneut auf sein Administratorrecht geprüft.
- Offene Ströme: ein Ereignis `recht.*` löst im Strom jedes Abonnenten des Boards sofort die Sichtbarkeitsprüfung aus; ist das Board nicht mehr sichtbar, sendet der Strom den Schlussrahmen `zugriff.beendet` und endet, ohne das auslösende Ereignis; Sitzungen bleiben, Rechte werden je Anfrage frisch gelesen (kein Zwischenspeicher).
- Die Oberfläche liegt unter `#/board/<slug>/rechte`, erreichbar über den Eintrag „Rechte“ in der Kopfzeile der Boardsicht — nur bei `recht = administrator` (Superadmin gilt als Administrator); sie ruft nur die drei Wege und `GET /api/benutzer-suche` (I0186); Fremdtext (Name, Kürzel) nur als Text; Zustand „Zugriff verloren“ mit „Du hast keinen Zugriff mehr auf dieses Board.“ in Boardsicht und Rechte-Seite.
- Neue Spalte `StufeSeit` an `BoardRecht` (Altzeilen bekommen `Board.AngelegtAm`).

## Nicht-funktionale Anforderungen

- Sicherheit: neue Zugriffsgrenze mit Angriffsmatrix vor dem Bau (security-reviewer): Key an jeder Methode (mit Cookie daneben), vertikale Rechte je Stufe und je Board (IDOR: Administrator von A auf B), Kürzel im Pfad (`../`, `%2e`, Großschreibung, 9 Zeichen, Unicode-Ähnliche, Steuerzeichen, SQL-Zeichen), Körper (Stufe 0/4/`"3"`/`null`/Zahl, Zusatzfelder, Doppelschlüssel, 1024/1025 Byte mit Content-Length und chunked), Superadmin als Ziel, Selbstherabstufung, Wettläufe, Strom nach Entzug, Herkunftsprüfung, Offenlegung (kein Anmeldename in Antwort, Ereignis, Protokoll), Fremdtext; **Sollte** (Härtung): Weckruf-Flut durch den Wechsel eingeladen↔bearbeiten begrenzen, bis I0047 den Takt bringt.
- Arbeit begrenzt: das Lesen kostet je Aufruf genau die Zeilen des Boards plus einen Namensaufruf (gezählt bei 1, 20 und 300 Berechtigten), keine Wanduhrgrenze im Gate; die Prüfung des Stroms kostet je Abonnent höchstens zwei Abfragen (Sitzung und Sichtbarkeit) je Weckruf `recht.*`.
- Protokoll: `recht.gewaehrt`, `recht.geaendert`, `recht.entzogen` mit Board-Id, Benutzer-Id und Stufe; `recht.abgewiesen grund=<kein-recht|ungueltig|unbekannt|superadmin|letzter-administrator|zu-gross|kein-json>` je Abweisung; nie Slug-Eingabe, Kürzel-Eingabe, Name oder Anmeldename im Wortlaut (Leitplanke 11; Probe mit Markenwort im Kürzel).
- Antwort: Entzug wirkt auf der nächsten Anfrage; ein offener Strom des Entzogenen endet in unter 1 s (gemessen mit Herzschlag 30 s, damit „sofort“ vom Herzschlag unterscheidbar bleibt).
- Barrierefreiheit und Darstellung nach Artboard D0009: vollständig per Tastatur bedienbar (Stufenwahl als Gruppe von Optionen mit Pfeiltasten), hell, dunkel, ab 360 px.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. „Browser“ heißt Browser-Eigenes (Darstellung, Tastatur, Fehlerpfad durch die Oberfläche), kein Hot Path. Alle Kriterien sind heute rot: die Wege, die Spalte und die Seite gibt es nicht. Wortlaute der Meldungen stammen aus den vom product-owner freigegebenen Artboards D0009 und D0007; die Kriterien halten fest, **wo** eine Meldung erscheint.

### Vergeben und Entziehen

- [ ] Gegeben `mi` ist Administratorin von „Entwicklung“ und `jb`, `tk`, `ab` haben kein Recht, wenn `mi` `jb` „eingeladen“, `tk` „bearbeiten“ und `ab` „Administrator“ gibt und danach `tk` das Recht entzieht, dann sieht `jb` das Board (`recht` „eingeladen“), `ab` kann selbst `PUT` und `DELETE` (200 bzw. 204), `tk` bekommt auf das Board 404 und findet es nicht mehr im Umschalter, und die Ereignisse des Boards nennen in dieser Reihenfolge genau dreimal `recht.gewaehrt` (`jb` „eingeladen“, `tk` „bearbeiten“, `ab` „administrator“) und einmal `recht.entzogen` (`tk`, „bearbeiten“), je mit Benutzer-Id und Stufe (Anzeige löst Kürzel und Name beim Lesen auf), nie mit Anmeldenamen; scheitert eine Aktion in ihrer Transaktion (Haken im Einfügen bzw. Löschen), bleiben weder Recht noch Ereignis zurück und der Verteiler hat nichts gemeldet (Positivkontrolle ohne Haken: Ereignis und Meldung entstehen). (Integrationstest gegen SQL Server, Interactor in-process mit aufzeichnendem Verteiler und gestellter Uhr; Akzeptanztest über den API-Treiber für die 404 und den Umschalter; ohne Browser)

### Abweisungen und Lesen

- [ ] Gegeben „Entwicklung“ mit `mi` (Administratorin), `tk` (bearbeiten), `jb` (eingeladen), `fr` (ohne Recht), dem Superadmin `sa` und dem Key von `mi`, wenn jeder `GET`, `PUT` und `DELETE` auf die Rechte ruft, dann antwortet kanbanE in dieser Reihenfolge: ohne Sitzung 401 `anmeldung.erforderlich`; der Key (auch mit Sitzungs-Cookie daneben) beim `GET` 403 `anmeldung.sitzung-erforderlich`, beim `PUT` und `DELETE` als Agent `entw` 403 `agent.einstellung-gesperrt`, je ohne den Körper zu lesen, und als `mi` selbst wie `mi` mit Sitzung (Fälle unten gelten für ihn genauso); `fr` 404 `board.nicht-gefunden` mit demselben Rumpf wie bei einem Board, das es nicht gibt; `tk` und `jb` 403 `recht.fehlt`, auch beim Lesen; als `mi` beim `PUT`: Körper ohne JSON 415 `anfrage.kein-json`, 1025 Byte 413 `anfrage.zu-gross` (1024 Byte gültig gepolstert → 200; je mit Content-Length und chunked), `{"stufe":3}`, `{"stufe":null}`, `{"stufe":"Administrator"}`, ein Zusatzfeld und ein doppeltes Feld je 400 (`stufe.ungueltig` bzw. `anfrage.ungueltig`), ein unbekanntes Kürzel, `JB`, `../`, `%2e%2e`, ein 9-stelliges Kürzel und eines mit Steuerzeichen je 404 `benutzer.unbekannt` mit demselben Rumpf, `sa` als Ziel 409 `recht.superadmin`; nach jeder Abweisung gibt es weder eine neue Zeile noch ein Ereignis, das Protokoll nennt `recht.abgewiesen grund=…` ohne ein Eingabewort (Marke im Kürzel steht nirgends), und `GET /api/endpunkte` führt `GET` nicht unter den Key-Wegen, `PUT` und `DELETE` unter den Key-Wegen mit der Abweisung `agent.einstellung-gesperrt` (Abtastung der Routentabelle: je Methode Key → 403 bzw. Agent → 403). Ein Benutzer, der bereits gelöscht wurde, ist als Ziel erst mit I0021 herstellbar und dort Kriterium. (Akzeptanztest über den API-Treiber; Grenzprobe 1024/1025 als Test zuerst; Rücklese-Test des Kürzels als Integrationstest)
- [ ] Gegeben „Entwicklung“ mit den Administratoren `mi` „Mira Imhof“ und `ab` „Anna Berg“, `tk` „Tom Kraus“ (bearbeiten) und `jb` „Jonas Bauer“ (eingeladen) und gestellter Uhr, wenn `mi` die Rechte liest, dann ist die Antwort 200 mit „Anna Berg“, „Mira Imhof“, „Jonas Bauer“, „Tom Kraus“ in dieser Reihenfolge (Administratoren zuerst, danach nach Name), je Eintrag genau `kuerzel`, `name`, `stufe`, `seit`, `ich` (wahr nur bei `mi`), nie ein Anmeldename, und der Superadmin steht nicht darin, sieht aber als Aufrufer dieselbe Liste; ein `PUT` von `jb` „eingeladen“, der schon „eingeladen“ ist, ist 200 mit `vorher` „eingeladen“, `seit` unverändert (auch zwei Tage später) und ohne Ereignis; ein `DELETE` von `fr` ohne Zeile ist 204 ohne Ereignis; die Herabstufung von `tk` auf „eingeladen“ ist 200 mit `vorher` „bearbeiten“, neuem `seit` und genau einem `recht.geaendert` (alter Wert „bearbeiten“, neuer „eingeladen“), die erste Vergabe an `fr` hat `vorher` `null`; das Lesen kostet bei 1, 20 und 300 Berechtigten die Zeilen des Boards plus einen Namensaufruf, nie Zeilen anderer Boards. (Integrationstest mit Zähler gegen SQL Server; Akzeptanztest über den API-Treiber für die Antwortform)

### Letzter Administrator

- [ ] Gegeben `mi` ist die einzige Administratorin von „Entwicklung“ (daneben `tk` „bearbeiten“), wenn `mi` sich das Recht entzieht oder sich auf „bearbeiten“ herabstuft — oder der Superadmin ihr das Recht entzieht —, dann ist die Antwort 409 `recht.letzter-administrator`, `mi` bleibt Administratorin, und es entsteht kein Ereignis; macht `mi` zuerst `tk` zum Administrator, gelingt dasselbe beim zweiten Versuch; sind `mi` und `ab` Administratoren und entziehen sich gleichzeitig (Haken zwischen Prüfung und Schreiben, 20 Wiederholungen), gelingt genau einer, der andere bekommt 409, und danach besteht mindestens eine Administrator-Zeile (Positivkontrolle ohne Haken: beide Aufrufe nacheinander, genau einer scheitert); wird `mi` zwischen Vorprüfung und Sperre von `ab` auf „bearbeiten“ herabgestuft (Haken), schreibt ihre Aktion nichts und antwortet 403 `recht.fehlt`; kein Lauf endet mit SQL 1205. Der Fall „Setzen gegen Löschen des Ziels“ folgt mit I0021, weil es gelöschte Benutzer vorher nicht gibt. (Integrationstest gegen SQL Server mit Haken; Akzeptanztest über den API-Treiber für das 409)

### Entzug wirkt: Strom und „Zugriff verloren“

- [ ] Gegeben `tk` (bearbeiten) und `jb` (eingeladen) haben den Strom von „Entwicklung“ offen (Herzschlag im Test 30 s) und `tk` zeigt das Board im Browser, wenn `mi` `tk` das Recht entzieht, dann endet der Strom von `tk` in unter 1 s mit dem Schlussrahmen `zugriff.beendet`, ein danach gemeldetes Ereignis des Boards erreicht ihn nicht (Positivkontrolle: dasselbe Ereignis erreicht `jb`), der Strom von `jb` bleibt offen, und die Herabstufung von `tk` auf „eingeladen“ oder jeder Wechsel zwischen „eingeladen“ und „bearbeiten“ beendet nichts; in der Boardsicht von `tk` steht statt der Spalten „Du hast keinen Zugriff mehr auf dieses Board.“ mit einem Weg zur Boardauswahl und ohne Aufgaben oder Titel des Boards, nach Neuladen die 404-Meldung des Boards; dasselbe zeigt die Rechte-Seite eines zweiten Administrators, dem das Recht entzogen wird, statt der Liste. (Integrationstest gegen das echte Programm für den Strom; Browser für die Meldung, ein Browser-Test)

### Rechte-Seite

- [ ] Gegeben `mi` ist Administratorin von „Entwicklung“, `jb` „Jonas Bauer“ und `jk` „Julia Kern“ haben kein Recht, `ab` ist zweiter Administrator und `tk` hat „bearbeiten“, wenn `mi` in der Kopfzeile der Boardsicht „Rechte“ wählt, dann öffnet `#/board/entwicklung/rechte` mit der Liste (Name, Kürzel, Stufe, „Seit“, die eigene Zeile als „du“); „j“ in „Benutzer suchen“ zeigt „Jonas Bauer“ und „Julia Kern“ mit Kürzel und Name, die vorgewählte Stufe ist „eingeladen“, und „Recht geben“ für `jb` setzt die Zeile „Jonas Bauer“ mit „eingeladen“ in die Liste; der Wechsel der Stufe einer Zeile per Maus und per Pfeiltasten wirkt sofort und der Fokus bleibt auf der Zeile; „Entziehen“ geschieht ohne Rückfrage, bei der eigenen Zeile erst nach Bestätigung („Du verlierst den Zugriff auf dieses Board.“) mit anschließender Startseite samt Hinweis; ist `mi` die einzige Administratorin, ist ihre Zeile gesperrt und trägt den Hinweis; für `tk` und `jb` fehlt der Eintrag „Rechte“, und die Adresse zeigt ihnen die Meldung zu 403 ohne Liste; jeder Fehlercode des Weges (`recht.letzter-administrator`, `recht.superadmin`, `benutzer.unbekannt`, 403, 404, `stufe.ungueltig` und ein unbekannter Code) erscheint als Meldung in Worten am zugehörigen Ort, 5xx und Netzfehler mit „Erneut versuchen“, die Eingaben bleiben; bei einer Antwort nach 2 s steht „lädt“ (nie „leer“ und nie die alte Liste), ein Doppelklick auf „Recht geben“ oder „Entziehen“ sendet genau eine Anfrage, von zwei schnellen Suchen („j“, dann „ju“) bleibt die Trefferliste der späteren, und Neuladen an jeder Position (Liste, Suche, Meldung) führt zur selben Seite; Name `<img src=x onerror="window.__x=1">` und ein Name aus 200 Einheiten erscheinen als Text (kein `img`, `window.__x` ungesetzt, bei 360 px kein waagerechtes Scrollen), nirgends steht ein Anmeldename im DOM, und die Seite ist hell, dunkel und bei 360 px per Tastatur vollständig bedienbar. (Browser, mit verzögertem Fake der Wege; Abtastung über alle Fehlercodes der API-Beschreibung und alle Zeilen)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0046, A00096 und A00097:

- Topic `Boards/Rechte`: `Source/KanbanE.BL/Boards/Rechte/` — `RechteRepository` bekommt Schreiben, Zählen und Lesen der Zeilen eines Boards; neu `Verwaltung/` mit `RechteLesen`, `RechtSetzen`, `RechtEntziehen`; Migration `Source/KanbanE.BL/Migrationen/NNNN_board_recht_stufe_seit.sql` (**Nummer beim Bau prüfen**, andere Zweige nehmen ebenfalls die nächste).
- Topic `Benutzer`: Lesefragen `SperreAktivenNachKuerzel` und `LiesAnzeige` (Eigner von `dbo.Benutzer`).
- Strom: `Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs` (Prüfung bei `recht.*`, Schlussrahmen).
- Host: `Source/KanbanE.Web/Boards/Rechteendpunkt.cs` — dünner Adapter, nur Sitzung.
- Oberfläche: `Source/KanbanE.Web/wwwroot/board-rechte.js` und `board-rechte.css`, Eintrag in `index.html` und in der Kopfzeile der Boardsicht, Zustand „Zugriff verloren“ in der Boardsicht.
- Tests: `Source/KanbanE.BL.Tests/Boards/Rechte/`, `Source/KanbanE.BL.IntegrationTests/Boards/Rechte/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/Rechte/` samt Testsprache und Treibern.
- Wireframes: Artboard **D0009 „Rechte eines Boards“ (neu)** nach der Vorlage `Dokumentation/Auftrag/Wireframes/BoardRechte.html`, dazu der Zustand „Zugriff verloren“ in [D0007](../Dokumentation/Wireframes/D0007.dc.html); beide vom gestalter gezeichnet, vom product-owner freigegeben **vor dem Bau von B0450 bis B0452**.

## Technische Überlegungen

Vorplanung nach der WBS (I0087, Bubbles B0441–B0452); welche Bubbles es am Ende wirklich werden, entscheidet der Entwickler beim Bauen.

### Ablauf

1. **`RechtSetzen`** (Interactor, ADR-0046 Entscheidung 4)
   - 1.1 Vorprüfung ohne Sperre: Board sichtbar (404), Aufrufer Administrator (403), Körper und Form (415, 413, 400)
   - 1.2 Transaktion: Ziel-Benutzer sperren (`UPDLOCK`, über das Kürzel) → Board sperren (`UPDLOCK`) → Aufrufer erneut prüfen
   - 1.3 Ziel Superadmin → 409; Zeile des Ziels lesen; gleiche Stufe → fertig ohne Ereignis
   - 1.4 wird eine Administrator-Zeile herabgestuft: Administratoren zählen; 1 → 409 `recht.letzter-administrator`
   - 1.5 schreiben (`StufeSeit` aus der Uhr), Ereignis anhängen, Commit, **danach** den Verteiler melden
2. **`RechtEntziehen`**: wie 1, Ziel nur lesen, keine Zeile → 204 ohne Ereignis; Zähler wie 1.4
3. **`RechteLesen`**: Sichtbarkeit → Administratorprüfung → Zeilen des Boards → ein gebündelter Aufruf für Kürzel und Name
4. **Strom**: `recht.*` → je Abonnent Sichtbarkeitsprüfung des Herzschlags sofort → nicht mehr sichtbar: `zugriff.beendet`, Ende
5. **Oberfläche**: Route → `GET` → Liste; Suche (Laufnummer) → `PUT`; „Entziehen“ → `DELETE`; Strom `recht.*` → Liste nachlesen; `zugriff.beendet` → „Zugriff verloren“

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Route `…/rechte` am Host (`Rechteendpunkt`), Weckruf im Strom (`EreignisstromEndpunkt`), Eintrag „Rechte“ in der Kopfzeile der Boardsicht, Migration `StufeSeit`.

**Klassen-Entwurf:**
- `RechtSetzen` (Integration) — setzt oder ändert die Stufe in einer Transaktion
  - `Task<Rechtergebnis> AusfuehrenAsync(Aufrufer aufrufer, string slug, string kuerzel, byte[] rohangaben, CancellationToken ct)`
- `RechtEntziehen` (Integration) — nimmt das Recht, idempotent
  - `Task<Entzugsergebnis> AusfuehrenAsync(Aufrufer aufrufer, string slug, string kuerzel, CancellationToken ct)`
- `RechteLesen` (Integration) — liest die Rechteliste eines Boards
  - `Task<Leseergebnis> AusfuehrenAsync(Aufrufer aufrufer, string slug, CancellationToken ct)`
- `Rechtergebnis`, `Entzugsergebnis`, `Leseergebnis` (DTO-Familien, immutable) — je ein Fall je Ausgang (`Gesetzt`, `BoardUnbekannt`, `KeinRecht`, `Ungueltig`, `ZielUnbekannt`, `Superadmin`, `LetzterAdministrator`)
- `Rechteliste` (benannte Collection) — Einträge mit Kürzel, Name, Stufe, Seit, ich; sortiert Administratoren zuerst
- `RechteRepository` (Operation, wirft) — `Setzen`, `Entziehen`, `ZaehleAdministratoren`, `LiesZeilen`, `SperreBoard`
- `Rechteendpunkt` (dünner Adapter) — nur Sitzung, 1 KiB
- `Stufenregel` (pur) — rohe Zeichenkette → Stufe (genau die drei Schreibweisen, keine Zahl, kein `null`)

### Änderungen an bestehenden Klassen
- `RechteRepository`: neue Schreib- und Zähloperationen, `GewaehrenAsync` schreibt `StufeSeit`.
- `Benutzer`-Repository: `SperreAktivenNachKuerzel`, `LiesAnzeige`.
- `EreignisstromEndpunkt`: Prüfung und Schlussrahmen bei `recht.*`.
- Boardsicht (`board.js`): Eintrag „Rechte“, Zustand „Zugriff verloren“.

## Tests

Nach `~/.claude/skills/test-pyramide/SKILL.md`: Akzeptanzkriterien laufen als Integrationstests gegen den Interactor (Treiber in-process); Browser-E2E nur für Browser-Eigenes.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** `Stufenregel` (drei Zeichenketten, Zahl, `null`, Groß-/Kleinschreibung, Zusatzfelder), Kürzelform `^[a-z0-9]{1,8}$`, Reihenfolge der Liste (Administratoren, Name, Kürzel).

**Integration:** `RechtSetzen`, `RechtEntziehen`, `RechteLesen` und `RechteRepository` gegen SQL Server mit Haken zwischen Prüfung und Schreiben (Wettläufe, 20 Wiederholungen, Positivkontrolle), Zähler am einen Lesepunkt, Migration `StufeSeit`; Strom gegen das echte Programm mit Herzschlag 30 s.

**Akzeptanz (API):** Abweisungsmatrix, Grenzprobe 1024/1025 Byte mit Content-Length und chunked, Abtastung der Routentabelle für Keys.

**E2E (Browser, nur Browser-Eigenes):** Rechte-Seite (Tastatur, Fehlerpfad je Code, Neuladen, verzögerter Fake, Fremdtext, 360 px) und „Zugriff verloren“; je ein Test, keine Wiederholung der Fachregeln.

## Offene Fragen

- Entschieden durch den product-owner am 2026-12-02 (`AI-Team/po-entscheidungen.md`): Keys nur mit Sitzung; Berechtigte ohne Administratorrecht sehen die Liste nicht; Meldung im offenen Board des Entzogenen — alle drei wie in ADR-0046 empfohlen, in die Kriterien eingearbeitet.
- **Gelöschte Benutzer** als Ziel und der Wettlauf „Vergeben gegen Löschen“ sind mit dem heutigen Stand nicht herstellbar (es gibt `GeloeschtAm` erst mit I0021); die Kriterien dafür stehen in der WBS-Notiz von I0021. Empfehlung: dort aufnehmen — die Sperre ist so gebaut, dass die Bedingung nur ergänzt wird.
- Nachgezogen am 2026-12-15 (planer, Karte #46, `/anforderung review` nach PO #46 (1)): US-4-Satz, Szenario „Kein Recht, Key, fremdes Board“, die Zeilen zum Key und zur Abweisungsreihenfolge und das Kriterium der Abweisungsreihenfolge — der Key als eigene Person setzt und entzieht Rechte, ein Agent nie (R00147). Bewusst getragene Schwäche: ein gestohlener Administrator-Key ohne Kopf kann Rechte an bestehende Benutzer vergeben.
- Navigation „Einrichten“ der Vorlage: nicht verlinkt, bis D0008 existiert (Entscheidung des gestalter mit dem Artboard).

## Notizen

**Verworfene Alternativen** (ADR-0046): Sammelressource `PUT …/rechte` mit der ganzen Liste (Lost Update, Diff-Ereignisse) und Befehlsstil `POST`/`PATCH`/`DELETE` (drei Wege, 409-Rennen); Strom beim Herzschlag beenden lassen (bis 20 s Aktivitätsprofil) und Abos je Benutzer schließen (Umbau des Verteilers); Abschnitt in D0008 (existiert nicht) und Dialog über dem Board (360 px unbrauchbar).

**Umfang** (`/planung zaehlen I0087`, Hypothese-Zählung): 12 Bubbles gezählt (7 mit 2, 5 mit 2–4), Untergrenze 12 × 2 = 24 Stunden, Spanne 24–34 Stunden; nicht enthalten: Artboard D0009 und der Zustand in D0007 (gestalter), Angriffsmatrix (security-reviewer), I0089, I0090, I0021.

**I0088:** das Fertig-Kriterium von I0088 steht wörtlich in Kriterium „Letzter Administrator“; die Karte #88 wird mit der Abnahme von #87 mit abgenommen und vom Director geschlossen.
