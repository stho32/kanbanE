"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { join } = require("node:path");
const { test } = require("node:test");
const { runInNewContext } = require("node:vm");

function ladeKuerzelstueck() {
  const datei = join(__dirname, "../../Source/KanbanE.Web/wwwroot/kuerzelstueck.js");
  const window = { kanbanE: {} };
  runInNewContext(readFileSync(datei, "utf8"), { window }, { filename: datei });
  return window.kanbanE.kuerzelstueck;
}

test("Das Suchstück folgt dem Cursor und behält die Schreibweise", function () {
  const { amCursor } = ladeKuerzelstueck();
  assert.equal(amCursor("mi, ent", 7).text, "ent");
  assert.equal(amCursor("mi, ent, ck", 7).text, "ent");
  assert.equal(amCursor("mi,  JB ", 8).text, "JB");
  assert.equal(amCursor("mi, ent, ck", 8).text, "ck");
  assert.equal(amCursor("ent, ck", 0).text, "ent");
});

test("Nur nichtleere Stücke mit höchstens 64 UTF-16-Einheiten sind suchbar", function () {
  const { amCursor } = ladeKuerzelstueck();
  const grenzwert = "ä".repeat(62) + "𝄞";
  assert.equal(amCursor("", 0), null);
  assert.equal(amCursor("mi, ", 4), null);
  assert.equal(amCursor(grenzwert + "x", 65), null);
  assert.equal(amCursor(grenzwert, 64).text, grenzwert);
});

test("Die Wahl verändert nur das aktuelle Stück und setzt den Cursor passend", function () {
  const { amCursor, ersetze } = ladeKuerzelstueck();
  const amEnde = ersetze("mi, ent", amCursor("mi, ent", 7), "entw");
  assert.equal(amEnde.text, "mi, entw, ");
  assert.equal(amEnde.cursor, 10);
  const inDerMitte = ersetze("mi, ent, ck", amCursor("mi, ent, ck", 7), "entw");
  assert.equal(inDerMitte.text, "mi, entw, ck");
  assert.equal(inDerMitte.cursor, 8);
});

test("Ein vorhandenes Kürzel erscheint nach der Wahl nicht doppelt", function () {
  const { amCursor, ersetze } = ladeKuerzelstueck();
  assert.equal(ersetze("mi, m", amCursor("mi, m", 5), "mi").text, "mi, ");
  assert.equal(ersetze("mi, c, ck", amCursor("mi, c, ck", 5), "ck").text, "mi, ck");
});
