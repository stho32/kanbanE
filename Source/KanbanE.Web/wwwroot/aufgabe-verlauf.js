(function () {
  "use strict";

  // Ansicht „Verlauf“ im Aufgabenfenster (I0113, Artboard D0011 #ansichten-verlauf, A00181): die Spur der Aufgabe neueste zuerst, je Eintrag Person, Zeit und der Satz der Art.
  // Jeder Name und Text kommt nur als Text ins Dokument (textContent), nie als Markup (X00013). Wortlaute bindend nach PO 2026-12-16 (Karte #113).
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const TITELGRENZE = 200;
  const BOARDADRESSE = /^#\/board\/([a-z0-9-]+)\/aufgabe\//;
  const ZEITFORMAT = new Intl.DateTimeFormat("de-DE", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
  const WORTLAUT = {
    laedt: "Verlauf lädt …",
    leer: "Noch keine Einträge.",
    fehler: "Der Verlauf konnte nicht geladen werden.",
    nochmal: "Erneut versuchen",
    aeltere: "Ältere laden",
    aelterLaedt: "Ältere Einträge laden …",
    aelterFehler: "Ältere Einträge konnten nicht geladen werden.",
    nachgetragen: "nachgetragen",
    geschriebenAm: "Geschrieben am",
    stillgelegt: "stillgelegt",
    keine: "keine",
    unbekannteSpalte: "(gelöschte Spalte)",
    zeitUnbekannt: "Zeitpunkt unbekannt"
  };
  let zustand = null;

  // ---- Sätze (rein) ----

  function zahlAlsText(zahl) {
    return String(zahl).replace(/\B(?=(\d{3})+(?!\d))/g, " ");
  }

  function kuerze(text) {
    const codepunkte = Array.from(String(text));
    if (codepunkte.length <= TITELGRENZE) {
      return codepunkte.join("");
    }

    return codepunkte.slice(0, TITELGRENZE).join("") + "…";
  }

  function wertOderKeine(wert) {
    if (wert === null || wert === undefined || wert === "") {
      return WORTLAUT.keine;
    }

    return kuerze(wert);
  }

  function liste(werte) {
    if (!Array.isArray(werte) || werte.length === 0) {
      return WORTLAUT.keine;
    }

    return werte.map(String).join(", ");
  }

  function datum(wert) {
    const treffer = /^(\d{4})-(\d{2})-(\d{2})$/.exec(String(wert));
    if (treffer === null) {
      return WORTLAUT.keine;
    }

    return treffer[3] + "." + treffer[2] + "." + treffer[1];
  }

  function person(angabe) {
    if (angabe === null || typeof angabe !== "object") {
      return WORTLAUT.keine;
    }

    return String(angabe.kuerzel) + " " + String(angabe.name);
  }

  function anfuehren(text) {
    return "„" + kuerze(text) + "“";
  }

  function spaltenname(spalte) {
    if (spalte === null || typeof spalte !== "object") {
      return WORTLAUT.unbekannteSpalte;
    }

    if (typeof spalte.name !== "string") {
      return WORTLAUT.unbekannteSpalte;
    }

    return anfuehren(spalte.name);
  }

  function boardtitel(board) {
    if (board === null || typeof board !== "object") {
      return "„“";
    }

    return anfuehren(board.titel);
  }

  function alsAenderung(name, alt, neu) {
    return name + " geändert: " + alt + " → " + neu;
  }

  function klassentext(klasse) {
    if (klasse === null || typeof klasse !== "object") {
      return WORTLAUT.keine;
    }

    return String(klasse.schluessel);
  }

  // Die Teile des Satzes: Text, oder bei der Ausgliederung der Verweis auf die neue Aufgabe. `einzelheiten` sind die Zeilen unter dem Satz (Anlegen).
  const SAETZE = {
    "aufgabe.titel": e => [alsAenderung("Titel", anfuehren(e.alt), anfuehren(e.neu))],
    "aufgabe.klasse": e => [alsAenderung("Klasse", klassentext(e.alt), klassentext(e.neu))],
    "aufgabe.labels": e => [alsAenderung("Labels", liste(e.alt), liste(e.neu))],
    "aufgabe.faellig": e => [alsAenderung("Fälligkeit", datum(e.alt), datum(e.neu))],
    "aufgabe.beschreibung": e => [beschreibung(e.laenge)],
    "aufgabe.herkunft": e => [herkunft(e)],
    "aufgabe.commits": e => ["Commit-Verweise geändert (jetzt " + zahlAlsText(e.anzahl) + ")."],
    "aufgabe.signal": e => [(e.gesetzt ? "Signal gesetzt: " : "Signal entfernt: ") + (e.signal ? String(e.signal.bezeichnung) : WORTLAUT.keine) + "."],
    "aufgabe.zustaendige": e => [person(e.person) + (e.gesetzt ? " als zuständig eingetragen." : " als zuständig entfernt.")],
    "aufgabe.reserviert": e => [reserviert(e)],
    "aufgabe.freigegeben": e => ["Reservierung von " + String(e.instanz) + " (" + person(e.person) + ") freigegeben."],
    "teilaufgabe.angelegt": e => ["Teilaufgabe angelegt: " + anfuehren(e.text)],
    "teilaufgabe.text": e => [alsAenderung("Teilaufgabe", anfuehren(e.alt), anfuehren(e.neu))],
    "teilaufgabe.erledigt": e => ["Teilaufgabe erledigt: " + anfuehren(e.text)],
    "teilaufgabe.geoeffnet": e => ["Teilaufgabe wieder geöffnet: " + anfuehren(e.text)],
    "teilaufgabe.entfernt": e => ["Teilaufgabe entfernt: " + anfuehren(e.text)],
    "teilaufgabe.wiederhergestellt": e => ["Teilaufgabe wiederhergestellt: " + anfuehren(e.text)],
    "teilaufgabe.verschoben": e => ["Teilaufgabe verschoben: " + anfuehren(e.text)],
    "teilaufgabe.ausgegliedert": e => ausgegliedert(e),
    "aufgabe.ausgegliedert": () => ["Aus einer Teilaufgabe ausgegliedert."],
    "aufgabe.archiviert": () => ["Aufgabe archiviert."],
    "aufgabe.zurueckgeholt": () => ["Aus dem Archiv zurückgeholt."],
    "aufgabe.bewegt": e => ["Auf Board " + boardtitel(e.board) + " von " + spaltenname(e.von) + " nach " + spaltenname(e.nach) + " bewegt."],
    "aufgabe.zugang": e => ["Zum Board " + boardtitel(e.board) + " hinzugefügt, Spalte " + spaltenname(e.nach) + "."],
    "aufgabe.board-entfernt": e => ["Vom Board " + boardtitel(e.board) + " entfernt."],
    "aufgabe.bewegt-anonym": () => ["Auf einem anderen Board bewegt."]
  };

  function beschreibung(laenge) {
    if (laenge === 0) {
      return "Beschreibung entfernt.";
    }

    return "Beschreibung geändert (" + zahlAlsText(laenge) + " Zeichen).";
  }

  function herkunft(e) {
    if (!e.gesetzt) {
      return "Herkunft entfernt.";
    }

    return "Herkunft gesetzt: " + String(e.anwendung === null ? WORTLAUT.keine : e.anwendung) + " " + String(e.verweis) + ".";
  }

  function reserviert(e) {
    let satz = "Reserviert von Instanz " + String(e.instanz) + " für " + person(e.person);
    if (e.abgeloest !== null && e.abgeloest !== undefined && typeof e.abgeloest === "object") {
      satz += ", übernommen von " + String(e.abgeloest.instanz) + " (" + person(e.abgeloest.person) + ")";
    }

    return satz + ".";
  }

  // Mit Sicht auf die neue Aufgabe trägt die Antwort ihre Nummer; sonst steht der Satz ohne „als Aufgabe #<n>“.
  function ausgegliedert(e) {
    const text = "Teilaufgabe " + anfuehren(e.text);
    if (typeof e.neueAufgabeNummer !== "string" || e.neueAufgabeNummer === "") {
      return [text + " ausgegliedert."];
    }

    return [text + " als Aufgabe ", { verweis: e.neueAufgabeNummer, id: e.neueAufgabeId }, " ausgegliedert."];
  }

  function angelegtZeilen(e) {
    const zeilen = ["Titel: " + anfuehren(e.titel)];
    if (Array.isArray(e.zustaendige) && e.zustaendige.length > 0) {
      zeilen.push("Zuständig: " + e.zustaendige.map(person => String(person.kuerzel)).join(", "));
    }

    if (e.board) {
      zeilen.push("Board: " + boardtitel(e.board) + ", Spalte: " + spaltenname(e.spalte));
    }

    return zeilen;
  }

  // Der Satz eines Eintrags als Teile; eine unbekannte Art heißt „Aufgabe geändert.“, nie der Name der Art.
  function satz(eintrag) {
    if (eintrag.art === "aufgabe.angelegt") {
      return ["Aufgabe angelegt."];
    }

    const baue = Object.prototype.hasOwnProperty.call(SAETZE, eintrag.art) ? SAETZE[eintrag.art] : null;
    if (baue === null) {
      return ["Aufgabe geändert."];
    }

    return baue(eintrag);
  }

  function einzelheiten(eintrag) {
    return eintrag.art === "aufgabe.angelegt" ? angelegtZeilen(eintrag) : [];
  }

  function zeitText(roh) {
    const zeitpunkt = new Date(roh);
    if (typeof roh !== "string" || Number.isNaN(zeitpunkt.getTime())) {
      return WORTLAUT.zeitUnbekannt;
    }

    return ZEITFORMAT.format(zeitpunkt) + " Uhr";
  }

  // ---- Darstellung ----

  function zeige(bereichDomElement, aufgabe) {
    vergiss();
    zustand = { kennung: kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id), bereich: bereichDomElement, lauf: 0, weiter: null, liest: false, nochmal: false, erste: true };
    bereichDomElement.className = "verlauf-ansicht";
    zeichneGeruest();
    liesErsteSeite(true);
  }

  function vergiss() {
    if (zustand !== null) {
      zustand.lauf += 1;
    }

    zustand = null;
  }

  function element(name) {
    return zustand.bereich.querySelector("[data-verlauf='" + name + "']");
  }

  function zeichneGeruest() {
    const statusDomElement = document.createElement("p");
    statusDomElement.className = "ansichten-leer";
    statusDomElement.dataset.verlauf = "status";
    statusDomElement.setAttribute("role", "status");
    const fehlerDomElement = document.createElement("div");
    fehlerDomElement.className = "verlauf-fehler";
    fehlerDomElement.dataset.verlauf = "fehler";
    fehlerDomElement.hidden = true;
    const listeDomElement = document.createElement("ol");
    listeDomElement.className = "verlauf-liste";
    listeDomElement.dataset.verlauf = "liste";
    listeDomElement.setAttribute("aria-label", "Verlauf");
    const weiterDomElement = document.createElement("div");
    weiterDomElement.className = "verlauf-weiter";
    weiterDomElement.dataset.verlauf = "weiter";
    const ansageDomElement = document.createElement("p");
    ansageDomElement.className = "beschr-neben";
    ansageDomElement.dataset.verlauf = "ansage";
    ansageDomElement.setAttribute("role", "status");
    zustand.bereich.replaceChildren(statusDomElement, fehlerDomElement, listeDomElement, weiterDomElement, ansageDomElement);
  }

  function zeigeStatus(text) {
    const statusDomElement = element("status");
    statusDomElement.textContent = text;
    statusDomElement.hidden = text === "";
  }

  function weg(kennung, nach) {
    let pfad = "/api/aufgaben/" + kennung + "/verlauf";
    if (nach !== null) {
      pfad += "?nach=" + encodeURIComponent(nach);
    }

    return pfad;
  }

  function istSeite(inhalt) {
    return inhalt !== null && typeof inhalt === "object" && Array.isArray(inhalt.eintraege) && typeof inhalt.anzahl === "number";
  }

  // Die erste Seite: beim Öffnen mit Ladezustand, bei einer Strommeldung still (kein Ansagen, keine Fokusbewegung); Meldungen während einer Lesung werden zu einer.
  async function liesErsteSeite(mitLadezustand) {
    if (zustand.liest) {
      zustand.nochmal = true;
      return;
    }

    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    zustand.liest = true;
    if (mitLadezustand) {
      zeigeStatus(WORTLAUT.laedt);
      element("fehler").hidden = true;
    }

    const antwort = await seite.frage(weg(zustand.kennung, null), undefined, 15000);
    if (zustand !== auftrag.zustand || zustand.lauf !== auftrag.lauf) {
      return;
    }

    zustand.liest = false;
    const hatFolgelesung = zustand.nochmal;
    zustand.nochmal = false;
    if (antwort.status === 404) {
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
      return;
    }

    if (antwort.status !== 200 || !istSeite(antwort.inhalt)) {
      zeigeFehlerErsteSeite(mitLadezustand);
      return;
    }

    uebernimmErsteSeite(antwort.inhalt);
    if (hatFolgelesung) {
      liesErsteSeite(false);
    }
  }

  function zeigeFehlerErsteSeite(mitLadezustand) {
    const hatListe = element("liste").children.length > 0;
    if (!mitLadezustand && hatListe) {
      return;
    }

    zeigeStatus("");
    const fehlerDomElement = element("fehler");
    fehlerDomElement.replaceChildren();
    const meldungDomElement = document.createElement("p");
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.textContent = WORTLAUT.fehler;
    const knopfDomElement = baueKnopf(WORTLAUT.nochmal, () => liesErsteSeite(true));
    fehlerDomElement.append(meldungDomElement, knopfDomElement);
    fehlerDomElement.hidden = false;
  }

  function baueKnopf(text, beiKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "verlauf-knopf";
    knopfDomElement.textContent = text;
    knopfDomElement.addEventListener("click", beiKlick);
    return knopfDomElement;
  }

  function uebernimmErsteSeite(inhalt) {
    element("fehler").hidden = true;
    element("ansage").textContent = "";
    zustand.weiter = typeof inhalt.weiter === "string" ? inhalt.weiter : null;
    element("liste").replaceChildren(...inhalt.eintraege.map(baueEintrag));
    zeichneWeiter();
    if (inhalt.eintraege.length === 0) {
      zeigeStatus(WORTLAUT.leer);
      return;
    }

    zeigeStatus("");
  }

  function zeichneWeiter() {
    const weiterDomElement = element("weiter");
    weiterDomElement.replaceChildren();
    if (zustand.weiter === null) {
      return;
    }

    weiterDomElement.append(baueKnopf(WORTLAUT.aeltere, liesAeltere));
  }

  // Ältere Einträge hängen unten an; der Fokus bleibt am Knopf (oder geht an den ersten neuen Eintrag, wenn der Knopf entfällt).
  async function liesAeltere() {
    if (zustand.liest || zustand.weiter === null) {
      return;
    }

    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    const nach = zustand.weiter;
    zustand.liest = true;
    const ansageDomElement = element("ansage");
    ansageDomElement.textContent = WORTLAUT.aelterLaedt;
    const antwort = await seite.frage(weg(zustand.kennung, nach), undefined, 15000);
    if (zustand !== auftrag.zustand || zustand.lauf !== auftrag.lauf) {
      return;
    }

    zustand.liest = false;
    if (antwort.status === 404) {
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
      return;
    }

    if (antwort.status !== 200 || !istSeite(antwort.inhalt)) {
      zeigeAelterFehler();
      return;
    }

    haengeAn(antwort.inhalt);
  }

  function zeigeAelterFehler() {
    const weiterDomElement = element("weiter");
    element("ansage").textContent = "";
    weiterDomElement.replaceChildren();
    const meldungDomElement = document.createElement("p");
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.textContent = WORTLAUT.aelterFehler;
    const knopfDomElement = baueKnopf(WORTLAUT.nochmal, liesAeltere);
    weiterDomElement.append(meldungDomElement, knopfDomElement);
    knopfDomElement.focus();
  }

  function haengeAn(inhalt) {
    const listeDomElement = element("liste");
    const neue = inhalt.eintraege.map(baueEintrag);
    listeDomElement.append(...neue);
    zustand.weiter = typeof inhalt.weiter === "string" ? inhalt.weiter : null;
    const hatteFokus = element("weiter").contains(document.activeElement);
    zeichneWeiter();
    const anzahl = neue.length;
    element("ansage").textContent = anzahl === 1 ? "1 älterer Eintrag geladen." : zahlAlsText(anzahl) + " ältere Einträge geladen.";
    if (!hatteFokus) {
      return;
    }

    const knopfDomElement = element("weiter").querySelector("button");
    if (knopfDomElement !== null) {
      knopfDomElement.focus();
    } else if (neue.length > 0) {
      neue[0].focus();
    }
  }

  function baueEintrag(eintrag) {
    const eintragDomElement = document.createElement("li");
    eintragDomElement.className = "verlauf-eintrag";
    eintragDomElement.tabIndex = -1;
    const kopfDomElement = document.createElement("div");
    kopfDomElement.className = "verlauf-kopf";
    kopfDomElement.append(baueWer(eintrag), baueZeit(eintrag));
    const satzDomElement = baueSatz(eintrag);
    eintragDomElement.append(kopfDomElement, satzDomElement);
    einzelheiten(eintrag).forEach(zeile => {
      const zeileDomElement = document.createElement("p");
      zeileDomElement.className = "verlauf-einzelheit";
      zeileDomElement.textContent = zeile;
      eintragDomElement.append(zeileDomElement);
    });
    return eintragDomElement;
  }

  function baueWer(eintrag) {
    const wer = eintrag.wer || {};
    const ueber = eintrag.ueber;
    if (ueber !== null && typeof ueber === "object") {
      return kanbanE.aufgabeurheber.baue("", wer, ueber);
    }

    const personDomElement = document.createElement("strong");
    const kuerzelDomElement = document.createElement("bdi");
    kuerzelDomElement.className = "person-kuerzel mono";
    kuerzelDomElement.textContent = String(wer.kuerzel || "");
    const nameDomElement = document.createElement("bdi");
    nameDomElement.textContent = String(wer.name || "");
    personDomElement.append(kuerzelDomElement, " ", nameDomElement);
    if (wer.stillgelegt === true) {
      const zusatzDomElement = document.createElement("span");
      zusatzDomElement.className = "verlauf-stillgelegt";
      zusatzDomElement.textContent = WORTLAUT.stillgelegt;
      personDomElement.append(" ", zusatzDomElement);
    }

    return personDomElement;
  }

  function baueZeitpunkt(roh) {
    const zeitDomElement = document.createElement("time");
    const zeitpunkt = new Date(roh);
    if (typeof roh === "string" && !Number.isNaN(zeitpunkt.getTime())) {
      zeitDomElement.dateTime = roh;
    }

    zeitDomElement.textContent = zeitText(roh);
    return zeitDomElement;
  }

  // Der fachliche Zeitpunkt; bei einem Nachtrag daneben die Marke und die Schreibzeit (dauerhaft sichtbar, PO 2026-12-16).
  function baueZeit(eintrag) {
    const gruppeDomElement = document.createElement("span");
    gruppeDomElement.className = "verlauf-zeit";
    gruppeDomElement.append(baueZeitpunkt(eintrag.zeitpunkt));
    const nachtrag = eintrag.nachgetragen;
    if (nachtrag !== null && typeof nachtrag === "object") {
      const markeDomElement = document.createElement("span");
      markeDomElement.className = "verlauf-nachgetragen";
      markeDomElement.textContent = WORTLAUT.nachgetragen;
      const schreibzeitDomElement = document.createElement("span");
      schreibzeitDomElement.className = "verlauf-schreibzeit";
      schreibzeitDomElement.append(WORTLAUT.geschriebenAm + " ", baueZeitpunkt(nachtrag.geschriebenAm));
      gruppeDomElement.append(markeDomElement, schreibzeitDomElement);
    }

    return gruppeDomElement;
  }

  function baueSatz(eintrag) {
    const satzDomElement = document.createElement("p");
    satzDomElement.className = "verlauf-satz";
    satz(eintrag).forEach(teil => {
      if (typeof teil === "string") {
        satzDomElement.append(teil);
        return;
      }

      satzDomElement.append(baueVerweis(teil));
    });
    return satzDomElement;
  }

  // Der Verweis auf die neue Aufgabe: Nummer als Text, Adresse nur aus dem Board der Fensteradresse und der geprüften Kennung der Antwort.
  function baueVerweis(teil) {
    const kennung = kanbanE.aufgabenfenster.pruefeKennung(teil.id);
    const treffer = BOARDADRESSE.exec(window.location.hash || "");
    if (kennung === "" || treffer === null) {
      return "#" + String(teil.verweis).split("#").pop();
    }

    const verweisDomElement = document.createElement("a");
    verweisDomElement.href = "#/board/" + treffer[1] + "/aufgabe/" + kennung;
    verweisDomElement.textContent = "#" + String(teil.verweis).split("#").pop();
    return verweisDomElement;
  }

  // Eine Strommeldung der offenen Aufgabe (neuer Stand) liest die erste Seite still neu; nachgeladene ältere Seiten entfallen.
  function beiNeuemStand() {
    if (zustand !== null) {
      liesErsteSeite(false);
    }
  }

  kanbanE.aufgabeVerlauf = { satz, einzelheiten, zeitText };
  kanbanE.aufgabenfenster.ansicht({ name: "verlauf", titel: "Verlauf", zeige: zeige, beiNeuemStand: beiNeuemStand, vergiss: vergiss });
}());
