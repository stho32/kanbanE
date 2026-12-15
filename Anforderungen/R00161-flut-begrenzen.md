---
id: R00161
status: Neu
datum: 2026-12-15
---

# R00161: Flut begrenzen — höchstens 20 Anfragen je Key in jeder Sekunde, höchstens 10 Ereignisströme je Benutzer, davon höchstens 7 über Keys

## Beschreibung

Ein Key, der in einer Sekunde mehr Anfragen stellt als seine Grenze erlaubt, bekommt für jede weitere Anfrage 503 `anfrage.zu-viele` mit `Retry-After: 1` — bevor kanbanE Wer-Kopf, Rechte und Körper prüft. Alle anderen Keys, auch die desselben Benutzers, werden in derselben Zeit bedient wie ohne Flut. Ein Benutzer hält höchstens 10 Ereignisströme offen, und seine Keys zusammen höchstens 7 davon: mindestens 3 bleiben dem Menschen im Browser. Alle drei Grenzen stehen als Einstellungen in der Konfiguration, und ein ungültiger Wert verweigert den Start.

Diese Anforderung deckt Karte #47 (I0047) ab, Slices F0137 und F0138.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 12 („Flut: jenseits der Grenzen (Anfragen je Key und Sekunde, Ereignisströme je Benutzer) 503 mit `Retry-After`“), Zielbild 1 (Änderungen erscheinen live in allen offenen Sichten, auch wenn ein Agent in einer Schleife hängt), Leitplanke 6 (Mensch und Agent gleichberechtigt; der Agent nimmt seinem Menschen nichts weg).

### Domänenbezug
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

## User Stories

### US-1

**Ein Agent in einer Schleife bremst nur sich selbst**

Als Benutzerin `mi`, deren Agenten `entw` und `test` je mit einem eigenen Key von ihr arbeiten, möchte ich, dass ein Agent, der in einer Schleife hängt, ab der 21. Anfrage in einer Sekunde abgewiesen wird, damit der andere Agent und alle übrigen Keys weiter in normaler Zeit bedient werden.

**Szenario: Die 21. Anfrage in derselben Sekunde**
- **Gegeben** `entw` arbeitet mit Key A von `mi`, Grenze 20 (Standard)
- **Wenn** `entw` innerhalb von 300 ms 21 Mal `GET /api/boards` ruft
- **Dann** bekommen die ersten 20 Aufrufe 200, der 21. bekommt 503 `{"fehler":"anfrage.zu-viele"}` mit `Retry-After: 1`
- **Und** eine Sekunde nach dem ersten Aufruf bekommt `entw` wieder 200

**Szenario: Der Nachbar wird bedient**
- **Gegeben** `entw` hat mit Key A die Grenze erreicht, `test` arbeitet mit Key B von `mi`
- **Wenn** `test` in derselben Sekunde `GET /api/boards` ruft
- **Dann** bekommt `test` 200

**Szenario: Die Abweisung kommt vor allem anderen**
- **Gegeben** `entw` hat mit Key A die Grenze erreicht
- **Wenn** `entw` als 21. Aufruf einen Körper mit Müll an einen Schreibweg schickt, mit einem Wer-Kopf `xx`, den es nicht gibt
- **Dann** bekommt `entw` 503 `anfrage.zu-viele` — nicht 400, 403 oder 404

**Szenario: Kein Unterschied zwischen Keys**
- **Gegeben** Key A von `mi` und Key C von `st` haben beide ihre Grenze erreicht
- **Wenn** beide noch einmal rufen, einmal ohne Wer-Kopf, einmal mit Wer-Kopf `entw`
- **Dann** sind alle vier Antworten Byte für Byte gleich (Status, `Retry-After`, Körper)

**Szenario: Ungültiger Key und Sitzung**
- **Gegeben** ein Key, den es nicht gibt, und die Sitzung von `mi` im Browser
- **Wenn** beide je 30 Mal in einer Sekunde `GET /api/boards` rufen
- **Dann** bekommt der ungültige Key jedes Mal 401 `anmeldung.erforderlich` und die Sitzung jedes Mal 200

### US-2

**Der Agent nimmt dem Menschen nicht die Live-Ansicht**

Als Benutzerin `mi`, deren Agent `entw` mit ihrem Key Ereignisströme öffnet und nicht wieder schließt, möchte ich im Browser trotzdem meine Boards live sehen, damit ich merke, was der Agent tut, und ihn stoppen kann.

**Szenario: Der 8. Key-Strom**
- **Gegeben** `entw` hält mit dem Key von `mi` 7 Ereignisströme offen (Standard 10 gesamt, 7 für Keys)
- **Wenn** `entw` einen 8. Strom öffnet
- **Dann** bekommt er 503 `{"fehler":"strom.zu-viele"}` mit `Retry-After`

**Szenario: Die Sitzung bekommt die Reserve**
- **Gegeben** derselbe Zustand, 7 Key-Ströme offen
- **Wenn** `mi` im Browser nacheinander drei Boards öffnet
- **Dann** sind alle drei live verbunden (8., 9., 10. Strom gesamt)
- **Und** ein 4. Board im Browser bekommt keinen Strom: 503 `strom.zu-viele`, wie ein 11. Strom über den Key

