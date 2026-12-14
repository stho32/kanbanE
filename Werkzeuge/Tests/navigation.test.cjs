"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const vm = require("node:vm");
const fs = require("node:fs");
const path = require("node:path");

function lade(mitNavigation = false) {
  const fehler = [];
  const kontext = vm.createContext({ window: { location: {} }, Element: class {}, Date, AbortController,
    setTimeout, clearTimeout, console: { error: (...teile) => fehler.push(teile.join(" ")) },
    document: { querySelector: () => null, getElementById: () => null,
      addEventListener(art, aktion) { if (art === "keydown") kontext.taste = aktion; } } });
  function skript(name) {
    const datei = path.resolve(__dirname, "../../Source/KanbanE.Web/wwwroot", name);
    vm.runInContext(fs.readFileSync(datei, "utf8"), kontext);
  }
  skript("tasten.js");
  skript("sitzungsende.js");
  if (mitNavigation) skript("navigation.js");
  function druecke(...tasten) {
    for (const key of tasten) kontext.taste({ key, preventDefault() {} });
  }
  return { ...kontext.window.kanbanE, druecke, fehler, adresse: kontext.window.location };
}

test("Die zweite Taste wird auch bei einer unbekannten Folge verbraucht", () => {
  const { tasten, druecke } = lade();
  const aktionen = [];
  tasten.setzeOrt("board");
  for (const kombination of ["g b", "b", "n"]) {
    tasten.registriere({ ort: "board", kombination, aktion: () => aktionen.push(kombination) });
  }
  druecke("g", "n", "g", "b", "b");
  assert.deepEqual(aktionen, ["g b", "b"]);
});

test("Seitenweite Kürzel kollidieren in beiden Anmeldereihenfolgen", () => {
  for (const [ort, anderer] of [["*", "board"], ["board", "*"]]) {
    const { tasten } = lade();
    tasten.registriere({ ort, kombination: "g p" });
    for (const kombination of ["g", "g p", "g p x"]) {
      assert.throws(() => tasten.registriere({ ort: anderer, kombination }));
    }
    tasten.registriere({ ort: anderer, kombination: "g b" });
  }
});

test("Angebot ist sortiert, sitzungsgebunden und schließt fehlerhafte Regeln aus", () => {
  const { navigation, fehler } = lade(true);
  const angebot = () => Array.from(navigation.angebotene({ recht: "administrator" }), ziel => ziel.id);
  const ziel = { id: "personen", kuerzel: "g p", rang: 20, hash: "#/benutzer", sichtbar: () => true };
  navigation.registriereZiel(ziel);
  navigation.registriereZiel({ ...ziel, id: "boards", rang: 10, kuerzel: "g b" });
  navigation.registriereZiel({ ...ziel, id: "nein", kuerzel: "g n", sichtbar: () => false });
  navigation.registriereZiel({ ...ziel, id: "defekt", kuerzel: "g d", sichtbar() { throw Error("Fehler"); } });
  assert.throws(() => navigation.registriereZiel({ ...ziel, id: "doppelt" }));
  assert.deepEqual(angebot(), []);
  navigation.aktiviere();
  assert.deepEqual(angebot(), ["boards", "personen"]);
  assert.deepEqual(fehler, ["navigation.ziel-fehlgeschlagen defekt"]);
  navigation.sperre();
  assert.deepEqual(angebot(), []);
});

