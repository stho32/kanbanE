"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { join } = require("node:path");
const { test } = require("node:test");
const { runInNewContext } = require("node:vm");

const wwwroot = join(__dirname, "../../Source/KanbanE.Web/wwwroot");

function ladeModul() {
  const ansichten = [];
  const window = { kanbanE: { seite: {}, aufgabenfenster: { ansicht: function (eintrag) { ansichten.push(eintrag); } } }, location: { hash: "" } };
  const datei = join(wwwroot, "aufgabe-verlauf.js");
  runInNewContext(readFileSync(datei, "utf8"), { window, Intl, Date, String, Array, Object, Number }, { filename: datei });
  return { modul: window.kanbanE.aufgabeVerlauf, ansichten };
}

const wer = { kuerzel: "mi", name: "Mira Imhof", stillgelegt: false };

function eintrag(art, felder) {
  return Object.assign({ art, zeitpunkt: "2026-12-16T10:00:00+01:00", nachgetragen: null, wer, ueber: null }, felder);
}

function text(teile) {
  return teile.map(teil => typeof teil === "string" ? teil : "#" + teil.verweis.split("#").pop()).join("");
}

// PO #113 (Wortlaute bindend): der Satz je Art, ohne die Person im Satz zu wiederholen.
test("Der Satz je Art folgt dem freigegebenen Wortlaut", function () {
  const { modul } = ladeModul();
  const fall = [
    [eintrag("aufgabe.angelegt", {}), "Aufgabe angelegt."],
    [eintrag("aufgabe.titel", { alt: "Login", neu: "Login reparieren" }), "Titel geändert: „Login“ → „Login reparieren“"],
    [eintrag("aufgabe.titel", { alt: "", neu: "x" }), "Titel geändert: „“ → „x“"],
    [eintrag("aufgabe.klasse", { alt: null, neu: { schluessel: "bug" } }), "Klasse geändert: keine → bug"],
    [eintrag("aufgabe.labels", { alt: [], neu: ["a", "b"] }), "Labels geändert: keine → a, b"],
    [eintrag("aufgabe.faellig", { alt: null, neu: "2026-12-24" }), "Fälligkeit geändert: keine → 24.12.2026"],
    [eintrag("aufgabe.beschreibung", { laenge: 1234 }), "Beschreibung geändert (1 234 Zeichen)."],
    [eintrag("aufgabe.beschreibung", { laenge: 1 }), "Beschreibung geändert (1 Zeichen)."],
    [eintrag("aufgabe.beschreibung", { laenge: 0 }), "Beschreibung entfernt."],
    [eintrag("aufgabe.herkunft", { gesetzt: true, anwendung: "kd", verweis: "I0007" }), "Herkunft gesetzt: kd I0007."],
    [eintrag("aufgabe.herkunft", { gesetzt: false, anwendung: "kd", verweis: "I0007" }), "Herkunft entfernt."],
    [eintrag("aufgabe.commits", { anzahl: 3 }), "Commit-Verweise geändert (jetzt 3)."],
    [eintrag("aufgabe.signal", { gesetzt: true, signal: { schluessel: "fragen", bezeichnung: "Ich habe Fragen" } }), "Signal gesetzt: Ich habe Fragen."],
    [eintrag("aufgabe.signal", { gesetzt: false, signal: { schluessel: "fragen", bezeichnung: "Ich habe Fragen" } }), "Signal entfernt: Ich habe Fragen."],
    [eintrag("aufgabe.zustaendige", { gesetzt: true, person: { kuerzel: "jb", name: "Jo Bach", stillgelegt: false } }), "jb Jo Bach als zuständig eingetragen."],
    [eintrag("aufgabe.zustaendige", { gesetzt: false, person: { kuerzel: "jb", name: "Jo Bach", stillgelegt: false } }), "jb Jo Bach als zuständig entfernt."],
    [eintrag("aufgabe.reserviert", { instanz: "a1", person: { kuerzel: "entw", name: "Entwickler" }, abgeloest: null }), "Reserviert von Instanz a1 für entw Entwickler."],
    [eintrag("aufgabe.reserviert", { instanz: "a2", person: { kuerzel: "entw", name: "Entwickler" }, abgeloest: { instanz: "a1", person: { kuerzel: "st", name: "Stef" } } }), "Reserviert von Instanz a2 für entw Entwickler, übernommen von a1 (st Stef)."],
    [eintrag("aufgabe.freigegeben", { instanz: "a1", person: { kuerzel: "entw", name: "Entwickler" } }), "Reservierung von a1 (entw Entwickler) freigegeben."],
    [eintrag("teilaufgabe.angelegt", { text: "T" }), "Teilaufgabe angelegt: „T“"],
    [eintrag("teilaufgabe.text", { alt: "a", neu: "b" }), "Teilaufgabe geändert: „a“ → „b“"],
    [eintrag("teilaufgabe.erledigt", { text: "T" }), "Teilaufgabe erledigt: „T“"],
    [eintrag("teilaufgabe.geoeffnet", { text: "T" }), "Teilaufgabe wieder geöffnet: „T“"],
    [eintrag("teilaufgabe.entfernt", { text: "T" }), "Teilaufgabe entfernt: „T“"],
    [eintrag("teilaufgabe.wiederhergestellt", { text: "T" }), "Teilaufgabe wiederhergestellt: „T“"],
    [eintrag("teilaufgabe.verschoben", { text: "T" }), "Teilaufgabe verschoben: „T“"],
    [eintrag("aufgabe.bewegt", { board: { slug: "e", titel: "Entwicklung" }, von: { id: 1, name: "In Arbeit" }, nach: { id: 2, name: "Erledigt" } }), "Auf Board „Entwicklung“ von „In Arbeit“ nach „Erledigt“ bewegt."],
    [eintrag("aufgabe.bewegt", { board: { slug: "e", titel: "Entwicklung" }, von: { id: 1, name: null }, nach: { id: 2, name: "Erledigt" } }), "Auf Board „Entwicklung“ von (gelöschte Spalte) nach „Erledigt“ bewegt."],
    [eintrag("aufgabe.zugang", { board: { slug: "e", titel: "Entwicklung" }, nach: { id: 2, name: "Erledigt" } }), "Zum Board „Entwicklung“ hinzugefügt, Spalte „Erledigt“."],
    [eintrag("aufgabe.board-entfernt", { board: { slug: "e", titel: "Entwicklung" } }), "Vom Board „Entwicklung“ entfernt."],
    [eintrag("aufgabe.bewegt-anonym", {}), "Auf einem anderen Board bewegt."],
    [eintrag("aufgabe.ausgegliedert", {}), "Aus einer Teilaufgabe ausgegliedert."],
    [eintrag("aufgabe.archiviert", {}), "Aufgabe archiviert."],
    [eintrag("aufgabe.zurueckgeholt", {}), "Aus dem Archiv zurückgeholt."],
    [eintrag("teilaufgabe.ausgegliedert", { text: "Bauen", neueAufgabeId: "3f2a8c10-1b2c-4d5e-8f90-123456789abc", neueAufgabeNummer: "entwicklung#2" }), "Teilaufgabe „Bauen“ als Aufgabe #2 ausgegliedert."],
    [eintrag("teilaufgabe.ausgegliedert", { text: "Bauen", neueAufgabeId: null, neueAufgabeNummer: null }), "Teilaufgabe „Bauen“ ausgegliedert."]
  ];
  fall.forEach(function ([e, erwartet]) {
    assert.equal(text(modul.satz(e)), erwartet, e.art);
  });
});

