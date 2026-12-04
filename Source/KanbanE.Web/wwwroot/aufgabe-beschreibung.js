(function () {
  "use strict";

  // Abschnitt „Beschreibung“ im Aufgabenfenster (R00043, Artboard D0011 #beschreibung-*): lesen über die eine Senke, bearbeiten
  // mit Zähler in Codepunkten, Senden genau einmal, Konflikt und Hinweis „geändert“ ohne den Entwurf anzutasten.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const HOECHSTENS = 20000;
  const UEBERSCHRIFTSTUFE = 3;
  const WORTLAUT = {
    stift: "Beschreibung bearbeiten",
    leer: "Noch keine Beschreibung.",
    feld: "Beschreibung (Markdown)",
    hilfe: "Strg + Enter speichert · Esc verwirft.",
    verwerfen: "Verwerfen",
    speichern: "Speichern",
    speichert: "Speichert …",
    sendet: "Beschreibung wird gespeichert …",
    zuLang: "Die Beschreibung darf höchstens 20 000 Zeichen haben.",
    ungueltig: "Der Text enthält ein ungültiges Zeichen. Prüfe deine Eingabe.",
    ohneRecht: "Du darfst diese Beschreibung nicht mehr ändern. Dein Entwurf bleibt erhalten.",
    weg: "Die Aufgabe ist nicht mehr verfügbar. Dein Entwurf bleibt erhalten.",
    unbestaetigt: "Das Speichern konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten.",
    geaendert: "Die Beschreibung wurde inzwischen geändert. Dein Entwurf bleibt erhalten.",
    aufgabeGeaendert: "Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.",
    konflikt: "Die Beschreibung wurde inzwischen geändert. Wenn du deine Fassung speicherst, ersetzt sie den neueren Text.",
    neuLaden: "Neu laden",
    meineFassung: "Meine Fassung speichern",
    rueckfrage: "Entwurf verwerfen?",
    rueckfrageText: "Deine Änderungen sind noch nicht gespeichert.",
    weiter: "Weiter bearbeiten",
    entwurfVerwerfen: "Entwurf verwerfen",
    rohtext: "Die Formatierung konnte nicht angezeigt werden. Hier ist der Originaltext.",
    tabelle: "Tabelle",
    codeblock: "Codeblock"
  };
  let zustand = null;

  // Dieselbe Zählung wie die Prüfregel des Servers (Aufgabenbeschreibungspruefung): Codepunkte nach \r\n → \n.
  function zaehleCodepunkte(text) {
    let anzahl = 0;
    for (const codepunkt of text.replace(/\r\n?/g, "\n")) {
      anzahl += 1;
    }

    return anzahl;
  }

  function zahlAlsText(zahl) {
    return String(zahl).replace(/\B(?=(\d{3})+(?!\d))/g, " ");
  }

  function zeige(platzDomElement, aufgabe) {
    vergiss();
    zustand = {
      kennung: kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id),
      platz: platzDomElement,
      text: aufgabe.beschreibung,
      version: aufgabe.version,
      darfBearbeiten: aufgabe.darfBearbeiten === true,
      entwurf: null,
      lauf: 0
    };
    platzDomElement.className = "beschr";
    platzDomElement.setAttribute("aria-labelledby", "aufgabe-beschreibung-titel");
    zeichneLesen();
  }

  function vergiss() {
    if (zustand !== null) {
      zustand.lauf += 1;
    }

    zustand = null;
  }

  function zeichneLesen() {
    const platzDomElement = zustand.platz;
    platzDomElement.dataset.version = String(zustand.version);
    platzDomElement.replaceChildren(baueKopf());
    const istLeer = zustand.text === "";
    if (istLeer) {
      const leerDomElement = document.createElement("p");
      leerDomElement.className = "beschr-leer";
      leerDomElement.textContent = WORTLAUT.leer;
      platzDomElement.append(leerDomElement);
      return;
    }

    const lesetextDomElement = document.createElement("div");
    lesetextDomElement.className = "beschr-lesetext";
    platzDomElement.append(lesetextDomElement);
    const istGerendert = kanbanE.markdownSenke.zeige(lesetextDomElement, zustand.text, UEBERSCHRIFTSTUFE);
    if (!istGerendert) {
      lesetextDomElement.classList.add("beschr-roh");
      platzDomElement.insertBefore(baueMeldung("status", WORTLAUT.rohtext, "beschr-hinweis"), lesetextDomElement);
      return;
    }

    lesetextDomElement.querySelectorAll(".md-tab").forEach(huelleDomElement => macheErreichbar(huelleDomElement, WORTLAUT.tabelle));
    lesetextDomElement.querySelectorAll("pre").forEach(huelleDomElement => macheErreichbar(huelleDomElement, WORTLAUT.codeblock));
  }

  // Breite Tabellen und Codeblöcke scrollen in ihrer Hülle: benannt und per Tab erreichbar, damit Pfeiltasten sie scrollen (WCAG 2.1.1).
  function macheErreichbar(huelleDomElement, name) {
    huelleDomElement.tabIndex = 0;
    huelleDomElement.setAttribute("role", "region");
    huelleDomElement.setAttribute("aria-label", name);
  }

  function baueKopf() {
    const kopfDomElement = document.createElement("div");
    kopfDomElement.className = "beschr-kopf";
    const titelDomElement = document.createElement("h3");
    titelDomElement.id = "aufgabe-beschreibung-titel";
    titelDomElement.textContent = "Beschreibung";
    kopfDomElement.append(titelDomElement);
    const zeigtDenStift = zustand.darfBearbeiten && zustand.entwurf === null;
    if (zeigtDenStift) {
      kopfDomElement.append(baueStift());
    }

    return kopfDomElement;
  }

  function baueStift() {
    const stiftDomElement = document.createElement("button");
    stiftDomElement.type = "button";
    stiftDomElement.className = "aufgabe-knopf beschr-stift";
    stiftDomElement.setAttribute("aria-label", WORTLAUT.stift);
    stiftDomElement.title = WORTLAUT.stift;
    const svgNamensraum = "http://www.w3.org/2000/svg";
    const bildDomElement = document.createElementNS(svgNamensraum, "svg");
    bildDomElement.setAttribute("width", "16");
    bildDomElement.setAttribute("height", "16");
    bildDomElement.setAttribute("viewBox", "0 0 24 24");
    bildDomElement.setAttribute("fill", "none");
    bildDomElement.setAttribute("stroke", "currentColor");
    bildDomElement.setAttribute("stroke-width", "2");
    bildDomElement.setAttribute("stroke-linecap", "round");
    bildDomElement.setAttribute("stroke-linejoin", "round");
    bildDomElement.setAttribute("aria-hidden", "true");
    const pfadDomElement = document.createElementNS(svgNamensraum, "path");
    pfadDomElement.setAttribute("d", "M4 20l5-1 11-11-4-4L5 15zM13 7l4 4");
    bildDomElement.append(pfadDomElement);
    stiftDomElement.append(bildDomElement);
    stiftDomElement.addEventListener("click", beginneEntwurf);
    return stiftDomElement;
  }

  function baueMeldung(rolle, text, klasse) {
    const meldungDomElement = document.createElement("p");
    meldungDomElement.className = "beschr-meldung " + klasse;
    meldungDomElement.setAttribute("role", rolle);
    meldungDomElement.textContent = text;
    return meldungDomElement;
  }

  function fokussiereStift() {
    const stiftDomElement = zustand.platz.querySelector(".beschr-stift");
    if (stiftDomElement !== null) {
      stiftDomElement.focus();
    }
  }

  // Bearbeiten: der Entwurf merkt sich Text und Stand beim Beginn; darauf beruhen Konflikt und stilles Wiederholen.
  function beginneEntwurf() {
    zustand.entwurf = { text: zustand.text, basisText: zustand.text, basisVersion: zustand.version, sendet: false, meldung: null,
      geaendert: false, beschreibungGeaendert: false, konflikt: false, rueckfrage: null };
    zeichneEntwurf();
    feld().focus();
  }

  function zeichneEntwurf() {
    const entwurf = zustand.entwurf;
    const editDomElement = document.createElement("div");
    editDomElement.className = "beschr-edit";
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = "aufgabe-beschreibung-feld";
    labelDomElement.textContent = WORTLAUT.feld;
    const feldDomElement = document.createElement("textarea");
    feldDomElement.id = "aufgabe-beschreibung-feld";
    feldDomElement.className = "beschr-feld";
    feldDomElement.rows = 10;
    feldDomElement.value = entwurf.text;
    feldDomElement.setAttribute("aria-describedby", "aufgabe-beschreibung-zaehler aufgabe-beschreibung-meldung aufgabe-beschreibung-hilfe");
    feldDomElement.addEventListener("input", aktualisiereEntwurf);
    feldDomElement.addEventListener("keydown", beiTasteImFeld);
    const zaehlerDomElement = document.createElement("p");
    zaehlerDomElement.id = "aufgabe-beschreibung-zaehler";
    zaehlerDomElement.className = "beschr-neben mono";
    const meldungDomElement = document.createElement("p");
    meldungDomElement.id = "aufgabe-beschreibung-meldung";
    meldungDomElement.className = "beschr-meldung aufgabe-fehler";
    meldungDomElement.setAttribute("role", "alert");
    const statusDomElement = document.createElement("p");
    statusDomElement.id = "aufgabe-beschreibung-status";
    statusDomElement.className = "beschr-meldung beschr-hinweis";
    statusDomElement.setAttribute("role", "status");
    const hilfeDomElement = document.createElement("p");
    hilfeDomElement.id = "aufgabe-beschreibung-hilfe";
    hilfeDomElement.className = "beschr-neben";
    hilfeDomElement.textContent = WORTLAUT.hilfe;
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "beschr-aktionen";
    const verwerfenDomElement = baueKnopf("aufgabe-beschreibung-verwerfen", "", beiVerwerfen);
    const speichernDomElement = baueKnopf("aufgabe-beschreibung-speichern", "", speichere);
    speichernDomElement.classList.add("beschr-haupt");
    aktionenDomElement.append(verwerfenDomElement, speichernDomElement);
    editDomElement.append(labelDomElement, feldDomElement, zaehlerDomElement, meldungDomElement, statusDomElement, hilfeDomElement, aktionenDomElement);
    zustand.platz.replaceChildren(baueKopf(), editDomElement);
    zeichneEntwurfszustand();
  }

  function baueKnopf(id, text, beiKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.id = id;
    knopfDomElement.className = "aufgabe-knopf";
    knopfDomElement.textContent = text;
    knopfDomElement.addEventListener("click", beiKlick);
    return knopfDomElement;
  }

  function feld() {
    return document.getElementById("aufgabe-beschreibung-feld");
  }

  function aktualisiereEntwurf() {
    zustand.entwurf.text = feld().value;
    zustand.entwurf.meldung = null;
    zeichneEntwurfszustand();
  }

  // Zeichnet nur Zähler, Meldung, Status und Knöpfe; das Feld behält Wert, Cursor und Fokus.
  function zeichneEntwurfszustand() {
    const entwurf = zustand.entwurf;
    const laenge = zaehleCodepunkte(entwurf.text);
    const istZuLang = laenge > HOECHSTENS;
    document.getElementById("aufgabe-beschreibung-zaehler").textContent = zahlAlsText(laenge) + " von " + zahlAlsText(HOECHSTENS) + " Zeichen";
    let meldung = entwurf.meldung;
    if (istZuLang) {
      meldung = WORTLAUT.zuLang;
    }

    if (meldung === null && entwurf.konflikt) {
      meldung = WORTLAUT.konflikt;
    }

    const meldungDomElement = document.getElementById("aufgabe-beschreibung-meldung");
    meldungDomElement.textContent = meldung || "";
    meldungDomElement.hidden = !meldung;
    feld().setAttribute("aria-invalid", String(istZuLang || entwurf.meldung !== null));
    let status = "";
    if (entwurf.sendet) {
      status = WORTLAUT.sendet;
    } else if (entwurf.geaendert && !entwurf.konflikt) {
      status = WORTLAUT.aufgabeGeaendert;
      if (entwurf.beschreibungGeaendert) {
        status = WORTLAUT.geaendert;
      }
    }

    const statusDomElement = document.getElementById("aufgabe-beschreibung-status");
    statusDomElement.textContent = status;
    statusDomElement.hidden = status === "";
    // Während des Sendens und der Rückfrage „Entwurf verwerfen?“ sind Feld und ursprüngliche Knöpfe inaktiv (Artboard D0011).
    const istGesperrt = entwurf.sendet || entwurf.rueckfrage !== null;
    feld().readOnly = istGesperrt;
    const verwerfenDomElement = document.getElementById("aufgabe-beschreibung-verwerfen");
    const speichernDomElement = document.getElementById("aufgabe-beschreibung-speichern");
    verwerfenDomElement.textContent = WORTLAUT.verwerfen;
    speichernDomElement.textContent = WORTLAUT.speichern;
    if (entwurf.konflikt) {
      verwerfenDomElement.textContent = WORTLAUT.neuLaden;
      speichernDomElement.textContent = WORTLAUT.meineFassung;
    }

    if (entwurf.sendet) {
      speichernDomElement.textContent = WORTLAUT.speichert;
    }

    // aria-disabled statt disabled: ein gesperrter Knopf behält den Fokus, sonst fiele er beim Senden auf BODY (WCAG 2.4.3).
    verwerfenDomElement.setAttribute("aria-disabled", String(istGesperrt));
    speichernDomElement.setAttribute("aria-disabled", String(istGesperrt || istZuLang));
  }

  function beiTasteImFeld(ereignis) {
    const istStrgEnter = ereignis.key === "Enter" && (ereignis.ctrlKey || ereignis.metaKey);
    if (istStrgEnter) {
      ereignis.preventDefault();
      speichere();
    }
  }

  // Esc im Editor verwirft den Entwurf (ohne Rückfrage) und lässt das Fenster offen; in der Rückfrage wirkt Esc wie „Weiter bearbeiten“.
  function beiEsc() {
    if (zustand === null || zustand.entwurf === null) {
      return false;
    }

    if (zustand.entwurf.rueckfrage !== null) {
      bearbeiteWeiter();
      return true;
    }

    if (zustand.entwurf.sendet) {
      return true;
    }

    verwirfEntwurf();
    return true;
  }

  function beiVerwerfen() {
    if (zustand.entwurf.sendet || zustand.entwurf.rueckfrage !== null) {
      return;
    }

    verwirfEntwurf();
  }

  function verwirfEntwurf() {
    const warKonflikt = zustand.entwurf.konflikt || zustand.entwurf.geaendert;
    zustand.entwurf = null;
    zeichneLesen();
    fokussiereStift();
    if (warKonflikt) {
      liesNach();
    }
  }

  function hatGeaendertenEntwurf() {
    return zustand !== null && zustand.entwurf !== null && !zustand.entwurf.sendet && zustand.entwurf.text !== zustand.text;
  }

  // ✕, Zurück-Taste und Adresswechsel: bei geändertem Entwurf hält der Abschnitt das Fenster mit einer Rückfrage auf.
  function haeltAuf(weiter) {
    if (!hatGeaendertenEntwurf()) {
      return false;
    }

    const auswahl = zustand.platz.querySelector(".beschr-entscheidung");
    if (auswahl !== null) {
      zustand.entwurf.rueckfrage = weiter;
      document.getElementById("aufgabe-beschreibung-weiter").focus();
      return true;
    }

    const feldDomElement = feld();
    zustand.entwurf.cursor = [feldDomElement.selectionStart, feldDomElement.selectionEnd];
    zustand.entwurf.rueckfrage = weiter;
    const entscheidungDomElement = document.createElement("div");
    entscheidungDomElement.className = "beschr-entscheidung";
    entscheidungDomElement.setAttribute("role", "group");
    entscheidungDomElement.setAttribute("aria-labelledby", "aufgabe-beschreibung-rueckfrage");
    const frageDomElement = document.createElement("h4");
    frageDomElement.id = "aufgabe-beschreibung-rueckfrage";
    frageDomElement.textContent = WORTLAUT.rueckfrage;
    const textDomElement = document.createElement("p");
    textDomElement.textContent = WORTLAUT.rueckfrageText;
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "beschr-aktionen";
    const weiterDomElement = baueKnopf("aufgabe-beschreibung-weiter", WORTLAUT.weiter, bearbeiteWeiter);
    weiterDomElement.classList.add("beschr-haupt");
    aktionenDomElement.append(weiterDomElement, baueKnopf("aufgabe-beschreibung-entwurf-verwerfen", WORTLAUT.entwurfVerwerfen, fuehreWunschAus));
    entscheidungDomElement.append(frageDomElement, textDomElement, aktionenDomElement);
    zustand.platz.append(entscheidungDomElement);
    zeichneEntwurfszustand();
    weiterDomElement.focus();
    return true;
  }

  function bearbeiteWeiter() {
    const entscheidungDomElement = zustand.platz.querySelector(".beschr-entscheidung");
    if (entscheidungDomElement !== null) {
      entscheidungDomElement.remove();
    }

    const cursor = zustand.entwurf.cursor || [0, 0];
    zustand.entwurf.rueckfrage = null;
    zeichneEntwurfszustand();
    const feldDomElement = feld();
    feldDomElement.focus();
    feldDomElement.setSelectionRange(cursor[0], cursor[1]);
  }

  function fuehreWunschAus() {
    const weiter = zustand.entwurf.rueckfrage;
    zustand.entwurf = null;
    zeichneLesen();
    weiter();
  }

  // Senden genau einmal: während des Sendens sind Feld und Knöpfe gesperrt; die Antwort zählt nur für denselben Lauf.
  async function speichere() {
    const entwurf = zustand.entwurf;
    const darfSenden = !entwurf.sendet && entwurf.rueckfrage === null && zaehleCodepunkte(entwurf.text) <= HOECHSTENS;
    if (!darfSenden) {
      return;
    }

    let version = entwurf.basisVersion;
    if (entwurf.konflikt) {
      version = zustand.version;
    }

    entwurf.sendet = true;
    entwurf.meldung = null;
    zeichneEntwurfszustand();
    await sende(entwurf, version);
  }

  async function sende(entwurf, version) {
    const auftrag = { zustand: zustand, lauf: zustand.lauf, entwurf: entwurf };
    const koerper = JSON.stringify({ beschreibung: entwurf.text, version: version });
    const antwort = await seite.frage("/api/aufgaben/" + zustand.kennung,
      { method: "PATCH", headers: { Accept: "application/json", "Content-Type": "application/json" }, body: koerper }, 15000);
    const istNochDerselbeEntwurf = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf && zustand.entwurf === auftrag.entwurf;
    if (!istNochDerselbeEntwurf) {
      return;
    }

    entwurf.sendet = false;
    if (antwort.status === 200 && typeof antwort.inhalt.beschreibung === "string") {
      uebernimmGespeichert(antwort.inhalt);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 409) {
      await loeseKonflikt(entwurf);
      return;
    }

    entwurf.meldung = fehlerwortlaut(antwort);
    zeichneEntwurfszustand();
    feld().focus();
  }

  function fehlerwortlaut(antwort) {
    const code = antwort.inhalt.fehler;
    if (antwort.status === 413 || code === "beschreibung.zu-lang") {
      return WORTLAUT.zuLang;
    }

    if (code === "beschreibung.ungueltig") {
      return WORTLAUT.ungueltig;
    }

    if (antwort.status === 403) {
      return WORTLAUT.ohneRecht;
    }

    if (antwort.status === 404) {
      return WORTLAUT.weg;
    }

    return WORTLAUT.unbestaetigt;
  }

  function uebernimmGespeichert(aufgabe) {
    zustand.text = aufgabe.beschreibung;
    zustand.version = aufgabe.version;
    zustand.darfBearbeiten = aufgabe.darfBearbeiten === true;
    zustand.entwurf = null;
    zeichneLesen();
    fokussiereStift();
    // Die eigene Antwort geht durch die Eingangstür des Fensters: eine ältere Lesung, die danach eintrifft, kann sie nicht zurückdrehen.
    kanbanE.aufgabenfenster.uebernimmStand(aufgabe);
  }

  // Nach 409 liest das Fenster nach; ist die Beschreibung seit Beginn des Entwurfs unverändert, sendet es still erneut.
  async function loeseKonflikt(entwurf) {
    const neu = await liesAufgabe();
    const istNochDerselbeEntwurf = zustand !== null && zustand.entwurf === entwurf;
    if (!istNochDerselbeEntwurf) {
      return;
    }

    if (neu === null) {
      entwurf.meldung = WORTLAUT.unbestaetigt;
      zeichneEntwurfszustand();
      feld().focus();
      return;
    }

    zustand.version = neu.version;
    zustand.text = neu.beschreibung;
    kanbanE.aufgabenfenster.uebernimmStand(neu);
    const istTextUnveraendert = neu.beschreibung === entwurf.basisText;
    if (istTextUnveraendert) {
      entwurf.basisVersion = neu.version;
      entwurf.sendet = true;
      zeichneEntwurfszustand();
      await sende(entwurf, neu.version);
      return;
    }

    entwurf.konflikt = true;
    zeichneEntwurfszustand();
    feld().focus();
  }

  async function liesAufgabe() {
    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    const antwort = await seite.frage("/api/aufgaben/" + zustand.kennung, undefined, 15000);
    const istNochDieselbeAufgabe = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf;
    if (!istNochDieselbeAufgabe || antwort.status !== 200 || typeof antwort.inhalt.beschreibung !== "string") {
      return null;
    }

    return antwort.inhalt;
  }

  async function liesNach() {
    const neu = await liesAufgabe();
    if (neu === null) {
      return;
    }

    beiNeuemStand(neu);
  }

  // Meldung „aufgabe.geaendert“: ohne Entwurf zeigt der Abschnitt den neuen Text, mit Entwurf nur den Hinweis.
  function beiNeuemStand(aufgabe) {
    if (zustand === null || aufgabe.version === zustand.version) {
      return;
    }

    if (zustand.entwurf === null) {
      zustand.text = aufgabe.beschreibung;
      zustand.version = aufgabe.version;
      zustand.darfBearbeiten = aufgabe.darfBearbeiten === true;
      const fokusschluessel = merkeFokus();
      zeichneLesen();
      stelleFokusHer(fokusschluessel);
      return;
    }

    // Der Hinweis nennt die Beschreibung nur, wenn deren Text sich geändert hat; jede andere Änderung der Aufgabe (Signal, Herkunft, Titel) heißt
    // „Die Aufgabe“. Hat sich der Text einmal geändert, bleibt der Hinweis bei der Beschreibung.
    zustand.entwurf.geaendert = true;
    if (aufgabe.beschreibung !== zustand.text) {
      zustand.entwurf.beschreibungGeaendert = true;
    }

    zeichneEntwurfszustand();
  }

  // Fokus beim Neuzeichnen über einen Inhaltsschlüssel halten (Element, Ziel, Text), nie über die Position; fehlt das Ziel, der Stift.
  function merkeFokus() {
    const aktivDomElement = document.activeElement;
    const liegtImAbschnitt = aktivDomElement !== null && zustand.platz.contains(aktivDomElement);
    if (!liegtImAbschnitt) {
      return null;
    }

    return inhaltsschluessel(aktivDomElement);
  }

  function inhaltsschluessel(zielDomElement) {
    return zielDomElement.tagName + "|" + (zielDomElement.getAttribute("href") || "") + "|" + zielDomElement.textContent;
  }

  function stelleFokusHer(fokusschluessel) {
    if (fokusschluessel === null) {
      return;
    }

    const kandidaten = Array.from(zustand.platz.querySelectorAll(".beschr-lesetext a, .beschr-lesetext [tabindex='0']"));
    const zielDomElement = kandidaten.find(kandidatDomElement => inhaltsschluessel(kandidatDomElement) === fokusschluessel);
    if (zielDomElement === undefined) {
      fokussiereStift();
      return;
    }

    zielDomElement.focus({ preventScroll: true });
  }

  function warnVorDemVerlassen(ereignis) {
    if (hatGeaendertenEntwurf()) {
      ereignis.preventDefault();
      ereignis.returnValue = "";
    }
  }

  window.addEventListener("beforeunload", warnVorDemVerlassen);
  kanbanE.aufgabenfenster.abschnitt({ name: "beschreibung", reihenfolge: 10, zeige: zeige, vergiss: vergiss, beiEsc: beiEsc, haeltAuf: haeltAuf,
    beiNeuemStand: beiNeuemStand });
  kanbanE.aufgabeBeschreibung = { zaehleCodepunkte: zaehleCodepunkte };
}());
