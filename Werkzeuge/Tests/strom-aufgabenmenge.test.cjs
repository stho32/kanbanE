"use strict";

// Der Weckruf eines Sammelaufrufs (I0036, A00153): „aufgaben.geaendert“ ruft beiAufgabenmenge genau einmal, auch bei kaputten oder fehlenden Daten; die Zahl wird nie gelesen.
// Der Weckruf einer einzelnen Aufgabe („aufgabe.geaendert“) ist ein anderer Vorgang und löst ihn nicht aus.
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

test("jeder Rahmen von aufgaben.geaendert ruft beiAufgabenmenge einmal, auch bei kaputten Daten", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiAufgabenmenge: () => { aufrufe += 1; } });
  const horcher = quellen[0].horcher;
  assert.ok(horcher.has("aufgaben.geaendert"));

  for (const daten of ['{"zahl":3}', '{"zahl":"3"}', '{"zahl":{}}', "{}", "kaputt", ""]) {
    horcher.get("aufgaben.geaendert")({ data: daten });
  }

  assert.equal(aufrufe, 6);
});

test("der Weckruf einer einzelnen Aufgabe löst beiAufgabenmenge nicht aus", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiAufgabenmenge: () => { aufrufe += 1; }, beiAufgabe: () => {} });

  quellen[0].horcher.get("aufgabe.geaendert")({ data: '{"aufgabe":"3f2a9c1e-0000-4000-8000-000000000001"}' });

  assert.equal(aufrufe, 0);
});

test("ohne beiAufgabenmenge bleibt der Rahmen folgenlos", () => {
  const { strom, quellen } = starte();
  strom.oeffne("entwicklung", () => {}, () => {}, {});

  assert.equal(quellen[0].horcher.has("aufgaben.geaendert"), false);
});

// Die Anlage einer Liste (I0096, A00182, Angriffsmatrix G5): „aufgaben.angelegt“ ist derselbe Weckruf — das offene Board liest nach, die Zahl wird nie gelesen oder als HTML gebraucht.
test("jeder Rahmen von aufgaben.angelegt ruft beiAufgabenmenge einmal, auch mit Schadtext, Minuszahl und Zusatzfeldern", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiAufgabenmenge: () => { aufrufe += 1; } });
  const horcher = quellen[0].horcher;
  assert.ok(horcher.has("aufgaben.angelegt"));

  for (const daten of ['{"zahl":3}', '{"zahl":"<img src=x onerror=alert(1)>"}', '{"zahl":-1}', '{"zahl":1e9}', '{"zahl":3,"extra":"x","aufgabe":"y"}', "kaputt", ""]) {
    horcher.get("aufgaben.angelegt")({ data: daten });
  }

  assert.equal(aufrufe, 7);
});

test("aufgaben.angelegt und aufgaben.geaendert sind je ein Weckruf und zählen getrennt", () => {
  const { strom, quellen } = starte();
  let aufrufe = 0;
  strom.oeffne("entwicklung", () => {}, () => {}, { beiAufgabenmenge: () => { aufrufe += 1; } });

  quellen[0].horcher.get("aufgaben.angelegt")({ data: '{"zahl":3}' });
  quellen[0].horcher.get("aufgaben.geaendert")({ data: '{"zahl":2}' });

  assert.equal(aufrufe, 2);
});

test("ohne beiAufgabenmenge horcht niemand auf aufgaben.angelegt", () => {
  const { strom, quellen } = starte();
  strom.oeffne("entwicklung", () => {}, () => {}, {});

  assert.equal(quellen[0].horcher.has("aufgaben.angelegt"), false);
});
