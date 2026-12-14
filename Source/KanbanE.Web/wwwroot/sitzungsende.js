// Das eine Tor, durch das jeder Weg zum Anmeldeformular geht (I0255, A00150, ADR-0095): jedes Modul mit sitzungsgebundenem Zustand meldet sein
// `verwirf` hier an, jede Zugriffsstelle auf den Browserspeicher ihren Präfix. `beende` räumt alles — und ist wiederholbar: jeder Aufruf erhöht die Epoche, bricht die laufenden
// Fragen der alten Epoche ab und räumt erneut, damit ein spät eintreffender Rest beim nächsten Aufruf erwischt wird (ein Einmal-Schalter machte jeden späten Fund dauerhaft).
(function () {
  "use strict";

  const kanbanE = window.kanbanE = window.kanbanE || {};
  const WURZEL = "kanbanE.";
  // Was beim Sitzungsende im Browserspeicher bleibt, mit Grund: das Thema ist eine Gerätewahl ohne Inhalt (R00099), kein Boardinhalt.
  const AUSNAHMEN = new Map([["kanbanE.anzeige", "Thema der Anzeige: Gerätewahl ohne Inhalt (R00099, ADR-0060)"]]);
  const verwerfer = [];
  const praefixe = [];
  let epoche = 0;
  let abbruch = new AbortController();
  let laeuft = false;

  function registriere(name, verwirf) {
    if (typeof name !== "string" || name === "" || typeof verwirf !== "function") {
      throw new TypeError("sitzungsende.registriere braucht einen Namen und eine Funktion");
    }

    verwerfer.push({ name, verwirf });
  }

  function registriereSpeicher(praefix) {
    if (typeof praefix !== "string" || praefix === "") {
      throw new TypeError("sitzungsende.registriereSpeicher braucht einen Präfix");
    }

    praefixe.push(praefix);
  }

  function istZuRaeumen(schluessel) {
    if (AUSNAHMEN.has(schluessel)) {
      return false;
    }

    // Die Gegenliste: ein vergessener Präfix heißt „zu viel gelöscht“ statt „Leck“; ein künftiger bleibender Schlüssel gehört in die Ausnahmeliste.
    return schluessel.startsWith(WURZEL) || praefixe.some(praefix => schluessel.startsWith(praefix));
  }

  function raeumeSpeicher() {
    try {
      const speicher = window.localStorage;
      const schluessel = [];
      for (let stelle = 0; stelle < speicher.length; stelle += 1) {
        schluessel.push(speicher.key(stelle));
      }

      schluessel.filter(istZuRaeumen).forEach(name => speicher.removeItem(name));
    } catch (fehler) {
      // Privatmodus oder gesperrter Speicher: dann steht dort auch nichts, was zu räumen wäre.
    }

    try {
      window.sessionStorage.clear();
    } catch (fehler) {
      // wie oben
    }
  }

  function beende() {
    if (laeuft) {
      return { fehler: 0 };
    }

    laeuft = true;
    let fehler = 0;
    try {
      epoche += 1;
      const alter = abbruch;
      abbruch = new AbortController();
      alter.abort();
      for (const eintrag of verwerfer.slice().reverse()) {
        try {
          eintrag.verwirf();
        } catch (ausnahme) {
          fehler += 1;
          console.error("sitzungsende.verwirf-fehlgeschlagen " + eintrag.name);
        }
      }

      raeumeSpeicher();
    } finally {
      laeuft = false;
    }

    return { fehler };
  }

  kanbanE.sitzungsende = { registriere, registriereSpeicher, beende, epoche: () => epoche, abbruchsignal: () => abbruch.signal };
}());
