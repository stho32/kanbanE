"use strict";

// Der Strom lädt die Transkripterfassung nur bei der einen Art „board.transkripte-geaendert“ nach (I0082 B1355); Klassen, Spalten, Fever und Rechte lösen es nicht aus.
// Positivkontrolle: die Art ruft beiTranskripten genau einmal, ohne ihren Rahmen zu lesen. Das „gesetzt“ des Verlaufs ist kein Weckruf.
const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

function starte() {
  const quellen = [];
  class FalscherEventSource {
    constructor(adresse) {
      this.adresse = adresse;
      this.horcher = new Map();
      quellen.push(this);
    }

    addEventListener(art, funktion) {
      this.horcher.set(art, funktion);
    }

    close() {}
  }
  FalscherEventSource.CLOSED = 2;
  const window = { kanbanE: { sitzungsende: { epoche: () => 0, abbruchsignal: () => new AbortController().signal } } };
  const quelle = require.resolve("../../Source/KanbanE.Web/wwwroot/strom.js");
  runInNewContext(readFileSync(quelle, "utf8"), { window, EventSource: FalscherEventSource, encodeURIComponent, Object, Number, JSON }, { filename: quelle });
  return { strom: window.kanbanE.strom, quellen };
}

test("board.transkripte-geaendert ruft beiTranskripten genau einmal, andere Arten nicht", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiTranskripten: () => { aufrufe += 1; } });
  const horcher = quellen[0].horcher;

  assert.ok(horcher.has("board.transkripte-geaendert"));
  horcher.get("board.transkripte-geaendert")({ data: "{}" });
  assert.equal(aufrufe, 1);
  for (const art of ["board.transkripte-gesetzt", "board.fever-geaendert", "board.berichtsbasis-geaendert", "klasse.angelegt", "spalte.angelegt", "recht.gewaehrt"]) {
    if (horcher.has(art)) horcher.get(art)({ data: "{}" });
  }

  assert.equal(aufrufe, 1, "Verlaufsart, Fever, Berichte, Klassen, Spalten und Rechte wecken die Transkripte nicht");
});

test("ohne beiTranskripten bleibt der Weckruf folgenlos", () => {
  const { strom, quellen } = starte();
  strom.oeffne("entwicklung", () => {}, () => {}, {});

  assert.doesNotThrow(() => quellen[0].horcher.get("board.transkripte-geaendert")({ data: "{}" }));
});
