"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { join } = require("node:path");
const { test } = require("node:test");
const { runInNewContext } = require("node:vm");

const WWWROOT = join(__dirname, "../../Source/KanbanE.Web/wwwroot");

function lade(datei, klassen) {
  const pfad = join(WWWROOT, datei);
  const window = { kanbanE: { klassen } };
  runInNewContext(readFileSync(pfad, "utf8"), { window }, { filename: pfad });
  return window.kanbanE;
}

// Ein Zeitgeber ohne Wanduhr: Aktionen laufen, wenn die Probe die Zeit vorstellt.
function falscheUhr() {
  let jetzt = 0;
  let naechste = 1;
  const offene = new Map();
  return {
    setzeZeit: (aktion, dauer) => {
      const kennung = naechste++;
      offene.set(kennung, { aktion, faellig: jetzt + dauer });
      return kennung;
    },
    loescheZeit: kennung => offene.delete(kennung),
    stelle(millisekunden) {
      jetzt += millisekunden;
      for (const [kennung, eintrag] of [...offene]) {
        if (eintrag.faellig <= jetzt) {
          offene.delete(kennung);
          eintrag.aktion();
        }
      }
    },
    offen: () => offene.size
  };
}

// Eine Frage, deren Antwort die Probe selbst erteilt.
function verzoegerteFragen() {
  const anfragen = [];
  return {
    frage: text => new Promise(function (erfuellt) {
      anfragen.push({ text, antworte: antwort => erfuellt(antwort) });
    }),
    anfragen
  };
}

const bild = titel => ({ status: 200, inhalt: { titel, zustaendige: [], klasse: null, labels: [], faellig: null, herkunft: [], text: [], fehler: [] } });
const abwarten = () => new Promise(erfuellt => setImmediate(erfuellt));

function steuerung() {
  const { erzeugeSteuerung } = lade("aufgabe-neu-vorschau.js").aufgabeNeuVorschau;
  const uhr = falscheUhr();
  const fragen = verzoegerteFragen();
  const gezeigt = [];
  const s = erzeugeSteuerung({ frage: fragen.frage, zeige: zustand => gezeigt.push(zustand), setzeZeit: uhr.setzeZeit, loescheZeit: uhr.loescheZeit });
  return { s, uhr, fragen, gezeigt };
}

test("Erst nach 300 ms Tipp-Pause geht genau eine Anfrage hinaus, auch bei vielen Eingaben", async function () {
  const { s, uhr, fragen } = steuerung();
  s.aenderung("L");
  uhr.stelle(200);
  s.aenderung("Lo");
  uhr.stelle(200);
  s.aenderung("Log");
  assert.equal(fragen.anfragen.length, 0, "unter 300 ms nach der letzten Eingabe nichts gesendet");
  uhr.stelle(300);
  assert.deepEqual(fragen.anfragen.map(a => a.text), ["Log"]);
});

test("Eine Anfrage zugleich: der neue Text wartet, die alte Antwort wird nicht gezeigt, danach folgt die Frage zum neuen Text", async function () {
  const { s, uhr, fragen, gezeigt } = steuerung();
  s.aenderung("alt");
  uhr.stelle(300);
  s.aenderung("neu");
  uhr.stelle(300);
  assert.deepEqual(fragen.anfragen.map(a => a.text), ["alt"], "während „alt“ läuft, geht keine zweite hinaus");
  fragen.anfragen[0].antworte(bild("alt"));
  await abwarten();
  assert.deepEqual(gezeigt, [], "die Antwort zum alten Text erscheint nie");
  uhr.stelle(300);
  assert.deepEqual(fragen.anfragen.map(a => a.text), ["alt", "neu"]);
  fragen.anfragen[1].antworte(bild("neu"));
  await abwarten();
  assert.equal(gezeigt.length, 1);
  assert.equal(gezeigt[0].bild.titel, "neu");
});

test("Ein unverändertes Zeichenfeld fragt nicht erneut", async function () {
  const { s, uhr, fragen } = steuerung();
  s.aenderung("Login");
  uhr.stelle(300);
  fragen.anfragen[0].antworte(bild("Login"));
  await abwarten();
  s.aenderung("Login");
  uhr.stelle(1000);
  assert.equal(fragen.anfragen.length, 1);
});

