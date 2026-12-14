"use strict";

// Der Strom lädt die Klassen nur bei den vier Arten der Klassen nach (I0077 B1266); „spalte.archiviert“ und die Spaltenarten sind ein anderer Vorgang
// und lösen es nicht aus. Positivkontrolle: jede der vier Arten ruft beiKlassen genau einmal, ohne ihren Rahmen zu lesen.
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

test("jede der vier Arten der Klassen ruft beiKlassen, spalte.archiviert und die Spaltenarten nicht", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiKlassen: () => { aufrufe += 1; } });
  const horcher = quellen[0].horcher;

  for (const art of ["klassen.quelle-gesetzt", "klasse.angelegt", "klasse.geaendert", "klasse.entfernt"]) {
    assert.ok(horcher.has(art), art);
    horcher.get(art)({ data: "{}" });
  }

  assert.equal(aufrufe, 4);
  for (const art of ["spalte.archiviert", "spalte.angelegt", "spalte.umbenannt", "spalte.geordnet", "spalte.entfernt", "klasse.vorgabe-geaendert"]) {
    assert.ok(!horcher.has(art) || art.startsWith("spalte.") && art !== "spalte.archiviert", art);
  }

  for (const art of ["spalte.angelegt", "spalte.umbenannt", "spalte.geordnet", "spalte.entfernt"]) {
    horcher.get(art)({ data: "{}" });
  }

  assert.equal(aufrufe, 4, "die Spaltenarten wecken die Klassen nicht");
});

test("ohne beiKlassen bleibt jede Art folgenlos", () => {
  const { strom, quellen } = starte();
  strom.oeffne("entwicklung", () => {}, () => {}, {});

  assert.doesNotThrow(() => quellen[0].horcher.get("klasse.angelegt")({ data: "{}" }));
});
