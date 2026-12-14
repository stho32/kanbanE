"use strict";

// R00099 B0970/B0971: Test des Moduls ohne Browser (Treiber in-process): thema-start.js und vorlieben.js gegen ein gestelltes window.
// Angriffsmatrix I0163 I1–I13, I15, I16, G3, G4, G5, K3.
const assert = require("node:assert/strict");
const test = require("node:test");

const WURZEL = "../../Source/KanbanE.Web/wwwroot/";

function umgebung(inhalt, optionen = {}) {
  const attribute = new Map();
  const geschrieben = new Map();
  const parses = [];
  const ursprung = JSON.parse;
  const speicher = {
    getItem: schluessel => {
      if (optionen.lesenWirft) throw new Error("SecurityError");
      return inhalt[schluessel] ?? null;
    },
    setItem: (schluessel, wert) => {
      if (optionen.schreibenWirft) throw new Error("QuotaExceededError");
      geschrieben.set(schluessel, wert);
    }
  };
  const ereignisse = new Map();
  globalThis.document = {
    documentElement: {
      setAttribute: (name, wert) => attribute.set(name, wert),
      removeAttribute: name => attribute.delete(name)
    }
  };
  globalThis.window = {
    kanbanE: { sitzungsende: { registriere() {}, registriereSpeicher() {} } },
    localStorage: optionen.ohneSpeicher ? null : speicher,
    addEventListener: (art, behandler) => ereignisse.set(art, behandler)
  };
  JSON.parse = function (text, ...rest) {
    parses.push(text);
    return ursprung.call(this, text, ...rest);
  };
  return { attribute, geschrieben, parses, ereignisse, wiederherstellen: () => { JSON.parse = ursprung; } };
}

function ladeStart(inhalt, optionen) {
  const welt = umgebung(inhalt, optionen);
  delete require.cache[require.resolve(WURZEL + "thema-start.js")];
  require(WURZEL + "thema-start.js");
  welt.wiederherstellen();
  return welt;
}

function ladeVorlieben(inhalt, frage, optionen) {
  const welt = umgebung(inhalt, optionen);
  delete require.cache[require.resolve(WURZEL + "thema-start.js")];
  delete require.cache[require.resolve(WURZEL + "vorlieben.js")];
  require(WURZEL + "thema-start.js");
  const abgemeldet = [];
  globalThis.window.kanbanE.seite = { frage };
  globalThis.window.kanbanE.anmeldung = { zeigeSitzungAbgelaufen: () => abgemeldet.push(true) };
  require(WURZEL + "vorlieben.js");
  const ereignisliste = [];
  globalThis.window.kanbanE.vorlieben.beobachte(ereignis => ereignisliste.push(ereignis.art));
  welt.wiederherstellen();
  return Object.assign(welt, { vorlieben: globalThis.window.kanbanE.vorlieben, abgemeldet, ereignisliste });
}

const antwort = (status, inhalt = {}) => ({ status, inhalt, kopf: new Map() });

function verzoegert() {
  let erfuelle;
  const versprechen = new Promise(ok => { erfuelle = ok; });
  return { versprechen, erfuelle };
}

const spiegel = thema => ({ "kanbanE.anzeige": JSON.stringify({ thema }) });

test("Die Wörterliste des Browsers ist die des Servers (Themaregel): system, hell, dunkel in dieser Reihenfolge", () => {
  ladeStart({});
  assert.deepEqual(globalThis.window.kanbanE.thema.WOERTER, ["system", "hell", "dunkel"]);
});

test("I1: die drei Wörter ergeben light, dark und kein Attribut", () => {
  assert.equal(ladeStart(spiegel("dunkel")).attribute.get("data-theme"), "dark");
  assert.equal(ladeStart(spiegel("hell")).attribute.get("data-theme"), "light");
  assert.equal(ladeStart(spiegel("system")).attribute.has("data-theme"), false);
});

