"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const web = path.resolve(__dirname, "../../Source/KanbanE.Web/wwwroot");

test("Nur das Register hört am Dokument auf Tastendrücke", () => {
  const skripte = fs.readdirSync(web).filter(name => name.endsWith(".js"));
  const hoerer = skripte.filter(name => /document\.addEventListener\(\s*["']keydown/.test(fs.readFileSync(path.join(web, name), "utf8")));
  assert.deepEqual(hoerer, ["tasten.js"]);
});

test("Das Präfix ist bei aus gesperrt, die Hilfe behält die Folge", () => {
  const marke = { hidden: true };
  let druck;
  global.window = {};
  global.Element = class {};
  global.document = {
    addEventListener: (art, fn) => { if (art === "keydown") druck = fn; },
    getElementById: () => marke, querySelector: () => null
  };
  require(path.join(web, "tasten.js"));
  const t = window.kanbanE.tasten;
  t.setzeOrt("board");
  const treffer = [];
  for (const kombination of ["g p", "b", "Escape", "Alt+x"]) {
    t.registriere({ ort: "*", kombination, text: kombination, aktion: () => treffer.push(kombination) });
  }
  assert.throws(() => t.registriere({ ort: "*", kombination: "Shift+a" }));
  const taste = key => druck({ key, preventDefault() {} });
  taste("g");
  assert.equal(marke.hidden, false);
  t.setzeZeichenkuerzel(false);
  assert.equal(marke.hidden, true);
  taste("g");
  assert.equal(marke.hidden, true);
  taste("p");
  taste("b");
  taste("Escape");
  assert.deepEqual(treffer, ["Escape"]);
  assert.deepEqual(t.geltende().eintraege.map(e => e.ausgeschaltet), [true, true, false, false]);
  t.setzeZeichenkuerzel(true);
  taste("g");
  taste("p");
  assert.deepEqual(treffer, ["Escape", "g p"]);
});
