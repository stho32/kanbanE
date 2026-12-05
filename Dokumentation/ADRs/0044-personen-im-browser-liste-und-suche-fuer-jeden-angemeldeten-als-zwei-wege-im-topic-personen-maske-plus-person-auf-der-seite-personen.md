# ADR-0044: Personen im Browser — Liste und Suche für jeden Angemeldeten als zwei Wege im Topic `Personen`, Maske „+ Person“ auf der Seite „Personen“, Zeitleiste und Stilllegen später auf derselben Seite

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #189)
**Kontext-Anforderung**: R00033 (Person anlegen, Abschnitte Oberfläche und „Außerhalb dieses Slices“); WBS D0015 mit I0133, I0134, I0135, I0106, I0094; Auftrag Abschnitte „Personen“ und „Navigation“; Vision Leitplanken 2, 6, 11, 12; Planlücken-Bericht des product-owner 2026-12-01, Funde 1 und 4; Betreiber: „vollständige und nutzbare GUI“
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; die Wettläufe gibt es nicht, die Wege lesen nur)
**Ergänzt**: ADR-0041 (dort: „kein `GET`, kommt mit I0094/I0135“ und „Maske als eigene Bubble“ — beides wird hier eingelöst, nur nicht an den dort genannten Eignern), ADR-0043 (gleiche Bauform für Liste, Suche und Maske)

## Kontext

Eine Person lässt sich nur über `POST /api/personen` anlegen (I0133, erledigt). Es gibt **kein** Lesen von Personen und **keine** Maske:

- `Source/KanbanE.Web/Personen/Personenendpunkt.cs` bindet nur `MapPost`; der Quelltext kennt kein `GET /api/personen`.
- R00033:146 und :191 schieben die Maske auf „das Artboard D0015 zusammen mit I0134 und I0135“; R00033:216 und ADR-0041 nennen als Eigner des Lesens „I0094/I0135“. I0094 (Aufgabe im Dialog anlegen, erledigt) hat keine Lesestelle gebaut — der Dialog nimmt das Kürzel als Text (`aufgabe-neu.js`, Feld „Zuständige“ mit `mi` vorbelegt); I0135 (Personenübersicht) braucht den Timer I0114 und liegt weit hinten (`Braucht: I0133, I0114`). Beide Verweise führen zu keinem Eigner (Planlücken-Bericht, Funde 1 und 4).
- I0106 (Zuständige setzen) verlangt „300 Personen … findet die Auswahl Personen über die Suche nach Kürzel oder Name, statt alle zu zeigen, stillgelegte nicht“ — ohne Lesestelle nicht erfüllbar.
- Die Vorlage `Dokumentation/Auftrag/Wireframes/Personen.html` zeigt die **Personenübersicht** (Zeilen je Person mit Name, Kürzel, Art, „woran gerade“, Tagesleiste 0–24 Uhr, Filter „Alle / Menschen / Agenten“, „+ Person“, Zustand „abgebildet“ und „stillgelegt“). Die Zeitleiste hängt an I0114/I0135; **Zeilen, Filter und „+ Person“ hängen an nichts davon**. Die Seite ist also zweistufig baubar: erst Verzeichnis, später Zeiten dazu.
- Der Auftrag: „Personen gelten für die ganze Instanz“, „jeder Benutzer kann sie anlegen“, „Die Auswahl von Zuständigen sucht in den Personen, statt alle zu zeigen“, Navigation: „seltene Ziele (Aufgaben, Personen, Einrichten) im Menü ‚Mehr‘“ (Auftrag, Abschnitte „Personen“, „Navigation“). Das Menü „Mehr“ ist heute ein Platzhalter (`wwwroot/index.html:55`, `<span>`); es baut I0161.
- Die Schwesterkarte #188 hat die gleiche Aufgabe für Benutzer entschieden ([ADR-0043](0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md), Zweig `karte/188`): Liste nur für Berechtigte unter `/api/benutzer`, Suche für jeden Angemeldeten unter eigener Route `/api/benutzer-suche`, Fehlercodes `lesen.*` (Entscheidung des planer, R00035), drei Interactions je Liste, Suche, Maske, Artboard mit PO-Freigabe vor dem Bau. Wo es passt, bauen beide Masken gleich.
- Bestand der Daten: `dbo.Person (Id, Kuerzel UQ, Name, Art 1|2, AngelegtAm, AngelegtVonBenutzerId)`; `Benutzer.PersonId` Pflicht und eindeutig, die Gegenrichtung ist nicht erzwungen (ADR-0041, Entscheidung 2 A). Obergrenze 1000 Personen **nur** für `POST /api/personen`; über Benutzer anlegen kann sie überschritten werden (ADR-0041).
- Die Existenz eines Kürzels ist heute **schon** jedem Angemeldeten abfragbar: `POST /api/personen` mit einem fremden Kürzel antwortet 409 `person.kuerzel-vergeben` (ADR-0041, kein 403, kein Recht). Das Verzeichnis ist kein neues Geheimnis.
- Mengengerüst: Personen ≤ 1000, im Lastprofil 20 Menschen und 30 Agenten, bis 300 in I0106 (Vision Leitplanken 8 und 12, ADR-0020).