test("I2 bis I10: nichts Lesbares, kaputt, falsche Gestalt, Fremdwert, Injektion, vererbte Namen, englische Wörter ergeben kein Attribut", () => {
  const roh = [
    null, "", "{", "{\"thema\":", "undefined", "NaN", "[object Object]", "{'thema':'dunkel'}", "}{",
    "null", "\"dunkel\"", "123", "true", "[]", "[\"dunkel\"]", "[{\"thema\":\"dunkel\"}]", "{}", "{\"andere\":\"dunkel\"}",
    ...["x", "Hell", "HELL", "Dunkel", "dark", "light", "", " dunkel", "dunkel ", "dunkel\n", "dunkel\u0000", "ｄｕｎｋｅｌ", "d".repeat(10000)].map(wert => JSON.stringify({ thema: wert })),
    ...["dark\" onmouseover=\"window.__x=1", "dark\" style=\"background:url(//evil)", "<img src=x onerror=window.__x=1>", "javascript:window.__x=1", "dark;x"]
      .map(wert => JSON.stringify({ thema: wert })),
    ...["constructor", "toString", "valueOf", "hasOwnProperty", "__proto__", "__defineGetter__", "isPrototypeOf"].map(wert => JSON.stringify({ thema: wert })),
    "{\"__proto__\":{\"thema\":\"dunkel\"}}", "{\"constructor\":{\"prototype\":{\"thema\":\"dunkel\"}}}"
  ];
  for (const text of roh) {
    const welt = ladeStart(text === null ? {} : { "kanbanE.anzeige": text });
    assert.equal(welt.attribute.size, 0, String(text).slice(0, 40));
    assert.equal({}.thema, undefined, "Prototyp unverschmutzt");
  }
});

test("I8: die Zuordnung selbst kennt nur hell und dunkel, keinen vererbten Namen", () => {
  const welt = ladeStart({});
  const zuordnung = globalThis.window.kanbanE.thema.attributFuer;
  assert.equal(zuordnung("hell"), "light");
  assert.equal(zuordnung("dunkel"), "dark");
  for (const wort of ["system", "constructor", "toString", "valueOf", "hasOwnProperty", "__proto__", "__defineGetter__", "isPrototypeOf", "light", "dark", "", null, undefined, 1]) {
    assert.equal(zuordnung(wort), null, String(wort));
  }
  assert.equal(welt.attribute.size, 0);
});

test("I4: die Länge wird vor JSON.parse geprüft, ein langer Text erreicht JSON.parse nie", () => {
  for (const text of ["x".repeat(1_048_576), "[".repeat(10_000), "{\"thema\":\"" + "d".repeat(1_048_576) + "\"}", "{\"thema\":\"dunkel\"}" + " ".repeat(300)]) {
    const welt = ladeStart({ "kanbanE.anzeige": text });
    assert.equal(welt.attribute.size, 0);
    assert.deepEqual(welt.parses, [], "JSON.parse wurde nie aufgerufen");
  }
});

test("I11: ein Speicher, der wirft, fehlt oder null ist, lässt das Startskript still durchlaufen", () => {
  assert.equal(ladeStart({}, { lesenWirft: true }).attribute.size, 0);
  assert.equal(ladeStart({}, { ohneSpeicher: true }).attribute.size, 0);
});

test("I11: ein volles Schreiben lässt die Wahl wirksam und wirft nicht", async () => {
  const welt = ladeVorlieben({}, async () => antwort(200, { thema: "dunkel" }), { schreibenWirft: true });
  await welt.vorlieben.setze("thema", "dunkel");
  assert.equal(welt.attribute.get("data-theme"), "dark");
});

test("I12: der Spiegel enthält genau ein Feld mit einem der drei Wörter, sonst nichts im Gerät", async () => {
  const welt = ladeVorlieben({}, async () => antwort(200, { thema: "hell" }));
  welt.vorlieben.anwenden({ thema: "dunkel", anmeldename: "mi", kennung: 7 });
  await welt.vorlieben.setze("thema", "hell");
  assert.deepEqual([...welt.geschrieben.keys()], ["kanbanE.anzeige"]);
  for (const wert of welt.geschrieben.values()) {
    assert.deepEqual(Object.keys(JSON.parse(wert)), ["thema"]);
    assert.ok(["system", "hell", "dunkel"].includes(JSON.parse(wert).thema));
  }
});

