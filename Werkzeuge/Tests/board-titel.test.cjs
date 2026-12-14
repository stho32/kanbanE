"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

function ladeMitGehaltenenAntworten() {
  const lesungen = [];
  let meldeFolge;
  const folgelesung = new Promise(freigeben => { meldeFolge = freigeben; });
  function frage(pfad) {
    return new Promise(freigeben => {
      lesungen.push({ pfad, freigeben });
      if (lesungen.length === 2) meldeFolge();
    });
  }
  const window = { kanbanE: { seite: { frage }, sitzungsende: { registriere() {} } } };
  const quelle = readFileSync(new URL("../../Source/KanbanE.Web/wwwroot/board-titel.js", `file://${__filename}`), "utf8");
  runInNewContext(quelle, { window });
  return { titel: window.kanbanE.boardTitel, lesungen, folgelesung };
}

test("Mehrere Weckrufe überholen die gehaltene Antwort und lösen genau eine Folgelesung aus", { timeout: 1000 }, async () => {
  const { titel, lesungen, folgelesung } = ladeMitGehaltenenAntworten();
  const gezeichnet = [];
  const leseNach = titel.nachlesen("entwicklung", () => true, antwort => gezeichnet.push(antwort));
  const lauf = leseNach();
  await leseNach();
  await leseNach();
  assert.deepEqual(lesungen.map(lesung => lesung.pfad), ["/api/boards/entwicklung?kartenProSpalte=0"]);

  lesungen[0].freigeben("A");
  await folgelesung;
  assert.deepEqual(gezeichnet, []);
  assert.equal(lesungen.length, 2);
  lesungen[1].freigeben("B");
  await lauf;
  assert.deepEqual(gezeichnet, ["B"]);
  assert.equal(lesungen.length, 2);
});

test("Wechselt die Sicht, zeichnet eine alte Antwort nicht und liest auch nicht noch einmal", async () => {
  const { titel, lesungen } = ladeMitGehaltenenAntworten();
  const gezeichnet = [];
  let istAktuell = true;
  const leseNach = titel.nachlesen("entwicklung", () => istAktuell, antwort => gezeichnet.push(antwort));
  const lauf = leseNach();
  await leseNach();

  istAktuell = false;
  lesungen[0].freigeben("Bau");
  await lauf;

  assert.equal(lesungen.length, 1);
  assert.deepEqual(gezeichnet, []);
});
