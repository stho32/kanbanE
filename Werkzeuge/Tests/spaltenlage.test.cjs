"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

const schluessel = "kanbanE.spalten.entwicklung";

function starte(speicher, parser = JSON) {
  const window = { kanbanE: { sitzungsende: { registriere() {}, registriereSpeicher() {} } }, localStorage: speicher };
  const quelle = require.resolve("../../Source/KanbanE.Web/wwwroot/spaltenlage.js");
  runInNewContext(readFileSync(quelle, "utf8"), { window, JSON: parser }, { filename: quelle });
  return window.kanbanE.spaltenlage;
}

function speicherMit(roh = null) {
  const inhalt = new Map([[schluessel, roh]]);
  return {
    getItem: name => inhalt.get(name),
    setItem: (name, wert) => inhalt.set(name, wert)
  };
}

test("Zuklappen speichert die numerische Spalten-Id nur für dieses Board; Aufklappen entfernt sie", () => {
  const speicher = speicherMit();
  const lage = starte(speicher);
  lage.setze("entwicklung", 3, true);

  assert.deepEqual(JSON.parse(speicher.getItem(schluessel)), { zu: [3] });
  assert.deepEqual([...starte(speicher).lade("entwicklung", [1, 2, 3])], [3]);
  assert.deepEqual([...starte(speicher).lade("planung", [1, 2, 3])], []);

  lage.setze("entwicklung", 3, false);
  assert.deepEqual([...starte(speicher).lade("entwicklung", [1, 2, 3])], []);
});

test("Umbenennung ändert keine Id, entfernte Spalten verschwinden bei der nächsten Schreibung", () => {
  const speicher = speicherMit('{"zu":[3,9]}');
  const lage = starte(speicher);
  const spalten = [{ id: 2, name: "In Arbeit" }, { id: 3, name: "Jetzt fertig" }];
  assert.deepEqual([...lage.lade("entwicklung", spalten.map(spalte => spalte.id))], [3]);

  lage.setze("entwicklung", 2, true);

  assert.deepEqual(JSON.parse(speicher.getItem(schluessel)), { zu: [3, 2] });
});

for (const [fall, roh] of [
  ["leerer Eintrag", ""], ["ungültiges JSON", "{"], ["kein Array", '{"zu":"3"}'],
  ["Zeichenkette", '{"zu":["3"]}'], ["Null", '{"zu":[0]}'], ["negativ", '{"zu":[-1]}'],
  ["Bruch", '{"zu":[2.5]}'], ["101 Einträge", JSON.stringify({ zu: Array(101).fill(3) })]
]) {
  test(`${fall} öffnet alle Spalten`, () => {
    assert.deepEqual([...starte(speicherMit(roh)).lade("entwicklung", [1, 2, 3])], []);
  });
}

test("Nur gültige gezeigte Ids bleiben aus einem gemischten Eintrag", () => {
  const speicher = speicherMit('{"zu":[3,"2",0,-1,2.5,9,3]}');
  assert.deepEqual([...starte(speicher).lade("entwicklung", [1, 2, 3])], [3]);
});

test("2048 Zeichen werden geparst, 2049 erreichen den Parser nicht", () => {
  const roh = '{"zu":[3]}';
  const geparst = [];
  const parser = { parse(eingabe) { geparst.push(eingabe.length); return JSON.parse(eingabe); } };
  assert.deepEqual([...starte(speicherMit(roh.padEnd(2048)), parser).lade("entwicklung", [3])], [3]);
  assert.deepEqual([...starte(speicherMit(roh.padEnd(2049)), parser).lade("entwicklung", [3])], []);
  assert.deepEqual(geparst, [2048]);
});

for (const [fall, speicher] of [
  ["vollem", { getItem() { return null; }, setItem() { throw new Error("Voll"); } }],
  ["gesperrtem", { getItem() { throw new Error("Gesperrt"); }, setItem() { throw new Error("Gesperrt"); } }]
]) {
  test(`Zuklappen wirkt nur in der offenen Sicht bei ${fall} Speicher`, () => {
    const lage = starte(speicher);
    const zu = lage.lade("entwicklung", [3]);
    lage.setze("entwicklung", 3, true);

    assert.deepEqual([...zu], [3]);
    assert.deepEqual([...starte(speicher).lade("entwicklung", [3])], []);
  });
}

test("100 Einträge bleiben lesbar, beim 101. Eintrag bleibt das neue Zuklappen nach Neuladen erhalten", () => {
  const ids = Array.from({ length: 101 }, (_, index) => index + 1);
  const speicher = speicherMit(JSON.stringify({ zu: ids.slice(0, 100) }));
  const lage = starte(speicher);
  assert.deepEqual([...lage.lade("entwicklung", ids)], ids.slice(0, 100));

  lage.setze("entwicklung", 101, true);

  assert.deepEqual([...starte(speicher).lade("entwicklung", ids)], ids.slice(1));
});
