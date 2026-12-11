---
id: A00121
name: Fehlerformprüfung
code: KanbanE.AcceptanceTests/Testfaelle/Api
ebene: Komponente
eltern: A00010
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testfaelle/Api/
  - Source/KanbanE.AcceptanceTests/Testsprache/Api/
  - Source/KanbanE.Web/Api/Wegmetadaten.cs
verwandt:
  - A00003
  - A00037
  - A00063
  - A00129
domaene: []
blackbox: "Ein Testfall in Fachsprache mit seiner Testsprache; Treiber und Testumgebung kommen unverändert aus A00013 und A00014."
---

# Fehlerformprüfung

## Verantwortung

Die Fehlerformprüfung beweist mit Akzeptanztests gegen das gestartete Programm, dass jede Antwort mit Status ≥ 400 unter `/api` auf jedem Weg dieselbe Form hat: JSON-Objekt mit `fehler` als Code, Statusliste der [ADR-0073](../ADRs/0073-einheitliche-fehlerform-ein-koerper-fehler-ein-erzeugungsort-keine-framework-bindung-an-wegen-ein-allquantor-test-ueber-alle-wege.md), nie 422, nie Klartext, nie ein leerer Körper, nie ein Ausnahmetext.

## Schnittstellen

- eingehend: `dotnet test Source/KanbanE.AcceptanceTests --filter TestCategory=Akzeptanz`
- ausgehend: je Weg der Zeilen `api.endpunkt` (ohne Fangweg) die Provokationen der ADR (Pfadwert, Körper, Abfrage, Methode, Anmeldung, Key an Sitzungsweg, Überlast) gegen das Programm; als Orakel die Zeile `anfrage.abgewiesen` ([A00037](A00037-abweisungsprotokoll.md)) und die Beispieltabelle der Beschreibungsprüfung ([A00063](A00063-beschreibungspruefung.md))
- ausgehend: fünf Rohproben auf einem Socket für das, was Kestrel vor der Anwendung abweist (Beleg ohne Zusicherung auf den Körper)

## Abhaengigkeiten

- [A00010 Akzeptanztests](A00010-akzeptanztests.md)
- [A00063 Beschreibungsprüfung](A00063-beschreibungspruefung.md) — Prüfmenge der Wege und Beispielkörper
- [A00037 Abweisungsprotokoll](A00037-abweisungsprotokoll.md) — die Zeile als Beweis, dass die Antwort über `Abweisung.Merke` lief
- [A00003 Host und API](A00003-host-und-api.md) — die geprüfte Grenze

## Entscheidungen

- [ADR-0073: Einheitliche Fehlerform](../ADRs/0073-einheitliche-fehlerform-ein-koerper-fehler-ein-erzeugungsort-keine-framework-bindung-an-wegen-ein-allquantor-test-ueber-alle-wege.md) — Akzeptiert, 2026-12-11

## Offene Fragen

- Status und Körper der Kestrel-Abweisungen vor der Anwendung sind Vermutung; die Rohproben belegen sie beim ersten Lauf.

## Notizen / Quellen

Invarianten je Antwort ≥ 400: I1 Status aus der Liste ohne 500; I2 `Content-Type` JSON (außer `HEAD`); I3 Objekt, `fehler` nach Muster, Zusatzfelder nur aus der festen Liste; I4 `fehler` = `grund` der einen Zeile `anfrage.abgewiesen`; I5 keine Eingabemarke und kein Ausnahmetext im Körper; I6 Wiederholung gleich. Pflichtstatus als Positivkontrolle: 400 401 403 404 405 409 413 415 503 (409 aus der Einrichtung, 503 aus dem Ereignisstrom mit zu vielen Strömen). Dieselbe Wegemenge nutzt der Allquantor-Test der [Punktsegmentsperre A00129](A00129-punktsegmentsperre.md) (ADR-0079); `pfad.ungueltig` steht dort, nicht in der Beispieltabelle. Neben dem Test stehen zwei Wächter ohne Programmstart: R12 (Architekturtest, Quelltext) und `Wegmetadaten.PruefeHandlersignaturen` beim Start. Wer einen Weg hinzufügt, ergänzt die Beispieltabelle der Beschreibungsprüfung; sonst bricht deren Positivkontrolle.
