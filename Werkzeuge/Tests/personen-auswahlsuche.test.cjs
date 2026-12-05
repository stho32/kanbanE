"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { join } = require("node:path");
const { test } = require("node:test");
const { runInNewContext } = require("node:vm");

function suchprobe() {
  const anfragen = [];
  const ergebnisse = [];
  const timer = new Map();
  let kennung = 0;
  const window = {
    setTimeout: function (aktion, frist) {
      assert.equal(frist, 250);
      kennung += 1;
      timer.set(kennung, aktion);
      return kennung;
    },
    clearTimeout: function (id) { timer.delete(id); },
    kanbanE: { seite: { frage: function (pfad) {
      return new Promise(function (antworte) {
        anfragen.push({ pfad: pfad, antworte: antworte });
      });
    } } }
  };
  const datei = join(__dirname, "../../Source/KanbanE.Web/wwwroot/personen-auswahlsuche.js");
  runInNewContext(readFileSync(datei, "utf8"), { window }, { filename: datei });
  const suche = window.kanbanE.personenAuswahlsuche.binde(function (antwort) {
    ergebnisse.push(antwort);
  });
  return { suche, timer, anfragen, ergebnisse };
}

function beginneFaelligeAnfrage(probe) {
  assert.equal(probe.timer.size, 1);
  const [id, aktion] = probe.timer.entries().next().value;
  probe.timer.delete(id);
  return aktion();
}

test("Eine Eingabepause sendet genau die letzte Eingabe als Suchparameter", async function () {
  const probe = suchprobe();
  probe.suche.plane("e");
  probe.suche.plane("en");
  probe.suche.plane("ent &");
  assert.equal(probe.anfragen.length, 0);

  const antwort = beginneFaelligeAnfrage(probe);
  assert.deepEqual(probe.anfragen.map(anfrage => anfrage.pfad), ["/api/personen-suche?q=ent%20%26"]);
  const treffer = { status: 200, inhalt: { treffer: [], mehr: false } };
  probe.anfragen[0].antworte(treffer);
  await antwort;
  assert.deepEqual(probe.ergebnisse, [treffer]);
});

test("Die späte Antwort einer früheren Suche wird nicht mehr angewendet", async function () {
  const probe = suchprobe();
  probe.suche.plane("e");
  const alteAntwort = beginneFaelligeAnfrage(probe);
  probe.suche.plane("ent");
  const neueAntwort = beginneFaelligeAnfrage(probe);
  const passendeAntwort = { status: 200, inhalt: { treffer: ["entw"], mehr: false } };
  probe.anfragen[1].antworte(passendeAntwort);
  await neueAntwort;
  probe.anfragen[0].antworte({ status: 401 });
  await alteAntwort;
  assert.deepEqual(probe.ergebnisse, [passendeAntwort]);
});

test("Zurücksetzen verwirft sowohl anstehende Timer als auch Antworten", async function () {
  const probe = suchprobe();
  probe.suche.plane("e");
  const alteAntwort = beginneFaelligeAnfrage(probe);
  probe.suche.plane("ent");

  probe.suche.verwirf();
  probe.anfragen[0].antworte({ status: 200 });
  await alteAntwort;

  assert.equal(probe.timer.size, 0);
  assert.deepEqual(probe.ergebnisse, []);
});
