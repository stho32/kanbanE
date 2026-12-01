# ADR-0037: Stammzertifikat herunterladen — anonymer `GET /api/zertifikat` über dieselbe Operation, in jedem Einrichtungsschritt frei, `no-store`, schlichter Link auf der Anmeldeseite

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Karte #18)
**Kontext-Anforderung**: — (Vision Leitplanke 15; WBS I0018 unter D0003)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; kein Versuch nötig)
**Ergänzt**: ADR-0033 (Frage 5), ADR-0008 (Bytes, Kopfzeilen), ADR-0012 (Anmeldepflicht, anonyme Wege), ADR-0036 (Einrichtungsschritte)

## Kontext

ADR-0033 hat festgelegt, dass Befehl und Download **eine** Operation teilen (`Stammzertifikat.Lies(ablage)`, liest nur `ca.pem`), und ADR-0008 Content-Type und Dateiname. Offen waren die Form des Endpunkts (Fehlerweg, Zwischenspeicher, Methoden), sein Verhältnis zur Einrichtungssperre (ADR-0036 kennt drei Schritte), der Platz auf der Anmeldeseite und die Protokollzeile. Der Endpunkt ist der **einzige anonyme Weg, der Inhalte aus dem Zertifikatsordner liefert**, in dem `ca.key` liegt.

## Optionen

### Frage 1 — wann ist der Download frei?

**A: In jedem Einrichtungsschritt frei** (`offen`, `ablage`, `abgeschlossen`), anonym. Gewählt.
- Stärke: die Datei ist öffentlich (ein Zertifikat, kein Schlüssel); ein Betreiber, der gerade einrichtet und dem der Browser die Instanz noch nicht glaubt, kann das Vertrauen herstellen, bevor er ein Passwort tippt. In `ablage` ist die Anmeldeseite erreichbar (ADR-0036); ein Link, der dort 409 gäbe, wäre ein Widerspruch zur Anmeldeseite. Eine Zeile in `FreigegebeneWege` (alle Schritte), nicht in `FreigabenFuerAblage`.
- Schwäche: die Einrichtungssperre hat einen weiteren freien Weg (jetzt: Instanz, API-Beschreibung, Einrichtung, Zertifikat).

**B: Erst nach abgeschlossener Einrichtung** (Sperre gilt, 409 davor). Stärke: kleinere freie Fläche. Schwäche: der Link auf der Anmeldeseite stünde in `ablage` ohne Wirkung; kein Schutzgewinn, da die Datei nach der Einrichtung ohnehin anonym ist.

**C: Nur in `abgeschlossen` anonym, davor mit Sitzung.** Verworfen: widerspricht dem Zweck (vor dem Vertrauen kein Schlüssel zur Sitzung).

### Frage 2 — was liefert der Endpunkt, wenn keine CA lesbar ist?

**A: 404 mit `{fehler: "zertifikat.nicht-verfuegbar"}`, keine Pfade, kein Dateiinhalt; eine Warnzeile im Protokoll.** Gewählt. Im laufenden Prozess gibt es die CA (der Start hat sie sichergestellt, ADR-0008); fehlt oder verdirbt sie danach, hat jemand den Ordner angefasst — der Betreiber braucht die Zeile, der Anonyme nur „nicht verfügbar“. Stärke: gleiche Antwortform wie andere Fehler, kein Pfad in der Antwort. Schwäche: 404 statt 500 verschleiert einen Betriebsfehler vor dem Client; die Warnzeile fängt das auf.
**B: 500.** Stärke: ehrlicher. Schwäche: Fehlerbehandler und Fehlerseiten des Hosts könnten Ausnahmetext preisgeben; der Betreiber kann es beheben, also kein „Unerwartetes“. Verworfen.
**C: CA bei Bedarf neu ausstellen.** Verworfen (ADR-0033 Frage 2: nur der Start stellt aus).

### Frage 3 — Zwischenspeicher und Methoden

**A: `Cache-Control: no-store`, nur `GET`.** Gewählt. Stärke: nach einer (bewussten) Neuausstellung der CA liefert der Server nie eine alte Kopie; passt zur Regel „Antworten tragen `no-store`“ (ADR-0012). Schwäche: jede Anfrage liest und parst `ca.pem` (< 2 KiB, Kosten vernachlässigbar). `HEAD` beantwortet Minimal-API nicht; andere Methoden: 405 durch das Routing, und für anonyme Wege gilt die Herkunftsprüfung nur bei Schreibern (es gibt keinen).
**B: `ETag` = Fingerabdruck und `no-cache`.** Stärke: weniger Bytes. Schwäche: ein Mechanismus ohne Bedarf bei 1,5 KiB.

### Entschieden ohne echte Wahl