Qualitätsszenarien, die den Schnitt treiben:

1. **Offenlegung** — Jede Antwort der beiden Lesewege enthält nur Kürzel, Name, Art (und das Merkmal „mit Benutzer“, in der Suche seit der Berichtigung 2026-12-05); nie die Personen-Id, nie einen Anmeldenamen, nie `AngelegtVonBenutzerId`; die Suche nennt nie mehr als 20 Zeilen und nie „alle“ (leer ⇒ 400).
2. **Bedienbarkeit** — 1000 Personen: Liste 40 je Seite, p95 < 300 ms; Suche p95 < 300 ms bei höchstens 21 gelesenen Zeilen; die Maske legt eine Person mit Tastatur und Maus an und nennt jeden der sechs Fehler (vier mal 400, zwei mal 409) in Worten am Feld.
3. **Gleichheit der Masken** — Seite „Personen“ und „Benutzer“ (#188) verwenden dieselben Hilfen (Seitenwähler, Dialograhmen, Fehlerabbildung, Fokusführung) aus **einer** Quelle; die Fehlercodes von Liste und Suche gleichen denen von `GET /api/boards` und `GET /api/benutzer`.
4. **Darstellung fremden Textes** — Name und Kürzel stammen von jedem Angemeldeten (auch von Agenten über Keys) und werden von jedem gelesen (der Superadmin eingeschlossen); sie erscheinen nur als Text (X00013); der Name `<img src=x onerror=…>` ist in Liste, Dialog, Fehlermeldung und Statuszeile unschädlich.
5. **Erweiterbarkeit ohne Umbau** — I0134 (Stilllegen) und I0135 (Zeitleiste) ergänzen **nur Felder, Parameter und Spalten** an Liste, Suche und Seite; keine Adresse, kein Feldname und keine Fehlerform ändern sich.

## Optionen

### Frage 1 — Wer liest die Personen, mit welchem Umfang

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Jeder Angemeldete (Sitzung **oder** Key) liest Liste und Suche; Felder Kürzel, Name, Art, in der Liste zusätzlich „mit Benutzer“**. Gewählt | passt zum Auftrag („Personen gelten für die ganze Instanz“); Agenten und die Factory brauchen die Kürzel; die Existenz eines Kürzels ist über 409 ohnehin abfragbar, neu sind nur Name, Art und „mit Benutzer“; keine Rechtefrage zu bauen und zu prüfen | ein Verzeichnis aller ≤ 1000 Personen für jeden Angemeldeten und jeden Key (ein Agent mit gestohlenem Key liest alle); „mit Benutzer“ verrät, welche Menschen sich anmelden können |
| B | **Nur Superadmin** liest die Liste (wie `GET /api/benutzer`) | kleinste Grenze | Zuständigenwahl und Zuweisen gehen nicht für Normalbenutzer; der Zweck („jeder Benutzer kann sie anlegen“) liefe ins Leere: man legt an, was man nicht sehen darf |
| C | **Nur Personen auf Boards, die der Leser sieht** (Rechte-Filter wie bei I0135) | folgt dem Muster „nur sehen, was man sehen darf“ | Personen gehören der Instanz, nicht einem Board; eine frisch angelegte Person hat noch keine Arbeit auf einem Board und wäre für ihren Anleger unsichtbar; Auswahl für I0106 wäre unbrauchbar |
| D | **Wie A, aber ohne „mit Benutzer“** | keine Anmeldbarkeit preisgegeben | das Wireframe zeigt „abgebildet“ (Mensch ohne Benutzer); ohne das Merkmal sind ein Mensch mit Zugang und ein abgebildeter nicht zu unterscheiden, und I0135 brauchte es ohnehin |

Gegen B und C trägt der Beleg „jeder legt an, jeder wählt aus“. Die Schwäche von A (Merkmal „mit Benutzer“) ist benannt und gemindert: das Kürzel ist **nicht** der Anmeldename (ADR-0020); das Merkmal nennt nie den Anmeldenamen und kommt **nicht** in die Suche (die Auswahl braucht es nicht). Frage 1 an den PO.

### Frage 2 — Wie viele Wege

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Zwei Wege: `GET /api/personen` (Liste, seitenweise, Filter Art) und `GET /api/personen-suche?q=` (Auswahl, höchstens 20, nie „alle“)**. Gewählt | der Vertrag der Auswahl für I0106 und den Dialog bleibt klein und stabil (≤ 21 Zeilen gelesen, nie Stillgelegte, kein „alle“); gleiche Bauform wie #188 (gleiche Testmuster, gleiche Eintragung in die Key-Wege durch I0031); Liste darf Filter und Spalten wachsen lassen (I0134, I0135), ohne die Auswahl zu berühren | zwei Wege mit teilweise gleicher Abfrage; die Rechtefrage ist hier beide Male dieselbe, die Trennung bringt nicht Sicherheit, sondern Vertragsstabilität |
| B | **Ein Weg `GET /api/personen?q=&art=&zustand=&seite=&proSeite=`**, die Auswahl ruft ihn mit `proSeite=20` | ein Weg, ein Paar Tests | die Auswahl hängt von Vorgabewerten ab: ein vergessenes `zustand` oder `proSeite` zeigt Stillgelegte oder 100 Zeilen; „leer = alle“ wäre hier erlaubt, die Auswahl soll es verbieten (Auftrag: „statt alle zu zeigen“); jede neue Spalte der Liste ändert den Vertrag der Auswahl |
| C | **Nur die Liste, die Auswahl filtert im Browser** | kein zweiter Weg | 300 bis 1000 Zeilen je Aufruf an jeden Auswahlfeld-Fokus; widerspricht I0106 („über die Suche … statt alle zu zeigen“) |

Die Suche liegt **nicht** unter `/api/personen/suche`, weil `suche` ein gültiges Kürzel ist (`^[a-z0-9]{1,8}$`) und `/api/personen/{kuerzel}` (I0134: Stilllegen, Zurückholen) diese Adresse beanspruchen würde (Wegekollision, 405 statt Treffer) — derselbe Grund wie `/api/benutzer-suche` in ADR-0043.

### Frage 3 — Wo lebt die Fachlogik des Lesens

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Topic `Personen`** (Eigner von `dbo.Person`): Integrationen `PersonenLesen` und `Personensuche`, Lesefragen im `PersonenRepository`. Gewählt | Datenhoheit unverändert; ein Topic für alle Wege an `/api/personen`; kein neuer Baustein auf Topic-Ebene | die Spalte „mit Benutzer“ liest `dbo.Benutzer` per `LEFT JOIN` (ADR-0041 Entscheidung 2 A nennt genau diesen Weg); das Topic `Personen` wird zum zweiten **Leser** von `dbo.Benutzer` (Schreiber bleibt nur `Benutzer`) |
| B | **Neues Topic `Personenverwaltung`** (wie `Benutzerverwaltung`) | wie dort: Richtung eindeutig | `Benutzerverwaltung` entstand, weil Löschen vier Topics in einer Transaktion schreibt (ADR-0043 Frage 3); hier liest ein Weg eine Tabelle und ein Merkmal einer zweiten — das trägt kein neues Topic. Würde `Personen` für ein Merkmal hinter einen Port von `Benutzer` zwingen, wäre es teurer als der Join |
| C | **Lesen in `Benutzerverwaltung`** | Verzeichnis an einer Stelle | `Personen` ohne Benutzer (Agenten) haben mit `Benutzerverwaltung` nichts zu tun; der Superadmin-Bezug des Topics (Recht, nur Sitzung) ist das Gegenteil dieses Weges |

Das Merkmal „mit Benutzer“ heißt: existiert eine Zeile in `dbo.Benutzer` mit `PersonId` der Person **und** `GeloeschtAm IS NULL` (sobald I0021 die Spalte bringt). Die SQL-Abfrage dieses Merkmals kommt unter den Abtasttest von ADR-0043 (jede Abfrage über `dbo.Benutzer` enthält den Filter oder steht in der benannten Ausnahmeliste) — wer I0021 baut, setzt den Filter in diese Abfrage, der Test ist der Frühindikator.

### Frage 4 — Seite, Einstieg und Schnitt in Interactions

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eine Seite `#/personen` für Verzeichnis und später Zeitleiste; Einstieg bis I0161 über den Eintrag „Personen“ im Kontomenü (jeder Angemeldete); drei Interactions: Liste, Suche, Maske**. Gewählt | etwas Nutzbares im Browser ohne I0114 und ohne das Menü „Mehr“; die Zeilen der Seite sind die Zeilen der späteren Übersicht (I0135 ergänzt „woran gerade“ und Tagesleiste, ersetzt nichts); Suche und Maske sind je für sich prüfbar | der Kontomenü-Eintrag ist ein Behelf, den I0161 ins Menü „Mehr“ verlegt (eine Zeile Änderung, ein Test); die Liste zeigt ohne Zeiten weniger als die Vorlage — das Artboard sagt es offen |
| B | **Maske und Liste erst mit I0135** (wie R00033 es plante) | eine Seite, ein Zug | steht erst nach I0114 (Timer) im Browser: die Lücke „Person im Browser anlegen“ bliebe über viele Karten offen (Betreiber: „vollständige und nutzbare GUI“); I0135 ist durch Boardrechte und Timer gebunden, die Maske nicht |
| C | **Navigation „Mehr“ jetzt mitbauen** | Einstieg wie im Auftrag | I0161 (Hauptnavigation und Seitenkürzel) ist eine eigene Karte mit Tastenkürzeln und Menü; sie hier vorzuziehen vergrößert diese Karte um fremden Umfang und überschneidet #188 (Eintrag „Instanz-Einstellungen“) und I0161 |
| D | **Maske als Dialog auf dem Board (`+`)** | nah am Alltag | Personen sind nicht Board-Inhalt; das Wireframe hat „+ Person“ auf der Personenseite |

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A.**

### Wege

| Aufruf | Wer | Antwort |
|---|---|---|
| `GET /api/personen?q=&art=&seite=&proSeite=` | jeder Angemeldete, Sitzung **oder** Key (`.AuchMitKey()`, seit der Berichtigung vom 2026-12-01 schon in #189; der Eintrag in die Key-Wege und der Abtasttest B0388 gehören zu den Bubbles dieser Karte) | 200 `{eintraege: [{kuerzel, name, art, mitBenutzer}], seite, proSeite, gesamt}` |
| `GET /api/personen-suche?q=` | jeder Angemeldete, Sitzung **oder** Key (wie oben) | 200 `{treffer: [{kuerzel, name, art, mitBenutzer}], mehr}` (`mitBenutzer` seit Berichtigung 2026-12-05) |
| `POST /api/personen` | jeder Angemeldete | unverändert (ADR-0041) |

Es gibt **kein 403** an diesen Wegen (kein Recht, nur Anmeldepflicht), **keinen Schreibzugriff** und **keinen Körper**: `GET` liest keinen Körper und ignoriert einen mitgesendeten. Reihenfolge der Abweisungen: 401 `anmeldung.erforderlich` → 400 (`lesen.*`).

- **Liste**: `q` (Teilzeichenkette in Name oder Kürzel; nach Trimmen 0–64 UTF-16-Einheiten, ohne Steuerzeichen; die LIKE-Zeichen `% _ [` werden maskiert; sonst `lesen.suche-ungueltig`), `art` (`human` oder `agent`; fehlt = beide; anderer Text, auch `Human` oder leer ⇒ 400 `lesen.art-ungueltig`), `seite` 1–1000 (Vorgabe 1; 0, negativ, kein Zahlwert, über 1000 ⇒ 400 `lesen.seite-ungueltig`; eine Seite hinter dem Ende ist 200 mit leerem `eintraege`, `gesamt` bleibt), `proSeite` 1–100 (Vorgabe 40; sonst 400 `lesen.pro-seite-ungueltig`). Die Obergrenze 1000 für `seite` folgt aus Obergrenze 1000 Personen bei `proSeite = 1`; sie macht Überlauf im `OFFSET` unmöglich. Reihenfolge: nach `Name`, dann `Kürzel` (Gleichstand eindeutig). `art` in der Antwort `human`/`agent`; `mitBenutzer` ist `true`, wenn die Person einen Benutzer hat (der Superadmin `sa`: `true`). Nie `Id`, nie Anmeldename, nie `AngelegtVonBenutzerId`. Mit I0134 kommen **nur** `zustand` (`aktiv`/`stillgelegt`) und der Parameter `zustand` hinzu, die Sortierung stellt dann aktive voran; der Test „Felder genau …“ wird dort um `zustand` erweitert.
- **Suche**: `q` nach Trimmen 1–64, ohne Steuerzeichen (leer, nur Leerraum ⇒ 400 `lesen.suche-ungueltig`: es gibt kein „alle auflisten“); trifft, wenn das Kürzel mit dem kleingeschriebenen `q` beginnt (Kürzel sind klein; Kleinschreibung unabhängig von der Kultur) **oder** der Name `q` enthält; Kürzel-Gleichheit zuerst, dann Kürzel-Anfang, dann Name; **höchstens 20**, die Abfrage liest `TOP 21` und meldet `mehr`. Felder `kuerzel`, `name`, `art`, `mitBenutzer` (letzteres seit Berichtigung 2026-12-05). Mit I0134 kommt der Filter „nicht stillgelegt“ in diese Abfrage (Kriterium dort, wie „nie Gelöschte“ bei I0021).
- **Zwischenspeicher**: *berichtigt 2026-12-01* — der Weg setzt **keinen eigenen** `Cache-Control`-Kopf; es gilt `no-store` aus der Kette für alle `/api` (Angriffsmatrix E2). Die Seite zeigt nach dem Anlegen den aktuellen Stand. (Ursprünglich: `no-cache` und `Vary: Cookie` wie `GET /api/klassen`.)
- **Protokoll**: `personen.gelesen seite=<n> proSeite=<n> art=<…|->` und `personen.gesucht treffer=<n>`; **nie** der Suchtext, nie ein Name (Probe „Markenwort im Log“, wie bei `GET /api/boards`); Abweisungen als `anfrage.abgewiesen grund=lesen.…` wie dort.
- **Datenbank**: keine Migration, kein neuer Index (≤ 1000 Zeilen, `UQ_Person_Kuerzel` trägt den Kürzelvergleich). Lesen mit der Standardisolation, **ohne** `UPDLOCK`; ein paralleles Anlegen kann eine Seite verschieben (Reihenfolge nach Name/Kürzel ist eindeutig, eine Person erscheint nie doppelt in **einer** Antwort), über zwei Aufrufe kann sie auf keiner oder beiden Seiten stehen — benannte Schwäche, kein Korrekturbedarf bei ≤ 1000 Personen.

### Ablauf des Lesens

`PersonenLesen.AusfuehrenAsync(form, ct)` → `Gelesen(seite) | Ungueltig(grund)`; `Personensuche.AusfuehrenAsync(q, ct)` → `Treffer(treffer, mehr) | Ungueltig`. Form prüfen (rein, vor jedem Lesen) → Lesefrage im `PersonenRepository` (eine Abfrage mit Zählung, kein N+1) → Antwort. Der Host bindet beide Wege neben `POST` im `Personenendpunkt` und trägt sie in Endpunktliste und API-Beschreibung ein (`.Beschreibe`, `.Fehler`).

### Oberfläche

Seite `#/personen`, Baustein `wwwroot/personen.js` und `personen.css` (A00095), Eintrag „Personen“ im Kontomenü für jeden Angemeldeten (`index.html`, neben „Passwort ändern“); I0161 verlegt ihn in das Menü „Mehr“ und gibt `g p`. Vorlage `Personen.html`, **ohne** Zeitleiste und ohne „woran gerade“; das **Artboard D0015** (neu, gestalter) zeigt: Seite mit Zeilen (Avatar, Name, Kürzel, Art-Chip „Mensch“, „Agent“, „abgebildet“), Filter „Alle / Menschen / Agenten“, Suchfeld, Seitenwähler, Knopf „+ Person“; Zustände lädt, leer (nur für Filter und Suche ohne Treffer; ungefiltert steht immer mindestens `sa` da), Ladefehler, Liste; Dialog „Person anlegen“ (Kürzel, Name, Art als Auswahl „Mensch (ohne Anmeldung)“ / „Agent“, Hinweis „Kürzel nicht änderbar und nie wieder frei“) mit bereit, sendet, Feldfehler je Code, 409 `person.kuerzel-vergeben`, 409 `person.zu-viele`, fehlgeschlagen, erledigt (Statuszeile „Person ‚Name‘ (kürzel) angelegt“, Liste neu geladen, Fokus zurück auf „+ Person“). Jede Zeile hat rechts Platz für die Aktion von I0134 und für die Spalten von I0135; das Artboard legt sie nicht vor. **Freigabe des PO** vor dem Bau. Fremder Text (Name, Kürzel) nur als Text (X00013).

### Schnitt in Interactions und Reihenfolge

| Interaction | Inhalt | Braucht | Reihenfolge |
|---|---|---|---|
| **I0190 Personen auflisten** (D0015) | `GET /api/personen`, Seite `#/personen` mit Filter, Suche, Seiten, Kontomenü-Eintrag | I0133 | 1 — erstes Nutzbares im Browser |
| **I0192 Person in der Maske anlegen** (D0015) | Dialog „+ Person“ auf der Seite, Fehler in Worten | I0133, I0190 | 2 — Lücke „Person im Browser anlegen“ geschlossen |
| **I0191 Personen suchen** (D0015) | `GET /api/personen-suche`, ohne Oberfläche | I0133 | 3 (unabhängig von 1 und 2, darf parallel); Verbraucher I0106 und I0193 |
| **I0193 Zuständige im Dialog wählen** (D0010, Vorschlag an den planer) | Das Feld „Zuständige“ des Dialogs „Neue Aufgabe“ bietet Treffer aus der Suche statt nur Kürzel zu tippen | I0094, I0191 | nach 3 |

Begründung der Reihenfolge: I0190 vor I0192, weil die Maske ohne Liste nach dem Anlegen nichts zeigt; I0191 hinten, weil sie allein keinen Bildschirm hat (Verbraucher sind I0106 und I0193). Gegen das Bündeln in eine Karte: ein Teil (Suche) hat keinen Bildschirm und ein anderer (Maske) braucht das freigegebene Artboard — getrennte Interactions lassen die API-Teile vor der Freigabe laufen. Gegen „erst alle Wege, dann die Maske“: nichts Nutzbares bis zum Schluss.

I0106 bekommt `Braucht` I0191 dazu; die Aussage „I0094/I0135“ in R00033 (Zeile 216) und in ADR-0041 wird durch I0190/I0191 berichtigt (planer; die ADR bleibt, diese ADR ergänzt sie).

### Abgrenzung zu #134 und #135

| Karte | Setzt auf | Fügt hinzu | Berührt nicht |
|---|---|---|---|
| **#134 I0134 Person stilllegen und zurückholen** | I0190 (Liste, Zeilenplatz), I0191 (Suche) | Spalte `Person.StillgelegtAm` (Migration), Wege zum Stilllegen/Zurückholen unter `/api/personen/{kuerzel}/…`, Feld `zustand`, Parameter `zustand`, Filter „nicht stillgelegt“ in der Suche, Knopf in der Zeile, Artboard-Abschnitt; Recht „Menschen nur Superadmin“ | Adressen und Felder von Liste und Suche (nur additiv); `POST /api/personen` |
| **#135 I0135 Personenübersicht** | I0190 (Seite und Zeilen), I0114 (Timer) | eigener Weg `GET /api/personen/uebersicht?datum=` (nur Arbeit auf Boards, die der Leser sieht), Spalten „woran gerade“, Tagesleiste, Datumsblättern, Artboard-Abschnitt | `GET /api/personen` bleibt das Verzeichnis **ohne** Boardrechte; die Übersicht liest Aufgaben, Zeiten und Rechte und gehört in ein eigenes Topic oder zu `Zeiten` (Entscheidung bei I0135 mit eigener ADR) |

Die Übersicht trägt Rechtefilter, das Verzeichnis nicht: darum nie beides an einer Adresse (derselbe Grund wie bei ADR-0043 Frage 1 A).

### Angriffsmatrix (neue Zugriffsgrenze: Lesen für jeden Angemeldeten, auch mit Key)

| Angriff | Wirkung | Gegenmittel |
|---|---|---|
| Lesen ohne Anmeldung | Verzeichnis offen | Anmeldepflicht (B0076, Abtasttest „jeder Weg ist anonym oder nicht“): 401 an Liste und Suche |
| Abschöpfen des Verzeichnisses durch einen Angemeldeten oder einen Key | alle ≤ 1000 Kürzel, Namen, Arten | bewusst offen (Frage 1); drei Felder, mit `mitBenutzer` vier (Liste und Suche), nie Id, Anmeldename, Anleger; `proSeite` ≤ 100; Suche ≤ 20 und nie „alle“; Kürzel sind über 409 ohnehin abfragbar |
| „mit Benutzer“ nutzen, um Anmeldeziele zu wählen | Zielauswahl für Passwortraten | das Kürzel ist nicht der Anmeldename; Fehlversuchsbremse (A00046); das Merkmal in Liste und Suche (Suche seit Berichtigung 2026-12-05; kein Anmeldename, kein Anmeldetext); Frage 1 |
| Name als Markup (`<img src=x onerror=…>`) von einem Angemeldeten angelegt, vom Superadmin gelesen (gespeichertes XSS) | Skriptausführung im Konto des Lesers | X00013: nur `textContent`; Browserprobe mit Markenname in Zeile, Dialog, Statuszeile, Fehlermeldung |
| Irreführender Name (Bidi-Steuerzeichen U+202A–U+202E, U+2066–U+2069, unsichtbare Zeichen; Namen wie „Administrator“ für eine Agenten-Person) | Täuschung in Liste und Auswahl | heute lässt `Personenname` nur `char.IsControl` aus; Format-Zeichen (Unicode-Kategorie Cf) sind erlaubt — **Vorschlag für eine Anforderung** (Name ohne Cf-Zeichen, eine Regel für Person und Benutzer); bis dahin Sollte, weil der Name nur als Text und nie als Recht gilt |
| Suchtext mit `%`, `_`, `[` oder SQL | Treffer, die nicht gemeint sind; Einschleusen | Parameter statt Text; LIKE-Zeichen maskiert; Probe: `q=%` liefert nur Namen mit einem Prozentzeichen |
| `seite=2147483647`, `proSeite=0`, `art=` leer | Überlauf, Dauerlast, 500 | Grenzen 1–1000 und 1–100, 400 vor dem Lesen (Lesezähler 0); Probe mit den Randwerten |
| Wiederholtes Suchen mit Agenten-Key (50 Anfragen/s) | Last | `TOP 21` und `UQ_Person_Kuerzel`; Lastprofil 50/s bleibt unter p95 300 ms; kein Wirksamkeitsnachweis über die Bestandsgrößen hinaus nötig (≤ 1000 Zeilen) |
| Cookie-Diebstahl: lesen und anlegen | wie jede Sitzung | keine neue Wirkung; Anlegen ist offen (ADR-0041) |
| Vermüllen über die Maske (Schleife) | 1000er Obergrenze, Liste unbrauchbar | Obergrenze 409 `person.zu-viele` (ADR-0041); die Seite zeigt die Meldung in Worten; Stilllegen (I0134) mildert |

## Konsequenzen

- `Personen` (A00052) bekommt die Integrationen `PersonenLesen` und `Personensuche` (A00094) und Lesefragen im `PersonenRepository`; `Personenendpunkt` bindet `GET /api/personen` und `GET /api/personen-suche`; die Antwortformen sind eigene Datensätze (immutable). Kein Eintrag in `Instanzrecht`.
- Das Topic `Personen` liest `dbo.Benutzer` (Merkmal „mit Benutzer“); kein Aufruf in `Benutzer`. Der Abtasttest über SQL-Texte von ADR-0043 deckt diese Abfrage, sobald die Spalte `GeloeschtAm` existiert; wer I0021 baut, ergänzt `GeloeschtAm IS NULL` hier.
- `index.html`: neuer Eintrag im Kontomenü, Route `#/personen`; `personen.js` und `personen.css` (A00095). **Gemeinsame Hilfen mit #188**: Seitenwähler, Dialograhmen, Fehlerabbildung und Fokusführung der Masken liegen in einer Datei, die der **zuerst Bauende** von #188 und #189 anlegt (`wwwroot/maske-bausteine.js`), der zweite nutzt sie; keine Kopie. Bestand zum Ableiten: `board-anlegen.js`, `aufgabe-neu.js`, `signale.js`, `klassen.js`.
- A00003 nennt die zwei Wege, A00006 die Maske, A00004 die neuen Integrationen, A00052 die Lesefragen, A00090 verwandt A00094.
- Der Abtasttest „jeder Weg ist anonym, nur Sitzung oder auch Key“ (ADR-0042) deckt zwei neue Wege: beide mit Key; *berichtigt 2026-12-01*: API-Keys (#28, `Keyfreigabe`, `.AuchMitKey()`) liegen auf `main`, „bis I0031 gibt es keine Keys“ ist überholt. Der Abtasttest B0388 („Key-Wege genau …“) wird in #189 um `GET /api/personen` und `GET /api/personen-suche` erweitert; `POST /api/personen` bleibt ohne Key (403 `anmeldung.sitzung-erforderlich`). Der Zweig wird vor B0427/B0428 auf `main` rebased.
- Bubble-Nummern ab B0421 (Reservierung im Bericht; B0420 ist über `main` und alle `karte/*` die höchste), R00038, Interactions ab I0190 (I0187 ist die höchste auf `karte/188`; I0188 und I0189 sind frei geblieben und nicht Teil dieser Karte).
- Fehlercodes `lesen.*` statt eigener Namen; ADR-0043 sagt `suche.ungueltig`, der planer von #188 hat auf `lesen.suche-ungueltig` angeglichen — diese ADR nimmt die `lesen.*`-Form von vornherein.

## Berichtigung 2026-12-01 (nach der Angriffsmatrix, Karte #189)

Quelle: `Dokumentation/Sicherheit/Angriffsmatrix-I0190.md`, Entscheidungen E1 und E2 (security-reviewer), vom Director übernommen. Die Entscheidung der ADR (Sitzung oder Key) bleibt; berichtigt sind zwei Ausführungsdetails:

1. **Key (E1)**: der Key ist an `GET /api/personen` und `GET /api/personen-suche` erlaubt (`.AuchMitKey()`), an `POST /api/personen` nicht. Die Vertagung auf I0031 entfällt, weil #28 (API-Keys) auf `main` liegt; der Key-Wege-Abtasttest B0388 wird in #189 um beide Wege erweitert.
2. **Cache-Control (E2)**: `no-store` aus der Kette bleibt, der Weg setzt keinen eigenen Kopf (statt `no-cache` + `Vary: Cookie`); ein Key-Aufruf und ein Cookie-Aufruf teilen so nie eine Antwort.

Modell A00094 nennt „Sitzung oder Key“ schon und braucht keine Änderung.

## Berichtigung 2026-12-05 (Karte #194, PO-Entscheidung `AI-Team/po-entscheidungen.md` Zeile 223)

Der Suchvertrag `GET /api/personen-suche` liefert je Treffer zusätzlich `mitBenutzer` (Bedeutung und Name wie in `GET /api/personen`: wahr, wenn die Person einen Benutzer hat). Treffer sind `{kuerzel, name, art, mitBenutzer}`. Anlass: der Dialog „Neue Aufgabe“ (I0193, R00055) zeigt „abgebildet“ für einen Menschen ohne Benutzer und braucht das Merkmal, um zwei gleichnamige Personen zu unterscheiden. Die Entscheidung „Merkmal nur in der Liste“ (Qualitätsziel 1, Pre-Mortem unten, Zeile „mit Benutzer nutzen“) gilt nicht mehr; das Verbot bleibt **genau** für den Anmeldenamen und jeden Anmeldetext, nie in Liste, Suche oder Protokoll.

- **Bewertung Offenlegung**: nichts Neues, der gleiche Kreis (jeder Angemeldete, Sitzung oder Key) liest das Merkmal schon über die Liste; die Suche braucht `q` und liefert höchstens 20, ist nicht ergiebiger als die Liste.
- **Kosten (am Code belegt)**: `PersonenverzeichnisRepository.SucheKuerzelOderName` bekommt denselben `LEFT JOIN dbo.Benutzer b ON b.PersonId = p.Id` und denselben Ausdruck `CAST(CASE WHEN b.Id IS NULL THEN 0 ELSE 1 END AS BIT) AS MitBenutzer` wie `LiesListenseite`. Eine Abfrage, kein N+1; `UQ_Benutzer_Person UNIQUE (PersonId)` (Migration 0004) gibt einen Index-Seek je Treffer, höchstens 21 Seeks bei `TOP (21)`; der Zähler der gelesenen Zeilen bleibt ≤ 21. Die Mehrkosten sind ein Seek je Treffer, keine zweite Abfrage.
- **Anmeldename**: keine Abfrage des Topics `Personen` liest `Benutzer.Anmeldename`; `dbo.Benutzer` wird nur über `b.Id` als Existenzmerkmal verbunden, `Personentreffer` und `Personenzeile` tragen keinen Anmeldenamen. Der Test „Felder genau …“ der Suche wird um `mitBenutzer` erweitert (nur ergänzen, nie umbenennen), ein Test prüft weiter: Antwort und Protokollzeile `personen.gesucht` enthalten nie den Anmeldenamen.
- **Bedeutung gleich der Liste**: wie dort zählt jede `Benutzer`-Zeile der Person, auch eine geschlossene (`GeloeschtAm`, Migration 0016); wer die Liste auf „nur offene“ ändert, ändert die Suche im selben Zug (eine Wahrheit, ein Ausdruck).
- **Mit I0021/I0134**: der Filter „nicht stillgelegt“ der Suche bleibt unverändert; das Merkmal ist abwärtskompatibel additiv, der Browser ohne das Feld zeigt „Mensch“.
- **Erster Test**: Einheit auf Antwortform (`mitBenutzer` vorhanden, boolesch); Integration gegen SQL Server: Person ohne Benutzer ⇒ `false`, mit Benutzer ⇒ `true`, `Lesezaehlung` ≤ 21 Zeilen und genau 1 Abfrage; API-Treiber und `personen-auswahlsuche`: `ma` abgebildet, `mb` Mensch, `mc` Agent.

Nicht richtungsweisend im Sinn der Vision: ein additives Feld an einem Vertrag, den nur der eigene Browser liest; keine neue Interaction. Modell: A00094 und A00003 nachgezogen.

## Pre-Mortem

- *Es ist gescheitert, weil* die Maske ohne Liste gebaut wurde, nach dem Anlegen nichts zu sehen war und der Anwender doppelt anlegte (409). Gegenmittel: I0192 braucht I0190; Statuszeile „angelegt“ nennt Name und Kürzel; Akzeptanztest im Browser: anlegen, Liste enthält die Person, zweites Anlegen zeigt 409 am Feld.
- *…weil* die Auswahl für I0106 ein Verhalten der Liste erbte (alle Zeilen, Stillgelegte) und 300 Zeilen je Tastendruck lud. Gegenmittel: eigener Weg mit `TOP 21`, Zähler der gelesenen Zeilen ≤ 21 über 1, 10, 300 und 1000 Personen, leerer Suchtext 400.
- *…weil* ein Name mit Markup in der Liste ausgeführt wurde. Gegenmittel: X00013; Browserprobe mit Markenname in allen Anzeigeorten, auch in der Statuszeile nach dem Anlegen und im Fehlerfall.
- *…weil* I0134 oder I0135 eine Adresse oder einen Feldnamen von Liste oder Suche änderte und die Auswahl brach. Gegenmittel: der Test „Felder genau …“ steht je Weg (nur ergänzen, nie umbenennen); die Übersicht bekommt einen eigenen Weg; Abgrenzungstabelle oben.
- *…weil* `GET /api/personen/{kuerzel}` oder `…/suche` mit dem Kürzel `suche` kollidierte. Gegenmittel: Suche unter `/api/personen-suche`; Architektur-/Akzeptanztest legt die Person `suche` an und ruft `GET /api/personen-suche?q=suche` → 200 mit Treffer (kein 405).
- *…weil* ein Agent mit Key die Seite nicht lesen konnte (403 aus Gewohnheit der Instanzwege). Gegenmittel: kein 403 an diesen Wegen; Test mit Nicht-Superadmin; Key-Fall in #189 (B0388, nach Berichtigung 2026-12-01).
- *…weil* eine Seite beim parallelen Anlegen eine Person doppelt oder gar nicht zeigte. Gegenmittel: eindeutige Reihenfolge (Name, Kürzel), die Seite lädt nach dem Anlegen neu; benannte Schwäche, kein Fehler bei dieser Größe.
- *…weil* der Kontomenü-Eintrag nach I0161 doppelt stand (Menü „Mehr“ und Konto). Gegenmittel: I0161 bekommt den Hinweis, den Eintrag zu **verlegen**; Test auf genau einen Eintrag „Personen“ in der Kopfzeile.

## Fragen an den PO (mit Empfehlung)

1. Darf die Liste das Merkmal „mit Benutzer“ nennen (Chip „abgebildet“ für Menschen ohne Anmeldung, wie in der Vorlage), auch für jeden Angemeldeten und jeden Key? Empfehlung: ja — es zeigt Verwaltungswissen, nie den Anmeldenamen; die Alternative (Merkmal nur für den Superadmin) braucht eine Rechtefrage an einem Lesefeld.
2. Reicht als Einstieg bis I0161 der Eintrag „Personen“ im Kontomenü? Empfehlung: ja; I0161 verlegt ihn ins Menü „Mehr“.
3. Sollen Seite, Filter und Suchtext in der Adresse stehen (`#/personen?art=agent&q=…&seite=2`, Neuladen und Zurück), wie bei #188 beantragt? Empfehlung: ja, dieselbe Entscheidung wie dort.
4. Darf der Name einer Person keine unsichtbaren Format- und Bidi-Zeichen enthalten (eine Regel für Person und Benutzer, Änderung an R00033/R00012)? Empfehlung: ja, als eigene kleine Anforderung; bis dahin Sollte.

## Quellen / Bezüge

`Dokumentation/Auftrag/kanbanE-auftrag.md` (Personen, Navigation), `Dokumentation/Auftrag/Wireframes/Personen.html`, `Anforderungen/R00033-person-anlegen.md`, `Dokumentation/Planung/kanbane.md` (D0015, I0133–I0135, I0094, I0106, I0114, I0161), `.factory/laeufe/planluecken-po-1.md` (Funde 1 und 4), ADR-0020, ADR-0041, ADR-0042, ADR-0043 (Zweig `karte/188`), A00006, A00015, A00046, A00052, A00090, A00092, A00093 (Zweig `karte/188`), X00002, X00013, `Source/KanbanE.Web/Personen/Personenendpunkt.cs`, `Source/KanbanE.BL/Personen/PersonenRepository.cs`, `Source/KanbanE.BL/Personen/Personenname.cs`, `Source/KanbanE.Web/wwwroot/index.html:55`, `aufgabe-neu.js`.