**Szenario: Ein Platz wird frei**
- **Gegeben** 7 Key-Ströme und 3 Sitzungsströme von `mi` sind offen
- **Wenn** `entw` einen seiner Ströme schließt und danach zwei neue öffnet
- **Dann** ist der erste neue offen und der zweite bekommt 503 `strom.zu-viele`

### US-3

**Der Betreiber stellt die Grenzen ein**

Als Betreiber der Instanz möchte ich die drei Grenzen in der Konfiguration setzen und bei einem Tippfehler einen verweigerten Start statt eines stillen Ersatzwerts sehen, damit ich die Hypothesen 20/10/7 nach der Messung anpassen kann, ohne neu zu bauen.

**Szenario: Ohne Angabe gelten die Standardwerte**
- **Gegeben** `kanbanE.json` nennt keinen der Schlüssel `key-anfragen-je-sekunde`, `benutzer-stroeme`, `benutzer-key-stroeme`
- **Wenn** kanbanE startet
- **Dann** gelten 20, 10 und 7, und das Protokoll hat die Zeile `flut.grenzen key_anfragen_je_sekunde=20 benutzer_stroeme=10 benutzer_key_stroeme=7`

**Szenario: Eingestellte Grenze wirkt**
- **Gegeben** `"key-anfragen-je-sekunde": 3`
- **Wenn** ein Key 4 Mal in einer Sekunde ruft
- **Dann** bekommt der 4. Aufruf 503 `anfrage.zu-viele`

**Szenario: Ungültiger Wert**
- **Gegeben** `"key-anfragen-je-sekunde": 0`
- **Wenn** kanbanE startet
- **Dann** verweigert es den Start mit dem Exit-Code für Konfiguration und nennt den Schlüssel `key-anfragen-je-sekunde`

**Szenario: Gesamt kleiner als die Key-Reserve**
- **Gegeben** `"benutzer-stroeme": 5`, `benutzer-key-stroeme` nicht angegeben (Standard 7)
- **Wenn** kanbanE startet
- **Dann** verweigert es den Start und nennt beide Schlüssel; es setzt den Wert nicht still auf 5

## Funktionale Anforderungen

