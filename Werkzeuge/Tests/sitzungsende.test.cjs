"use strict";

const assert = require("node:assert/strict");
const test = require("node:test");

// Modultest des Tors (I0255 B1433, B1442): die Seite besteht nur aus dem Baustein, der Speicher ist ein Fake mit der Schnittstelle des Browsers.
function speicherMit(inhalte) {
  const eintraege = new Map(Object.entries(inhalte));
  return {
    get length() { return eintraege.size; },
    key: index => Array.from(eintraege.keys())[index] ?? null,
    getItem: schluessel => eintraege.get(schluessel) ?? null,
    setItem: (schluessel, wert) => eintraege.set(schluessel, String(wert)),
    removeItem: schluessel => eintraege.delete(schluessel),
    clear: () => eintraege.clear(),
    schluessel: () => Array.from(eintraege.keys())
  };
}

function lade(lokal = speicherMit({}), sitzung = speicherMit({})) {
  const meldungen = [];
  globalThis.window = { kanbanE: {}, localStorage: lokal, sessionStorage: sitzung };
  globalThis.console = Object.assign(Object.create(console), { error: (...teile) => meldungen.push(teile.join(" ")) });
  delete require.cache[require.resolve("../../Source/KanbanE.Web/wwwroot/sitzungsende.js")];
  require("../../Source/KanbanE.Web/wwwroot/sitzungsende.js");
  return { tor: globalThis.window.kanbanE.sitzungsende, meldungen };
}

test("Die Verwerfer laufen bei beende zuletzt angemeldet zuerst", () => {
  const { tor } = lade();
  const reihenfolge = [];
  tor.registriere("a", () => reihenfolge.push("a"));
  tor.registriere("b", () => reihenfolge.push("b"));
  tor.registriere("c", () => reihenfolge.push("c"));
  tor.beende();
  assert.deepEqual(reihenfolge, ["c", "b", "a"]);
});

test("Ein werfender Verwerfer bricht die übrigen nicht ab und wird in der Konsole genannt", () => {
  const { tor, meldungen } = lade();
  const gelaufen = [];
  tor.registriere("b", () => gelaufen.push("b"));
  tor.registriere("A", () => { throw new Error("kaputt"); });
  tor.registriere("c", () => gelaufen.push("c"));
  const ergebnis = tor.beende();
  assert.deepEqual(gelaufen, ["c", "b"]);
  assert.deepEqual(meldungen, ["sitzungsende.verwirf-fehlgeschlagen A"]);
  assert.equal(ergebnis.fehler, 1);
});

test("Ein Verwerfer mit einem Typfehler wird als Fehler gezählt, die übrigen laufen", () => {
  const { tor } = lade();
  const gelaufen = [];
  tor.registriere("x", () => gelaufen.push("x"));
  tor.registriere("y", () => { throw new TypeError("kein Knoten"); });
  assert.equal(tor.beende().fehler, 1);
  assert.deepEqual(gelaufen, ["x"]);
});

test("Der Speicher: angemeldete Präfixe und alles unter kanbanE. außer der Ausnahmeliste gehen, Fremdes bleibt, sessionStorage ist leer", () => {
  const lokal = speicherMit({
    "kanbanE.info.personal": "1", "kanbanE.info.x": "1", "kanbanE.infoX": "1", "kanbanE.anzeige": "{\"thema\":\"dunkel\"}", "fremd.x": "1"
  });
  const sitzung = speicherMit({ geheim: "1" });
  const { tor } = lade(lokal, sitzung);
  tor.registriereSpeicher("kanbanE.info.");
  tor.beende();
  assert.deepEqual(lokal.schluessel().sort(), ["fremd.x", "kanbanE.anzeige"]);
  assert.deepEqual(sitzung.schluessel(), []);
});

test("Ein angemeldeter Präfix außerhalb von kanbanE. wird ebenfalls geräumt, ein Schlüssel ohne den Punkt nicht", () => {
  const lokal = speicherMit({ "andere.lage.1": "1", "andere.lagerX": "1", "kanbanE.anzeige": "1" });
  const { tor } = lade(lokal);
  tor.registriereSpeicher("andere.lage.");
  tor.beende();
  assert.deepEqual(lokal.schluessel().sort(), ["andere.lagerX", "kanbanE.anzeige"]);
});

test("Ein Speicher, der beim Zugriff wirft, bricht beende nicht ab", () => {
  const kaputt = { get length() { throw new Error("gesperrt"); }, key: () => null, getItem: () => null, removeItem: () => {}, clear: () => { throw new Error("gesperrt"); } };
  const { tor } = lade(kaputt, kaputt);
  const gelaufen = [];
  tor.registriere("a", () => gelaufen.push("a"));
  assert.doesNotThrow(() => tor.beende());
  assert.deepEqual(gelaufen, ["a"]);
});

test("Wiederholbar: ein zweites beende räumt Speicher und wieder gefüllten Verwerfer erneut, die Epoche steigt um 2", () => {
  const lokal = speicherMit({ "kanbanE.info.personal": "1" });
  const { tor } = lade(lokal);
  let inhalt = "Personal";
  tor.registriere("sicht", () => { inhalt = ""; });
  const epocheVorher = tor.epoche();
  tor.beende();
  assert.equal(inhalt, "");
  inhalt = "Spätantwort zeichnet Personal";
  lokal.setItem("kanbanE.info.x", "1");
  tor.beende();
  assert.equal(inhalt, "");
  assert.deepEqual(lokal.schluessel(), []);
  assert.equal(tor.epoche(), epocheVorher + 2);
});

test("Das Abbruchsignal der alten Epoche ist nach beende ausgelöst, das der neuen nicht", () => {
  const { tor } = lade();
  const alt = tor.abbruchsignal();
  assert.equal(alt.aborted, false);
  tor.beende();
  const neu = tor.abbruchsignal();
  assert.equal(alt.aborted, true);
  assert.equal(neu.aborted, false);
  assert.notEqual(alt, neu);
  tor.beende();
  assert.equal(neu.aborted, true);
});

test("Ruft ein Verwerfer selbst beende, entsteht keine Schleife und die Epoche steigt nur einmal", () => {
  const { tor } = lade();
  let aufrufe = 0;
  tor.registriere("schleife", () => { aufrufe += 1; tor.beende(); });
  const vorher = tor.epoche();
  tor.beende();
  assert.equal(aufrufe, 1);
  assert.equal(tor.epoche(), vorher + 1);
});

test("Ein Verwerfer ohne Funktion oder ohne Namen wird abgelehnt, damit ein Tippfehler nicht still ein Leck hinterlässt", () => {
  const { tor } = lade();
  assert.throws(() => tor.registriere("x", undefined));
  assert.throws(() => tor.registriere("", () => {}));
  assert.throws(() => tor.registriereSpeicher(""));
});
