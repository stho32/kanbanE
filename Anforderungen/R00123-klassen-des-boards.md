---
id: R00123
status: Neu
datum: 2026-12-11
---

# R00123: Klassen des Boards — Quelle wählen, eigene Liste pflegen, Reiter „Klassen“

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) bestimmt, woher die Klassen seines Boards kommen: Es folgt der Vorgabe der Instanz, führt eigene Klassen oder keine. Eigene Klassen beginnen als Kopie der Vorgabe und gelten danach allein; spätere Änderungen der Vorgabe berühren sie nicht. Eine Karte behält ihre Klasse immer: führt das Board sie nicht (mehr), erscheint sie als Text ohne Farbe. Eine Kopie des Boards trägt dieselbe Quelle und dieselbe Liste.

Zahlt ein auf: [Vision](R00000-vision.md) — „Board-Administratoren richten ihre Boards selbst ein“ (Nutzer und Nutzen), Zielbild 2 (Agenten dürfen Board-Einstellungen nicht ändern), Leitplanke 7 (jede Aktion eine Transaktion, Historie unverändert).

Nicht Umfang (ADR-0082, PO #77): Ordnen der eigenen Liste (PO #77 (2)); Klasse für mehrere Karten (I0064); Filter nach Klasse (I0066/I0067); Berichte nach Klasse (I0151); Klassen mit API-Key ändern (ausgeschlossen, I0046); Änderungen der Vorgabe wecken weiterhin keine Sicht.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

Die Begriffe „Klasse“, „Klassen-Vorgabe“, „Quelle der Klassen“ (vorgabe, eigene, keine) und „fremde Klasse“ fehlen im Glossar — Eintrag durch den fachspezialist (WBS, Offene Fragen „Begriff Klasse“).

## User Stories

Personen und Daten: Vorgabe der Instanz `bug` „Fehler“ (rot) und `feature` „Funktion“ (blau), angelegt in dieser Reihenfolge; Board `entwicklung` „Entwicklung“ ohne Wahl der Quelle (folgt der Vorgabe), darauf die Karte #7 mit der Klasse `risiko`, die der Superadmin vorher aus der Vorgabe entfernt hat; Board „Betrieb“, Board „Geheim“ (nur `mi` sieht es). `mi` Mira Imhof (Administratorin von „Entwicklung“, „Betrieb“ und „Geheim“), `tk` Tom Kraus (bearbeiten auf „Entwicklung“ und „Betrieb“), `jb` Jonas Bauer (eingeladen auf „Entwicklung“), `ab` Anna Berg (kein Recht), dazu der Superadmin ohne eigenes Recht auf den Boards. `mi` hat außerdem einen API-Key.

### US-1

**Eigene Klassen wählen, die als Kopie beginnen** (F0086)

Als Administratorin eines Boards möchte ich für mein Board eigene Klassen wählen, damit es eine Farbsprache hat, die zu seinem Ablauf passt, ohne die Vorgabe der ganzen Instanz zu ändern.

**Szenario: Eigene beginnen als Kopie**
- **Gegeben** „Entwicklung“ folgt der Vorgabe `bug`, `feature`
- **Wenn** `mi` mit ihrer Sitzung die Quelle „eigene“ wählt
- **Dann** antwortet die API 200 mit Quelle `eigene` und `bug` „Fehler“ (rot), `feature` „Funktion“ (blau) in dieser Reihenfolge
- **Und** benennt der Superadmin danach `bug` in der Vorgabe in „Störung“ um, heißt `bug` auf „Entwicklung“ weiter „Fehler“

**Szenario: Fremde Klasse bleibt an der Karte**
- **Gegeben** „Entwicklung“ mit Quelle „eigene“ (`bug`, `feature`) und Karte #7 mit `risiko`
- **Wenn** `tk` die Karte #7 und das Aufgabenfenster liest
- **Dann** nennt die Karte `risiko`, `risiko` steht nicht unter den wählbaren Klassen
- **Und** speichert `tk` den Titel von #7 mit unveränderter Klasse, gelingt es

**Szenario: Keine Klassen**
- **Gegeben** „Entwicklung“ mit Quelle „eigene“
- **Wenn** `mi` die Quelle „keine“ wählt und `tk` danach an einer Karte `bug` setzen will
- **Dann** sind im Aufgabenfenster keine Klassen wählbar, und das Setzen wird mit 400 `klasse.unbekannt` abgewiesen

**Szenario: Eigene Klassen ohne Einträge sind nicht „keine Klassen“**
- **Gegeben** die Vorgabe der Instanz ist leer, „Entwicklung“ und „Betrieb“ folgen ihr
- **Wenn** `mi` für „Entwicklung“ die Quelle „eigene“ und für „Betrieb“ die Quelle „keine“ wählt und beide danach neu liest
- **Dann** meldet „Entwicklung“ Quelle `eigene` mit leerer Liste und „Betrieb“ Quelle `keine` mit leerer Liste
- **Und** legt `mi` auf „Entwicklung“ `risiko` an und entfernt sie wieder, bleibt die Quelle `eigene`

**Szenario: Zurück zur Vorgabe**
- **Gegeben** „Entwicklung“ mit Quelle „keine“
- **Wenn** `mi` die Quelle „vorgabe“ wählt
- **Dann** gelten wieder die Klassen der Vorgabe, und spätere Änderungen der Vorgabe wirken sofort

**Szenario: Kopie des Boards**
- **Gegeben** „Entwicklung“ mit Quelle „eigene“ und „Betrieb“ ohne Wahl
- **Wenn** `mi` beide dupliziert
- **Dann** trägt die Kopie von „Entwicklung“ Quelle „eigene“ und dieselbe Liste, die Kopie von „Betrieb“ folgt der Vorgabe

**Szenario: kein Recht**
- **Gegeben** „Entwicklung“
- **Wenn** `tk` die Quelle wählt, `mi` es mit ihrem API-Key tut oder `ab` es tut
- **Dann** antwortet die API 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 404 `board.nicht-gefunden`, und nichts ändert sich
- **Und** `jb` (eingeladen) liest die Liste und die Quelle von „Entwicklung“

### US-2

**Eigene Klassen pflegen** (F0087)

Als Administratorin eines Boards möchte ich eigene Klassen anlegen, umbenennen, umfärben und entfernen, damit die Liste meines Boards dem Ablauf folgt, ohne dass Karten ihre Klasse verlieren.

**Szenario: Anlegen, ändern, entfernen**
- **Gegeben** „Entwicklung“ mit Quelle „eigene“ (`bug`, `feature`) und eine Karte mit `feature`
- **Wenn** `mi` `risiko` „Risiko“ in Orange anlegt, `bug` in „Defekt“ umbenennt und `feature` entfernt
- **Dann** antwortet die API 201, 200 und 204, die Liste lautet `bug` „Defekt“, `risiko` „Risiko“
- **Und** die Karte nennt weiter `feature`, jetzt als Klasse ohne Farbe

**Szenario: vergeben**
- **Gegeben** `bug` „Defekt“ und `risiko` „Risiko“
- **Wenn** `mi` `risiko` noch einmal oder eine Klasse mit der Bezeichnung „defekt“ anlegt
- **Dann** antwortet die API 409 `klasse.schluessel-vergeben` bzw. `klasse.bezeichnung-vergeben`

**Szenario: Grenzen**
- **Gegeben** „Entwicklung“ mit 50 eigenen Klassen
- **Wenn** `mi` eine 51. anlegt
- **Dann** antwortet die API 409 `klasse.zu-viele`
- **Und** Gegeben die Instanz kennt 1000 Schlüssel, dann ist ein neuer Schlüssel auf einem Board mit 3 Klassen 409 `klasse.schluessel-erschoepft`, ein schon bekannter Schlüssel gelingt

**Szenario: Ein Benutzer verbraucht den Schlüsselvorrat nicht allein**
- **Gegeben** `mi` hat auf „Betrieb“ und „Geheim“ je 50 neue Schlüssel eingeführt (100) und die Instanz kennt weniger als 1000 Schlüssel
- **Wenn** `mi` auf „Entwicklung“ den neuen Schlüssel `wartung` und danach den bekannten Schlüssel `bug` anlegt
- **Dann** antwortet die API für `wartung` 409 `klasse.schluessel-erschoepft` und für `bug` 201
- **Und** führt der Superadmin danach `wartung` über die Vorgabe ein, antwortet die API 201

**Szenario: Board folgt der Vorgabe**
- **Gegeben** „Betrieb“ ohne Wahl
- **Wenn** `mi` dort `risiko` anlegt
- **Dann** antwortet die API 409 `klasse.vorgabe-gilt`; erst die Wahl „eigene“ macht die Liste pflegbar

**Szenario: kein Recht, falscher Schlüssel**
- **Gegeben** „Entwicklung“ mit Quelle „eigene“
- **Wenn** `tk` anlegt, `mi` mit dem API-Key ändert oder `mi` den Schlüssel `..` entfernt
- **Dann** antwortet die API 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 400 `klasse.schluessel-ungueltig`, und nichts ändert sich

### US-3

**Klassen auf einer Seite einrichten** (F0088)

Als Administratorin eines Boards möchte ich die Quelle und die Liste der Klassen auf einer Seite unter „Einrichten“ pflegen, damit ich die Farbsprache meines Boards an einem Ort sehe und alle, die das Board offen haben, sofort dieselben Farben sehen.

**Szenario: Seite zeigt die Quelle**
- **Gegeben** „Entwicklung“ folgt der Vorgabe
- **Wenn** `mi` „Einrichten · Klassen“ öffnet
- **Dann** sieht sie „Vorgabe der Instanz folgen“ gewählt und `bug`, `feature` nur lesend

**Szenario: Eigene Klasse, andere sehen sie sofort**
- **Gegeben** `tk` hat „Entwicklung“ in einem zweiten Fenster offen, Karte #7 trägt `risiko`
- **Wenn** `mi` „Eigene Klassen“ wählt und `risiko` „Risiko“ in Orange anlegt
- **Dann** zeigt die Board-Sicht von `tk` die Karte #7 mit „Risiko“ in Orange ohne Neuladen

**Szenario: Wechsel mit Folge**
- **Gegeben** „Entwicklung“ mit 3 eigenen Klassen
- **Wenn** `mi` „Keine Klassen“ wählt
- **Dann** nennt die Seite vorher, dass 3 eigene Klassen verloren gehen und Karten ihre Klasse als Text ohne Farbe behalten
- **Und** bricht sie ab, ändert sich nichts

**Szenario: Meldung an der Eingabe**
- **Gegeben** eigene Klassen mit „Risiko“
- **Wenn** `mi` eine Klasse „risiko“ als Bezeichnung oder eine Farbe ohne ausreichenden Kontrast anlegt
- **Dann** steht die Meldung an der Eingabe, und die Eingabe bleibt stehen

**Szenario: ohne Recht**
- **Gegeben** `tk` (bearbeiten)
- **Wenn** `tk` „Einrichten“ öffnet oder die Adresse der Seite direkt aufruft
- **Dann** sieht er keinen Zugang „Klassen“ bzw. die Meldung „kein Recht“ mit einem Weg zurück zum Board

## Funktionale Anforderungen
- Je Board genau eine Quelle der Klassen: „vorgabe“ (folgt der Vorgabe der Instanz, Stand jedes bestehenden Boards), „eigene“ (eigene Liste, auch leer) oder „keine“; „eigene“ mit leerer Liste und „keine“ sind zwei verschiedene, beim Lesen unterscheidbare Quellen (ADR-0082 N1).
- Der Wechsel zu „eigene“ aus „vorgabe“ oder „keine“ kopiert die Vorgabe (Schlüssel, Bezeichnung, Farbe, Reihenfolge); danach keine Bindung an die Vorgabe. Der Wechsel zu „vorgabe“ oder „keine“ verwirft die eigene Liste. Dieselbe Quelle noch einmal ändert nichts.
- Wirksam für ein Board ist genau eine Liste; Board-Antwort, Klassenprüfung beim Ändern einer Karte, wählbare Klassen und Klasse der Aufgabe im Aufgabenfenster lesen sie an derselben Stelle.
- Eine Aufgabe auf mehreren Boards: wählbar und zulässig ist die Vereinigung der wirksamen Listen der Boards der Aufgabe, die der Aufrufer sieht; bei gleichem Schlüssel gelten Bezeichnung und Farbe des ersten dieser Boards (PO #77 (1)).
- Eine Karte behält ihre Klasse immer; führt keines ihrer sichtbaren Boards den Schlüssel, erscheint er als Text ohne Farbe und darf unverändert gespeichert werden.
- Eigene Liste: anlegen, Bezeichnung und Farbe ändern, entfernen; Reihenfolge = Anlegereihenfolge; Regeln für Schlüssel, Bezeichnung und Farbe wie bei der Vorgabe; Entfernen prüft keine Verwendung.
- Höchstens 50 Klassen je Board und 1000 Schlüssel in der Instanz; ein schon bekannter Schlüssel zählt nicht neu (PO #77 (3)). Über die Wege eines Boards führt ein Benutzer höchstens 100 neue Schlüssel ein, alle Benutzer zusammen höchstens 900; die übrigen 100 bleiben der Pflege der Vorgabe; Einführungen bleiben gezählt, auch wenn Klasse oder Board später gelöscht werden; jede dieser Grenzen antwortet gleich mit 409 `klasse.schluessel-erschoepft` (PO #77 (5), ADR-0082 N2).
- Nur Administrator des Boards und Superadmin, nur mit Sitzung; Lesen für jeden, der das Board sieht.
- Jede Handlung, die etwas ändert, ist genau ein Ereignis und ein Weckruf ohne Bezeichnung; offene Sichten laden bei jedem Klassen-Weckruf nach.
- Duplizieren kopiert Quelle und Liste (auch „eigene“ mit leerer Liste und „keine“); ein Board ohne Wahl ergibt eine Kopie ohne Wahl.

## Nicht-funktionale Anforderungen
- Performance: Anlegen und Lesen der wirksamen Liste kosten bei 1, 10 und 50 Klassen gleich viele Datenbankanweisungen (Mechanismus im Gate, Befehls-Zähler); keine Wanduhr im Gate (`rollen/planer/zeitkriterien.md`).
- Sicherheit: Abweisungsfolge 401 → 403 Sitzung (Key, vor Pfad und Board) → 400 Pfad (`{schluessel}`, vor jeder Abfrage) → 404 Board → 403 Recht → 415 → 413 → 400 → 404 Klasse → 409; Körper höchstens 2 KiB vor dem Puffern; Klassen unsichtbarer Boards sind weder lesbar noch aus Fehlern ableitbar; Bezeichnungen nur als Text dargestellt; Grenzen unter Sperre gezählt, die Grenze je Benutzer tabellenweit (zwei Boards desselben Benutzers gleichzeitig ergeben nie 101); welche Grenze greift, verrät die Antwort nicht; keine Abweisung schreibt eine Zeile. Angriffsmatrix des security-reviewer vor dem Bau von F0086 (Eckpunkte unter „Offene Fragen“).
- Benutzerfreundlichkeit: Seite bei 360 px ohne waagrechtes Scrollen, hell und dunkel mit Kontrast ≥ 4,5:1, vollständig per Tastatur.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor (Integration gegen SQL Server, Uhr und Verteiler ersetzt) bzw. über den API-Treiber; Browser nur für die Seite und Browser-Eigenes. Klassen einrichten ist kein Hot Path.

### Klassenquelle eines Boards über die API wählen (F0086)

Fertig-Kriterium (wörtlich): Gegeben die Vorgabe `bug` „Fehler“ und `feature` „Funktion“ und eine Karte auf „Entwicklung“ mit der Klasse `risiko`, die der Superadmin vorher aus der Vorgabe entfernt hat, wenn Administratorin `mi` mit Sitzung für „Entwicklung“ die Quelle „eigene“ wählt, dann antwortet die API 200 mit Quelle `eigene` und `bug`, `feature` mit Bezeichnung, Farbe und Reihenfolge der Vorgabe, ändert der Superadmin danach `bug` in der Vorgabe, bleibt die Liste von „Entwicklung“ gleich, und Board-Antwort, Klassenprüfung beim Ändern einer Karte und wählbare Klassen im Aufgabenfenster nennen für „Entwicklung“ genau `bug`, `feature`; die Karte nennt weiter `risiko`, `risiko` ist nicht wählbar und unverändert speicherbar; mit Quelle „keine“ ist keine Klasse wählbar und `bug` an einer Karte wird mit 400 `klasse.unbekannt` abgewiesen; bei leerer Vorgabe meldet ein Board nach der Wahl „eigene“ Quelle `eigene` mit leerer Liste und ein Board nach der Wahl „keine“ Quelle `keine`, auch beim erneuten Lesen und in ihren Kopien; „vorgabe“ stellt die Vorgabe wieder her; eine Kopie von „Entwicklung“ trägt Quelle und Liste, eine Kopie eines Boards ohne Wahl folgt der Vorgabe; Eingeladener `jb` liest Liste und Quelle; `tk` (bearbeiten) 403 `recht.fehlt`, der Key von `mi` 403 `anmeldung.sitzung-erforderlich`, und keine Abweisung schreibt eine Zeile.

- [ ] **Erster Test** (Integration gegen SQL Server): Gegeben ein Board ohne Wahl, eines mit eigener Liste, eines mit leerer eigener Liste und eines mit „keine“, wenn die wirksame Liste gelesen wird, dann meldet sie `vorgabe` mit der Vorgabe, `eigene` mit den eigenen Klassen, `eigene` leer bzw. `keine` leer; wechselt eine zweite Sitzung währenddessen zwischen „eigene“ und „vorgabe“ (beide Reihenfolgen, je 50 Läufe, Haken zwischen den Schreibschritten), dann liest keine Lesung `vorgabe` mit eigenen Zeilen oder `eigene` mit halber Liste.
- [ ] Gegeben jedes Paar aus {vorgabe, eigene, keine} als Quelle vorher und nachher (9 Paare), wenn `mi` die Quelle wählt, dann ist der Zustand danach der aus ADR-0082 Entscheidung 2, ein Wechsel ergibt genau ein Ereignis „Quelle der Klassen gesetzt“ mit vorher und nachher und einen Weckruf, gleiche Quelle schreibt nichts, und keine Karte ändert sich. (Integration, Tabelle)
- [ ] Gegeben „Entwicklung“ mit eigener Liste aus der Vorgabe, wenn der Superadmin `bug` in der Vorgabe in „Störung“ umbenennt oder `feature` aus der Vorgabe entfernt, dann bleibt die Liste von „Entwicklung“ byte-gleich; Gegeben eine leere Vorgabe, wenn `mi` „eigene“ wählt, dann ist die Liste leer und die Quelle `eigene`. (Integration)
- [ ] **`eigene` (leer) unterscheidbar von `keine`**: Gegeben eine leere Vorgabe und die Boards „Eigen-leer“ und „Ohne“, wenn `mi` für „Eigen-leer“ „eigene“ und für „Ohne“ „keine“ wählt, dann meldet die Board-Antwort beim erneuten Lesen für „Eigen-leer“ `eigene` mit leerer Liste und für „Ohne“ `keine` mit leerer Liste; wechselt `mi` danach „Eigen-leer“ auf „keine“, nennt das Ereignis vorher `eigene` und nachher `keine`; wählt sie für „Eigen-leer“ noch einmal „eigene“, nachdem der Superadmin `bug` in die Vorgabe aufgenommen hat, bleibt die Liste leer (gleiche Quelle schreibt nichts); entfernt `mi` auf einem Board mit eigener Liste die letzte Klasse, bleibt die Quelle `eigene`; die Kopien von „Eigen-leer“ und „Ohne“ melden `eigene` bzw. `keine`. Abgelehnt wird die Lesart „Quelle aus der Zahl der Zeilen“ (die Probe ist dann rot). (Integration; Fixture mit leerer Vorgabe auch im Allquantor der vier Leser)
- [ ] Gegeben Boards mit {ohne Wahl, eigene mit 2 Klassen, eigene leer, keine} und Aufgaben auf einem und auf zwei Boards, wenn Board-Antwort, Prüfung beim Ändern, wählbare Klassen und Klasse der Aufgabe im Fenster gelesen werden, dann liefern alle vier für jedes Board dieselbe Menge von Schlüsseln (Abtastung über alle Boards und Aufgaben der Testinstanz). (Integration, Allquantor)
- [ ] Gegeben eine Aufgabe auf „Entwicklung“ (eigene: `bug` „Defekt“, `risiko`) und „Betrieb“ (Vorgabe: `bug` „Fehler“, `feature`), und „Entwicklung“ steht in der Leseantwort der Aufgabe vor „Betrieb“, wenn `tk` das Fenster öffnet, dann sind in dieser Reihenfolge `bug` „Defekt“, `risiko`, `feature` wählbar — Rechnung: „Entwicklung“ liefert [`bug` „Defekt“, `risiko`], „Betrieb“ [`bug` „Fehler“, `feature`]; `bug` ist schon da und behält „Defekt“, neu kommt nur `feature` ans Ende; liegt die Aufgabe zusätzlich auf „Geheim“ (eigene: `intern`), das `tk` nicht sieht, dann ist `intern` für `tk` weder wählbar noch setzbar (400 `klasse.unbekannt`), für `mi` schon. (Integration)
- [ ] Gegeben Karte #7 mit `risiko` auf „Entwicklung“ (eigene: `bug`, `feature`), wenn `tk` den Titel ändert und die Klasse unverändert mitschickt, dann 200; setzt er `risiko` neu auf eine andere Karte, dann 400 `klasse.unbekannt`. (Integration)
- [ ] Gegeben „Entwicklung“ mit „keine“, wenn `tk` an einer Karte `bug` setzt, dann 400 `klasse.unbekannt`, und die wählbaren Klassen sind leer. (Integration)
- [ ] Gegeben „Entwicklung“ mit eigener Liste, „Leer“ mit „keine“ und „Betrieb“ ohne Wahl, wenn `mi` jedes dupliziert, dann trägt die Kopie dieselbe Quelle und Liste bzw. keine Wahl (ändert der Superadmin danach die Vorgabe, zeigt die Kopie von „Betrieb“ die Änderung); das Original bleibt unverändert; das Wächter-Fixture mit nicht leeren Zeilen in beiden neuen Tabellen ist grün und ohne Eintrag in den Boardteilen rot. (Integration)
- [ ] Gegeben ein Wechsel der Quelle gleichzeitig mit einem Duplizieren von „Entwicklung“ (Haken im Duplizieren nach dem Lesen der Wahl und im Wechsel nach dem Löschen der Zeilen, beide Reihenfolgen, je 50 Läufe), dann trägt die Kopie ganz den Stand vor oder ganz den Stand nach dem Wechsel, und es tritt keine Verklemmung auf. (Integration, Haken)
- [ ] Gegeben `tk` (bearbeiten), `jb` (eingeladen), `ab` (kein Recht), der Key von `mi`, ein archiviertes Board, wenn sie die Quelle wählen, dann 403 `recht.fehlt`, 403 `recht.fehlt`, 404 `board.nicht-gefunden`, 403 `anmeldung.sitzung-erforderlich` (auch bei unbekanntem Slug und archiviertem Board byte-gleich), 404 `board.nicht-gefunden`; die Zeilenzahl aller Tabellen ist gleich, kein Weckruf; der Superadmin ohne eigenes Recht bekommt 200. (API-Treiber)
- [ ] Gegeben die Quelle „Eigene“, „x“ oder fehlend, dann 400 `klasse.quelle-ungueltig`; ein Körper von 2049 Byte per Content-Length und per chunked 413 `anfrage.zu-gross`; ohne JSON-Inhaltstyp 415. (API-Treiber)
- [ ] Gegeben `jb` (eingeladen), wenn er „Entwicklung“ liest, dann stehen dort die wirksame Liste und die Quelle. (API-Treiber)
- [ ] Gegeben eine Klasse mit der Bezeichnung „Geheimprojekt“, wenn ihre Quelle gesetzt, sie angelegt, geändert oder entfernt wird, dann enthält der Weckruf „Geheimprojekt“ nicht, nennt aber Art und Board. (Integration)
- [ ] Gegeben die Abtastung der Zugangsgrenze, dann führt sie den neuen Weg als „nur Sitzung“. (Integration)

### Eigene Klassen eines Boards über die API pflegen (F0087)

Fertig-Kriterium (wörtlich): Gegeben „Entwicklung“ mit Quelle „eigene“ und `bug`, `feature`, wenn `mi` mit Sitzung `risiko` „Risiko“ mit Farbe `orange` anlegt, `bug` in „Defekt“ umbenennt und `feature` entfernt, dann antwortet die API 201, 200 und 204, die Board-Antwort nennt `bug` „Defekt“ und `risiko` „Risiko“ in dieser Reihenfolge, eine Karte mit `feature` behält `feature` als Klasse ohne Farbe, und je Handlung entsteht genau ein Ereignis und ein Weckruf; `risiko` noch einmal oder „defekt“ als Bezeichnung ist 409 `klasse.schluessel-vergeben` bzw. `klasse.bezeichnung-vergeben`, die 51. Klasse 409 `klasse.zu-viele`, ein neuer Schlüssel bei 1000 Schlüsseln der Instanz 409 `klasse.schluessel-erschoepft` (ein schon bekannter Schlüssel gelingt), ebenso der 101. neue Schlüssel, den `mi` über ihre Boards einführt, während der Superadmin danach über die Vorgabe weiter einführt, Anlegen auf einem Board mit Quelle „vorgabe“ 409 `klasse.vorgabe-gilt`, ein unbekannter Schlüssel 404 `klasse.unbekannt`, `..` oder `BUG` im Pfad 400 `klasse.schluessel-ungueltig`, eine Farbe ohne Kontrast 400 `klasse.farbe-kontrast`; `tk` 403 `recht.fehlt`, der Key von `mi` an allen drei Wegen 403 `anmeldung.sitzung-erforderlich`, und keine Abweisung schreibt eine Zeile.

- [ ] Gegeben „Entwicklung“ mit `bug`, `feature`, wenn `mi` `risiko` „Risiko“ `orange` anlegt, dann 201, `risiko` steht am Ende, ein Ereignis „Klasse angelegt“, ein Weckruf; ist `risiko` schon auf „Betrieb“ eigene Klasse, tragen beide dieselbe Identität. (Integration)
- [ ] Gegeben `bug` „Fehler“, wenn `mi` sie in „Defekt“ umbenennt, dann 200 und ein Ereignis mit „Fehler“ und „Defekt“; mit denselben Werten 200 ohne Ereignis und ohne Weckruf. (Integration)
- [ ] Gegeben eine Karte mit `feature`, wenn `mi` `feature` entfernt, dann 204, die Karte nennt `feature` ohne Bezeichnung und Farbe, und ihr Verlauf ist unverändert; ein zweites Entfernen 404 `klasse.unbekannt`. (Integration)
- [ ] Gegeben 0, 9 und 49 eigene Klassen, wenn `mi` eine anlegt, dann 201; Gegeben 50, dann 409 `klasse.zu-viele`; die Zahl der Datenbankanweisungen beim Anlegen ist bei 1, 10 und 50 gleich. (Integration, Zählprobe)
- [ ] Gegeben 999 Schlüssel in der Instanz, wenn `mi` einen neuen anlegt, dann 201; bei 1000 dann 409 `klasse.schluessel-erschoepft` für einen neuen und 201 für einen bekannten; nach 1, 10 und 30 abgewiesenen Versuchen kennt die Instanz höchstens 1000 Schlüssel; dieselbe Grenze gilt für die Vorgabe des Superadmin; zwei gleichzeitige neue Schlüssel bei 999 (Haken zwischen Zählung und Einfügen) ergeben genau ein 201 und ein 409. (Integration, Zählprobe und Haken)
- [ ] **Grenze je Benutzer**: Gegeben `mi` hat über Boards 99 neue Schlüssel eingeführt, wenn sie einen neuen anlegt, dann 201 (100), beim nächsten neuen 409 `klasse.schluessel-erschoepft`, ein bekannter Schlüssel gelingt und zählt nicht (Rechnung: 99 + bekannt = 99, + neu = 100, + neu → 409); löscht sie das Board, auf dem sie die Schlüssel eingeführt hat, bleibt es bei 409. Gegeben 899 über Board-Wege eingeführte Schlüssel, dann gelingt ein neuer (900), danach 409 auch für einen Benutzer unter 100; Gegeben 900 über Board-Wege und 99 über die Vorgabe, dann führt der Superadmin über die Vorgabe den 1000. ein (201), danach auch dort 409; die Vorgabe zählt nie auf den Deckel eines Benutzers. Gegeben `mi` bei 99 und zwei gleichzeitige neue Schlüssel auf „Entwicklung“ und „Betrieb“ (Haken zwischen Zählung und Einfügen), dann genau ein 201 und ein 409, danach 100. Nach 20 Runden „50 anlegen, 50 entfernen“ hat `mi` höchstens 100 Schlüssel eingeführt. Die Antwort an der Benutzergrenze ist byte-gleich zu der an der Instanzgrenze. (Integration, Zählprobe und Haken; Antwortvergleich über den API-Treiber)
- [ ] Gegeben zwei gleichzeitige Anlegen von `qa` auf „Entwicklung“, dann ein 201 und ein 409 `klasse.schluessel-vergeben`; auf „Entwicklung“ und „Betrieb“ zugleich, dann beide 201 mit einer Identität. (Integration)
- [ ] Gegeben „Betrieb“ ohne Wahl, wenn `mi` dort anlegt, ändert oder entfernt, dann 409 `klasse.vorgabe-gilt`; Gegeben „Leer“ mit „keine“, wenn `mi` anlegt, dann 201, und „Leer“ meldet danach Quelle `eigene` mit genau dieser Klasse. (Integration)
- [ ] Gegeben der Pfadschlüssel `..`, `BUG`, `none` oder einer aus 25 Zeichen, dann 400 `klasse.schluessel-ungueltig` bzw. `klasse.schluessel-reserviert`, bevor ein Board gelesen wird. (API-Treiber)
- [ ] Gegeben `tk`, `jb`, `ab`, der Key von `mi` an allen drei Wegen (auch mit `..`, unbekanntem Slug, archiviertem Board), dann 403 `recht.fehlt`, 403 `recht.fehlt`, 404 `board.nicht-gefunden`, 403 `anmeldung.sitzung-erforderlich` byte-gleich; Körper über 2 KiB 413; eine Farbe ohne Kontrast 400 `klasse.farbe-kontrast`; die Zeilenzahl aller Tabellen ist gleich, kein Weckruf; die Abtastung der Zugangsgrenze führt alle drei Wege als „nur Sitzung“. (API-Treiber)

### Reiter „Klassen“ in „Einrichten“ und Nachladen offener Sichten (F0088)

Fertig-Kriterium (wörtlich): Gegeben „Entwicklung“ mit Quelle „vorgabe“ (`bug`, `feature`) und eine Karte mit `risiko`, wenn Administratorin `mi` „Einrichten · Klassen“ öffnet, dann sieht sie die Quelle „Vorgabe der Instanz folgen“ und die Vorgabe nur lesend; wählt sie „Eigene Klassen“, legt `risiko` „Risiko“ in Orange an und ändert die Farbe von `bug`, dann zeigen die Seite und eine offene Board-Sicht von `tk` in einem zweiten Fenster die Karte mit `risiko` in Orange ohne Neuladen; wählt sie danach „Keine Klassen“, nennt die Seite vorher, dass 3 eigene Klassen verloren gehen und Karten ihre Klasse als Text ohne Farbe behalten, und nach Abbrechen ändert sich nichts; eine Farbe ohne Kontrast und ein vergebener Name erscheinen als Meldung an der Eingabe, die Eingabe bleibt; `tk` (bearbeiten) sieht keinen Zugang „Klassen“ und bekommt beim direkten Aufruf „kein Recht“; die Seite ist bei 360 px, hell und dunkel bedienbar.

- [ ] Gegeben „Entwicklung“ folgt der Vorgabe, wenn `mi` die Seite öffnet, dann ist „Vorgabe der Instanz folgen“ gewählt und `bug`, `feature` stehen nur lesend. (Browser)
- [ ] Gegeben `tk` im zweiten Fenster und Karte #7 mit `risiko` (Text ohne Farbe), wenn `mi` „Eigene Klassen“ wählt und `risiko` „Risiko“ in Orange anlegt, dann zeigt `tk`s Board die Karte #7 mit „Risiko“ in Orange ohne Neuladen; ein Weckruf „Spalte archiviert“ lädt die Klassen nicht (gezählt, Positivkontrolle „Klasse angelegt“). (Browser)
- [ ] Gegeben 3 eigene Klassen, wenn `mi` „Keine Klassen“ oder „Vorgabe der Instanz folgen“ wählt, dann nennt die Rückfrage „3 eigene Klassen“ und die Folge für Karten; Abbrechen sendet nichts (gezählt, Positivkontrolle Bestätigen); aus einer leeren eigenen Liste fragt die Seite nicht. (Modultest, verzögert antwortender Fake)
- [ ] Gegeben eine Klasse „Risiko“, wenn `mi` eine weitere mit „risiko“ anlegt, eine Farbe ohne Kontrast wählt oder die 51. Klasse anlegt, dann steht die passende Meldung an der Eingabe und die Eingabe bleibt stehen. (Modultest, verzögert antwortender Fake)
- [ ] Gegeben eine leere Vorgabe, ein Board mit „eigene“ (leer), eines mit „keine“ und eines, das der Vorgabe folgt, wenn `mi` je die Seite öffnet, dann ist die gewählte Quelle verschieden und es stehen die drei Leerhinweise des Artboards D0008 `#klassen-eigene-leer` („Noch keine eigenen Klassen vorhanden.“ mit „Klasse anlegen“), `#klassen-keine` und `#klassen-leere-vorgabe`, nie zweimal derselbe; eine Abweisung `klasse.schluessel-erschoepft` zeigt den Wortlaut aus `#klassen-409-erschoepft`, gleich für Instanz- und Benutzergrenze. (Browser)
- [ ] Gegeben eine Bezeichnung `<img src=x onerror=alert(1)>`, dann erscheint sie als Text auf der Seite und am Board, kein Skript läuft. (Browser)
- [ ] Gegeben `tk` (bearbeiten), wenn er „Einrichten“ öffnet, dann gibt es keinen Zugang „Klassen“; ruft er die Adresse direkt auf, dann steht „kein Recht“ mit einem Weg zurück zum Board. (Browser)
- [ ] Gegeben 360 px Breite, hell und dunkel, dann ist die Seite ohne waagrechtes Scrollen per Tastatur bedienbar, Ziele ≥ 44 px, Kontrast ≥ 4,5:1. (Browser)

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Klassenvorgabe/Boardklassen/` (A00133: je Handlung ein Interactor, Repository, Lesebaustein); der gemeinsame `Boardeinstellungszugang` neben dem bisherigen `Boards/Spalten/Spaltenzugang.cs`; Kopierschritte in `Boardkopie/Boardteile.cs`; Web-Adapter `Source/KanbanE.Web/Klassenvorgabe/` (neben `Klassenendpunkt.cs`); Seite unter `Source/KanbanE.Web/wwwroot/` neben „Einrichten · Spalten“ (A00134), Strom-Anschluss in `strom.js`; eine Migration mit der nächsten freien Nummer am Bauzeitpunkt; Tests spiegeln die Themenordner.

## Technische Überlegungen

### Ablauf
1. **Quelle wählen** (ADR-0082 Entscheidung 2)
   - 1.1 Sitzung (Key → 403 in der Middleware, vor Pfad und Board) → Boardzeile `UPDLOCK, ROWLOCK` über `Boardeinstellungszugang` → Recht unter der Sperre
   - 1.2 Zustandswechsel nach der Tabelle; Kopie der Vorgabe in einer `INSERT … SELECT`
   - 1.3 ein Ereignis, Commit, Weckruf
2. **Liste pflegen** (Entscheidungen 5, 6)
   - 2.1 Pfadschlüssel prüfen vor jeder Abfrage
   - 2.2 Zugang wie 1.1; Quelle „vorgabe“ → 409 `klasse.vorgabe-gilt`
   - 2.3 Grenze 50 in der Sperre der Boardzeile im einfügenden Schritt; neuer Schlüssel: Grenzen 1000, je Benutzer 100 und Board-Wege 900 tabellenweit unter `UPDLOCK, HOLDLOCK` am einzigen Schreiber von `dbo.Klasse` (Zählspalte `ErstmalsVonBenutzerId`, ADR-0082 N2); unter Quelle „keine“ vorher Quelle auf „eigene“
   - 2.4 schreiben, ein Ereignis, Commit, Weckruf
3. **Lesen** (Entscheidung 3): eine Anweisung „Quelle und Zeilen“; ein SQL-Baustein „wirksame Klassen von Boards“ für Board-Antwort, Prüfung beim Ändern und Aufgabenfenster, immer über die für den Aufrufer sichtbaren Boards
4. **Duplizieren** (Entscheidung 7): Wahl vor Zeilen, je eine mengenorientierte Anweisung, gleiche `KlasseId`

### Grobentwurf

**Wichtige Einstiegsstellen:** `PUT /api/boards/{slug}/klassenquelle`, `POST /api/boards/{slug}/klassen`, `PUT|DELETE /api/boards/{slug}/klassen/{schluessel}`; Feld `klassenquelle` in `GET /api/boards/{slug}`; Reiter „Klassen“ unter „Einrichten“ (D0008); Strom-Weckrufe `klassen.quelle-gesetzt`, `klasse.angelegt|geaendert|entfernt`.

**Vorplanung** (Bubbles der WBS, B1249–B1267 — welche es am Ende werden, entscheidet der entwickler):
- F0086: Migration (B1249) · `Boardeinstellungszugang` (B1250) · Lesestelle „Quelle und Zeilen“, erster Test (B1251) · `KlassenquelleSetzen` mit Zustandstabelle (B1252) · drei Leser umstellen (B1253) · Allquantor-Probe vier Leser (B1254) · Duplizieren mit Wettlauf (B1255) · Endpunkt `…/klassenquelle` (B1256) · Strommeldungen ohne Inhalt (B1257)
- F0087: Repository (B1258) · Zählprobe 1000 (B1259) · Grenze je Benutzer 100, Board-Wege 900 (B1267) · `BoardklasseAnlegen` (B1260) · `BoardklasseAendern`/`-Entfernen` (B1261) · Endpunkte (B1262)
- F0088: Reiter, Quellenwahl, Liste (B1263) · Wechsel mit Rückfrage (B1264) · Anlegen/Ändern/Entfernen (B1265) · Nachladen bei Weckruf (B1266)

Klassen nach A00133:
- `Boardeinstellungszugang` (Integration) — Sitzung, Sichtbarkeit, Stufe, Sperre der Boardzeile, Recht unter der Sperre; von Spalten und Klassen gemeinsam benutzt.
- `KlassenquelleSetzen`, `BoardklasseAnlegen`, `BoardklasseAendern`, `BoardklasseEntfernen` (Interactor je Handlung) — Ergebnis als geschlossene Menge von Fällen (`Gesetzt | Unveraendert | VorgabeGilt | ZuViele | Erschoepft | SchluesselVergeben | BezeichnungVergeben | KlasseUnbekannt | …`).
- `Klassenquelle` (Wert: `Vorgabe | Eigene | Keine`).
- `KlassenAuskunft.WirksamFuerBoardAsync` (bestehend, erweitert) → `Klassenliste` mit `Quelle`.
- `BoardKlassenRepository` (Ressourcenzugriff) — einziger Schreiber von `dbo.BoardKlassenwahl` und `dbo.BoardKlasse`.

Artboard: `Dokumentation/Wireframes/D0008.dc.html`, Abschnitt „Einrichten · Klassen“ `#klassen`, freigegeben ohne Änderung mit allen Wortlauten aus `#klassen-notiz` (PO #77 (4), Commit 12cb9a29), Zustände nach ADR-0082 Entscheidung 9 und N1 (`#klassen-eigene-leer`, `#klassen-keine`, `#klassen-leere-vorgabe`), Aufgabenfenster `#klassen-aufgabe`; Farbfelder und Liste aus `D0004.dc.html` „Klassen-Vorgabe“.

### Änderungen an bestehenden Klassen
- `Spaltenzugang` → `Boardeinstellungszugang` (verallgemeinert, Tests von #75 unverändert); `KlassenAuskunft` (Quelle); `KlassenwahlRepository.KlasseFuerBoardsAsync` und `AufgabenleseRepository.LiesFelder` (wirksame Listen der sichtbaren Boards statt Vorgabe); `Boardsichtantwort` (`klassenquelle`); `Boardteile` (zwei Einträge); `KlassenRepository` (Grenze 1000 auch für die Vorgabe; `dbo.Klasse.ErstmalsVonBenutzerId` bleibt dort `NULL`); `Strommeldung` (vier Arten); `strom.js`; Abtastung der Zugangsgrenze (A00063); A00130 (Zeile `{schluessel}`, liegt auf `karte/276`).

## Tests
Nach Skill `test-pyramide`: Unit für Zustandsregeln, die ohne Datenbank gelten; Integration gegen SQL Server für Lesestelle, Zustandstabelle, Allquantor über vier Leser, Grenzen (Zählproben, Haken), Duplizieren mit Wettlauf, Wächter; Akzeptanz über den API-Treiber für Wege, Abweisungsfolge, Körpergrenze, Zugangsgrenze; Browser nur für die Seite (zweites Fenster, Darstellung, Fremdtext, 360 px), Modultests mit verzögert antwortendem Fake für Rückfrage und Meldungen.

## Abhängigkeiten
- Abhängig von: I0023 Klassen-Vorgabe (grün), I0050 Board ansehen (grün), I0075 Spalten einrichten (`Spaltenzugang` auf `main`), I0084 Board duplizieren (grün), I0101 Felder der Aufgabe bearbeiten (grün); innerhalb: F0087 braucht F0086, F0088 braucht F0086 und F0087.
- Vor dem Bau von F0086: Angriffsmatrix (security-reviewer).
- Vor dem Bau von F0088: Artboard D0008 „Einrichten · Klassen“ — freigegeben (PO #77 (4)).
- Hinweis: Pfadwertregeln A00130 liegen auf `karte/276`; wer F0087 nach #276 baut, trägt `{schluessel}` dort ein, wer davor, beim Zusammenführen.
- Blockiert: I0046 (Abtastung der Klassenwege), I0064, I0066/I0067, I0151 lesen die wirksame Liste über dieselbe Stelle.

## Offene Fragen
- PO #77 (1)–(5) sind entschieden (Vereinigung über sichtbare Boards, kein Ordnen, Grenzen 50/1000 mit 409 unter Sperre, Artboard D0008 ohne Änderung, 100 neue Schlüssel je Benutzer und 900 für die Board-Wege); die Kriterien folgen ihnen.
- Glossar: „Klasse“, „Klassen-Vorgabe“, „Quelle der Klassen“, „fremde Klasse“ — fachspezialist.
- Eckpunkte für die Angriffsmatrix (security-reviewer, vor dem Bau von F0086), aus ADR-0082 und A00133: Key an den vier Wegen (403 vor Pfad und Board); Eingeladener, Bearbeiter, kein Recht, Superadmin; nicht sichtbares, archiviertes, gelöschtes Board (404 ohne Orakel); Klassen eines unsichtbaren Boards über Aufgabenfenster und Prüfung beim Ändern (KL3, KL4); fremder Schlüssel an einer Karte; Pfadwert `{schluessel}` (`..`, Großbuchstaben, `none`, Länge, Prozent-Kodierung); 999/1000/1001 Schlüssel und 50/51 Klassen, Zählung unter Sperre, Wiederverwendung; Farbe im `style`-Attribut (freies Hex, Kontrast); Bezeichnung als Text (Fremdtext); Körper 2 KiB, doppelte JSON-Felder, `quelle` als falscher Typ; Wettlauf Anlegen derselben Klasse auf zwei Boards; Wettlauf Wechsel gegen Duplizieren; Wettlauf Wechsel gegen Lesen (RCSI); Weckruf ohne Bezeichnung, Protokoll ohne Bezeichnung.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute gilt für jedes Board die Vorgabe der Instanz; ein Team, dessen Ablauf andere Klassen braucht, kann sie nur für alle Boards ändern und zerstört damit die Farbsprache der anderen. Weil das Board mit der Wahl „eigene“ eine Kopie der Vorgabe erhält und danach nicht mehr an ihr hängt, kann ein Administrator seine Klassen ändern, ohne ein anderes Board zu berühren, und eine Änderung der Vorgabe überrascht kein Board mit eigener Liste. Weil alle Leser die wirksame Liste an einer Stelle und nur über die sichtbaren Boards lesen, zeigen Karte, Fenster und Prüfung dasselbe, und kein Bearbeiter erfährt die Klassen eines Boards, das er nicht sieht. Weil die Karte ihre Klasse als Identität trägt, verliert keine Karte etwas, wenn ein Board eine Klasse entfernt oder „keine“ wählt. Der Hebel ist die eine Lesestelle mit der Quelle und nicht die Seite: Filter, Sammeländerungen und Berichte (I0064, I0066/I0067, I0151) lesen später dieselbe Stelle.

## Missing-Docs
- Dass eine Anweisung mit `LEFT JOIN` auf die Wahlzeile unter RCSI nie „Vorgabe mit eigenen Zeilen“ liest, ist für diesen Plan nicht belegt — der erste Test (B1251) entscheidet.

## Notizen

**Verworfene Alternativen** (ADR-0082 Entscheidung 1, 2): nur Zeilentabelle („keine Klassen“ nicht ausdrückbar); Bit in `dbo.Board` (zwei Schreiber über einen Zustand); Delta zur Vorgabe (widerspricht „beginnen als Kopie … und nur sie gelten“); JSON je Board (kein Fremdschlüssel); drei Wege je Quelle statt einer Ressource „Quelle“.

**Schnitt** (planer #77): den Kern des architekt (F1) in zwei Slices geschnitten — F0086 „Quelle wählen“ erfüllt das Fertig-Kriterium von I0077 schon über die API und trägt Tabellen, Zugang, Lesestelle und Kopie; F0087 „Liste pflegen“ fügt Pflege und Grenzen hinzu. Zusammen wären es 14 Bubbles in einem Slice gewesen.

Umfang (Zählung aus der WBS, Untergrenze je Bubble 2): F0086 9 Bubbles, F0087 6, F0088 4 — 19 Bubbles, davon 2 mit Aufwand `2`, 17 mit `2-4` (gezählt; Bandbreite 38–72 Einheiten, Hypothese über die Bubble-Größe, kein Urteil).

**Nachtrag Detailplanung** (planer #77, Lauf 77-planer-2, 2026-12-11): nach ADR-0082 N1 und N2 und PO #77 (4), (5) ergänzt — Szenario und Kriterium „`eigene` (leer) unterscheidbar von `keine`“, Szenario und Kriterium „Grenze je Benutzer“, Fertig-Kriterien von F0086 und F0087 wörtlich wie in der WBS erweitert, Artboard-Anker für F0088, B1267 in der Vorplanung.
