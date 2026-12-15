"use strict";

// Der Strom lädt die Spaltenstruktur nur bei den fünf Arten der Spalten nach (I0075 B1212, I0076 B1533); „spalte.archiviert“ (I0058) ist ein anderer Vorgang
// und löst es nicht aus. Positivkontrolle: jede der fünf Arten ruft beiSpalten genau einmal, ohne ihren Rahmen zu lesen.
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

test("jede der fünf Arten der Spalten ruft beiSpalten, spalte.archiviert und ein Fremdes nicht", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiSpalten: () => { aufrufe += 1; } });
  const horcher = quellen[0].horcher;

  for (const art of ["spalte.angelegt", "spalte.umbenannt", "spalte.geordnet", "spalte.entfernt", "spalte.eingestellt"]) {
    assert.ok(horcher.has(art), art);
    horcher.get(art)({ data: "{\"spalte\":1}" });
  }

  assert.equal(aufrufe, 5);
  assert.ok(!horcher.has("spalte.archiviert"));
  assert.ok(!horcher.has("spalte.zusammengeklappt"));
});

test("ohne beiSpalten bleibt jede Art folgenlos", () => {
  const { strom, quellen } = starte();
  strom.oeffne("entwicklung", () => {}, () => {}, {});

  assert.doesNotThrow(() => quellen[0].horcher.get("spalte.geordnet")({ data: "{}" }));
});
