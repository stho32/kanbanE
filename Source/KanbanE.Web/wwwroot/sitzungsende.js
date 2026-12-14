// Das eine Tor, durch das jeder Weg zum Anmeldeformular geht (I0255, A00150, ADR-0095): jedes Modul mit sitzungsgebundenem Zustand meldet sein
// `verwirf` hier an, jede Zugriffsstelle auf den Browserspeicher ihren Präfix. `beende` räumt alles — und ist wiederholbar: jeder Aufruf erhöht die Epoche, bricht die laufenden
// Fragen der alten Epoche ab und räumt erneut, damit ein spät eintreffender Rest beim nächsten Aufruf erwischt wird (ein Einmal-Schalter machte jeden späten Fund dauerhaft).
(function () {
  "use strict";

  const kanbanE = window.kanbanE = window.kanbanE || {};
  const WURZEL = "kanbanE.";
  // Was beim Sitzungsende im Browserspeicher bleibt, mit Grund: das Thema ist eine Gerätewahl ohne Inhalt (R00099), kein Boardinhalt.
  const AUSNAHMEN = new Map([["kanbanE.anzeige", "Thema der Anzeige: Gerätewahl ohne Inhalt (R00099, ADR-0060)"]]);
  // Was ein Knoten im ausgelieferten Markup (nach dem Aufbau durch die Module, vor der ersten Sitzung) trug und was beim Sitzungsende dorthin zurückkehrt: Text,
  // inhaltstragende Attribute, Eingabewerte. Der Rest bleibt, wie ihn das Modul verwirft (Sichtbarkeit, Listenzeilen).
  const INHALTSATTRIBUTE = ["aria-label", "aria-description", "aria-valuetext", "title", "href", "src", "placeholder", "alt", "value"];
  const ruhezustand = new WeakMap();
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

  function istInhaltsattribut(name) {
    return INHALTSATTRIBUTE.includes(name) || name.startsWith("data-");
  }

  // Die Ansichtsbereiche, die Inhalt einer Sitzung tragen können: alles in `main` außer dem Anmeldeformular (es gehört dem Nachfolger), die Info und jeder Dialog.
  function inhaltswurzeln() {
    const kandidaten = document.querySelectorAll("main > *, #info-bereich, dialog");
    return Array.from(kandidaten).filter(knoten => knoten.id !== "anmelden");
  }

  function nimmAuf(knoten) {
    const aufnahme = { kinder: Array.from(knoten.childNodes) };
    if (knoten.nodeType === Node.ELEMENT_NODE) {
      aufnahme.attribute = new Map(Array.from(knoten.attributes).filter(attribut => istInhaltsattribut(attribut.name)).map(attribut => [attribut.name, attribut.value]));
      aufnahme.wert = knoten.defaultValue;
      aufnahme.angehakt = knoten.defaultChecked;
    } else {
      aufnahme.daten = knoten.data;
    }

    ruhezustand.set(knoten, aufnahme);
    aufnahme.kinder.forEach(nimmAuf);
  }

  // Der Ruhezustand ist das, was die Oberfläche ohne Sitzung zeigt: das Markup mit allem, was die Module beim Laden dazu aufbauen. Das Tor merkt ihn sich einmal, sobald das
  // Dokument gelesen ist (vor jeder Antwort des Servers), und stellt ihn bei jedem Sitzungsende wieder her — auch für Knoten, deren Modul das Verwerfen vergessen hat.
  function merkeRuhezustand() {
    if (typeof Node === "undefined" || typeof document === "undefined" || typeof document.querySelectorAll !== "function") {
      return;
    }

    inhaltswurzeln().forEach(nimmAuf);
  }

  function istText(knoten) {
    return knoten.nodeType === Node.TEXT_NODE || knoten.nodeType === Node.COMMENT_NODE;
  }

  function sindDieselben(aktuelle, ruhende) {
    return aktuelle.length === ruhende.length && aktuelle.every((knoten, stelle) => knoten === ruhende[stelle]);
  }

  // Die Kinder eines Elements kehren zurück, wie das Dokument sie trug. Unter `main` gehört jeder Knoten, den das Dokument beim Laden nicht trug, der Sitzung (Listenzeilen,
  // Auswahloptionen, Meldungen) und geht mit ihr. Die Dialoge hinter `main` bauen einzelne Bereiche beim ersten Zeigen und merken sich das (aufgabe-fenster): dort ersetzt
  // das Tor nur Inhalt, der ganz aus Text besteht (jede Zuweisung von `textContent` tauscht den Textknoten aus), und lässt gebaute Elemente stehen.
  function stelleKinderWiederHer(knoten, aufnahme, entferneFremde) {
    const aktuelle = Array.from(knoten.childNodes);
    const istNurText = aktuelle.every(istText) && aufnahme.kinder.every(istText);
    if ((entferneFremde || istNurText) && !sindDieselben(aktuelle, aufnahme.kinder)) {
      knoten.replaceChildren(...aufnahme.kinder);
    }
  }

  function stelleWiederHer(knoten, entferneFremde) {
    const aufnahme = ruhezustand.get(knoten);
    if (aufnahme === undefined) {
      return;
    }

    if (knoten.nodeType !== Node.ELEMENT_NODE) {
      if (knoten.data !== aufnahme.daten) {
        knoten.data = aufnahme.daten;
      }

      return;
    }

    if (knoten.tagName === "DIALOG" && knoten.open) {
      knoten.close();
    }

    stelleAttributeWiederHer(knoten, aufnahme.attribute);
    stelleEingabeWiederHer(knoten, aufnahme);
    stelleKinderWiederHer(knoten, aufnahme, entferneFremde);
    Array.from(knoten.childNodes).forEach(kind => stelleWiederHer(kind, entferneFremde));
  }

  function stelleAttributeWiederHer(element, attribute) {
    Array.from(element.attributes).map(attribut => attribut.name)
      .filter(name => istInhaltsattribut(name) && !attribute.has(name))
      .forEach(name => element.removeAttribute(name));
    attribute.forEach((wert, name) => {
      if (element.getAttribute(name) !== wert) {
        element.setAttribute(name, wert);
      }
    });
  }

  function stelleEingabeWiederHer(element, aufnahme) {
    const art = element.tagName;
    if (art === "INPUT" || art === "TEXTAREA") {
      element.value = aufnahme.wert;
    }

    if (art === "INPUT" && (element.type === "checkbox" || element.type === "radio")) {
      element.checked = aufnahme.angehakt;
    }

    if (art === "OPTION") {
      element.selected = element.defaultSelected;
    }
  }

  function stelleRuhezustandWiederHer() {
    if (typeof Node === "undefined" || typeof document === "undefined" || typeof document.querySelectorAll !== "function") {
      return;
    }

    inhaltswurzeln().forEach(wurzel => stelleWiederHer(wurzel, wurzel.closest("main") !== null));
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

      stelleRuhezustandWiederHer();
      raeumeSpeicher();
    } finally {
      laeuft = false;
    }

    return { fehler };
  }

  if (typeof document !== "undefined" && typeof document.addEventListener === "function") {
    document.addEventListener("DOMContentLoaded", merkeRuhezustand);
  }

  kanbanE.sitzungsende = { merkeRuhezustand, registriere, registriereSpeicher, beende, epoche: () => epoche, abbruchsignal: () => abbruch.signal };
}());
