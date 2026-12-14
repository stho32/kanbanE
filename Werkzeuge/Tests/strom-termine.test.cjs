"use strict";

// Der Strom lädt die Termine nur bei den drei Arten der Termine nach (I0079 B1312/B1319); Klassen, Spalten und Rechte sind ein anderer Vorgang und lösen es nicht aus.
// Positivkontrolle: jede der drei Arten ruft beiTermine genau einmal, ohne ihren Rahmen zu lesen.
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

test("jede der drei Arten der Termine ruft beiTermine, andere Arten nicht", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiTermine: () => { aufrufe += 1; } });
  const horcher = quellen[0].horcher;

  for (const art of ["board.termin-gesetzt", "board.termin-geaendert", "board.termin-entfernt"]) {
    assert.ok(horcher.has(art), art);
    horcher.get(art)({ data: "{}" });
  }

  assert.equal(aufrufe, 3);
  for (const art of ["klasse.angelegt", "klassen.quelle-gesetzt", "spalte.angelegt", "recht.gewaehrt"]) {
    if (horcher.has(art)) horcher.get(art)({ data: "{}" });
  }

  assert.equal(aufrufe, 3, "Klassen, Spalten und Rechte wecken die Termine nicht");
});

test("ohne beiTermine bleibt jede Art folgenlos", () => {
  const { strom, quellen } = starte();
  strom.oeffne("entwicklung", () => {}, () => {}, {});

  assert.doesNotThrow(() => quellen[0].horcher.get("board.termin-gesetzt")({ data: "{}" }));
});