test("I13: ein Satz, der nicht zum Vertrag passt, ändert weder Attribut noch Spiegel noch löst er etwas aus", () => {
  const welt = ladeVorlieben(spiegel("dunkel"), async () => antwort(200));
  welt.vorlieben.anwenden({ thema: "dunkel" });
  const vorher = [welt.attribute.get("data-theme"), welt.geschrieben.get("kanbanE.anzeige"), welt.ereignisliste.length];
  const saetze = [{ thema: "x" }, { thema: "dark\" onload=window.__x=1" }, { thema: null }, { thema: "constructor" }, null, undefined, {}, { vorlieben: null },
    "dunkel", [], { thema: ["hell"] }, Object.create({ thema: "hell" })];
  for (const satz of saetze) {
    welt.vorlieben.anwenden(satz);
    assert.deepEqual([welt.attribute.get("data-theme"), welt.geschrieben.get("kanbanE.anzeige"), welt.ereignisliste.length], vorher, JSON.stringify(satz));
  }
});

test("Server gewinnt: der Satz des Servers stellt um, schreibt den Spiegel und meldet es", () => {
  const welt = ladeVorlieben(spiegel("hell"), async () => antwort(200));
  welt.vorlieben.anwenden({ thema: "dunkel" });
  assert.equal(welt.attribute.get("data-theme"), "dark");
  assert.equal(welt.geschrieben.get("kanbanE.anzeige"), "{\"thema\":\"dunkel\"}");
  welt.vorlieben.anwenden({ thema: "system" });
  assert.equal(welt.attribute.has("data-theme"), false);
  assert.deepEqual(welt.ereignisliste, ["angewendet", "angewendet"]);
});

test("Eine Wahl wirkt sofort, schreibt den Spiegel und sendet genau einen PATCH mit dem Wort", async () => {
  const gesendet = [];
  const welt = ladeVorlieben({}, async (pfad, optionen) => { gesendet.push([pfad, optionen]); return antwort(200, { thema: "hell" }); });
  const fertig = welt.vorlieben.setze("thema", "hell");
  assert.equal(welt.attribute.get("data-theme"), "light", "vor der Antwort");
  await fertig;
  assert.equal(gesendet.length, 1);
  assert.equal(gesendet[0][0], "/api/wer/vorlieben");
  assert.equal(gesendet[0][1].method, "PATCH");
  assert.equal(gesendet[0][1].body, "{\"thema\":\"hell\"}");
  assert.deepEqual(welt.ereignisliste, ["speichert", "gespeichert"]);
});

test("Ein unbekanntes Feld oder Wort sendet nichts", async () => {
  let aufrufe = 0;
  const welt = ladeVorlieben({}, async () => { aufrufe++; return antwort(200); });
  await welt.vorlieben.setze("thema", "Hell");
  await welt.vorlieben.setze("signaleOben", "dunkel");
  await welt.vorlieben.setze("thema", "constructor");
  assert.equal(aufrufe, 0);
  assert.equal(welt.attribute.size, 0);
});

test("Scheitert das Sichern (503, Netzfehler, 400 mit Markup), kehrt die Anzeige zum bestätigten Stand zurück und meldet es", async () => {
  for (const schlecht of [antwort(503, { fehler: "vorlieben.ueberlastet" }), antwort(0), antwort(400, { fehler: "<img src=x onerror=window.__x=1>" }), antwort(500)]) {
    const welt = ladeVorlieben({}, async () => schlecht);
    welt.vorlieben.anwenden({ thema: "hell" });
    await welt.vorlieben.setze("thema", "dunkel");
    assert.equal(welt.attribute.get("data-theme"), "light", "zurück auf Hell");
    assert.equal(welt.geschrieben.get("kanbanE.anzeige"), "{\"thema\":\"hell\"}");
    assert.deepEqual(welt.ereignisliste, ["angewendet", "speichert", "nicht-gespeichert"]);
    assert.equal(welt.vorlieben.thema(), "hell");
  }
});