- Gezählt wird jede Anfrage mit gültigem Key, lesend wie schreibend, auch eine, die danach mit 400, 403, 404 oder 409 abgewiesen wird; eine mit 503 `anfrage.zu-viele` abgewiesene zählt nicht (ADR-0115 Z1).
- Eine Anfrage wird angenommen, wenn der Key im Zeitraum der letzten 1 s weniger als N angenommene Anfragen hat; eine Anfrage, die genau 1 s alt ist, zählt nicht mehr (gleitendes Fenster, ADR-0115 C).
- Schlüssel der Zählung ist die Kennung des aufgelösten Keys, nie der Text des Kopfes `Authorization`; Sitzungen und anonyme Wege werden nicht gezählt (PO #47 (1)); der Superadmin hat keine Ausnahme.
- Reihenfolge der Abweisungen: 401 `anmeldung.erforderlich` → 503 `anfrage.zu-viele` → 403 `anmeldung.sitzung-erforderlich` → Passwortpflicht → `wer.*` → 403 `agent.einstellung-gesperrt` → der Weg (Sicht, Recht, Körper, Fachfehler).
- Antwort der Taktgrenze: 503, `Retry-After: 1` (fest, nie die Restzeit), `Cache-Control: no-store`, Körper `{"fehler":"anfrage.zu-viele"}` — für jeden Key byte-gleich, ohne Zähler, Grenze oder Kennung.
- Die abgewiesene Anfrage vermerkt die Nutzung des Keys wie jede Anfrage mit gültigem Key (ADR-0063), höchstens einmal je Key und Minute.
- Ein Benutzer hält höchstens `benutzer-stroeme` Ereignisströme gesamt und über alle seine Keys zusammen höchstens `benutzer-key-stroeme`; ob ein Strom zum Key oder zur Sitzung zählt, entscheidet der Zugang der Anfrage, nicht der Wer-Kopf (ein Key mit Wer-Kopf ist ein Key). Geltung: `GET /api/ereignisse`.
- Der Ereignisstrom weist für beide Zugänge gleich ab: 503 `{"fehler":"strom.zu-viele"}`, `Retry-After: 2` (Bestand); eine Grenze je einzelnem Key unterhalb der Reserve gibt es nicht.
- Einstellungen: `key-anfragen-je-sekunde` (Standard 20, ganze Zahl 1–1000), `benutzer-stroeme` (Standard 10, 1–100), `benutzer-key-stroeme` (Standard 7, 1 bis zum Wert von `benutzer-stroeme`); jeder andere Wert verweigert den Start mit dem Exit-Code für Konfiguration und nennt den Schlüssel; es gibt keinen Wert „aus“. `null` und ein unbekannter Schlüsselname gelten wie „nicht angegeben“ (Standard); die Startzeile `flut.grenzen` zeigt die wirksamen Werte und ist die Kontrolle (Matrix-Entscheidung E3). Die Kopplung gilt am zusammengesetzten Wert aus Datei, Umgebung und Kommandozeile.
- Die Taktgrenze gilt für jede Anfrage mit gültigem Key an jedem Weg außer den anonymen — also auch an Wegen nur mit Sitzung (dort kommt 503 vor 403 `anmeldung.sitzung-erforderlich`) und an `DELETE /api/sitzung`; anonyme Wege werten den Kopf nicht aus und zählen nicht (Angriffsmatrix-Entscheidung E1).
- Die API-Beschreibung nennt die Abweisung 503 `anfrage.zu-viele` einmal im Block `ausweis` von `/api/endpunkte` und in der OpenAPI-Beschreibung, gültig für jeden Weg außer den anonymen; je Weg steht sie nur an Wegen, die einen Key annehmen — neben einem eigenen 503-Code des Wegs, nicht statt seiner —, nicht an den Wegen nur mit Sitzung (Größenbudget, Matrix-Entscheidung E4).
- Betriebsdoku: `Auslieferung/LIESMICH.md` nennt die drei Schlüssel mit Standard, Spanne, der Kopplung `benutzer-key-stroeme ≤ benutzer-stroeme` und der Folge (503 mit `Retry-After`).
- Protokoll: je Abweisung genau eine Zeile `anfrage.abgewiesen` mit `status`, `grund` und `keyId`; die Gründe der Flut (`anfrage.zu-viele`, `strom.zu-viele`) stehen an einer Stelle, die I0008 liest; I0047 verdichtet nichts.

## Nicht-funktionale Anforderungen

- Sicherheit: kein Orakel — die 503 entsteht nur für einen gültigen Ausweis, hängt nur vom eigenen Zähler ab und ist für jeden Key byte-gleich; ein ungültiger Key bekommt auch über N hinaus 401.
- Sicherheit: kein Wachstum — die Zählung enthält nach einem Aufräumlauf (höchstens einmal je Minute) nur Keys mit einer angenommenen Anfrage jünger als 1 s, je Key höchstens N Zeitstempel; ein Strom-Eintrag verschwindet, wenn der Benutzer keinen Strom mehr hält.
- Sicherheit: Prüfen und Eintragen geschehen atomar (Taktgrenze und Stromplätze), am letzten Platz deterministisch geprüft.
- Sicherheit: Abnahme ist die [Angriffsmatrix-I0047](../Dokumentation/Sicherheit/Angriffsmatrix-I0047.md): jede Muss-Zeile (T1–T22, S1–S14, E1–E5) wird als Test zuerst gebaut und war einmal rot, jeder dort genannte Mutant macht die Suite einzeln rot; die Restrisiken R1–R5 sind bekannt und kein Gate.
- Leistung (Messung, kein Gate): Key A mit 1000 Anfragen je Sekunde, Key B mit 5 je Sekunde, p95 von B < 300 ms (Leitplanke 12), gepaart mit und ohne Flut bei vergleichbarer Last; dazu die Protokollmenge der Abweisungen bei 1000/s (Matrix R5, Hypothese ≈ 0,6 MB/s).
- Größe der API-Beschreibung: Kurzform ≤ 24 576 Byte, Vollform ≤ 49 152 Byte, gemessen vor und nach dem Bau; über 22 118 Byte (90 %) wird der neue Text gekürzt, die Grenze wird nie angehoben.
- Zeit nur über die monotone Uhr des Hauses: `TimeProvider.GetTimestamp`/`GetElapsedTime` wie `Infotakt` (ADR-0115 Festlegung 1), nie `GetUtcNow` — ein Sprung der Wanduhr (NTP, Betreiber) ändert keine Belegung (Matrix T19).

## Akzeptanzkriterien

Ebene je Kriterium in Klammern (Vorschlag des planer; der entwickler nennt die gewählte im Bericht). Rechenbeispiele mit gestellter Uhr; t = Zeit seit der ersten Anfrage.

### Taktgrenze je Key (F0137)

- [ ] Gegeben N = 20 und Key A, wenn bei t = 0, 10, 20, …, 190 ms 20 Anfragen angenommen sind und bei t = 200 ms die 21. kommt, dann wird sie abgewiesen; bei t = 999 ms ist A weiter belegt, bei t = 1000 ms ist die Anfrage von t = 0 hinausgealtert und eine neue wird angenommen (19 + 1 = 20), eine zweite bei t = 1000 ms wird abgewiesen. Gegeben 20 angenommene bei t = 900 ms, wenn bei t = 1000…1100 ms 20 weitere kommen, dann werden alle abgewiesen, frei erst ab t = 1900 ms (kein Kanteneffekt 2N; Mutant „festes Fenster“ rot). (Einheit, gestellte Uhr; Matrix T2, T3)
- [ ] Gegeben Key A hat 20 angenommene Anfragen bei t = 0, wenn bis t = 900 ms 1000 weitere kommen, dann werden alle 1000 abgewiesen und bei t = 1000 ms sind wieder 20 frei — abgewiesene tragen nichts ein. (Einheit)
- [ ] Gegeben Key A ist belegt, wenn Key B desselben Benutzers im selben Augenblick anfragt, dann wird B angenommen. (Einheit)
- [ ] Gegeben 19 Anfragen von A sind angenommen und ein Haken hält den ersten von zwei Aufrufen zwischen Entscheiden und Eintragen fest, wenn der zweite Aufruf kommt, dann wartet er und wird danach abgewiesen (genau einer von zwei angenommen); mit gelöster Sperre (Mutant) sind beide angenommen und der Test ist rot. (Einheit, deterministischer Haken, kein Barrier)
- [ ] Gegeben 100 000 Keys mit je einer angenommenen Anfrage bei t = 0, wenn bei t = 60 s ein Key X anfragt, dann enthält die Zählung danach genau 1 Eintrag; bei t = 30 s findet kein Aufräumlauf statt. (Einheit)
- [ ] Gegeben der Key von `mi` hat seine Grenze 2 erreicht, wenn der 3. Aufruf mit Müllkörper und Wer-Kopf `xx` kommt, dann antwortet kanbanE 503 `anfrage.zu-viele`, `Retry-After: 1`, `Cache-Control: no-store`; der Weg läuft nicht, kein Körperbyte ist gelesen, der Wer-Kopf ist nicht aufgelöst; die Nutzung des Keys ist vermerkt. Mit der Prüfung hinter der Zulassung (Mutant) ist der Test rot. (Integration, Wegwerf-Host)
- [ ] Gegeben ein Key, den es nicht gibt, und die Sitzung von `mi`, wenn beide 30 Mal in einer Sekunde rufen, dann bekommt der Key jedes Mal 401 und die Sitzung jedes Mal die normale Antwort. (Integration)
- [ ] Gegeben Grenze 3 per Konfiguration, Key A und B von `mi`, Key C von `st`, wenn A und C je 4 Mal rufen und B danach einmal, dann bekommen der 4. Aufruf von A und von C je 503 und B 200; die beiden 503 sind byte-gleich, ebenso mit Wer-Kopf `entw` und mit ungültigem Wer-Kopf; der Key des Superadmins bekommt beim 4. Aufruf ebenfalls 503. (Akzeptanz, echtes Programm)
- [ ] Gegeben dieselbe Flut, wenn das Protokoll gelesen wird, dann steht je 503 genau eine Zeile `anfrage.abgewiesen` mit `status=503`, `grund=anfrage.zu-viele` und der `keyId` von A bzw. C, nie der Key im Wortlaut (Probe: den Key-Text im Protokoll suchen → 0 Treffer). (Akzeptanz)
- [ ] Gegeben die Liste aller Wege der Beschreibung (heute 122: 58 „auch mit Key“, 56 „nur Sitzung“, 8 „anonym“), wenn je Weg ein Aufruf mit gültigem Key kommt, dann zählt die Taktgrenze an jedem Weg „auch mit Key“ und jedem Weg „nur Sitzung“ genau eine Prüfung je Aufruf — lesend wie schreibend und auch bei späterem 400/403/404 — und an keinem anonymen Weg (ausgenommen `DELETE /api/sitzung`, das den Kopf prüft); bei erschöpfter Grenze antworten alle gezählten Wege 503; `HEAD`, `OPTIONS`, `/API/WER` und ein unbekannter Weg mit Key zählen je genau eine Prüfung. Die Mutanten „Prüfung nach der Zulassung“, „Prüfung nur an `GET`“ und „Prüfung nur an Wegen auch mit Key“ sind rot. Abgenommen über die Routentabelle, nicht über Beispiele. (Akzeptanz, Allquantor; Matrix T13)
- [ ] Gegeben der Code der Handler und Integrationen, wenn der Architekturtest läuft, dann ruft nur die Prüfklasse der Anmeldepflicht die Taktgrenze. (Architektur)

### Ströme je Benutzer mit Reserve (F0138)

- [ ] Gegeben Grenzen 10/7 und `mi` ohne offene Ströme, wenn sie 7 Ströme über ihre Keys öffnet, dann sind alle offen und der 8. über einen Key bekommt 503 `strom.zu-viele` mit `Retry-After: 2`. (Einheit und Akzeptanz)
- [ ] Gegeben 7 Key-Ströme offen, wenn `mi` 3 Ströme mit ihrer Sitzung öffnet, dann sind alle offen (Rechnung: 7 + 3 = 10); der 11. bekommt 503 — mit Sitzung wie mit Key, byte-gleich. (Akzeptanz)
- [ ] Gegeben 7 Key- und 3 Sitzungsströme offen, wenn ein Key-Strom schließt und danach zwei Key-Ströme öffnen, dann ist der erste offen und der zweite 503 — die Zählung driftet nicht; mit „`Gib` bucht den falschen Zugang“ (Mutant) ist der Test rot. (Einheit und Akzeptanz)
- [ ] Gegeben ein Key mit Wer-Kopf `entw`, wenn er einen Strom öffnet, dann zählt der Strom als Key-Strom. (Integration)
- [ ] Gegeben 6 Key- und 3 Sitzungsströme offen und ein Haken zwischen Entscheiden und Eintragen, wenn zwei Key-Aufrufe um den 7. Key-Platz und zwei Sitzungsaufrufe um den 10. Platz konkurrieren, dann wird je genau einer angenommen; mit gelöster Sperre (Mutant) rot. (Einheit, deterministischer Haken)
- [ ] Gegeben 100 Key-Ströme werden geöffnet und vom Client abgebrochen, wenn danach 7 Key-Ströme öffnen, dann sind alle 7 offen (kein Leck). (Integration)
- [ ] Gegeben `"benutzer-stroeme": 3`, `"benutzer-key-stroeme": 2`, wenn `mi` 3 Key-Ströme öffnet, dann ist der 3. 503; ein Sitzungsstrom danach ist offen (3 gesamt), ein weiterer 503. (Akzeptanz)
- [ ] Gegeben das Protokoll nach einer Abweisung am Strom, dann nennt die Zeile `grund=strom.zu-viele`, `zugang=key` bzw. `zugang=sitzung` und `offen=<Zahl>`, nur Zahlen und Kennungen. (Integration)

### Sicherheit (Abnahme: Angriffsmatrix-I0047)

Die [Angriffsmatrix-I0047](../Dokumentation/Sicherheit/Angriffsmatrix-I0047.md) ist die Abnahme dieses Abschnitts: jede Muss-Zeile ist ein Kriterium dieser Anforderung, „je Variante“ ist ein Testfall aus einer Tabelle, und jeder Mutant der Spalte „Bubble · Mutant“ macht die Suite einzeln rot. Die Zeilen unten heben die Muss-Zeilen heraus, die über die Kriterien oben hinausgehen; die Bubble steht in der Matrix.
- [ ] Gegeben Key A von `mi` hat seine Grenze erreicht, wenn der nächste Aufruf (a) mit Wer-Kopf `xx`, (b) mit `X-KanbanE-Wer: XX!`, (c) mit Müllkörper `{muell` an `POST /api/boards`, (d) an einen Weg nur mit Sitzung (`GET /api/benutzer`), (e) an einen unbekannten Weg, (f) an ein Board ohne Sicht kommt, dann antwortet kanbanE jedes Mal 503 `anfrage.zu-viele` — heute (a) 403, (b) 400, (c) 403, (d) 403, (e) 404; der Weg läuft nicht, kein Körperbyte ist gelesen. (Integration, Wegwerf-Host; Matrix T9, Mutant „Takt nach Zulassung“)
- [ ] Gegeben Grenze 3 und Key K von `mi`, wenn K in einer Sekunde als `Bearer K`, `bearer K`, `BEARER K` und `Bearer K␠` (Leerzeichen am Ende) ruft, dann bekommt der 4. Aufruf 503 — alle vier sind derselbe Key. (Integration; Matrix T5, Mutant „Schlüssel = Kopftext statt `KeyId`“)
- [ ] Gegeben Formen, die nicht zu einem Key auflösen (`Bearer␠␠K`, `Bearer<TAB>K`, `K` ohne Schema, `Basic K`, `Bearer ` leer, zwei Köpfe `Authorization`), wenn je 30 Aufrufe in einer Sekunde kommen, dann antwortet kanbanE jedes Mal 401 (Nullbyte: 400), nie 503, und die Zählung enthält 0 Einträge; ebenso Sitzungs-Cookie mit ungültigem Key: 401. (Integration; Matrix T6, T7, Mutant „Takt vor der Auflösung“)
- [ ] Gegeben Key A, Key C von `st` und der Key des Superadmins, je an ihrer Grenze, wenn jeder ohne Wer-Kopf, mit gültigem und mit ungültigem Wer-Kopf ruft, dann sind alle neun Antworten bis auf `Date` byte-gleich: Status, Köpfe, Körper; `Retry-After` ist fest 1, nie die Restzeit, und der Körper nennt weder Zähler, Grenze noch `keyId`. (Akzeptanz; Matrix T10, T12)
- [ ] Gegeben 1000 abgewiesene Aufrufe von Key A, dann hält die Zählung für A höchstens 20 Zeitstempel; Gegeben A hat 20 Zeitstempel in der letzten Sekunde und ein Aufräumlauf fällt dazwischen, wenn der 21. Aufruf kommt, dann wird er abgewiesen (der Lauf schenkt keine Grenze). (Einheit; Matrix T17, T18)
- [ ] Gegeben `mi` hält einen Strom über einen Key und einen über ihre Sitzung, wenn der Key widerrufen bzw. die Sitzung abgemeldet wird, dann endet der jeweilige Strom und der Platz genau dieses Zugangs ist frei (danach 7 Key-Plätze bzw. 3 Sitzungsplätze wie vorher). (Integration; Matrix S14, Mutant „`Gib` mit anderem Zugang“)
- [ ] Gegeben der Key des Superadmins hält 7 Ströme, wenn er einen 8. öffnet, dann 503 `strom.zu-viele` — keine Ausnahme. (Akzeptanz; Matrix S9)
- [ ] Gegeben die Taktgrenze mit gestellter Uhr, wenn die Wanduhr 1 h zurück und danach 1 h vor springt, dann ist ein Key nach höchstens 1 s monotoner Zeit wieder frei und kein Eintrag überlebt; Mutant „`GetUtcNow` statt `GetTimestamp`“ rot. (Einheit; Matrix T19, Sollte nach Entscheidung E2)

### Startkonfiguration (F0137, F0138)

- [ ] Gegeben keine der drei Einstellungen, wenn kanbanE startet, dann gelten 20, 10, 7 und das Protokoll nennt `flut.grenzen key_anfragen_je_sekunde=20 benutzer_stroeme=10 benutzer_key_stroeme=7`. (Einheit und Akzeptanz Start)
- [ ] Gegeben `key-anfragen-je-sekunde` = `1`, `1000`, `"20"` bzw. `"020"`, dann startet kanbanE; = `""`, `0`, `-1`, `20.5`, `1e1`, `true`, `[20]`, `1001`, `2147483648`, `" 20"`, `"+20"`, `"٢٠"`, dann verweigert es den Start mit dem Exit-Code für Konfiguration und nennt den Schlüssel; die Mutanten „zu groß“, „zu klein“, „fest 20“ sind rot. (Einheit; ein Fall über den echten Start)
- [ ] Gegeben `benutzer-stroeme` = `1` bzw. `100`, dann gültig (mit passender Key-Grenze); = `""`, `0`, `-1`, `10.5`, `true`, `101`, dann Start verweigert. Gegeben Gesamt 10, `benutzer-key-stroeme` = `1` bzw. `10`, dann gültig (10 = keine Reserve); = `""`, `0`, `-1`, `7.5`, `11`, dann Start verweigert. Mutanten „zu groß“, „zu klein“, „fest 10/7“, „ignoriert“ rot. (Einheit)
- [ ] Gegeben `"benutzer-stroeme": 5` ohne `benutzer-key-stroeme`, wenn kanbanE startet, dann verweigert es den Start und die Meldung nennt `benutzer-stroeme` und `benutzer-key-stroeme`; ebenso bei Datei `benutzer-stroeme: 7` und Umgebung `KANBANE_benutzer-stroeme=5` (Key-Wert Standard 7 > 5) und bei Kommandozeile `--benutzer-key-stroeme=11`; Mutant „Prüfung je Quelle“ rot. (Einheit; Matrix E5)
- [ ] Gegeben `"key-anfragen-je-sekunde": null` bzw. der Tippfehler `"key-anfragen-je-sekund": 3`, wenn kanbanE startet, dann startet es mit dem Standard 20, und die Startzeile `flut.grenzen` zeigt `key_anfragen_je_sekunde=20`. (Einheit; Matrix E4, Sollte nach Entscheidung E3)
- [ ] Gegeben `Auslieferung/LIESMICH.md`, wenn der Betreiber den Abschnitt zur Konfiguration liest, dann findet er die drei Schlüssel mit Standard, Spanne, Kopplung und der Folge 503. (Review)

### Beschreibung (F0137)

- [ ] Gegeben `GET /api/endpunkte`, wenn der Block `ausweis` gelesen wird, dann nennt er die Abweisung 503 `anfrage.zu-viele` mit `Retry-After: 1` genau einmal, gültig für jeden Weg außer den anonymen; die OpenAPI-Beschreibung (`/api/openapi.json`, `info.description`) nennt sie ebenso einmal. Wenn die Wege mit Zugang „auch mit Key“ gezählt werden, dann führt jeder sie auch je Weg, kein Weg nur mit Sitzung und kein anonymer führt sie je Weg; `GET /api/ereignisse` führt unter 503 beide Codes `strom.zu-viele` und `anfrage.zu-viele`, `PUT` am Info-Weg beide Codes `info.zu-schnell` und `anfrage.zu-viele` (Reihenfolge frei); die Kurzform ist ≤ 24 576 Byte, die Vollform ≤ 49 152 Byte (Werte vor/nach im Bericht). (Akzeptanz)

### Messreihe (kein Gate)

- [ ] Gegeben erzeugter Bestand in voller Größe, Key A mit 1000 Anfragen je Sekunde über 30 s und Key B mit 5 je Sekunde, wenn gemessen wird, dann liegt p95 von B unter 300 ms und B bekommt kein 503; berichtet werden p95 von B mit und ohne Flut (gepaart), die Last (`uptime`) und die Zahl der 503 je Key. (Messung, nicht im Gate)

## Betroffene Verzeichnisstruktur

Taktgrenze, Flutgründe und Stromplätze in `KanbanE.BL/Flut/` (Stromplätze heute `KanbanE.BL/Ereignisse/`, Umzug nach A00173 dem entwickler überlassen); Einstellungen in `KanbanE.BL/Konfiguration/`; Einbau in `KanbanE.Web/Anmeldung/` (Anmeldepflicht und eigene Prüfklasse) und `KanbanE.Web/Strom/EreignisstromEndpunkt.cs`; Beschreibung in `KanbanE.Web/Api/Wegtransformer.cs`; Betriebsdoku `Auslieferung/LIESMICH.md`; Tests spiegeln die Themenordner (`KanbanE.BL.Tests/Flut`, `KanbanE.BL.Tests/Konfiguration`, `KanbanE.AcceptanceTests/Testfaelle/Keys`, `…/Start`, `…/Ereignisse`).

## Technische Überlegungen

Grundlage: [ADR-0115](../Dokumentation/ADRs/0115-flut-begrenzen-gleitendes-fenster-je-key-nach-dem-ausweis-vor-wer-kopf-und-koerper-ein-503-ohne-orakel-grenzen-als-startkonfiguration-stromgrenze-wird-einstellung-sitzungen-ungezaehlt.md) (Festlegungen 1–10), [A00173 Flutgrenzen](../Dokumentation/Architektur/A00173-flutgrenzen.md).

### Ablauf

1. **Start**
   - 1.1 `KonfigurationLeser` liest drei Zahlen, prüft Spanne und Kopplung, sonst Start verweigert
   - 1.2 Zeile `flut.grenzen …`; Taktgrenze und Stromplätze bekommen die Werte
2. **Anmeldepflicht** (je Anfrage unter `/api`)
   - 2.1 Ausweis auflösen (401 bei ungültigem)
   - 2.2 Zugang Key: `Taktgrenze.Pruefe(keyId)`; abgewiesen → Nutzung vermerken, 503 `anfrage.zu-viele`, Ende
   - 2.3 Zulassung wie bisher (Key-Freigabe, Passwortpflicht, Wer-Kopf, Agentensperre), dann der Weg
3. **Ereignisstrom**
   - 3.1 Board auflösen (404)
   - 3.2 `Stromplaetze.Belege(benutzerId, zugang, out offen)`; abgewiesen → 503 `strom.zu-viele`, Zeile mit Zugang
   - 3.3 Strom; im `finally` `Gib(benutzerId, zugang)` mit demselben Zugang

### Grobentwurf

**Wichtige Einstiegsstellen:** `Anmeldepflicht` unmittelbar nach `ausweis.Benutzer is not null` und vor `PruefeZulassungAsync`; `EreignisstromEndpunkt` an der Stelle von `_plaetze.Belege`; `KonfigurationLeser.Lies`; `Wegtransformer.ErgaenzeAbweisungen` (Zweig `nimmtKeyAn`).

**Vorplanung** (Bubbles der WBS — welche es am Ende werden, entscheidet der Entwickler):
- F0137: B1682 Schlüssel + Uhr → angenommen (Taktgrenze) · B1683 Aufräumen je Minute · B1684 Konfiguration → `key-anfragen-je-sekunde` · B1685 Einreihen in die Anmeldepflicht (Integration) · B1686 Orakel, Nachbar, Zeile für I0008 (Akzeptanz) · B1687 Allquantor über alle Key-Wege und Architekturtest · B1688 Beschreibung und Größe · B1689 Messreihe (kein Gate)
- F0138: B1690 Stromplätze nach Zugang · B1691 Konfiguration → (gesamt, Keys) · B1692 Strom-Endpunkt bucht nach Zugang · B1693 Reserve über das echte Programm

**Klassen-Entwurf:**
- `Taktgrenze<TSchluessel>` (Operation, Zustand im Speicher, atomar) — höchstens N angenommene Anfragen je Schlüssel in jedem Zeitraum von 1 s, Aufräumen je Minute
  - `bool Pruefe(TSchluessel schluessel)`
- `Flutgruende` (Konstanten) — die Gründe `anfrage.zu-viele` und `strom.zu-viele` an einer Stelle für I0008
- `Stromplaetze` (Operation, Bestand) — zählt je Benutzer gesamt und davon Keys
  - `bool Belege(int benutzerId, Zugangsart zugang, out int offen)`
  - `void Gib(int benutzerId, Zugangsart zugang)`
- Prüfklasse im Host (Name dem entwickler überlassen) — ruft die Taktgrenze mit der `KeyId` und baut die Abweisung über dieselbe Funktion wie `Bremsantwort.Ueberlastet`

### Änderungen an bestehenden Klassen

`Konfiguration`, `KonfigurationLeser` (drei Werte), `Anmeldepflicht` (ein Aufruf und die Abweisung), `EreignisstromEndpunkt` (Zugang an `Belege`/`Gib`, Protokollzeile), `Stromplaetze` (Parameter statt Konstante, Zählung nach Zugang), `Wegtransformer` (503 an Key-Wegen), Start des Hosts (Zeile `flut.grenzen`, Registrierung von `Taktgrenze` mit `TimeProvider`).

## Tests

**Einheit:** Taktgrenze (Fensterkante, kein Strafkasten, Nachbar, Haken am letzten Platz, Aufräumen); Stromplätze nach Zugang (Reserve, Drift, Haken); Konfiguration als Spanne mit Mutanten.
**Integration:** Wegwerf-Host mit Anmeldepflicht, zählendem Handler, Körperleser und Wer-Kopf-Naht (Reihenfolge, 0 gelesene Bytes, Vermerk der Nutzung, ungültiger Key, Sitzung); Strom-Endpunkt (Zugang, `finally`, Protokollzeile, Abbruch).
**Akzeptanz (API):** Orakel und Nachbar mit drei Keys, Superadmin, Protokoll; Allquantor über alle Key-Wege; Beschreibung; Reserve über das echte Programm; Start mit ungültigem Wert.
**Architektur:** nur die Prüfklasse ruft die Taktgrenze; nur `EreignisstromEndpunkt` ruft `Stromplaetze`.
**E2E (Browser):** keiner — keine Oberfläche, kein Weg des Hot Path ändert sich sichtbar.
**Bestandstests nachziehen:** die Tests zu B0308 (Stromgrenze 10 als Konstante) bekommen die Grenzen als Parameter; Testläufe, die schnelle Folgen mit einem Key fahren, bekommen eine passende Einstellung statt einer Wartezeit.

## Abhängigkeiten

- Abhängig von: I0031 Mit API-Key aufrufen (gruen), I0070 Änderungen live in allen Sichten (gruen), I0178 (Stromgrenze als Konstante, B0308 gruen); ADR-0063 (Vermerk der Nutzung), ADR-0072 (Reihenfolge), ADR-0073 (Fehlerform)
- Blockiert: I0008 Flut und lange Transaktionen protokollieren (liest `Flutgruende` und die Zeile `anfrage.abgewiesen`)
- Merge mit Karte #66 (I0066 Board filtern): beide bauen eine 503 mit `Retry-After` und eine Platzgrenze je Schlüssel (B1681 Textlesung 2/4 ↔ `Stromplaetze`); zusammengeführt wird erst, wenn beide auf `main` stehen (A00173 Offene Fragen); wer als Zweiter nach `main` geht, zieht die Abweisungsreihenfolge in der Anmeldepflicht und die Beschreibung nach; danach werden T1, T9, T13 und S11 der Angriffsmatrix-I0047 einmal erneut gefahren (Takt zuerst; `lesen.ueberlastet`/`lesen.filter-zu-teuer` laufen erst im Handler und zählen als angenommene Anfrage) und die Größe der Beschreibung neu gemessen (Matrix-Entscheidung E5).

## Offene Fragen

- Entschieden durch den Betreiber am 2026-11-28 (WBS „Grenzen der Flut“): 20 Anfragen je Key und Sekunde, 10 Ströme je Benutzer, beide als Einstellung.
- Entschieden durch den product-owner am 2026-12-15 (`AI-Team/po-entscheidungen.md`, #47 (1)–(4)): Sitzungen ungezählt; keine Summe je Benutzer; keine Grenze für ungültige Keys (Restrisiko in der Angriffsmatrix); Strom-Reserve ja — Keys zusammen höchstens 7 von 10, mindestens 3 für die Sitzung.
- Offen bis zur Messreihe: die Zahlen 20, 10 und 7 sind Hypothese; geändert wird die Einstellung, nicht der Code.
- Entschieden durch den Director am 2026-12-15 nach Empfehlung der Angriffsmatrix-I0047 (E1–E6): anonyme Wege zählen nicht; monotone Uhr `GetTimestamp`; `null`/Tippfehler = Standard mit Startzeile als Kontrolle; 503 einmal im Block `ausweis`; Nachlauf nach dem Merge mit #66; Protokollflut nur gemessen, keine Karte.

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix-I0047 liegt vor (security-reviewer, Lauf 47-security-reviewer-1, `Dokumentation/Sicherheit/Angriffsmatrix-I0047.md`).
- Vollform der API-Beschreibung auf dem Ausgangsstand messen (Kurzform 17 712 B laut Matrix).

## Manuelle Nachbereitungstätigkeiten

- Messreihe (B1689) fahren und die Werte im Bericht der Karte nennen; weicht p95 ab oder treffen die Grenzen legitime Agenten, Frage an den Betreiber zu den Einstellungen.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann ein einzelner Agent in einer Endlosschleife beliebig viele Anfragen je Sekunde stellen, und jede läuft bis in Rechteprüfung, Körper und Datenbank — die übrigen Agenten und Menschen warten mit, gegen Leitplanke 12. Wenn jede Anfrage mit Key direkt nach dem Ausweis gegen ein gleitendes Fenster von 1 s geprüft wird, dann endet die Flut eines Keys nach der 20. Anfrage mit einer billigen 503, bevor teure Arbeit entsteht, und der Server hat für die anderen Keys Platz — das ist das Kriterium „andere Keys werden weiter bedient“. Bei den Strömen ist der Auslöser ein Agent, der Ströme öffnet und nie schließt: mit der heutigen gemeinsamen Grenze 10 nimmt er seinem Menschen die Live-Ansicht. Die Reserve (Keys zusammen höchstens 7) lässt die Gesamtgrenze der Vision unverändert und hält 3 Plätze für die Sitzung frei, sodass der Mensch sieht, was der Agent tut, und ihn stoppen kann. Der Hebel ist die Anmeldepflicht bzw. der Strom-Endpunkt, weil nur dort der Key schon bekannt und die teure Arbeit noch nicht begonnen ist; ein Proxy davor kennt den Key nicht, eine Prüfung je Weg ließe sich vergessen.

## Missing-Docs

- `System.Threading.RateLimiting` wurde nicht erprobt (ADR-0115 Option D als Vermutung verworfen); belegt ist nur, dass der eigene Baustein die gestellte Uhr des Hauses nutzt.
- Größe der API-Beschreibung: Kurzform 17 712 B von 24 576 B laut Angriffsmatrix-I0047 (Entscheidung E4, Stand f92df0fe); Vollform ungemessen.

## Notizen

**Umfang** (gezählt aus der WBS, I0047 bis Bubble): 12 Bubbles — F0137: 8 (4 mit 2 h, 4 mit 2–4 h), F0138: 4 (2 mit 2 h, 2 mit 2–4 h); 12 h klar + 12–24 h unklar = 24–36 h (Richtwerte des Skills, ungemessen); nicht enthalten: Angriffsmatrix (security-reviewer), I0008 Verdichtung, Zusammenführung mit der Platzgrenze von #66.

**Verworfene Alternativen** (ADR-0115): festes Fenster (Kanteneffekt bis 2N), Token-Bucket (erlaubt 2N je Sekunde, Kriterium nicht wörtlich prüfbar), Framework-Ratenbegrenzer (angenäherte Fenster, fremde Uhr, Schlüssel entsteht erst in der Anmeldepflicht), Proxy (Leitplanke 13, kennt den Key nicht); Zählung vor der Auflösung (wächst mit erfundenen Keys), je Weg (vergessbar); Strom: gemeinsam ungetrennt (Agent sperrt Menschen aus), feste Grenze je Key (drei Keys sperren trotzdem aus), getrennte Zähler 10 + 10 (widerspricht „10 je Benutzer“).

**Bewusst nicht in dieser Anforderung** (PO #47 (1)–(3), ADR-0115 Festlegung 10): Grenze für Sitzungen, Summe je Benutzer oder Gesamtgrenze, Begrenzung ungültiger Keys, Umzug von `Infotakt` auf die Taktgrenze, Verdichtung zu Episoden (I0008).
