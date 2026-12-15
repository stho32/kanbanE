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

// Fremde Änderung (Weckruf, Artboard D0008 #spalten-einstellungen-live): genau ein Feld an genau einer Spalte nennt Feld und neuen Wert, mehr ist der allgemeine Satz, nichts ist null.
const standard = { wipGrenze: null, notiz: null, farbe: null, eigentuemer: null, datumstrenner: false };
const spalte = (id, name, aenderung = {}) => ({ id, name, einstellungen: { ...standard, ...aenderung } });
const vorher = [spalte(1, "Zu erledigen"), spalte(2, "In Arbeit")];

test("keine Änderung gibt null, auch bei gleichem Stand in neuer Hülle", () => {
  assert.equal(e.beschreibeFremdeAenderung(vorher, [spalte(1, "Zu erledigen"), spalte(2, "In Arbeit")]), null);
});

for (const [aenderung, erwartet] of [
  [{ farbe: "green" }, "Die Farbe von „In Arbeit“ ist jetzt Grün."],
  [{ farbe: "teal" }, "Die Farbe von „In Arbeit“ ist jetzt Petrol."],
  [{ wipGrenze: 3 }, "Die WIP-Grenze von „In Arbeit“ ist jetzt 3."],
  [{ notiz: "Geheimprojekt X" }, "Die Notiz von „In Arbeit“ wurde geändert."],
  [{ eigentuemer: "human" }, "Der Eigentümer von „In Arbeit“ ist jetzt Mensch."],
  [{ datumstrenner: true }, "Der Datums-Trenner von „In Arbeit“ ist jetzt an."]
]) {
  test(`eine Änderung ${JSON.stringify(aenderung)} heißt „${erwartet}“`, () => {
    const text = e.beschreibeFremdeAenderung(vorher, [spalte(1, "Zu erledigen"), spalte(2, "In Arbeit", aenderung)]);
    assert.equal(text, erwartet);
    assert.ok(!text.includes("Geheimprojekt"), "die Notiz steht nie im Wortlaut");
  });
}

test("das Zurücksetzen nennt „aufgehoben“ bzw. „entfernt“, der Schalter „aus“", () => {
  const alt = [spalte(2, "In Arbeit", { wipGrenze: 3, farbe: "red", eigentuemer: "human", datumstrenner: true })];
  assert.equal(e.beschreibeFremdeAenderung(alt, [spalte(2, "In Arbeit", { farbe: "red", eigentuemer: "human", datumstrenner: true })]), "Die WIP-Grenze von „In Arbeit“ wurde aufgehoben.");
  assert.equal(e.beschreibeFremdeAenderung(alt, [spalte(2, "In Arbeit", { wipGrenze: 3, eigentuemer: "human", datumstrenner: true })]), "Die Farbe von „In Arbeit“ wurde entfernt.");
  assert.equal(e.beschreibeFremdeAenderung(alt, [spalte(2, "In Arbeit", { wipGrenze: 3, farbe: "red", datumstrenner: true })]), "Der Eigentümer von „In Arbeit“ wurde entfernt.");
  assert.equal(e.beschreibeFremdeAenderung(alt, [spalte(2, "In Arbeit", { wipGrenze: 3, farbe: "red", eigentuemer: "human" })]), "Der Datums-Trenner von „In Arbeit“ ist jetzt aus.");
});

test("mehrere Felder oder mehrere Spalten sind der allgemeine Satz", () => {
  const allgemein = "Einstellungen wurden in einer anderen Sitzung geändert.";
  assert.equal(e.beschreibeFremdeAenderung(vorher, [spalte(1, "Zu erledigen"), spalte(2, "In Arbeit", { farbe: "red", wipGrenze: 2 })]), allgemein);
  assert.equal(e.beschreibeFremdeAenderung(vorher, [spalte(1, "Zu erledigen", { farbe: "red" }), spalte(2, "In Arbeit", { farbe: "red" })]), allgemein);
});

test("eine neue oder umbenannte Spalte ist keine Änderung der Einstellungen", () => {
  assert.equal(e.beschreibeFremdeAenderung(vorher, [...vorher, spalte(3, "Neu", { farbe: "red" })]), null);
  assert.equal(e.beschreibeFremdeAenderung(vorher, [spalte(1, "Zu erledigen"), spalte(2, "Läuft")]), null);
});

test("beim Ablösen tragen alle Felder der Liste die Marke, die das „change“ des Entfernens ignoriert", () => {
  const felder = [{ dataset: {} }, { dataset: { ungueltig: "1" } }];
  e.loese({ querySelectorAll: auswahl => (auswahl === "[data-aktion]" ? felder : []) });
  assert.deepEqual(felder.map(feld => feld.dataset.abgeloest), ["1", "1"]);
});