test("G3: Dunkel, dann gleich System, nur die erste Sicherung scheitert spät: es bleibt System und nichts wird zurückgenommen", async () => {
  const erste = verzoegert();
  let nummer = 0;
  const welt = ladeVorlieben({}, async () => (++nummer === 1 ? erste.versprechen : antwort(200, { thema: "system" })));
  welt.vorlieben.anwenden({ thema: "hell" });
  const a = welt.vorlieben.setze("thema", "dunkel");
  const b = welt.vorlieben.setze("thema", "system");
  await b;
  erste.erfuelle(antwort(503));
  await a;
  assert.equal(welt.vorlieben.thema(), "system");
  assert.equal(welt.attribute.has("data-theme"), false);
  assert.equal(welt.ereignisliste.includes("nicht-gespeichert"), false);
});

test("G4: ein spätes Lesen mit altem Thema überschreibt keine jüngere Wahl, solange ihre Sicherung offen ist", async () => {
  const offen = verzoegert();
  const welt = ladeVorlieben({}, async () => offen.versprechen);
  welt.vorlieben.anwenden({ thema: "hell" });
  const wahl = welt.vorlieben.setze("thema", "dunkel");
  welt.vorlieben.anwenden({ thema: "hell" });
  assert.equal(welt.attribute.get("data-theme"), "dark");
  offen.erfuelle(antwort(200, { thema: "dunkel" }));
  await wahl;
  welt.vorlieben.anwenden({ thema: "dunkel" });
  assert.equal(welt.attribute.get("data-theme"), "dark");
});

test("K3: endet die Sitzung beim Sichern (401), steht die Anmeldeseite und der Spiegel bleibt ohne Servertext", async () => {
  const welt = ladeVorlieben({}, async () => antwort(401, { fehler: "<img src=x>" }));
  welt.vorlieben.anwenden({ thema: "hell" });
  await welt.vorlieben.setze("thema", "dunkel");
  assert.deepEqual(welt.abgemeldet, [true]);
  assert.match(welt.geschrieben.get("kanbanE.anzeige"), /^\{"thema":"(hell|dunkel)"\}$/);
});

test("I15 und I16, G5: das storage-Ereignis folgt nur dem eigenen Schlüssel mit geprüftem Wert und sendet nie", async () => {
  let gesendet = 0;
  const welt = ladeVorlieben({}, async () => { gesendet++; return antwort(200); });
  const ereignis = welt.ereignisse.get("storage");
  ereignis({ key: "kanbanE.info.x", newValue: "{\"thema\":\"dunkel\"}" });
  ereignis({ key: null, newValue: null });
  assert.equal(welt.attribute.size, 0);
  for (const neu of ["{\"thema\":\"x\"}", "{\"thema\":\"constructor\"}", "{", "null", null, "x".repeat(1000), "{\"thema\":\"dark\\\" onload=window.__x=1\"}"]) {
    ereignis({ key: "kanbanE.anzeige", newValue: neu });
    assert.equal(welt.attribute.size, 0, String(neu).slice(0, 30));
  }
  ereignis({ key: "kanbanE.anzeige", newValue: "{\"thema\":\"dunkel\"}" });
  assert.equal(welt.attribute.get("data-theme"), "dark");
  assert.equal(gesendet, 0);
  assert.equal(welt.geschrieben.size, 0, "kein Schreib-Echo in den Spiegel");
});

