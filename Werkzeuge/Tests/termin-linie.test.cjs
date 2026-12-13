"use strict";

// Die eine Tabelle der Linien (I0079 B1316): alle 144 Kombinationen aus 16 Farben, 3 Linien und 3 Stärken setzen Ton, Art und Breite; unbekannte Wörter setzen nichts.
const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

const FARBEN = ["yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet", "indigo", "blue", "sky", "cyan", "teal", "green", "lime", "grey"];

function starte() {
  const window = { kanbanE: { klassen: { farbnamen: new Map(FARBEN.map(farbe => [farbe, farbe])) } } };
  const quelle = require.resolve("../../Source/KanbanE.Web/wwwroot/termin-linie.js");
  runInNewContext(readFileSync(quelle, "utf8"), { window, Map }, { filename: quelle });
  return window.kanbanE.terminLinie;
}

function neuesElement() {
  const werte = new Map();
  return { werte, style: { setProperty: (name, wert) => werte.set(name, wert), removeProperty: name => werte.delete(name) } };
}

test("alle 144 Kombinationen setzen Ton, Strichart und Breite aus der Tabelle", () => {
  const linie = starte();
  const arten = { durchgezogen: "solid", gestrichelt: "dashed", gepunktet: "dotted" };
  const breiten = { duenn: "1px", mittel: "2px", dick: "4px" };
  let zahl = 0;

  for (const farbe of FARBEN) {
    for (const [wort, art] of Object.entries(arten)) {
      for (const [staerke, breite] of Object.entries(breiten)) {
        const domElement = neuesElement();
        linie.setzeLinie(domElement, farbe, wort, staerke);
        assert.deepEqual([...domElement.werte], [["--ton", `var(--kd-c-${farbe}-line)`], ["--art", art], ["--breite", breite]]);
        zahl += 1;
      }
    }
  }

  assert.equal(zahl, 144);
});

test("ein unbekanntes Wort oder eine freie Farbe setzt nichts und räumt vorhandene Werte ab", () => {
  const linie = starte();
  for (const [farbe, wort, staerke] of [["red;x", "solid", "dick"], ["#ff0000", "durchgezogen", "dick"], ["red", "wellig", "dick"], ["red", "durchgezogen", "fett"], ["RED", "durchgezogen", "dick"]]) {
    const domElement = neuesElement();
    linie.setzeLinie(domElement, "red", "durchgezogen", "dick");
    linie.setzeLinie(domElement, farbe, wort, staerke);
    assert.equal(domElement.werte.size, 0, `${farbe} ${wort} ${staerke}`);
  }
});
