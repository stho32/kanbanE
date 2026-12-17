"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

function attrappe() {
  return {
    hidden: false, open: false, textContent: "", dataset: {}, addEventListener() {}, focus() {}, close() {}, append() {}, replaceChildren() {}, setAttribute() {},
    querySelector() { return null; }, contains() { return false; }
  };
}

function lade() {
  const lesungen = [];
  function frage(pfad) {
    return new Promise(freigeben => lesungen.push({ pfad, freigeben }));
  }
  const dokument = { getElementById: attrappe, createElement: attrappe, createElementNS: attrappe, createTextNode: attrappe, activeElement: null };
  const fenster = {
    kanbanE: { seite: { frage }, maskenbausteine: { halteFokusImDialog() {}, oeffneDialog() {} }, anmeldung: { zeigeAnmeldeseite() {} } },
    setTimeout() { return 1; }, clearTimeout() {}
  };
  const quelle = readFileSync(new URL("../../Source/KanbanE.Web/wwwroot/board-reservierungen.js", `file://${__filename}`), "utf8");
  runInNewContext(quelle, { window: fenster, document: dokument, HTMLElement: class {} });
  return { reservierungen: fenster.kanbanE.boardReservierungen, lesungen };
}

const kontext = { slug: "entwicklung", liesRecht: () => "bearbeiten", nummerAlsText: nummer => "#" + nummer.nummer, liesSpaltenNach() {} };

test("Zeit heute nur als Uhrzeit, sonst mit Datum, in der Ortszeit Berlins", () => {
  const { reservierungen } = lade();
  const jetzt = new Date("2026-12-15T10:00:00Z");
  assert.equal(reservierungen.formatiereZeit("2026-12-15T08:00:00Z", jetzt), "09:00");
  assert.equal(reservierungen.formatiereZeit("2026-12-16T08:00:00Z", jetzt), "16.12.2026 09:00");
  assert.equal(reservierungen.formatiereZeit("2026-12-15T23:30:00Z", jetzt), "16.12.2026 00:30", "nach Mitternacht Berlin ist es der nächste Tag");
  assert.equal(reservierungen.formatiereZeit("kein Zeitpunkt", jetzt), "");
});

test("Je Sicht läuft höchstens eine Lesung; Weckrufe währenddessen ergeben genau eine Folgelesung und die jüngste Antwort gewinnt", async () => {
  const { reservierungen, lesungen } = lade();
  reservierungen.oeffneBoard(kontext);
  reservierungen.beiWeckruf();
  reservierungen.beiWeckruf();
  reservierungen.beiWeckruf();
  assert.equal(lesungen.length, 1, "eine Lesung gleichzeitig");
  assert.equal(lesungen[0].pfad, "/api/boards/entwicklung/reservierungen?limit=50");

  lesungen[0].freigeben({ status: 200, inhalt: { anzahl: 0, reservierungen: [], weiter: null } });
  await new Promise(weiter => setImmediate(weiter));

  assert.equal(lesungen.length, 2, "genau eine Folgelesung");
  lesungen[1].freigeben({ status: 200, inhalt: { anzahl: 0, reservierungen: [], weiter: null } });
});

test("Nach dem Schließen des Boards gilt eine späte Antwort nicht mehr", async () => {
  const { reservierungen, lesungen } = lade();
  reservierungen.oeffneBoard(kontext);
  reservierungen.schliesseBoard();
  lesungen[0].freigeben({ status: 200, inhalt: { anzahl: 3, reservierungen: [], weiter: null } });
  await new Promise(weiter => setImmediate(weiter));

  reservierungen.beiWeckruf();

  assert.equal(lesungen.length, 1, "ohne gezeigtes Board liest nichts nach");
});