// Nacharbeit I0163 (Code-Review Muss, UX M2): Wahlen desselben Tabs erreichen die Datenbank in Wahlreihenfolge. Der Fake hält einen Serverstand
// und schreibt beim Eintreffen der Anfrage; eine Anfrage lässt sich vor dem Schreiben anhalten (Tor). Nichts hier wartet auf Zeit.
function zustandsbehafteterServer(startwert, regeln = {}) {
  const server = { wert: startwert, anfragen: [], tore: new Map() };
  server.frage = async (pfad, optionen) => {
    const nr = server.anfragen.length + 1;
    const wort = JSON.parse(optionen.body).thema;
    server.anfragen.push(wort);
    if (server.tore.has(nr)) await server.tore.get(nr).versprechen;
    if (regeln.scheitert && regeln.scheitert(nr, wort)) return antwort(503, { fehler: "vorlieben.ueberlastet" });
    server.wert = wort;
    return antwort(200, { thema: wort });
  };
  server.haltAn = nr => { const tor = verzoegert(); server.tore.set(nr, tor); return tor.erfuelle; };
  return server;
}

// Eine frische Sitzung liest den Serverstand wie GET /api/wer.
function frischeSitzung(server) {
  const welt = ladeVorlieben({}, async () => antwort(200));
  welt.vorlieben.anwenden({ thema: server.wert });
  return welt.vorlieben.thema();
}

test("M2: hell gespeichert, sofort dunkel, dann system, die erste Anfrage vor dem Schreiben angehalten: zwei erfolgreiche Sicherungen ergeben system in Anzeige, Spiegel und frischer Sitzung", async () => {
  const server = zustandsbehafteterServer("hell");
  const gibErsteFrei = server.haltAn(1);
  const welt = ladeVorlieben({}, server.frage);
  welt.vorlieben.anwenden({ thema: "hell" });

  const erste = welt.vorlieben.setze("thema", "dunkel");
  const zweite = welt.vorlieben.setze("thema", "system");
  assert.equal(welt.vorlieben.thema(), "system", "die Anzeige wirkt sofort");
  gibErsteFrei();
  await Promise.all([erste, zweite]);

  assert.equal(server.wert, "system", "der Server hält die jüngste Wahl, nicht die ältere");
  assert.equal(welt.vorlieben.thema(), "system");
  assert.equal(welt.attribute.has("data-theme"), false);
  assert.equal(welt.geschrieben.get("kanbanE.anzeige"), "{\"thema\":\"system\"}");
  assert.equal(frischeSitzung(server), "system");
  assert.equal(welt.ereignisliste.includes("nicht-gespeichert"), false);
  assert.equal(welt.ereignisliste.at(-1), "gespeichert");
});

test("M2: die Schreibvorgänge laufen nacheinander, nie zwei Anfragen zugleich unterwegs; Zwischenwahlen entfallen", async () => {
  let unterwegs = 0;
  let hoechstens = 0;
  const server = zustandsbehafteterServer("hell");
  const gibErsteFrei = server.haltAn(1);
  const welt = ladeVorlieben({}, async (pfad, optionen) => {
    unterwegs++;
    hoechstens = Math.max(hoechstens, unterwegs);
    try { return await server.frage(pfad, optionen); } finally { unterwegs--; }
  });
  welt.vorlieben.anwenden({ thema: "hell" });

  const lauf = welt.vorlieben.setze("thema", "dunkel");
  welt.vorlieben.setze("thema", "system");
  welt.vorlieben.setze("thema", "hell");
  welt.vorlieben.setze("thema", "dunkel");
  assert.deepEqual(server.anfragen, ["dunkel"], "nur die erste Anfrage ist unterwegs, die übrigen warten");
  gibErsteFrei();
  await lauf;

  assert.equal(hoechstens, 1);
  assert.deepEqual(server.anfragen, ["dunkel", "dunkel"], "nach der ersten geht nur die jüngste offene Wahl hinaus");
  assert.equal(server.wert, "dunkel");
});