test("Ein leerer Text fragt nie, verwirft eine laufende Antwort und zeigt nichts", async function () {
  const { s, uhr, fragen, gezeigt } = steuerung();
  s.aenderung("Login");
  uhr.stelle(300);
  s.aenderung("   ");
  uhr.stelle(1000);
  fragen.anfragen[0].antworte(bild("Login"));
  await abwarten();
  assert.equal(fragen.anfragen.length, 1);
  assert.deepEqual(gezeigt, [null]);
});

test("Schließen verwirft den Zeitgeber und späte Antworten", async function () {
  const { s, uhr, fragen, gezeigt } = steuerung();
  s.aenderung("Login");
  uhr.stelle(300);
  s.stoppe();
  fragen.anfragen[0].antworte(bild("Login"));
  await abwarten();
  assert.deepEqual(gezeigt, [null], "nur die Rücksetzung, keine späte Antwort");
  s.aenderung("Neu");
  s.stoppe();
  assert.equal(uhr.offen(), 0);
});

test("Die Zustände: Bild, Ausfall bei Fehlerstatus und Abbruch, Abmeldung bei 401", async function () {
  const { zustandAus } = lade("aufgabe-neu-vorschau.js").aufgabeNeuVorschau;
  assert.equal(zustandAus(bild("x")).art, "bild");
  assert.equal(zustandAus({ status: 500, inhalt: {} }).art, "ausfall");
  assert.equal(zustandAus({ status: 0, inhalt: null }).art, "ausfall");
  assert.equal(zustandAus({ status: 200, inhalt: { unerwartet: true } }).art, "ausfall");
  assert.equal(zustandAus({ status: 401, inhalt: {} }).art, "abgemeldet");
  const { s, uhr, gezeigt } = (function () {
    const { erzeugeSteuerung } = lade("aufgabe-neu-vorschau.js").aufgabeNeuVorschau;
    const uhr2 = falscheUhr();
    const zeige = [];
    const st = erzeugeSteuerung({ frage: () => Promise.reject(new Error("Netz")), zeige: z => zeige.push(z), setzeZeit: uhr2.setzeZeit, loescheZeit: uhr2.loescheZeit });
    return { s: st, uhr: uhr2, gezeigt: zeige };
  }());
  s.aenderung("Login");
  uhr.stelle(300);
  await abwarten();
  assert.equal(gezeigt[0].art, "ausfall", "ein Netzabbruch ist ein Ausfall, kein Absturz");
});

test("Der Tag steht ausgeschrieben mit Wochentag, unabhängig von der Zeitzone", function () {
  const { tagAlsText } = lade("aufgabe-neu-vorschau.js").aufgabeNeuVorschau;
  assert.equal(tagAlsText("2026-12-16"), "Mittwoch, 16.12.2026");
  assert.equal(tagAlsText("2026-12-15"), "Dienstag, 15.12.2026");
  assert.equal(tagAlsText("2028-02-29"), "Dienstag, 29.02.2028");
});

test("Wörter, die Text blieben, sind im Titel markiert, in Reihenfolge und ohne Verlust", function () {
  const { titelAlsStuecke } = lade("aufgabe-neu-vorschau.js").aufgabeNeuVorschau;
  const stuecke = titelAlsStuecke("Mail an hans@firma.de @jbb x:y", ["@jbb", "x:y"]);
  assert.equal(stuecke.map(s => s.text).join(""), "Mail an hans@firma.de @jbb x:y");
  assert.equal(JSON.stringify(stuecke.filter(s => s.markiert).map(s => s.text)), JSON.stringify(["@jbb", "x:y"]));
  assert.equal(JSON.stringify(titelAlsStuecke("abc", ["fehlt"]).map(s => s.text)), JSON.stringify(["abc"]));
});

