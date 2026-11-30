---
id: A00077
name: Variantenraster
code: Variantenraster
ebene: Komponente
eltern: A00010
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testsprache/Variantenraster.cs
verwandt:
  - A00013
  - A00078
domaene: []
blackbox: "Eine Funktion, die aus Aufzählungen Testfalldaten erzeugt, und ein kleiner Test ihrer Eigenschaften; kein eigener Dienst, keine Oberfläche."
---

# Variantenraster

## Verantwortung

Das Variantenraster erzeugt die Fälle einer Browser-Probe aus den Aufzählungen ihrer Achsen in drei Fallarten (Vertreter, Mitglied, Spiegel).

## Schnittstellen

- eingehend: `[TestCaseSource]` der Browser-Klassen mit Kreuzprodukt (`EigenesPasswortImBehaelterBrowserTests`, `BoardWechselnImBrowserTests`, `AufgabeAnlegenImBrowserTests`), je Klasse mit den Achsen Behälter (falls vorhanden), Weg, Ausgang, Rolle und einer Abbildung `Ausgang → Klasse`
- ausgehend: `TestCaseData` mit sprechendem Namen (Klasse, Mitglied, Rolle, Art); Vertreterfälle = Behälter × Weg × Ausgangsklassen für die erste Rolle; Mitgliedsfälle = je übrigem Mitglied einer Klasse ein Fall mit demselben Prüfkörper; Spiegelfälle = je weiterer Rolle so viele Fälle wie die größere der Zahlen (Wege, Ausgangsklassen), Behälter, Weg und Klasse reihum
- Fehler: ein Aufzählungswert ohne Klasse wirft bei der Erzeugung (`default: throw` der Abbildung)

## Abhaengigkeiten

- [A00013 Treiber](A00013-treiber.md) (geplant) — die Aufzählungen (`Passwortausgang`, `Suchausgang`, `Aufgabenausgang`, `Behaelterweg`, `Suchschliessweg`, `Schliessversuch`, `Behaelter`) und die Abbildungen `Ausgang → Klasse` stehen im Treiber
- [A00078 Belegliste](A00078-belegliste.md) (geplant) — nennt je Klasse den Beleg

## Entscheidungen

- [ADR-0029: Browser-Varianten ausdünnen](../ADRs/0029-browser-varianten-ausduennen-aequivalenzklassen-mit-mitgliedsfaellen-spiegelfaelle-je-rolle-belegliste-mit-mutant-reihenfolge-nach-ersparnis-und-grenze.md) — Vorgeschlagen, 2026-11-30 (Entscheidung 1 und 2)

## Offene Fragen

- Keine.

## Notizen / Quellen

Heute erzeugen die drei Klassen ihre Fälle je selbst mit verschachtelten Schleifen über `Enum.GetValues` (248 Fälle: 120, 72, 56); `BoardAnlegenImBrowserTests` und `KarteZiehenTests` tun dasselbe und sind Folgeklassen. Eigenschaften des Erzeugers (Test ohne Browser, unter einer Sekunde): jeder Aufzählungswert kommt in mindestens einem Fall vor; jedes Tripel Behälter × Weg × Klasse genau einmal; jedes Paar Rolle × Weg, Rolle × Klasse und Rolle × Behälter mindestens einmal; Reihenfolge und Namen sind bei gleichen Aufzählungen gleich. Mutanten: ADR-0029, Abschnitt „Konsequenzen“ (m1–m3).
