"use strict";

const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { runInNewContext } = require("node:vm");
const test = require("node:test");

const window = { kanbanE: { navigation: { registriereZiel() {} }, sitzungsende: { registriere() {}, registriereSpeicher() {} } } };
for (const datei of ["maske-bausteine", "board-eintrag", "boards"]) {
  const quelle = require.resolve(`../../Source/KanbanE.Web/wwwroot/${datei}.js`);
  runInNewContext(readFileSync(quelle, "utf8"), { window, URLSearchParams });
}
const boards = window.kanbanE.boards;

for (const [rolle, ueberSuperadmin, erwartet] of [
  ["administrator", false, "Administrator"], ["bearbeiten", false, "Bearbeiter"],
  ["eingeladen", false, "Eingeladen"], ["administrator", true, "über Superadmin"]
]) {
  test(`Zeile für ${erwartet} zeigt die eigene Nutzung und alle Karten`, () => {
    const titel = "<img src=x onerror=alert(1)>";
    const board = { slug: "altsystem", titel, rolle, ueberSuperadmin, karten: 17, kennung: "alt", zuletztBenutztAm: "2026-12-08T09:14:00" };
    const zeile = boards.zeile(board);
    assert.equal(zeile.ziel, "#/board/altsystem");
    assert.equal(zeile.titel, titel);
    assert.equal(zeile.adresse, "Adresse: altsystem");
    assert.deepEqual({ ...zeile.daten }, {
      "Eigene Rolle": erwartet, "Karten gesamt": 17, "Zuletzt benutzt": "08.12.2026, 09:14", Nummernkreis: "alt"
    });
  });
}

test("Ohne Nutzung, ohne Karten und mit ungültiger Adresse bleibt die Zeile ohne Verweis", () => {
  for (const slug of [null, "../a", "x-", "-x", "a/b", "a".repeat(41)]) {
    const zeile = boards.zeile({ slug, karten: 0, zuletztBenutztAm: null });
    assert.equal(zeile.ziel, null);
    assert.equal(zeile.daten["Karten gesamt"], 0);
    assert.equal(zeile.daten["Zuletzt benutzt"], "Nie benutzt");
  }
  assert.equal(boards.zeile({ slug: "a".repeat(40) }).ziel, "#/board/" + "a".repeat(40));
});

test("Erste Seite, Titel und angehängte Seite haben genau eine Sortierung", () => {
  assert.equal(boards.abfrage("", "zuletzt", 1), "zustand=aktiv&sortierung=zuletzt&seite=1&proSeite=25");
  assert.equal(boards.abfrage("  ", "titel", 2), "zustand=aktiv&sortierung=titel&seite=2&proSeite=25");
});

test("Trefferfolge statt Sortierung, einzeilig, maximal 100 Codepunkte", () => {
  assert.equal(boards.abfrage(" Alt ", "titel", 1), "zustand=aktiv&q=Alt&seite=1&proSeite=25");
  const text = "𐐀".repeat(98) + "&+";
  const werte = new URLSearchParams(boards.abfrage(text + "Z", "titel", 2));
  assert.equal(werte.get("q"), text);
  assert.equal(werte.get("seite"), "2");
  assert.equal(werte.has("sortierung"), false);
});

for (const rolle of ["administrator", "bearbeiten", "eingeladen", "unbekannt"]) {
  for (const ueberSuperadmin of [true, false]) {
    test(`Zeilenaktionen für ${rolle}, über Superadmin: ${ueberSuperadmin}`, () => {
      const alle = ["Öffnen", "Einrichten", "Duplizieren …", "Archivieren …", "Löschen …"];
      const erwartet = ueberSuperadmin || rolle === "administrator" ? alle : [];
      const zeile = boards.zeile({ rolle, ueberSuperadmin, slug: "bau", titel: "Bau" });
      assert.deepEqual(Array.from(zeile.aktionen), erwartet);
    });
  }
}

const eintrag = {
  slug: "altsystem", titel: "Altsystem", karten: 3, rolle: "administrator",
  archiviertAm: "2026-12-08T10:30:00", archiviertVon: { kuerzel: "mi", name: "Mira Imhof" }
};

test("Archivabfrage behält den Zustand bei der Suche", () => {
  assert.equal(boards.abfrage("", "zuletzt", 1, "archiviert"), "zustand=archiviert&sortierung=zuletzt&seite=1&proSeite=25");
  assert.equal(boards.abfrage("Alt", "titel", 1, "archiviert"), "zustand=archiviert&q=Alt&seite=1&proSeite=25");
});

test("Archivzeile ohne Link verlangt Zeitpunkt und Person", () => {
  const zeile = boards.zeile(eintrag, "archiviert");
  assert.equal(zeile.ziel, null);
  assert.equal(zeile.vermerk, "Archiviert von Mira Imhof (mi) am 08.12.2026 um 10:30 Uhr");
  for (const fehler of [{ archiviertAm: null }, { archiviertAm: "?" }, { archiviertVon: { name: "Mira" } },
    { archiviertVon: { kuerzel: "mi" } }, { slug: "../weg" }, { karten: -1 }]) {
    assert.equal(boards.zeile({ ...eintrag, ...fehler }, "archiviert"), null);
  }
});

test("Im Archiv nur Zurückholen und Löschen für die Verwaltung", () => {
  for (const rolle of ["administrator", "bearbeiten", "eingeladen", "unbekannt"]) {
    for (const ueberSuperadmin of [true, false]) {
      const zeile = boards.zeile({ ...eintrag, rolle, ueberSuperadmin }, "archiviert");
      const erwartet = ueberSuperadmin || rolle === "administrator" ? ["Zurückholen", "Löschen …"] : [];
      assert.deepEqual(Array.from(zeile.aktionen), erwartet);
    }
  }
});

test("Die Oberfläche enthält keinen zweiten Archivleseweg", () => {
  const { readdirSync } = require("node:fs");
  const ordner = require("node:path").dirname(require.resolve("../../Source/KanbanE.Web/wwwroot/boards.js"));
  for (const datei of readdirSync(ordner).filter(name => /\.(js|html)$/.test(name))) {
    assert.doesNotMatch(readFileSync(`${ordner}/${datei}`, "utf8"), /\/api\/archivierte-boards|archiv-seite/, datei);
  }
});