test("Die Meldung bei einer stillgelegten Person nennt Kürzel in Festbreite, Einzahl und Mehrzahl", function () {
  const { fehlerAlsTeile } = lade("aufgabe-neu-vorschau.js").aufgabeNeuVorschau;
  const eins = fehlerAlsTeile({ feld: "zustaendige", code: "zustaendige.stillgelegt", kuerzel: ["pk"] });
  assert.equal(eins.map(t => t.text).join(""), "@pk ist stillgelegt und kann nicht zuständig werden. Entferne das Kürzel oder wähle eine andere Person.");
  assert.equal(eins[0].fest, true);
  const zwei = fehlerAlsTeile({ feld: "zustaendige", code: "zustaendige.stillgelegt", kuerzel: ["pk", "hk"] });
  assert.equal(zwei.map(t => t.text).join(""), "@pk, @hk sind stillgelegt und können nicht zuständig werden. Entferne die Kürzel oder wähle andere Personen.");
  assert.equal(fehlerAlsTeile({ code: "labels.ungueltig" })[0].text, "Höchstens 20 Labels sind möglich. Entferne mindestens ein Label.");
  assert.ok(fehlerAlsTeile({ code: "unbekannt.neu" })[0].text.length > 0, "ein unbekannter Code bleibt eine lesbare Meldung");
});

// Ein DOM aus Text: erlaubt nur das, was die Datei benutzen darf. innerHTML und outerHTML sind verboten; wer sie setzt, lässt die Probe fallen.
function falschesDokument() {
  function knoten(tag) {
    const kinder = [];
    const eigenschaften = {};
    return {
      tag, kinder, className: "", attribute: {},
      append(...neue) { kinder.push(...neue); },
      replaceChildren(...neue) { kinder.length = 0; kinder.push(...neue); },
      setAttribute(name, wert) { this.attribute[name] = wert; },
      style: { setProperty() {} },
      set innerHTML(wert) { throw new Error("innerHTML gesetzt: " + wert); },
      set textContent(wert) { kinder.length = 0; kinder.push({ text: String(wert) }); },
      get textContent() { return kinder.map(k => (k.text !== undefined ? k.text : k.textContent)).join(""); },
      eigenschaften
    };
  }

  return { createElement: knoten, createTextNode: text => ({ text }) };
}

test("Fremdtext steht als Text im DOM, nie als HTML", function () {
  const { zeichne } = lade("aufgabe-neu-vorschau.js", { setzeFarbe() {} }).aufgabeNeuVorschau;
  const dokument = falschesDokument();
  const status = dokument.createElement("div");
  const hostil = "<img src=x onerror=alert(1)>";
  zeichne(status, {
    art: "bild",
    bild: { titel: hostil + " @x", zustaendige: [{ kuerzel: hostil, name: hostil }], klasse: { schluessel: "bug", bezeichnung: hostil, farbe: "red" },
      labels: [hostil], faellig: "2026-12-16", herkunft: [{ anwendung: "kd", verweis: hostil }], text: ["@x"], fehler: [] }
  }, dokument);
  assert.ok(status.textContent.includes("<img src=x onerror=alert(1)>"), "der Fremdtext ist als Text vorhanden");
  assert.equal(status.className, "se-vorschau");
  zeichne(status, { art: "ausfall" }, dokument);
  assert.equal(status.className, "se-vorschau se-ausfall");
  assert.match(status.textContent, /Vorschau nicht verfügbar.*Du kannst die Aufgabe trotzdem anlegen\./);
  zeichne(status, { art: "bild", bild: { titel: "x", fehler: [{ code: "labels.ungueltig" }] } }, dokument);
  assert.equal(status.className, "se-vorschau se-fehler");
  zeichne(status, null, dokument);
  assert.equal(status.kinder.length, 0);
});

test("Die Oberfläche kennt kein Schlüsselwort der Eingabe: nur der Server deutet (X1, X2)", function () {
  for (const datei of ["aufgabe-neu.js", "aufgabe-neu-vorschau.js", "aufgabe-neu-chips.js"]) {
    const inhalt = readFileSync(join(WWWROOT, datei), "utf8");
    assert.doesNotMatch(inhalt, /(^|[^\wÄÖÜäöüß])(class|label|due):/, datei + ": ein Schlüsselwort steht als Text oder Muster");
    assert.doesNotMatch(inhalt, /\binnerHTML\b|\bouterHTML\b|insertAdjacentHTML|\.cssText|\.href\s*=|location\s*=/, datei + ": eine Senke für Fremdtext");
  }
});
