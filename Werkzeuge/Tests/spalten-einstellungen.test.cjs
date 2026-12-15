"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

// Die Regeln der Einstellungen je Spalte (I0076, ADR-0103): Bereich, Länge, Palette. Die Seite zeigt nur Bereichs- und Längenfehler vorab; der Server entscheidet endgültig.
const window = { kanbanE: { fremdtext: { pruefeEinzeiler: roh => (roh.trim() === "" || /[\n\r]/.test(roh) ? null : roh.normalize("NFC").trim()) } } };
const quelle = require.resolve("../../Source/KanbanE.Web/wwwroot/spalten-einstellungen.js");
runInNewContext(readFileSync(quelle, "utf8"), { window, Intl, document: {} }, { filename: quelle });
const e = window.kanbanE.spaltenEinstellungen;
// Objekte aus dem vm-Kontext haben einen anderen Prototyp; verglichen wird der Inhalt.
const glatt = wert => JSON.parse(JSON.stringify(wert));

test("die Grenzen sind 1 bis 9999 und 200 Zeichen", () => {
  assert.deepEqual(glatt([e.WIP_MIN, e.WIP_MAX, e.NOTIZ_MAX]), [1, 9999, 200]);
});

for (const [text, erwartet] of [["1", 1], ["9999", 9999], [" 3 ", 3], ["", null], ["   ", null]]) {
  test(`WIP „${text}“ gilt als ${erwartet}`, () => {
    assert.deepEqual(glatt(e.pruefeWip(text)), { wert: erwartet });
  });
}

for (const text of ["0", "10000", "-1", "1.5", "1e2", "abc", "+3", "00000000000"]) {
  test(`WIP „${text}“ ist ein Fehler`, () => {
    assert.equal(e.pruefeWip(text).fehler, "Gib eine ganze Zahl von 1 bis 9999 ein oder lass das Feld leer.");
  });
}

test("eine leere Notiz setzt zurück, nur Leerzeichen sind ein Fehler", () => {
  assert.deepEqual(glatt(e.pruefeNotiz("")), { wert: null });
  assert.equal(e.pruefeNotiz("   ").fehler, "Gib mehr als Leerzeichen ein oder leere das Feld.");
});

test("ein Zeilenumbruch ist kein Einzeiler", () => {
  assert.equal(e.pruefeNotiz("a\nb").fehler, "Verwende nur eine Zeile ohne Steuerzeichen.");
});

test("200 Codepunkte passen, 201 nicht, auch wenn UTF-16 doppelt zählt", () => {
  assert.deepEqual(glatt(e.pruefeNotiz("😀".repeat(200))), { wert: "😀".repeat(200) });
  assert.equal(e.pruefeNotiz("😀".repeat(201)).fehler, "Kürze die Notiz auf höchstens 200 Zeichen.");
  assert.equal(e.pruefeNotiz("a".repeat(201)).fehler, "Kürze die Notiz auf höchstens 200 Zeichen.");
});

test("die Palette hat die 16 Namen der Spalte in der Reihenfolge des Servers", () => {
  assert.deepEqual(glatt(e.FARBEN.map(eintrag => eintrag[0])), ["yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet", "indigo", "blue", "sky", "cyan", "teal", "green", "lime", "grey"]);
  assert.equal(e.farbname("teal"), "Petrol");
  assert.equal(e.farbname(""), "keine");
});

test("jeder Fehlercode des Servers gehört zu seinem Feld", () => {
  assert.deepEqual(e.serverfehler("spalte.wip-ungueltig")[0], "wipGrenze");
  assert.deepEqual(e.serverfehler("spalte.notiz-zu-lang")[0], "notiz");
  assert.deepEqual(e.serverfehler("spalte.farbe-ungueltig")[0], "farbe");
  assert.deepEqual(e.serverfehler("spalte.eigentuemer-ungueltig")[0], "eigentuemer");
  assert.deepEqual(e.serverfehler("spalte.datumstrenner-ungueltig")[0], "datumstrenner");
  assert.equal(e.serverfehler("anfrage.ungueltig"), null);
});
