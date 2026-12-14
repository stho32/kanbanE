"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const vm = require("node:vm");
const fs = require("node:fs");
const path = require("node:path");

for (const [name, taste, text] of [
  ["felder", "e", "Titel bearbeiten"],
  ["beschreibung", "b", "Beschreibung bearbeiten"],
  ["teilaufgaben", "s", "Teilaufgabe anlegen"],
  ["kommentare", "k", "Kommentar schreiben"],
  ["zustaendige", "m", "Mich zuweisen oder entfernen"]
]) {
  test(name + " meldet " + taste + " selbst an und bietet es vor dem Laden nicht an", () => {
    const abschnitte = [];
    const aufgabenfenster = { abschnitt: eintrag => abschnitte.push(eintrag) };
    const datei = path.resolve(__dirname, "../../Source/KanbanE.Web/wwwroot/aufgabe-" + name + ".js");
    vm.runInNewContext(fs.readFileSync(datei, "utf8"), { window: { addEventListener() {}, kanbanE: { aufgabenfenster } } });
    const eintrag = abschnitte.find(teil => teil.name === name);
    assert.equal(eintrag.kuerzel?.taste, taste);
    assert.equal(eintrag.kuerzel.text, text);
    assert.equal(eintrag.kuerzel.angeboten(), false);
  });
}
