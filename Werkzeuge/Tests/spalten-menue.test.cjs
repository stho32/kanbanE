"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

function ladeMenue() {
  const window = { kanbanE: {}, location: { hash: "" } };
  const quelle = require.resolve("../../Source/KanbanE.Web/wwwroot/spalten-menue.js");
  runInNewContext(readFileSync(quelle, "utf8"), { window }, { filename: quelle });
  return window;
}

test("Spalten einrichten steht nur im Administratormenü zuletzt und öffnet die kodierte Adresse", () => {
  const window = ladeMenue();
  const eintraege = window.kanbanE.spaltenMenueEintraege;
  const spalte = { id: 2 };
  const lage = { slug: "qa-team", position: 1, anzahlSpalten: 3, laeuft: false };

  assert.equal(eintraege("bearbeiten", spalte, lage).at(-1).text, "Karte hinzufügen");
  const einrichten = eintraege("administrator", spalte, lage).at(-1);
  assert.equal(einrichten.text, "Spalten einrichten");
  assert.equal(einrichten.grund, undefined);
  einrichten.aktion();
  assert.equal(window.location.hash, "#/board/qa-team/spalten");
});

for (const [lage, position, anzahlSpalten, laeuft, links, rechts] of [
  ["erste", 0, 3, false, "Schon die erste Spalte", undefined],
  ["mittlere", 1, 3, false, undefined, undefined],
  ["letzte", 2, 3, false, undefined, "Schon die letzte Spalte"],
  ["einzige", 0, 1, false, "Schon die erste Spalte", "Schon die letzte Spalte"],
  ["laufender Zug am Rand", 0, 3, true, "Eine Änderung läuft", "Eine Änderung läuft"]
]) {
  test(`Spaltenmenü: Rechte und Gründe für ${lage}`, () => {
    const { spaltenMenueEintraege } = ladeMenue().kanbanE;
    const spalte = { id: 2 };
    const stand = { position, anzahlSpalten, laeuft };

    for (const [recht, erwartet] of [
      ["eingeladen", []], ["unbekannt", []], ["bearbeiten", ["Karte hinzufügen"]],
      ["administrator", ["Karte hinzufügen", "Spalte nach links", "Spalte nach rechts", "Spalten einrichten"]]
    ]) {
      const eintraege = spaltenMenueEintraege(recht, spalte, stand);
      assert.deepEqual(Array.from(eintraege, eintrag => eintrag.text), erwartet, recht);
      if (recht !== "administrator") continue;
      assert.equal(eintraege[1].grund, links);
      assert.equal(eintraege[2].grund, rechts);
      assert.equal(eintraege[3].grund, undefined);
    }
  });
}

test("ein laufender Zug sperrt jeden weiteren; die Stelle folgt der aktuellen Folge", async () => {
  const { kanbanE } = ladeMenue();
  const sicht = { slug: "qa-team", spalten: [{ id: 5 }, { id: 2 }, { id: 9 }] };
  const anfragen = [];
  let beantworte;
  kanbanE.seite = { frage: (pfad, optionen) => {
    anfragen.push({ pfad, methode: optionen.method, rumpf: JSON.parse(optionen.body) });
    return new Promise(aufloesen => { beantworte = aufloesen; });
  } };
  const antworten = [];
  const uebernimm = antwort => antworten.push(antwort.status);

  const ersterZug = kanbanE.sendeSpaltenzug(sicht, 2, 1, uebernimm);
  assert.equal(sicht.spaltenzugLaeuft, true);
  await kanbanE.sendeSpaltenzug(sicht, 5, 1, uebernimm);
  assert.deepEqual(anfragen, [{ pfad: "/api/boards/qa-team/spalten/2/stelle", methode: "PUT", rumpf: { index: 2 } }]);
  beantworte({ status: 500 });
  await ersterZug;

  assert.deepEqual(antworten, [500]);
  assert.equal(sicht.spaltenzugLaeuft, false);
  assert.equal(anfragen.length, 1);
});

for (const [vorher, nachher, hinweis] of [
  [3, [{ id: 2, name: "In Arbeit" }, { id: 3, name: "Erledigt" }], ""],
  [3, [{ id: 3, name: "Erledigt" }, { id: 2, name: "In Arbeit" }], "Abschlussspalte ist jetzt „In Arbeit“."],
  [7, [{ id: 7, name: "B" }, { id: 4, name: "A" }], "Abschlussspalte ist jetzt „A“."]
]) {
  test(`Abschluss nach dem Ordnen: ${hinweis || "kein Wechsel"}`, () => {
    assert.equal(ladeMenue().kanbanE.abschlussNachSpaltenzug(vorher, nachher), hinweis);
  });
}

const unbestaetigt = "Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem erfolgt sein; die Sicht wird neu gelesen.";
for (const [status, fehler, art, text] of [
  [200, undefined, "geordnet", ""],
  [401, undefined, "anmelden", ""],
  [403, "recht.fehlt", "nachlesen", "Du darfst die Spalten dieses Boards nicht ordnen."],
  [404, "board.nicht-gefunden", "zugriff-verloren", ""],
  [404, "spalte.nicht-gefunden", "nachlesen", "Die Spalte gibt es nicht mehr. Die Sicht wurde aktualisiert."],
  [0, undefined, "nachlesen", unbestaetigt],
  [409, "spalte.veraltet", "nachlesen", unbestaetigt],
  [500, undefined, "nachlesen", unbestaetigt]
]) {
  test(`Ordnen: Antwort ${status} ${fehler || ""} hat den vorgesehenen Ausweg`, () => {
    const ergebnis = ladeMenue().kanbanE.spaltenzugErgebnis({ status, inhalt: { fehler } });
    assert.equal(ergebnis.art, art);
    assert.equal(ergebnis.text, text);
  });
}
