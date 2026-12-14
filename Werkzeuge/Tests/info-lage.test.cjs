"use strict";

const assert = require("node:assert/strict");
const test = require("node:test");

function lade(speicher) {
  globalThis.window = { kanbanE: { sitzungsende: { registriere() {}, registriereSpeicher() {} } }, localStorage: speicher };
  delete require.cache[require.resolve("../../Source/KanbanE.Web/wwwroot/info-lage.js")];
  require("../../Source/KanbanE.Web/wwwroot/info-lage.js");
  return globalThis.window.kanbanE.infolage;
}

function speicherMit(inhalte) {
  const geschrieben = new Map(Object.entries(inhalte));
  return { getItem: schluessel => geschrieben.get(schluessel) ?? null, setItem: (schluessel, wert) => geschrieben.set(schluessel, wert), geschrieben };
}

const VORGABE = { sichtbar: false, seite: "rechts", groesse: 320 };

test("Ohne gemerkte Lage gilt rechts, 320 Pixel, ausgeblendet", () => {
  assert.deepEqual(lade(speicherMit({})).lade("entwicklung"), VORGABE);
});

test("Eine gemerkte Lage gilt je Board und kommt unverändert zurück", () => {
  const infolage = lade(speicherMit({
    "kanbanE.info.entwicklung": JSON.stringify({ sichtbar: true, seite: "oben", groesse: 300 })
  }));
  assert.deepEqual(infolage.lade("entwicklung"), { sichtbar: true, seite: "oben", groesse: 300 });
  assert.deepEqual(infolage.lade("personal"), VORGABE);
});

test("Eine unbekannte Seite fällt auf die Vorgabe zurück, alle vier Seiten gelten", () => {
  for (const seite of ["oben", "unten", "links", "rechts"]) {
    const infolage = lade(speicherMit({ "kanbanE.info.b": JSON.stringify({ seite }) }));
    assert.equal(infolage.lade("b").seite, seite);
  }
  for (const seite of ["mitte", "", null, 3, ["oben"], "Oben"]) {
    const infolage = lade(speicherMit({ "kanbanE.info.b": JSON.stringify({ sichtbar: true, seite, groesse: 200 }) }));
    assert.deepEqual(infolage.lade("b"), { sichtbar: true, seite: "rechts", groesse: 200 }, JSON.stringify(seite));
  }
});

test("Eine Größe, die keine endliche Zahl ist, fällt auf 320 zurück", () => {
  for (const groesse of ["x", "300", null, true, [], {}, "NaN"]) {
    const infolage = lade(speicherMit({ "kanbanE.info.b": JSON.stringify({ seite: "links", groesse }) }));
    assert.deepEqual(infolage.lade("b"), { sichtbar: false, seite: "links", groesse: 320 }, JSON.stringify(groesse));
  }
  const unendlich = lade(speicherMit({ "kanbanE.info.b": '{"seite":"links","groesse":1e999}' }));
  assert.equal(unendlich.lade("b").groesse, 320);
});

test("Eine sehr große Zahl bleibt gemerkt; die Sicht begrenzt sie auf 60 Prozent des Fensters", () => {
  const infolage = lade(speicherMit({ "kanbanE.info.b": '{"sichtbar":true,"seite":"mitte","groesse":99999}' }));
  assert.deepEqual(infolage.lade("b"), { sichtbar: true, seite: "rechts", groesse: 99999 });
});

test("Nur der Wert true blendet ein", () => {
  for (const sichtbar of ["true", 1, "ja", null]) {
    const infolage = lade(speicherMit({ "kanbanE.info.b": JSON.stringify({ sichtbar }) }));
    assert.equal(infolage.lade("b").sichtbar, false, JSON.stringify(sichtbar));
  }
});

test("Kaputtes, zu langes oder nicht lesbares Gemerktes ergibt die Vorgabe", () => {
  for (const roh of ["{", "[]", "null", "7", '"x"', "{" + '"a":"' + "x".repeat(300) + '"}']) {
    assert.deepEqual(lade(speicherMit({ "kanbanE.info.b": roh })).lade("b"), VORGABE, roh.slice(0, 20));
  }
  const werfend = { getItem() { throw new Error("gesperrt"); }, setItem() { throw new Error("gesperrt"); } };
  const infolage = lade(werfend);
  assert.deepEqual(infolage.lade("b"), VORGABE);
  assert.doesNotThrow(() => infolage.speichere("b", VORGABE));
});

test("Gemerktes ist höchstens 256 Zeichen lang gültig", () => {
  const mitLaenge = laenge => {
    const rumpf = '{"sichtbar":true,"seite":"oben","groesse":300,"x":""}';
    return rumpf.replace('"x":""', '"x":"' + "y".repeat(laenge - rumpf.length + 0) + '"');
  };
  assert.equal(mitLaenge(256).length, 256);
  assert.deepEqual(lade(speicherMit({ "kanbanE.info.b": mitLaenge(256) })).lade("b"), { sichtbar: true, seite: "oben", groesse: 300 });
  assert.equal(mitLaenge(257).length, 257);
  assert.deepEqual(lade(speicherMit({ "kanbanE.info.b": mitLaenge(257) })).lade("b"), VORGABE);
});

test("Speichern legt die Lage unter dem Schlüssel des Boards ab", () => {
  const speicher = speicherMit({});
  const infolage = lade(speicher);
  infolage.speichere("entwicklung", { sichtbar: true, seite: "unten", groesse: 240 });
  assert.deepEqual(JSON.parse(speicher.geschrieben.get("kanbanE.info.entwicklung")), { sichtbar: true, seite: "unten", groesse: 240 });
  assert.equal(speicher.geschrieben.has("kanbanE.info.personal"), false);
});