test("M2: scheitert nur die jüngste Sicherung, bleibt alles dunkel und Nicht gespeichert wird gemeldet", async () => {
  const server = zustandsbehafteterServer("hell", { scheitert: nr => nr === 2 });
  const gibErsteFrei = server.haltAn(1);
  const welt = ladeVorlieben({}, server.frage);
  welt.vorlieben.anwenden({ thema: "hell" });

  const erste = welt.vorlieben.setze("thema", "dunkel");
  const zweite = welt.vorlieben.setze("thema", "system");
  gibErsteFrei();
  await Promise.all([erste, zweite]);

  assert.equal(server.wert, "dunkel");
  assert.equal(welt.vorlieben.thema(), "dunkel", "Anzeige");
  assert.equal(welt.attribute.get("data-theme"), "dark");
  assert.equal(welt.geschrieben.get("kanbanE.anzeige"), "{\"thema\":\"dunkel\"}", "Spiegel");
  assert.equal(frischeSitzung(server), "dunkel", "frische Sitzung");
  assert.equal(welt.ereignisliste.at(-1), "nicht-gespeichert");
});

test("M2: scheitert die erste Sicherung und eine jüngere ist offen, geht die jüngere hinaus und gewinnt; die Rücknahme entfällt", async () => {
  const server = zustandsbehafteterServer("hell", { scheitert: nr => nr === 1 });
  const gibErsteFrei = server.haltAn(1);
  const welt = ladeVorlieben({}, server.frage);
  welt.vorlieben.anwenden({ thema: "hell" });

  const erste = welt.vorlieben.setze("thema", "dunkel");
  const zweite = welt.vorlieben.setze("thema", "system");
  gibErsteFrei();
  await Promise.all([erste, zweite]);

  assert.equal(server.wert, "system");
  assert.equal(welt.vorlieben.thema(), "system");
  assert.equal(welt.ereignisliste.includes("nicht-gespeichert"), false);
});

test("M2: eine späte Lesung (anwenden) während der wartenden Wahl ändert nichts, danach gilt der Server", async () => {
  const server = zustandsbehafteterServer("hell");
  const gibErsteFrei = server.haltAn(1);
  const welt = ladeVorlieben({}, server.frage);
  welt.vorlieben.anwenden({ thema: "hell" });
  const erste = welt.vorlieben.setze("thema", "dunkel");
  const zweite = welt.vorlieben.setze("thema", "system");
  welt.vorlieben.anwenden({ thema: "hell" });
  assert.equal(welt.vorlieben.thema(), "system", "solange eine Wahl wartet, wirkt die Lesung nicht");
  gibErsteFrei();
  await Promise.all([erste, zweite]);
  welt.vorlieben.anwenden({ thema: "system" });
  assert.equal(welt.vorlieben.thema(), "system");
});

// Nacharbeit 2 I0163 (Code-Review Muss): eine wartende Wahl gehört zu ihrer Sitzung. Endet die Sitzung (Abmelden, 401), wird sie verworfen,
// und die späte Antwort der alten Sitzung berührt Anzeige, Spiegel und Reihe der neuen nicht. Kein Schritt wartet auf Zeit.
async function sitzungswechselMitWartenderWahl() {
  const server = zustandsbehafteterServer("hell");
  const gibErsteFrei = server.haltAn(1);
  const welt = ladeVorlieben({}, server.frage);
  welt.vorlieben.anwenden({ thema: "hell" });
  const erste = welt.vorlieben.setze("thema", "dunkel");
  const zweite = welt.vorlieben.setze("thema", "system");
  assert.deepEqual(server.anfragen, ["dunkel"], "die zweite Wahl wartet");

  welt.vorlieben.beendeSitzung();
  server.wert = "hell";
  welt.vorlieben.anwenden({ thema: "hell" });
  const ereignisseVorher = welt.ereignisliste.length;
  const spiegelVorher = welt.geschrieben.get("kanbanE.anzeige");

  gibErsteFrei();
  await Promise.all([erste, zweite]);
  return { server, welt, ereignisseVorher, spiegelVorher };
}