- **Route**: `GET /api/zertifikat`, kein Parameter, kein Pfadanteil, kein Abfrageanteil (ADR-0005, ADR-0033). Es gibt **keine Eingabe**, die den gelesenen Ort bestimmt: gelesen wird allein `ca.pem` im Zertifikatsordner der laufenden Instanz über `IZertifikatsablage.LiesStammzertifikat()`.
- **Antwort 200**: Körper = `Stammzertifikat.Pem` aus **derselben** Operation wie der Befehl (ASCII, `\n`), `Content-Type: application/x-pem-file`, `Content-Disposition: attachment; filename="kanbanE-ca.pem"` (ADR-0008), `Cache-Control: no-store`, `X-Content-Type-Options: nosniff`. Der Körper enthält nie einen Schlüsselblock (Parsen und Wiederausgabe als Zertifikat, ADR-0033 Frage 3).
- **Anmeldung**: gekennzeichnet `.Anonym()` (Immer) und mit `.Beschreibe(...)`/`.Produces`/`.Fehler` für die API-Beschreibung (A00062, A00063); damit steht der Weg in `GET /api/endpunkte` mit `anonym: true`, und die Abtastung (B0076) bleibt ohne Sonderfall.
- **Protokoll**: `zertifikat.heruntergeladen fingerabdruck=<…>` auf Stufe **Debug** (ein anonymer Weg darf das Protokoll nicht füllen; Stufe Debug nur über `log-stufe`, ADR-0006); `zertifikat.nicht-verfuegbar` auf Warning, ohne Pfad und ohne Ausnahmetext mit Ordnerangabe (Ereignisname und Grund). Kein Schlüssel, kein Zertifikatstext in der Zeile.
- **Platz auf der Anmeldeseite**: ein schlichter Link „Stammzertifikat herunterladen“ unter der Karte, in jedem Zustand der Anmeldeseite, der das Formular zeigt (leer, sendet, fehlgeschlagen, nicht geklappt, Wartezeit); `<a href="/api/zertifikat" download="kanbanE-ca.pem">`, kein JavaScript, kein Zustand. Kein Hinweistext über Vertrauen im Artboard außer einer Zeile, die die Datei benennt („Zertifikat der Instanz (PEM), zum Import in Browser oder System“). Der Fingerabdruck steht **nicht** auf der Seite: derselbe Server zeigte beides, die Prüfung wäre kein Gewinn; der Betreiber vergleicht mit der Zeile des Befehls (ADR-0033).
- **Dasselbe wie der Befehl** wird am Ergebnis geprüft (Kriterium der Karte): Akzeptanztest vergleicht die Bytes des Downloads mit der Datei, die `kanbanE --stammzertifikat` schreibt.

## Entscheidung

**Gewählt: 1 A (in jedem Schritt frei), 2 A (404 `zertifikat.nicht-verfuegbar`, Warnzeile), 3 A (`no-store`, nur GET), Link ohne Skript auf der Anmeldeseite.**

**Angriffsmatrix: nicht nötig.** Gründe: der Weg nimmt keine Eingabe (keine Parameter, kein Körper, nur GET), liest genau eine fest benannte Datei über eine Schnittstelle, die `ca.key` nicht öffnen kann (ADR-0033: Zugriffsgrenze statt Ausgabefilter), und liefert ein öffentliches Zertifikat. Die Gefährdungen — Schlüssel in der Antwort, Preisgabe von Pfaden, anonymes Füllen des Protokolls, Sperren-Umgehung, Abtastlücke — sind fünf Prüfpunkte und stehen als Kriterien (siehe Bericht); eine Matrix mit Angreifern, Eingaben und Orakeln hätte keinen Gegenstand. Läuft die Eingabefläche später aus (Parameter für DER oder Formatwahl), entsteht die Matrix mit dieser Änderung.

## Konsequenzen

**Positiv:**
- Befehl und Download liefern dieselben Bytes bauartbedingt; ein Weg weniger, der `ca.key` erreichen könnte.
- Der Betreiber kann am Client ohne SSH-Zugang Vertrauen herstellen.

**Negativ / Inkauf zu nehmen:**
- Der Download vom nicht vertrauten Server ist Vertrauen beim ersten Mal (TOFU): wer die Seite gegen einen Angreifer in der Mitte lädt, bekommt dessen CA. Der Fingerabdruck des Befehls ist die Gegenprobe (Handarbeit des Betreibers); das wird in der Anmeldeseite nicht erklärt.
- Der Endpunkt ist anonym und liest je Anfrage eine Datei; Last sind Kilobytes, aber eine Begrenzung der Anfragezahl gibt es nicht (wie bei `GET /api/instanz`).
- Ein fehlendes `ca.pem` zeigt dem Client nur 404; der Betreiber findet die Ursache im Protokoll (`zertifikat.nicht-verfuegbar`).
- Die Datei `Einrichtungssperre.cs` ändert auch Karte #13 (Freigaben); die Zeile ist klein, der Konflikt trivial.

**Folgeentscheidungen / Aufgaben:**
- [ ] Endpunkt `KanbanE.Web/Zertifikate/Stammzertifikatendpunkt.cs` über `Stammzertifikat.Lies`; Eintrag in `FreigegebeneWege` der Einrichtungssperre.
- [ ] Artboard D0003: Link in den Formularzuständen ergänzen (gestalter).
- [ ] Prüfpunkt für den security-reviewer: Antwortkörper ohne `PRIVATE KEY`, 404-Antwort ohne Pfad, keine Eingabe, die den gelesenen Ort ändert.

## Quellen / Bezuege

- [ADR-0033](0033-stammzertifikat-per-befehl-ausgeben-nur-ca-pem-ohne-konfigurationspruefung-keine-ausstellung-ziel-ausserhalb-des-zertifikatsordners.md), [ADR-0008](0008-zertifikatsablage-san-liste-und-treiberpruefung.md), [ADR-0005](0005-https-mit-eigener-ca.md), [ADR-0012](0012-anmelden-und-abmelden.md), [ADR-0036](0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md)
- Vision Leitplanke 15; WBS `Dokumentation/Planung/kanbane.md` I0018
- [A00019 Zertifikate](../Architektur/A00019-zertifikate.md), [A00022 Einrichtungssperre und Sitzung im Host](../Architektur/A00022-einrichtungssperre-und-sitzung-im-host.md)
