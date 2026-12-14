"use strict";

const assert = require("node:assert/strict");
const test = require("node:test");

// Modultest der Epoche (I0255 B1442): eine Antwort oder ein Strom-Rahmen aus einer früheren Sitzung zeichnet nach beende nichts.
// Die Seite besteht aus sitzungsende.js, seite.js und strom.js; fetch und EventSource sind Fakes.
const WURZEL = "../../Source/KanbanE.Web/wwwroot/";

function ladeBaustein(datei) {
  delete require.cache[require.resolve(WURZEL + datei)];
  require(WURZEL + datei);
}

class FakeEventSource {
  static CLOSED = 2;
  static instanzen = [];
  constructor(adresse) {
    this.adresse = adresse;
    this.zuhoerer = new Map();
    this.readyState = 1;
    FakeEventSource.instanzen.push(this);
  }
  addEventListener(art, zuhoerer) { this.zuhoerer.set(art, [...(this.zuhoerer.get(art) ?? []), zuhoerer]); }
  close() { this.readyState = FakeEventSource.CLOSED; }
  sende(art, daten) { (this.zuhoerer.get(art) ?? []).forEach(zuhoerer => zuhoerer({ type: art, data: JSON.stringify(daten) })); }
}

function welt() {
  const abrufe = [];
  globalThis.window = {
    kanbanE: {}, setTimeout, clearTimeout, addEventListener() {}, localStorage: { length: 0, key: () => null, removeItem() {} }, sessionStorage: { clear() {} },
    location: { hash: "" }, EventSource: FakeEventSource
  };
  globalThis.document = { addEventListener() {}, getElementById: () => ({}), querySelectorAll: () => [] };
  globalThis.EventSource = FakeEventSource;
  FakeEventSource.instanzen = [];
  // Der Fake-Server hält jede Anfrage, bis der Test sie freigibt; er beachtet das Signal nur, wenn der Test es will.
  globalThis.fetch = (pfad, anfrage) => new Promise((erfuellt, abgelehnt) => {
    const abruf = { pfad, signal: anfrage.signal, liefere: antwort => erfuellt(antwort), lehneAb: fehler => abgelehnt(fehler) };
    abrufe.push(abruf);
  });
  ladeBaustein("sitzungsende.js");
  ladeBaustein("seite.js");
  ladeBaustein("strom.js");
  return { kanbanE: globalThis.window.kanbanE, abrufe };
}

function antwort(inhalt) {
  return { status: 200, headers: new Headers(), json: async () => inhalt };
}

const NIE = Symbol("nie");

async function ergebnisOderNie(versprechen) {
  return Promise.race([versprechen, new Promise(erfuellt => setTimeout(() => erfuellt(NIE), 60))]);
}

test("Eine Frage, die beim Sitzungsende unterwegs ist, bekommt ein ausgelöstes Abbruchsignal", async () => {
  const { kanbanE, abrufe } = welt();
  kanbanE.seite.frage("/api/boards/personal");
  assert.equal(abrufe[0].signal.aborted, false);
  kanbanE.sitzungsende.beende();
  assert.equal(abrufe[0].signal.aborted, true);
});

test("Liefert der Server trotz Abbruch, kehrt die Frage nie zurück — weder mit Inhalt noch mit status 0", async () => {
  const { kanbanE, abrufe } = welt();
  const frage = kanbanE.seite.frage("/api/boards/personal");
  kanbanE.sitzungsende.beende();
  abrufe[0].liefere(antwort({ titel: "Marker-Info-P7" }));
  assert.equal(await ergebnisOderNie(frage), NIE);
});

test("Wirft der Abbruch einen Fehler, kehrt die Frage ebenfalls nie zurück und meldet keinen Fehlerstatus", async () => {
  const { kanbanE, abrufe } = welt();
  const frage = kanbanE.seite.frage("/api/boards/personal");
  kanbanE.sitzungsende.beende();
  abrufe[0].lehneAb(Object.assign(new Error("abgebrochen"), { name: "AbortError" }));
  assert.equal(await ergebnisOderNie(frage), NIE);
});

test("Eine Frage nach dem Sitzungsende kehrt normal zurück", async () => {
  const { kanbanE, abrufe } = welt();
  kanbanE.sitzungsende.beende();
  const frage = kanbanE.seite.frage("/api/boards/entwicklung");
  abrufe[0].liefere(antwort({ titel: "Entwicklung" }));
  const ergebnis = await ergebnisOderNie(frage);
  assert.equal(ergebnis.status, 200);
  assert.equal(ergebnis.inhalt.titel, "Entwicklung");
});

test("Ein Fehler ohne Sitzungsende bleibt status 0, die Frist der Frage bleibt wirksam", async () => {
  const { kanbanE, abrufe } = welt();
  const frage = kanbanE.seite.frage("/api/boards/entwicklung");
  abrufe[0].lehneAb(new Error("Netz weg"));
  const ergebnis = await ergebnisOderNie(frage);
  assert.equal(ergebnis.status, 0);
});

test("Ein Strom-Rahmen aus der früheren Sitzung ruft nach beende keinen Rückruf, der Strom ist zu", () => {
  const { kanbanE } = welt();
  const gerufen = [];
  kanbanE.strom.oeffne("personal", () => gerufen.push("offen"), () => gerufen.push("info"), {
    beiTitel: () => gerufen.push("titel"), beiAufgabe: () => gerufen.push("aufgabe"), beiRechten: () => gerufen.push("rechte")
  });
  const strom = FakeEventSource.instanzen[0];
  strom.sende("info.geaendert", { text: "Marker-Info-P7" });
  assert.deepEqual(gerufen, ["info"]);
  kanbanE.sitzungsende.beende();
  assert.equal(strom.readyState, FakeEventSource.CLOSED);
  strom.sende("info.geaendert", { text: "Marker-Info-P7" });
  strom.sende("board.umbenannt", {});
  strom.sende("aufgabe.geaendert", { aufgabe: "00000000-0000-0000-0000-000000000001" });
  strom.sende("recht.gewaehrt", {});
  assert.deepEqual(gerufen, ["info"]);
});

test("Ein Strom, der nach dem Sitzungsende geöffnet wird, arbeitet normal und bleibt bis zum nächsten Ende offen", () => {
  const { kanbanE } = welt();
  kanbanE.sitzungsende.beende();
  const gerufen = [];
  kanbanE.strom.oeffne("entwicklung", () => {}, () => gerufen.push("info"), {});
  const strom = FakeEventSource.instanzen[0];
  strom.sende("info.geaendert", {});
  assert.deepEqual(gerufen, ["info"]);
  assert.notEqual(strom.readyState, FakeEventSource.CLOSED);
  kanbanE.sitzungsende.beende();
  assert.equal(strom.readyState, FakeEventSource.CLOSED);
});