test("N2: Sitzungswechsel mit wartender Wahl, alte Antwort erfolgreich: kein alter Auftrag an die neue Sitzung, Anzeige und Spiegel bleiben bei hell", async () => {
  const { server, welt, ereignisseVorher, spiegelVorher } = await sitzungswechselMitWartenderWahl();
  assert.deepEqual(server.anfragen, ["dunkel"], "die wartende Wahl 'system' geht nie hinaus");
  assert.equal(welt.vorlieben.thema(), "hell");
  assert.equal(welt.attribute.get("data-theme"), "light");
  assert.equal(welt.geschrieben.get("kanbanE.anzeige"), spiegelVorher);
  assert.equal(spiegelVorher, "{\"thema\":\"hell\"}");
  assert.equal(welt.ereignisliste.length, ereignisseVorher, "die alte Antwort meldet nichts");
  assert.equal(frischeSitzung({ wert: "hell" }), "hell");
});

test("N2: Sitzungswechsel mit wartender Wahl, alte Antwort 401: keine Rücknahme, keine Abgelaufen-Meldung, neues Konto bleibt bei hell", async () => {
  const server = zustandsbehafteterServer("hell");
  const tor = verzoegert();
  const welt = ladeVorlieben({}, async (pfad, optionen) => { server.anfragen.push(JSON.parse(optionen.body).thema); return tor.versprechen; });
  welt.vorlieben.anwenden({ thema: "hell" });
  const erste = welt.vorlieben.setze("thema", "dunkel");
  const zweite = welt.vorlieben.setze("thema", "system");
  welt.vorlieben.beendeSitzung();
  welt.vorlieben.anwenden({ thema: "hell" });
  const ereignisseVorher = welt.ereignisliste.length;

  tor.erfuelle(antwort(401, { fehler: "x" }));
  await Promise.all([erste, zweite]);

  assert.deepEqual(server.anfragen, ["dunkel"]);
  assert.deepEqual(welt.abgemeldet, [], "die alte 401 meldet die neue Sitzung nicht als abgelaufen");
  assert.equal(welt.vorlieben.thema(), "hell");
  assert.equal(welt.attribute.get("data-theme"), "light");
  assert.equal(welt.geschrieben.get("kanbanE.anzeige"), "{\"thema\":\"hell\"}");
  assert.equal(welt.ereignisliste.length, ereignisseVorher);
});

test("N2: die neue Sitzung sichert ihre eigene Wahl sofort, auch solange die alte Anfrage noch unterwegs ist; die späte alte Antwort ändert nichts", async () => {
  const server = zustandsbehafteterServer("hell");
  const gibErsteFrei = server.haltAn(1);
  const welt = ladeVorlieben({}, server.frage);
  welt.vorlieben.anwenden({ thema: "hell" });
  const alte = welt.vorlieben.setze("thema", "dunkel");
  welt.vorlieben.beendeSitzung();
  welt.vorlieben.anwenden({ thema: "hell" });

  await welt.vorlieben.setze("thema", "system");
  assert.deepEqual(server.anfragen, ["dunkel", "system"]);
  gibErsteFrei();
  await alte;
  assert.equal(welt.vorlieben.thema(), "system");
  assert.equal(welt.geschrieben.get("kanbanE.anzeige"), "{\"thema\":\"system\"}");
  assert.equal(welt.ereignisliste.at(-1), "gespeichert");
});

test("N2 Kontrolle: ohne Sitzungswechsel geht die jüngste wartende Wahl weiter hinaus", async () => {
  const server = zustandsbehafteterServer("hell");
  const gibErsteFrei = server.haltAn(1);
  const welt = ladeVorlieben({}, server.frage);
  welt.vorlieben.anwenden({ thema: "hell" });
  const erste = welt.vorlieben.setze("thema", "dunkel");
  const zweite = welt.vorlieben.setze("thema", "system");
  gibErsteFrei();
  await Promise.all([erste, zweite]);
  assert.deepEqual(server.anfragen, ["dunkel", "system"]);
  assert.equal(server.wert, "system");
  assert.equal(welt.vorlieben.thema(), "system");
});

