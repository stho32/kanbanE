"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

const window = { kanbanE: {} };
const quelle = require.resolve("../../Source/KanbanE.Web/wwwroot/spalten-waehler.js");
runInNewContext(readFileSync(quelle, "utf8"), { window }, { filename: quelle });
const aktiveSpalteAus = window.kanbanE.spaltenWaehler.aktiveSpalteAus;

for (const [links, breite, anzahl, erwartet] of [
  [0, 320, 4, 0], [320, 320, 4, 1], [959, 320, 4, 3], [960, 320, 4, 3],
  [162, 320, 4, 1], [150, 320, 4, 0], [1500, 320, 4, 3],
  [-25, 320, 4, 0], [0, 0, 4, -1], [0, 320, 0, -1]
]) {
  test(`Spalte aus Bildlauf ${links} bei ${breite}px und ${anzahl} Spalten`, () => {
    assert.equal(aktiveSpalteAus(links, breite, anzahl), erwartet);
  });
}
