"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { join } = require("node:path");
const { test } = require("node:test");
const { runInNewContext } = require("node:vm");

const wwwroot = join(__dirname, "../../Source/KanbanE.Web/wwwroot");

function ladeModul() {
  const abschnitte = [];
  const window = { kanbanE: { seite: {}, aufgabenfenster: { abschnitt: function (eintrag) { abschnitte.push(eintrag); } } } };
  const datei = join(wwwroot, "aufgabe-zustaendige.js");
  runInNewContext(readFileSync(datei, "utf8"), { window }, { filename: datei });
  return { modul: window.kanbanE.aufgabeZustaendige, abschnitte };
}

// Angriffsmatrix I0106 O2: das Kürzel eines Treffers geht genau einmal kodiert in den Pfad; ein feindliches Kürzel trifft nie einen anderen Weg.
test("Das Kürzel steht genau einmal kodiert im Pfad, auch wenn es Pfad, Abfrage oder Fragment sein will", function () {
  const { modul } = ladeModul();
  const kennung = "0a1b2c3d-0000-4000-8000-123456789abc";
  const vorlage = "/api/aufgaben/" + kennung + "/zustaendige/";
  assert.equal(modul.zustaendigenweg(kennung, "entw"), vorlage + "entw");
  const feindlich = {
    "a/../../benutzer": "a%2F..%2F..%2Fbenutzer", "a%2Fb": "a%252Fb", "a?x=1": "a%3Fx%3D1", "a#x": "a%23x", "a b": "a%20b", "": "",
    "ä": "%C3%A4", "a‮b": "a%E2%80%AEb"
  };
  Object.entries(feindlich).forEach(function ([roh, kodiert]) {
    const weg = modul.zustaendigenweg(kennung, roh);
    assert.equal(weg, vorlage + kodiert, roh);
    assert.equal(weg.slice(vorlage.length).includes("/"), false, "kein Schrägstrich im Kürzel: " + roh);
    assert.equal(weg.split("?").length, 1, "keine Abfrage: " + roh);
    assert.equal(weg.includes("#"), false, "kein Fragment: " + roh);
  });
});

test("Der Abschnitt meldet sich bei den Daten rechts nach Herkunft und Signalen an", function () {
  const { abschnitte } = ladeModul();
  assert.equal(abschnitte.length, 1);
  assert.equal(abschnitte[0].name, "zustaendige");
  assert.equal(abschnitte[0].ort, "daten");
  assert.ok(abschnitte[0].reihenfolge > 20, "nach der Herkunft (20)");
  ["zeige", "vergiss", "beiEsc", "beiNeuemStand"].forEach(function (haken) {
    assert.equal(typeof abschnitte[0][haken], "function", haken);
  });
});

// Angriffsmatrix I0106 O1: Namen von Personen sind Fremdtext; in diesen Dateien gibt es keinen Weg, Text als Markup zu setzen. Die Karte (board-sicht.js)
// setzt einmal ein festes Symbol als Markup (Plus am Spaltenkopf), nie etwas aus einer Antwort.
test("Keine Datei, die Namen von Personen zeigt, setzt Markup aus Text", function () {
  ["aufgabe-zustaendige.js", "personen-auswahl.js", "personen-auswahlsuche.js", "aufgabe-fenster.js", "board-sicht.js", "karte-ziehen.js"].forEach(function (name) {
    const quelltext = readFileSync(join(wwwroot, name), "utf8");
    const ohneFestesSymbol = quelltext.split("\n").filter(function (zeile) {
      return !/^\s*plusDomElement\.innerHTML = '<svg [^']*<\/svg>';\s*$/.test(zeile);
    }).join("\n");
    [/\binnerHTML\b/, /\binsertAdjacentHTML\b/, /\bouterHTML\b/, /\bdocument\.write\b/, /\bsrcdoc\b/, /\bDOMParser\b/, /\beval\s*\(/, /\bnew Function\b/].forEach(function (muster) {
      assert.equal(muster.test(ohneFestesSymbol), false, name + ": " + muster);
    });
  });
});

test("Das Kürzel wird nie ungeprüft aus dem Feld in den Pfad gebaut", function () {
  const quelltext = readFileSync(join(wwwroot, "aufgabe-zustaendige.js"), "utf8");
  const aufrufe = quelltext.match(/zustaendigenweg\(/g) || [];
  assert.equal(aufrufe.length, 2, "Definition und der eine Aufruf in sende");
  assert.match(quelltext, /zustaendigenweg\(auftrag\.kennung, person\.kuerzel\)/);
  assert.match(quelltext, /encodeURIComponent\(kuerzel\)/);
});