test("N2: die späte alte Antwort nimmt der neuen Sitzung keine wartende Wahl ab: die neue Reihe bleibt strikt nacheinander", async () => {
  const server = zustandsbehafteterServer("hell");
  const gibAlteFrei = server.haltAn(1);
  const gibNeueErsteFrei = server.haltAn(2);
  const welt = ladeVorlieben({}, server.frage);
  welt.vorlieben.anwenden({ thema: "hell" });
  const alte = welt.vorlieben.setze("thema", "dunkel");
  welt.vorlieben.beendeSitzung();
  welt.vorlieben.anwenden({ thema: "hell" });
  const neueErste = welt.vorlieben.setze("thema", "system");
  const neueZweite = welt.vorlieben.setze("thema", "hell");
  assert.deepEqual(server.anfragen, ["dunkel", "system"]);

  gibAlteFrei();
  await alte;
  assert.deepEqual(server.anfragen, ["dunkel", "system"], "die alte Schleife sendet die wartende Wahl der neuen Sitzung nicht neben deren laufender Anfrage");
  gibNeueErsteFrei();
  await Promise.all([neueErste, neueZweite]);
  assert.deepEqual(server.anfragen, ["dunkel", "system", "hell"]);
  assert.equal(server.wert, "hell");
});

test("Tastenwahl wirkt sofort, unabhängig vom Thema und ohne Gerätespiegel", async () => {
  const erste = verzoegert();
  const koerper = [];
  const welt = ladeVorlieben({}, (weg, anfrage) => {
    assert.equal(weg, "/api/wer/vorlieben");
    assert.equal(anfrage.method, "PATCH");
    const satz = JSON.parse(anfrage.body);
    koerper.push(satz);
    if (koerper.length === 1) return erste.versprechen;
    return antwort(200, { thema: "hell", tastenkuerzel: true });
  });
  const register = [];
  window.kanbanE.tasten = { setzeZeichenkuerzel: an => register.push(an) };
  const v = welt.vorlieben;
  v.anwenden({ thema: "dunkel" });
  assert.equal(v.tastenkuerzel(), true);
  const fertig = v.waehleTastenkuerzel(false);
  assert.equal(register.at(-1), false);
  assert.equal(v.tastenkuerzel(), false);
  await v.setze("thema", "hell");
  assert.equal(v.tastenkuerzel(), false);
  await v.waehleTastenkuerzel(true);
  assert.deepEqual(koerper, [{ tastenkuerzel: false }, { thema: "hell" }]);
  erste.erfuelle(antwort(503));
  await fertig;
  assert.equal(register.at(-1), true);
  assert.equal(koerper.length, 3);
  assert.deepEqual(koerper[2], { tastenkuerzel: true });
  assert.equal(welt.ereignisliste.includes("nicht-gespeichert"), false);
  assert.deepEqual([...welt.geschrieben], [["kanbanE.anzeige", '{"thema":"hell"}']]);
});

test("Fehlschlag zieht Register und Schalter auf den bestätigten Stand zurück", async () => {
  for (const status of [500, 0, 408, 401, 200]) {
    const welt = ladeVorlieben({}, () => antwort(status, { tastenkuerzel: "false" }));
    const register = [];
    window.kanbanE.tasten = { setzeZeichenkuerzel: an => register.push(an) };
    const v = welt.vorlieben;
    const meldungen = [];
    v.beobachte(e => meldungen.push(e));
    v.anwenden({ thema: "dunkel", tastenkuerzel: true });
    await v.waehleTastenkuerzel(false);
    assert.deepEqual(register.slice(-2), [false, true]);
    assert.equal(v.tastenkuerzel(), true);
    assert.equal(meldungen.at(-1).art, "nicht-gespeichert");
    assert.equal(meldungen.at(-1).feld, "tastenkuerzel");
    assert.equal(welt.abgemeldet.length, Number(status === 401));
    v.anwenden({ thema: "hell", tastenkuerzel: false });
    for (const wert of ["true", 0, null]) v.anwenden({ thema: "hell", tastenkuerzel: wert });
    assert.equal(v.tastenkuerzel(), false);
    assert.deepEqual([...welt.geschrieben], [["kanbanE.anzeige", '{"thema":"hell"}']]);
  }
});