test("Kürzel und Hilfe beachten das Recht beim Druck und vergessen das Board beim Sperren", () => {
  const { navigation, tasten, druecke, adresse } = lade(true);
  let aufrufe = 0;
  navigation.registriereZiel({ id: "wahl", kuerzel: "b", oeffne: () => aufrufe++, sichtbar: () => true });
  navigation.registriereZiel({ id: "seite", kuerzel: "g e", hash: k => "#/" + k.slug, sichtbar: k => k.recht === "administrator" });
  navigation.aktiviere();
  navigation.setzeBoard({ slug: "eins", recht: "administrator" });
  druecke("g", "e", "b");
  assert.equal(adresse.hash, "#/eins");
  assert.equal(aufrufe, 1);
  druecke("g");
  navigation.setzeBoard({ slug: "zwei", recht: "eingeladen" });
  druecke("e");
  assert.equal(adresse.hash, "#/eins");
  assert.deepEqual(Array.from(tasten.liste(""), e => e.kombination), ["b"]);
  navigation.setzeBoard({ slug: "drei", recht: "administrator" });
  navigation.sperre();
  druecke("b", "g", "e");
  assert.equal(aufrufe, 1);
  assert.equal(tasten.liste("").length, 0);
  navigation.aktiviere();
  druecke("g", "e");
  assert.equal(adresse.hash, "#/eins");
});

test("Fensterorte dürfen Seitenkürzel belegen, aber nie ein auch im Fenster aktives Kürzel", () => {
  for (const umgekehrt of [false, true]) {
    const { tasten, druecke } = lade();
    const aktionen = [];
    function melde(kombination, auchImFenster) {
      const orte = ["*", "fenster"];
      if (umgekehrt) orte.reverse();
      for (const ort of orte) tasten.registriere({ ort, kombination, auchImFenster, fenster: ort === "fenster", aktion: () => aktionen.push(ort) });
    }
    assert.doesNotThrow(() => melde("b", false));
    assert.throws(() => melde("?", true), /vergeben/);
    druecke("b");
    tasten.oeffneFenster("fenster");
    druecke("b");
    assert.deepEqual(aktionen, ["*", "fenster"]);
  }
});

test("Geltende Einträge folgen Ort, Fokus und Recht; defekte Angebote bleiben einzeln draußen", () => {
  const { tasten, fehler } = lade();
  let erlaubt = true;
  tasten.registriere({ ort: "*", kombination: "g p", text: "Benutzer" });
  tasten.registriere({ ort: "*", kombination: "?", text: "Hilfe", auchImFenster: true });
  tasten.registriere({ ort: "board", kombination: "n", text: "Neu" });
  tasten.registriere({ ort: "board", kombination: "Escape", text: "Abbrechen", giltFuer: () => false });
  tasten.registriere({ ort: "fenster", kombination: "e", text: "Titel", angeboten: () => erlaubt });
  tasten.setzeOrt("board", "Board");
  assert.equal(typeof tasten.geltende, "function");
  const lese = () => JSON.parse(JSON.stringify(tasten.geltende()));
  assert.deepEqual(lese(), { ort: "board", titel: "Board", eintraege: [
    { kombination: "n", text: "Neu", imWidget: false, zeichen: true, ausgeschaltet: false, quelle: "hier" },
    { kombination: "g p", text: "Benutzer", imWidget: false, zeichen: true, ausgeschaltet: false, quelle: "ueberall" },
    { kombination: "?", text: "Hilfe", imWidget: false, zeichen: true, ausgeschaltet: false, quelle: "ueberall" }] });
  tasten.oeffneFenster("fenster", "Aufgabenfenster");
  assert.equal(lese().titel, "Aufgabenfenster");
  assert.deepEqual(lese().eintraege.map(e => e.kombination), ["e", "?"]);
  erlaubt = false;
  assert.deepEqual(lese().eintraege.map(e => e.kombination), ["?"]);
  tasten.schliesseFenster();
  tasten.setzeOrt("");
  tasten.registriere({ ort: "", kombination: "e", text: "Fehler", angeboten() { throw Error(); } });
  const seite = lese();
  assert.equal(seite.titel, "Diese Seite");
  assert.deepEqual(seite.eintraege.map(e => e.kombination), ["g p", "?"]);
  assert.deepEqual(fehler, ["kuerzelhilfe.eintrag-fehlgeschlagen e"]);
});
