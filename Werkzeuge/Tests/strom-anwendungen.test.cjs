"use strict";

// Der Strom lädt die Anwendungen nur bei den zwei Arten der Anwendungen nach (I0078 B1291); Klassen, Spalten und Rechte sind ein anderer Vorgang und lösen es nicht aus.
// Positivkontrolle: jede der zwei Arten ruft beiAnwendungen genau einmal, ohne ihren Rahmen zu lesen.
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

test("jede der zwei Arten der Anwendungen ruft beiAnwendungen, andere Arten nicht", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiAnwendungen: () => { aufrufe += 1; } });
  const horcher = quellen[0].horcher;

  for (const art of ["board.anwendung-gebunden", "board.anwendung-geloest"]) {
    assert.ok(horcher.has(art), art);
    horcher.get(art)({ data: "{}" });
  }

  assert.equal(aufrufe, 2);
  for (const art of ["klasse.angelegt", "klassen.quelle-gesetzt", "spalte.angelegt", "recht.gewaehrt", "board.termin-gesetzt"]) {
    if (horcher.has(art)) horcher.get(art)({ data: "{}" });
  }

  assert.equal(aufrufe, 2, "Klassen, Spalten, Termine und Rechte wecken die Anwendungen nicht");
});

test("ohne beiAnwendungen bleibt jede Art folgenlos", () => {
  const { strom, quellen } = starte();
  strom.oeffne("entwicklung", () => {}, () => {}, {});

  assert.doesNotThrow(() => quellen[0].horcher.get("board.termin-gesetzt")({ data: "{}" }));
});