test("Eine unbekannte Art heißt „Aufgabe geändert.“ und nennt nie ihren Namen", function () {
  const { modul } = ladeModul();
  ["aufgabe.neu-erfunden", "constructor", "__proto__", "toString", "hasOwnProperty"].forEach(function (art) {
    const satz = text(modul.satz(eintrag(art, { geheim: "x" })));
    assert.equal(satz, "Aufgabe geändert.", art);
  });
});

test("Ein langer Titel wird nach 200 Zeichen mit „…“ gekürzt, ein leerer Wert heißt „keine“", function () {
  const { modul } = ladeModul();
  const lang = "ä".repeat(250);
  const satz = text(modul.satz(eintrag("aufgabe.titel", { alt: lang, neu: "x" })));
  assert.equal(satz, "Titel geändert: „" + "ä".repeat(200) + "…“ → „x“");
  assert.equal(text(modul.satz(eintrag("aufgabe.faellig", { alt: null, neu: null }))), "Fälligkeit geändert: keine → keine");
});

test("Das Anlegen nennt Titel, Zuständige und – nur bei sichtbarem Board – Board und Spalte", function () {
  const { modul } = ladeModul();
  const voll = modul.einzelheiten(eintrag("aufgabe.angelegt", { titel: "Login", zustaendige: [{ kuerzel: "mi" }, { kuerzel: "jb" }], board: { titel: "Entwicklung" }, spalte: { name: "In Arbeit" } }));
  assert.deepEqual(Array.from(voll), ["Titel: „Login“", "Zuständig: mi, jb", "Board: „Entwicklung“, Spalte: „In Arbeit“"]);
  const ohneOrt = modul.einzelheiten(eintrag("aufgabe.angelegt", { titel: "Login", zustaendige: [] }));
  assert.deepEqual(Array.from(ohneOrt), ["Titel: „Login“"]);
  assert.deepEqual(Array.from(modul.einzelheiten(eintrag("aufgabe.titel", { alt: "a", neu: "b" }))), []);
});

test("Die Zeit steht als „TT.MM.JJJJ, HH:MM Uhr“, eine unlesbare Zeit als „Zeitpunkt unbekannt“", function () {
  const { modul } = ladeModul();
  assert.match(modul.zeitText("2026-12-16T10:00:00+01:00"), /^\d{2}\.\d{2}\.\d{4}, \d{2}:\d{2} Uhr$/);
  assert.equal(modul.zeitText("kein Datum"), "Zeitpunkt unbekannt");
  assert.equal(modul.zeitText(null), "Zeitpunkt unbekannt");
});

test("Die Ansicht meldet sich unter dem Namen „verlauf“ an", function () {
  const { ansichten } = ladeModul();
  assert.equal(ansichten.length, 1);
  assert.equal(ansichten[0].name, "verlauf");
  assert.equal(ansichten[0].titel, "Verlauf");
  ["zeige", "vergiss", "beiNeuemStand"].forEach(function (haken) {
    assert.equal(typeof ansichten[0][haken], "function", haken);
  });
});

// X00013: Namen und Texte aus der Antwort stehen nur als Text im Dokument.
test("Die Datei setzt nie Markup aus Text", function () {
  const quelltext = readFileSync(join(wwwroot, "aufgabe-verlauf.js"), "utf8");
  [/\binnerHTML\b/, /\binsertAdjacentHTML\b/, /\bouterHTML\b/, /\bdocument\.write\b/, /\bsrcdoc\b/, /\bDOMParser\b/, /\beval\s*\(/, /\bnew Function\b/].forEach(function (muster) {
    assert.equal(muster.test(quelltext), false, String(muster));
  });
});
