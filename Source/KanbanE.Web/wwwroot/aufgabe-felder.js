(function () {
  "use strict";

  // Abschnitt „Felder“ im Aufgabenfenster (R00045, Artboard D0011 #felder-*, Wortlaute bindend nach PO #101): Titel und Labels als Entwurf,
  // Klasse, Fälligkeit und Spalte speichern mit der bestätigten Wahl; je Feld genau eine Anfrage, Konflikt mit stillem Wiederholen.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const FRIST = 15000;
  const WORTLAUT = {
    titelStift: "Titel bearbeiten",
    titelFeld: "Titel",
    titelHilfe: "Enter speichert · Esc verwirft.",
    titelSendet: "Titel wird gespeichert …",
    titelGespeichert: "Titel gespeichert.",
    titelUngueltig: "Der Titel braucht 1 bis 200 Zeichen und darf keine Steuer- oder Richtungszeichen enthalten.",
    titelKonflikt: "Der Titel wurde inzwischen geändert. Wenn du deine Fassung speicherst, ersetzt sie den neueren Titel.",
    verwerfen: "Verwerfen",
    speichern: "Speichern",
    speichert: "Speichert …",
    ueberschrift: "Felder",
    klasse: "Klasse",
    labels: "Labels",
    faelligkeit: "Fälligkeit",
    keineKlasse: "Keine Klasse",
    keineLabels: "Keine Labels",
    keineFaelligkeit: "Keine Fälligkeit",
    sofort: "Die Auswahl wird sofort gespeichert.",
    aktuell: " – aktuell",
    nichtMehrWaehlbar: "Nicht mehr wählbar",
    klasseAendern: "Klasse ändern",
    klasseSendet: "Klasse wird gespeichert …",
    klasseGespeichert: "Klasse gespeichert.",
    klasseUnbekannt: "Diese Klasse ist nicht mehr wählbar. Wähle eine andere Klasse.",
    klasseKonflikt: "Die Klasse wurde inzwischen geändert. Wenn du deine Wahl speicherst, ersetzt sie die neuere Klasse.",
    labelsBearbeiten: "Labels bearbeiten",
    labelsHilfe: "Ein Label je Zeile · höchstens 20 Labels mit je 1 bis 50 Zeichen. Enter speichert · Umschalt+Enter fügt eine Zeile ein.",
    labelsSendet: "Labels werden gespeichert …",
    labelsGespeichert: "Labels gespeichert.",
    labelsZuViele: "Höchstens 20 Labels. Entferne mindestens eine Zeile.",
    labelsZuLang: "Ein Label darf höchstens 50 Zeichen haben. Kürze die zu lange Zeile.",
    labelsUngueltig: "Prüfe deine Eingabe. Ein Label braucht 1 bis 50 Zeichen und darf keine Steuerzeichen enthalten.",
    labelsKonflikt: "Die Labels wurden inzwischen geändert. Wenn du deine Fassung speicherst, ersetzen sie die neueren Labels.",
    datumWaehlen: "Datum wählen",
    datumAendern: "Datum ändern",
    datumFeld: "Datum (TT.MM.JJJJ)",
    datumHilfe: "Datum wählen oder mit Enter bestätigen.",
    kalenderOeffnen: "Kalender öffnen",
    faelligkeitEntfernen: "Fälligkeit entfernen",
    faelligkeitSendet: "Fälligkeit wird gespeichert …",
    faelligkeitGespeichert: "Fälligkeit gespeichert.",
    datumUngueltig: "Gib ein gültiges Datum im Format TT.MM.JJJJ ein.",
    faelligkeitKonflikt: "Die Fälligkeit wurde inzwischen geändert. Wenn du deine Wahl speicherst, ersetzt sie die neuere Fälligkeit.",
    voriger: "Voriger Monat",
    naechster: "Nächster Monat",
    spalte: "Spalte",
    spalteSendet: "Karte wird bewegt …",
    keinRecht: "Du darfst dieses Feld nicht mehr ändern.",
    weg: "Die Aufgabe ist nicht mehr verfügbar.",
    unbestaetigtEntwurf: "Das Speichern konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten.",
    unbestaetigtWahl: "Das Speichern konnte nicht bestätigt werden. Deine Auswahl bleibt sichtbar.",
    geaendert: "Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.",
    aktuellGespeichert: "Aktuell gespeichert: ",
    gewaehlt: "Gewählt: ",
    neuLaden: "Neu laden",
    meineFassung: "Meine Fassung speichern",
    meineWahl: "Meine Wahl speichern",
    rueckfrage: "Entwurf verwerfen?",
    rueckfrageText: "Deine Änderungen sind noch nicht gespeichert.",
    weiter: "Weiter bearbeiten",
    entwurfVerwerfen: "Entwurf verwerfen",
    bewegtKeinRecht: "Du darfst auf diesem Board keine Karten bewegen.",
    bewegtWeg: "Diese Karte gibt es auf dem Board nicht mehr.",
    bewegtSpalteWeg: "Diese Spalte gibt es nicht mehr.",
    bewegtFehler: "Die Karte konnte nicht bewegt werden.",
    bewegtUnbestaetigt: "Die Bewegung konnte nicht bestätigt werden."
  };
  const WOCHENTAGE = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"];
  const MONATE = ["Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember"];
  let zustand = null;

  // Datum aus den Ziffern, nie über new Date("JJJJ-MM-TT") in Ortszeit (Angriffsmatrix I0101 FA2): gerechnet wird in UTC.
  function tagAusIso(iso) {
    const teile = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso);
    if (teile === null) {
      return null;
    }

    return { jahr: Number(teile[1]), monat: Number(teile[2]), tag: Number(teile[3]) };
  }

  function zweistellig(zahl) {
    return String(zahl).padStart(2, "0");
  }

  function isoAusTag(tag) {
    return String(tag.jahr).padStart(4, "0") + "-" + zweistellig(tag.monat) + "-" + zweistellig(tag.tag);
  }

  function deutschAusTag(tag) {
    return zweistellig(tag.tag) + "." + zweistellig(tag.monat) + "." + String(tag.jahr).padStart(4, "0");
  }

  function deutschAusIso(iso) {
    const tag = tagAusIso(iso);
    if (tag === null) {
      return "";
    }

    return deutschAusTag(tag);
  }

  function wochentag(tag) {
    const datum = new Date(Date.UTC(tag.jahr, tag.monat - 1, tag.tag));
    datum.setUTCFullYear(tag.jahr);
    return WOCHENTAGE[datum.getUTCDay()];
  }

  function anzeigeDerFaelligkeit(iso) {
    const tag = tagAusIso(iso);
    return wochentag(tag) + " " + deutschAusTag(tag);
  }

  // TT.MM.JJJJ, Tag und Monat ein- oder zweistellig; ein Tag, den es nicht gibt (31.2.), ist ungültig, nie still der 3.3.
  function tagAusDeutsch(text) {
    const teile = /^(\d{1,2})\.(\d{1,2})\.(\d{4})$/.exec(text.trim());
    if (teile === null) {
      return null;
    }

    const tag = { jahr: Number(teile[3]), monat: Number(teile[2]), tag: Number(teile[1]) };
    const istJahrImBereich = tag.jahr >= 1;
    const istMonatImBereich = tag.monat >= 1 && tag.monat <= 12;
    const istTagImMonat = tag.tag >= 1 && tag.tag <= tageImMonat(tag.jahr, tag.monat);
    if (!istJahrImBereich || !istMonatImBereich || !istTagImMonat) {
      return null;
    }

    return tag;
  }

  function tageImMonat(jahr, monat) {
    const datum = new Date(Date.UTC(2000, monat, 0));
    datum.setUTCFullYear(jahr, monat, 0);
    return datum.getUTCDate();
  }

  function zaehleCodepunkte(text) {
    return Array.from(text).length;
  }

  function sindGleicheListen(links, rechts) {
    return links.length === rechts.length && links.every(function (wert, index) {
      return wert === rechts[index];
    });
  }

  function klassenschluessel(aufgabe) {
    if (aufgabe.klasse === null || typeof aufgabe.klasse !== "object") {
      return null;
    }

    return aufgabe.klasse.schluessel;
  }

  function platzAufDemBoard(aufgabe, slug) {
    const platz = aufgabe.boards.find(function (board) {
      return board.slug === slug;
    });
    if (platz === undefined) {
      return null;
    }

    return platz;
  }

  // Das Board der geladenen Sicht, geprüft: nur [a-z0-9-] gelangt in einen Pfad (Angriffsmatrix I0101 SP5).
  function geladenesBoard() {
    const board = kanbanE.boardsicht.aktuellesBoard();
    const istGeprueft = board !== null && typeof board.slug === "string" && /^[a-z0-9-]+$/.test(board.slug);
    if (!istGeprueft) {
      return null;
    }

    return board;
  }

  // Das Recht zum Bewegen kommt vom Board der Adresse, nie aus darfBearbeiten der Aufgabe (SP3).
  function darfBewegen(board) {
    return board !== null && (board.recht === "bearbeiten" || board.recht === "administrator");
  }

  function zeige(platzDomElement, aufgabe) {
    vergiss();
    zustand = {
      kennung: kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id),
      platz: platzDomElement,
      aufgabe: aufgabe,
      lauf: 0,
      titel: null,
      labels: null,
      datum: null,
      wahl: null,
      offeneListe: null,
      rueckfrage: null,
      status: { feld: "", text: "" }
    };
    platzDomElement.className = "felder";
    platzDomElement.setAttribute("aria-labelledby", "aufgabe-felder-titel");
    zeichneAlles();
  }

  function vergiss() {
    if (zustand !== null) {
      zustand.lauf += 1;
      leereKopf();
    }

    zustand = null;
  }

  function leereKopf() {
    const kopfplatzDomElement = kanbanE.aufgabenfenster.kopfplatz();
    kopfplatzDomElement.replaceChildren();
  }

  function zeichneAlles() {
    zeichneKopf();
    zeichneAbschnitt();
  }

  // Der Titel bleibt im Kopf des Fensters; der Stift steht daneben, der Editor darunter (Artboard #felder-titel).
  function zeichneKopf() {
    const kopfplatzDomElement = kanbanE.aufgabenfenster.kopfplatz();
    kopfplatzDomElement.replaceChildren();
    const darfBearbeiten = zustand.aufgabe.darfBearbeiten === true;
    if (darfBearbeiten && zustand.titel === null) {
      kopfplatzDomElement.append(baueStift());
    }

    if (zustand.titel !== null) {
      kopfplatzDomElement.append(baueTiteleditor());
      zeichneTitelzustand();
    }

    const meldetTitel = zustand.status.feld === "titel" && zustand.titel === null;
    if (meldetTitel) {
      kopfplatzDomElement.append(baueMeldung("status", zustand.status.text, "felder-meldung aufgabe-ok", "aufgabe-felder-titelstatus"));
    }
  }

  function baueStift() {
    const stiftDomElement = baueKnopf("aufgabe-felder-titelstift", "", beginneTitel);
    stiftDomElement.classList.add("felder-stift");
    stiftDomElement.setAttribute("aria-label", WORTLAUT.titelStift);
    stiftDomElement.title = WORTLAUT.titelStift;
    const svgNamensraum = "http://www.w3.org/2000/svg";
    const bildDomElement = document.createElementNS(svgNamensraum, "svg");
    [["width", "16"], ["height", "16"], ["viewBox", "0 0 24 24"], ["fill", "none"], ["stroke", "currentColor"], ["stroke-width", "2"],
      ["stroke-linecap", "round"], ["stroke-linejoin", "round"], ["aria-hidden", "true"]].forEach(function (eintrag) {
      bildDomElement.setAttribute(eintrag[0], eintrag[1]);
    });
    const pfadDomElement = document.createElementNS(svgNamensraum, "path");
    pfadDomElement.setAttribute("d", "M4 20l5-1 11-11-4-4L5 15zM13 7l4 4");
    bildDomElement.append(pfadDomElement);
    stiftDomElement.append(bildDomElement);
    return stiftDomElement;
  }

  function baueKnopf(id, text, beiKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    if (id !== "") {
      knopfDomElement.id = id;
    }

    knopfDomElement.className = "aufgabe-knopf";
    knopfDomElement.textContent = text;
    knopfDomElement.addEventListener("click", beiKlick);
    return knopfDomElement;
  }

  function baueMeldung(rolle, text, klasse, id) {
    const meldungDomElement = document.createElement("p");
    meldungDomElement.className = klasse;
    if (rolle !== "") {
      meldungDomElement.setAttribute("role", rolle);
    }

    if (id !== "") {
      meldungDomElement.id = id;
    }

    meldungDomElement.textContent = text;
    meldungDomElement.hidden = text === "";
    return meldungDomElement;
  }

  function fokussiere(id) {
    const zielDomElement = document.getElementById(id);
    if (zielDomElement !== null) {
      zielDomElement.focus();
    }
  }

  // ---------- Titel ----------

  function beginneTitel() {
    zustand.status = { feld: "", text: "" };
    zustand.titel = { text: zustand.aufgabe.titel, basis: zustand.aufgabe.titel, basisVersion: zustand.aufgabe.version, sendet: false, meldung: "",
      ungueltig: false, konflikt: false, geaendert: false, stillWiederholt: false };
    zeichneKopf();
    const feldDomElement = document.getElementById("aufgabe-felder-titelfeld");
    feldDomElement.focus();
    feldDomElement.select();
  }

  function baueTiteleditor() {
    const editorDomElement = document.createElement("div");
    editorDomElement.className = "felder-editor felder-titeleditor";
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = "aufgabe-felder-titelfeld";
    labelDomElement.textContent = WORTLAUT.titelFeld;
    const feldDomElement = document.createElement("input");
    feldDomElement.id = "aufgabe-felder-titelfeld";
    feldDomElement.type = "text";
    feldDomElement.value = zustand.titel.text;
    feldDomElement.setAttribute("aria-describedby", "aufgabe-felder-titelmeldung aufgabe-felder-titelhilfe");
    feldDomElement.addEventListener("input", function () {
      zustand.titel.text = feldDomElement.value;
    });
    feldDomElement.addEventListener("keydown", function (ereignis) {
      if (ereignis.key === "Enter") {
        ereignis.preventDefault();
        speichereOhneKonflikt(zustand.titel, speichereTitel);
      }
    });
    const hilfeDomElement = baueMeldung("", WORTLAUT.titelHilfe, "felder-hilfe", "aufgabe-felder-titelhilfe");
    editorDomElement.append(labelDomElement, feldDomElement, hilfeDomElement,
      baueMeldung("alert", "", "felder-meldung aufgabe-fehler", "aufgabe-felder-titelmeldung"),
      baueMeldung("status", "", "felder-meldung beschr-hinweis", "aufgabe-felder-titelsendet"),
      baueAktionen("titel", verwirfTitel, speichereTitel));
    return editorDomElement;
  }

  // Enter im Feld speichert nur ohne Konflikt; das Ersetzen eines neueren Werts bleibt an „Meine Fassung speichern“ gebunden (UX M2).
  function speichereOhneKonflikt(entwurf, speichere) {
    if (entwurf.konflikt) {
      return;
    }

    speichere();
  }

  function baueAktionen(feld, beiVerwerfen, beiSpeichern) {
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "beschr-aktionen felder-aktionen";
    const verwerfenDomElement = baueKnopf("aufgabe-felder-" + feld + "-verwerfen", WORTLAUT.verwerfen, beiVerwerfen);
    const speichernDomElement = baueKnopf("aufgabe-felder-" + feld + "-speichern", WORTLAUT.speichern, beiSpeichern);
    speichernDomElement.classList.add("beschr-haupt");
    aktionenDomElement.append(verwerfenDomElement, speichernDomElement);
    return aktionenDomElement;
  }

  // Zeichnet nur Meldung, Status und Knöpfe; das Feld behält Wert, Cursor und Fokus.
  function zeichneTitelzustand() {
    const entwurf = zustand.titel;
    zeichneEntwurfszustand("titel", "aufgabe-felder-titelfeld", "aufgabe-felder-titelmeldung", "aufgabe-felder-titelsendet", entwurf,
      WORTLAUT.titelSendet, WORTLAUT.titelKonflikt, zustand.aufgabe.titel);
  }

  function zeichneEntwurfszustand(feld, feldId, meldungId, statusId, entwurf, sendetText, konfliktText, gespeichert) {
    const feldDomElement = document.getElementById(feldId);
    const meldungDomElement = document.getElementById(meldungId);
    let meldung = entwurf.meldung;
    if (meldung === "" && entwurf.konflikt) {
      meldung = konfliktText + " " + WORTLAUT.aktuellGespeichert + gespeichert;
    }

    meldungDomElement.textContent = meldung;
    meldungDomElement.hidden = meldung === "";
    feldDomElement.setAttribute("aria-invalid", String(entwurf.ungueltig));
    let status = "";
    if (entwurf.sendet) {
      status = sendetText;
    } else if (entwurf.geaendert && !entwurf.konflikt) {
      status = WORTLAUT.geaendert;
    }

    const statusDomElement = document.getElementById(statusId);
    statusDomElement.textContent = status;
    statusDomElement.hidden = status === "";
    feldDomElement.readOnly = entwurf.sendet;
    const verwerfenDomElement = document.getElementById("aufgabe-felder-" + feld + "-verwerfen");
    const speichernDomElement = document.getElementById("aufgabe-felder-" + feld + "-speichern");
    verwerfenDomElement.textContent = WORTLAUT.verwerfen;
    speichernDomElement.textContent = WORTLAUT.speichern;
    if (entwurf.konflikt) {
      verwerfenDomElement.textContent = WORTLAUT.neuLaden;
      speichernDomElement.textContent = WORTLAUT.meineFassung;
    }

    if (entwurf.sendet) {
      speichernDomElement.textContent = WORTLAUT.speichert;
    }

    // aria-disabled statt disabled (Muster #21/#102): ein gesperrter Knopf behält den Fokus, sonst fiele er auf BODY (UX M3, WCAG 2.4.3).
    verwerfenDomElement.setAttribute("aria-disabled", String(entwurf.sendet));
    speichernDomElement.setAttribute("aria-disabled", String(entwurf.sendet));
  }

  function verwirfTitel() {
    if (zustand.titel.sendet) {
      return;
    }

    const warKonflikt = zustand.titel.konflikt || zustand.titel.geaendert;
    zustand.titel = null;
    zustand.rueckfrage = null;
    zeichneKopf();
    fokussiere("aufgabe-felder-titelstift");
    if (warKonflikt) {
      liesNach();
    }
  }

  async function speichereTitel() {
    const entwurf = zustand.titel;
    if (entwurf.sendet) {
      return;
    }

    entwurf.sendet = true;
    entwurf.meldung = "";
    zeichneTitelzustand();
    await sendeEntwurf("titel", entwurf, { titel: entwurf.text }, versionDesEntwurfs(entwurf));
  }

  // ---------- gemeinsamer Sendeweg der Entwürfe (Titel, Labels) ----------

  // Ein Entwurf sendet den Stand seines Beginns (R00045 K6: 1 → 409 → still mit 2); erst „Meine Fassung speichern“ ersetzt den neueren.
  function versionDesEntwurfs(entwurf) {
    if (entwurf.konflikt) {
      return zustand.aufgabe.version;
    }

    return entwurf.basisVersion;
  }

  async function sendeEntwurf(feld, entwurf, felder, version) {
    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    const antwort = await sendeFelder(Object.assign({}, felder, { version: version }));
    const istNochDerselbeEntwurf = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf && zustand[feld] === entwurf;
    if (!istNochDerselbeEntwurf) {
      return;
    }

    entwurf.sendet = false;
    if (antwort.status === 200 && istAufgabe(antwort.inhalt)) {
      uebernimmGespeichert(antwort.inhalt, feld);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 409) {
      await loeseEntwurfskonflikt(feld, entwurf, felder);
      return;
    }

    entwurf.meldung = entwurfsfehler(feld, antwort, felder);
    entwurf.ungueltig = antwort.status === 400;
    zeichneEntwurf(feld);
    fokussiere(feldId(feld));
  }

  function feldId(feld) {
    return "aufgabe-felder-" + feld + "feld";
  }

  function zeichneEntwurf(feld) {
    if (feld === "titel") {
      zeichneTitelzustand();
      return;
    }

    zeichneLabelzustand();
  }

  function entwurfsfehler(feld, antwort, felder) {
    if (antwort.status === 400 && feld === "titel") {
      return WORTLAUT.titelUngueltig;
    }

    if (antwort.status === 400 && feld === "labels") {
      return labelfehler(felder.labels);
    }

    return gemeinsamerFehler(antwort, WORTLAUT.unbestaetigtEntwurf);
  }

  function gemeinsamerFehler(antwort, unbestaetigt) {
    if (antwort.status === 403) {
      return WORTLAUT.keinRecht;
    }

    if (antwort.status === 404) {
      return WORTLAUT.weg;
    }

    return unbestaetigt;
  }

  // Das Fenster sperrt nicht vorab; die Meldung bestimmt es aus der gesendeten Liste (PO #101).
  function labelfehler(labels) {
    if (labels.length > 20) {
      return WORTLAUT.labelsZuViele;
    }

    const istEineZeileZuLang = labels.some(function (label) {
      return zaehleCodepunkte(label.trim()) > 50;
    });
    if (istEineZeileZuLang) {
      return WORTLAUT.labelsZuLang;
    }

    return WORTLAUT.labelsUngueltig;
  }

  // Nach 409 liest das Fenster nach; ist das eigene Feld seit Beginn des Entwurfs unverändert, sendet es einmal still erneut.
  async function loeseEntwurfskonflikt(feld, entwurf, felder) {
    const neu = await liesAufgabe();
    if (neu === null || zustand === null || zustand[feld] !== entwurf) {
      return;
    }

    const istFeldUnveraendert = istUnveraendert(feld, neu, entwurf.basis);
    uebernimmStandOhneEntwurf(neu);
    const darfStillWiederholen = istFeldUnveraendert && !entwurf.stillWiederholt;
    if (darfStillWiederholen) {
      entwurf.stillWiederholt = true;
      entwurf.basisVersion = neu.version;
      entwurf.sendet = true;
      zeichneEntwurf(feld);
      await sendeEntwurf(feld, entwurf, felder, neu.version);
      return;
    }

    entwurf.konflikt = !istFeldUnveraendert;
    entwurf.meldung = "";
    if (istFeldUnveraendert) {
      entwurf.meldung = WORTLAUT.unbestaetigtEntwurf;
    }

    zeichneEntwurf(feld);
    fokussiere(feldId(feld));
  }

  function istUnveraendert(feld, aufgabe, basis) {
    if (feld === "titel") {
      return aufgabe.titel === basis;
    }

    if (feld === "labels") {
      return sindGleicheListen(aufgabe.labels, basis);
    }

    if (feld === "klasse") {
      return klassenschluessel(aufgabe) === basis;
    }

    return aufgabe.faellig === basis;
  }

  // ---------- Abschnitt rechts: Spalte, Klasse, Labels, Fälligkeit ----------

  function zeichneAbschnitt() {
    const platzDomElement = zustand.platz;
    const titelDomElement = document.createElement("h3");
    titelDomElement.id = "aufgabe-felder-titel";
    titelDomElement.textContent = WORTLAUT.ueberschrift;
    platzDomElement.replaceChildren(titelDomElement, baueSpalte(), baueKlasse(), baueLabels(), baueFaelligkeit());
    if (zustand.rueckfrage !== null) {
      platzDomElement.append(baueRueckfrage());
    }
  }

  function baueGruppe(feld, name) {
    const gruppeDomElement = document.createElement("div");
    gruppeDomElement.className = "felder-gruppe";
    gruppeDomElement.dataset.feld = feld;
    gruppeDomElement.setAttribute("role", "group");
    gruppeDomElement.setAttribute("aria-labelledby", "aufgabe-felder-" + feld + "name");
    const nameDomElement = document.createElement("span");
    nameDomElement.className = "felder-name";
    nameDomElement.id = "aufgabe-felder-" + feld + "name";
    nameDomElement.textContent = name;
    gruppeDomElement.append(nameDomElement);
    return gruppeDomElement;
  }

  function ersetzeGruppe(feld, neueGruppeDomElement) {
    const alteGruppeDomElement = zustand.platz.querySelector('.felder-gruppe[data-feld="' + feld + '"]');
    if (alteGruppeDomElement !== null) {
      alteGruppeDomElement.replaceWith(neueGruppeDomElement);
    }
  }

  function baueWahlknopf(feld, beschriftung, inhaltDomElement) {
    const knopfDomElement = baueKnopf("aufgabe-felder-" + feld + "wahl", "", function () {
      oeffneListe(feld);
    });
    knopfDomElement.classList.add("felder-wahl");
    knopfDomElement.setAttribute("aria-label", beschriftung);
    knopfDomElement.setAttribute("aria-haspopup", "listbox");
    knopfDomElement.setAttribute("aria-expanded", String(zustand.offeneListe === feld));
    const pfeilDomElement = document.createElement("span");
    pfeilDomElement.setAttribute("aria-hidden", "true");
    pfeilDomElement.textContent = "▾";
    knopfDomElement.append(inhaltDomElement, " ", pfeilDomElement);
    const sendetDieseWahl = zustand.wahl !== null && zustand.wahl.feld === feld && zustand.wahl.sendet;
    if (sendetDieseWahl) {
      knopfDomElement.setAttribute("aria-disabled", "true");
    }

    return knopfDomElement;
  }

  function baueText(text, klasse) {
    const textDomElement = document.createElement("span");
    textDomElement.className = klasse;
    textDomElement.textContent = text;
    return textDomElement;
  }

  function wahlmeldungen(feld, gruppeDomElement) {
    const wahl = zustand.wahl;
    const betrifftDiesesFeld = wahl !== null && wahl.feld === feld;
    let status = "";
    if (zustand.status.feld === feld) {
      status = zustand.status.text;
    }

    if (betrifftDiesesFeld && wahl.sendet) {
      status = wahl.sendetText;
    }

    gruppeDomElement.append(baueMeldung("status", status, "felder-meldung beschr-hinweis", "aufgabe-felder-" + feld + "status"));
    const meldetFehler = betrifftDiesesFeld && !wahl.sendet && wahl.meldung !== "";
    if (!meldetFehler) {
      return;
    }

    gruppeDomElement.classList.add("felder-abgewiesen");
    gruppeDomElement.append(baueMeldung("alert", wahl.meldung, "felder-meldung aufgabe-fehler", "aufgabe-felder-" + feld + "meldung"),
      baueMeldung("", WORTLAUT.gewaehlt + wahl.anzeige, "felder-hilfe felder-gewaehlt", ""));
    if (wahl.konflikt) {
      const aktionenDomElement = document.createElement("div");
      aktionenDomElement.className = "beschr-aktionen felder-aktionen";
      const neuLadenDomElement = baueKnopf("aufgabe-felder-" + feld + "-neu-laden", WORTLAUT.neuLaden, verwirfWahl);
      const meineDomElement = baueKnopf("aufgabe-felder-" + feld + "-meine-wahl", WORTLAUT.meineWahl, speichereMeineWahl);
      meineDomElement.classList.add("beschr-haupt");
      aktionenDomElement.append(neuLadenDomElement, meineDomElement);
      gruppeDomElement.append(aktionenDomElement);
    }
  }

  // Spalte: das Board der Adresse zuerst (Auswahl nur mit dem Recht zum Bewegen dort), die übrigen Platzierungen als Text.
  function baueSpalte() {
    const board = geladenesBoard();
    const aufgabe = zustand.aufgabe;
    let slug = "";
    if (board !== null) {
      slug = board.slug;
    }

    const platz = platzAufDemBoard(aufgabe, slug);
    let name = WORTLAUT.spalte;
    if (platz !== null) {
      name = WORTLAUT.spalte + " · " + platz.titel;
    }

    const gruppeDomElement = baueGruppe("spalte", name);
    gruppeDomElement.classList.add("felder-spalten");
    if (platz !== null) {
      const zeigtWahl = darfBewegen(board);
      if (zeigtWahl) {
        gruppeDomElement.append(baueWahlknopf("spalte", WORTLAUT.spalte + " auf " + platz.titel + ": " + platz.spalte.name, baueText(platz.spalte.name, "")));
        if (zustand.offeneListe === "spalte") {
          gruppeDomElement.append(baueListe("spalte", spaltenoptionen(board, platz)));
        }
      } else {
        gruppeDomElement.append(baueText(platz.spalte.name, "felder-wert felder-platz"));
      }
    }

    const andereDomElement = baueAnderePlatzierungen(aufgabe.boards, slug);
    if (andereDomElement.childElementCount > 0) {
      gruppeDomElement.append(andereDomElement);
    }

    wahlmeldungen("spalte", gruppeDomElement);
    return gruppeDomElement;
  }

  function baueAnderePlatzierungen(boards, slugDerFensteradresse) {
    const andereDomElement = document.createElement("ul");
    andereDomElement.className = "felder-andere";
    const mitAdressen = kanbanE.boardEintrag.markiereGleichnamige(boards);
    boards.forEach((board, index) => {
      if (board.slug !== slugDerFensteradresse) {
        andereDomElement.append(baueAnderePlatzierung(board, mitAdressen[index]));
      }
    });
    return andereDomElement;
  }

  function baueAnderePlatzierung(board, mitAdresse) {
    const platzDomElement = document.createElement("li");
    platzDomElement.className = "felder-platz";
    const boardDomElement = kanbanE.boardEintrag.baue(board, { mitAdresse });
    const spalteDomElement = document.createElement("bdi");
    spalteDomElement.textContent = board.spalte.name;
    boardDomElement.firstElementChild.after(": ", spalteDomElement);
    platzDomElement.append(boardDomElement);
    return platzDomElement;
  }

  function spaltenoptionen(board, platz) {
    return board.spalten.map(function (spalte) {
      const istAktuell = spalte.id === platz.spalte.id;
      let text = spalte.name;
      if (istAktuell) {
        text += WORTLAUT.aktuell;
      }

      return { text: text, wert: spalte.id, anzeige: spalte.name, istAktuell: istAktuell };
    });
  }

  function klassenanzeige(aufgabe) {
    if (aufgabe.klasse === null || typeof aufgabe.klasse !== "object") {
      return baueText(WORTLAUT.keineKlasse, "");
    }

    const istGefuehrt = typeof aufgabe.klasse.bezeichnung === "string";
    if (!istGefuehrt) {
      return baueText(aufgabe.klasse.schluessel, "felder-klasse felder-klasse-alt");
    }

    const klasseDomElement = baueText(aufgabe.klasse.bezeichnung, "felder-klasse");
    kanbanE.klassen.setzeFarbe(klasseDomElement, aufgabe.klasse.farbe);
    return klasseDomElement;
  }

  function klassentext(aufgabe) {
    if (aufgabe.klasse === null || typeof aufgabe.klasse !== "object") {
      return WORTLAUT.keineKlasse;
    }

    if (typeof aufgabe.klasse.bezeichnung === "string") {
      return aufgabe.klasse.bezeichnung;
    }

    return aufgabe.klasse.schluessel;
  }

  function baueKlasse() {
    const aufgabe = zustand.aufgabe;
    const gruppeDomElement = baueGruppe("klasse", WORTLAUT.klasse);
    const darfBearbeiten = aufgabe.darfBearbeiten === true;
    const istNichtMehrGefuehrt = aufgabe.klasse !== null && typeof aufgabe.klasse === "object" && typeof aufgabe.klasse.bezeichnung !== "string";
    if (!darfBearbeiten) {
      gruppeDomElement.append(klassenanzeige(aufgabe));
      if (istNichtMehrGefuehrt) {
        gruppeDomElement.append(baueMeldung("", WORTLAUT.nichtMehrWaehlbar, "felder-hilfe", ""));
      }

      return gruppeDomElement;
    }

    if (istNichtMehrGefuehrt) {
      gruppeDomElement.append(klassenanzeige(aufgabe), baueMeldung("", WORTLAUT.nichtMehrWaehlbar, "felder-hilfe", ""),
        baueWahlknopf("klasse", WORTLAUT.klasseAendern, baueText(WORTLAUT.klasseAendern, "")));
    } else {
      gruppeDomElement.append(baueWahlknopf("klasse", WORTLAUT.klasse + ": " + klassentext(aufgabe), klassenanzeige(aufgabe)));
    }

    if (zustand.offeneListe === "klasse") {
      gruppeDomElement.append(baueListe("klasse", klassenoptionen(aufgabe)));
    }

    wahlmeldungen("klasse", gruppeDomElement);
    return gruppeDomElement;
  }

  function klassenoptionen(aufgabe) {
    const aktueller = klassenschluessel(aufgabe);
    let keineText = WORTLAUT.keineKlasse;
    if (aktueller === null) {
      keineText += WORTLAUT.aktuell;
    }

    const optionen = [{ text: keineText, wert: null, anzeige: WORTLAUT.keineKlasse, istAktuell: aktueller === null }];
    aufgabe.klassen.forEach(function (klasse) {
      const istAktuell = klasse.schluessel === aktueller;
      let text = klasse.bezeichnung;
      if (istAktuell) {
        text += WORTLAUT.aktuell;
      }

      optionen.push({ text: text, wert: klasse.schluessel, anzeige: klasse.bezeichnung, istAktuell: istAktuell });
    });
    return optionen;
  }

  // Eine offene Auswahl: Pfeile bewegen den Fokus, Enter oder Klick bestätigt, Esc schließt ohne Anfrage (PO #101).
  function baueListe(feld, optionen) {
    const listeDomElement = document.createElement("div");
    listeDomElement.className = "felder-optionen";
    listeDomElement.id = "aufgabe-felder-" + feld + "liste";
    listeDomElement.setAttribute("role", "listbox");
    listeDomElement.setAttribute("aria-labelledby", "aufgabe-felder-" + feld + "name");
    const hinweisDomElement = baueMeldung("", WORTLAUT.sofort, "felder-hilfe", "aufgabe-felder-" + feld + "hinweis");
    listeDomElement.setAttribute("aria-describedby", hinweisDomElement.id);
    listeDomElement.append(hinweisDomElement);
    optionen.forEach(function (option) {
      const optionDomElement = document.createElement("button");
      optionDomElement.type = "button";
      optionDomElement.className = "aufgabe-knopf felder-option";
      optionDomElement.setAttribute("role", "option");
      optionDomElement.setAttribute("aria-selected", String(option.istAktuell));
      optionDomElement.dataset.wert = JSON.stringify(option.wert);
      optionDomElement.textContent = option.text;
      optionDomElement.addEventListener("click", function () {
        waehle(feld, option);
      });
      optionDomElement.addEventListener("keydown", function (ereignis) {
        bewegeInDerListe(ereignis, listeDomElement);
      });
      listeDomElement.append(optionDomElement);
    });
    return listeDomElement;
  }

  function bewegeInDerListe(ereignis, listeDomElement) {
    const optionen = Array.from(listeDomElement.querySelectorAll(".felder-option"));
    const index = optionen.indexOf(document.activeElement);
    let ziel = -1;
    if (ereignis.key === "ArrowDown") {
      ziel = Math.min(index + 1, optionen.length - 1);
    } else if (ereignis.key === "ArrowUp") {
      ziel = Math.max(index - 1, 0);
    } else if (ereignis.key === "Home") {
      ziel = 0;
    } else if (ereignis.key === "End") {
      ziel = optionen.length - 1;
    }

    if (ziel >= 0) {
      ereignis.preventDefault();
      optionen[ziel].focus();
    }
  }

  function oeffneListe(feld) {
    const sendetEineWahl = zustand.wahl !== null && zustand.wahl.sendet;
    if (sendetEineWahl) {
      return;
    }

    if (zustand.offeneListe === feld) {
      schliesseListe();
      return;
    }

    zustand.offeneListe = feld;
    zeichneAbschnitt();
    const listeDomElement = document.getElementById("aufgabe-felder-" + feld + "liste");
    let zielDomElement = listeDomElement.querySelector('.felder-option[aria-selected="true"]');
    if (zielDomElement === null) {
      zielDomElement = listeDomElement.querySelector(".felder-option");
    }

    zielDomElement.focus();
  }

  function schliesseListe() {
    const feld = zustand.offeneListe;
    zustand.offeneListe = null;
    zeichneAbschnitt();
    fokussiere("aufgabe-felder-" + feld + "wahl");
  }

  // Dieselbe Wahl wie die gespeicherte sendet nicht; jede andere genau eine Anfrage.
  function waehle(feld, option) {
    zustand.offeneListe = null;
    if (option.istAktuell) {
      zeichneAbschnitt();
      fokussiere("aufgabe-felder-" + feld + "wahl");
      return;
    }

    if (feld === "spalte") {
      bewege(option);
      return;
    }

    sendeWahl({ feld: "klasse", wert: option.wert, anzeige: option.anzeige, basis: klassenschluessel(zustand.aufgabe), version: zustand.aufgabe.version,
      sendetText: WORTLAUT.klasseSendet, erfolg: WORTLAUT.klasseGespeichert, sendet: true, meldung: "", konflikt: false, stillWiederholt: false });
  }

  // ---------- gemeinsamer Sendeweg der Wahlen (Klasse, Fälligkeit) ----------

  async function sendeWahl(wahl) {
    zustand.wahl = wahl;
    zustand.status = { feld: "", text: "" };
    zeichneAbschnitt();
    fokussiere(wahlZiel(wahl.feld));
    const felder = {};
    felder[wahl.feld] = wahl.wert;
    felder.version = wahl.version;
    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    const antwort = await sendeFelder(felder);
    const istNochDieselbeWahl = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf && zustand.wahl === wahl;
    if (!istNochDieselbeWahl) {
      return;
    }

    if (antwort.status === 200 && istAufgabe(antwort.inhalt)) {
      bestaetigeWahl(wahl, antwort.inhalt);
      kanbanE.boardsicht.liesKarteNach(antwort.inhalt);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 409) {
      await loeseWahlkonflikt(wahl);
      return;
    }

    if (antwort.status === 0 || antwort.status >= 500) {
      await liesNachDerWahl(wahl);
      return;
    }

    weiseWahlAb(wahl, wahlfehler(wahl, antwort));
  }

  function wahlZiel(feld) {
    if (feld === "faellig") {
      return "aufgabe-felder-faelligwahl";
    }

    return "aufgabe-felder-" + feld + "wahl";
  }

  function wahlfehler(wahl, antwort) {
    if (antwort.status === 400 && wahl.feld === "klasse") {
      return WORTLAUT.klasseUnbekannt;
    }

    if (antwort.status === 400) {
      return WORTLAUT.datumUngueltig;
    }

    return gemeinsamerFehler(antwort, WORTLAUT.unbestaetigtWahl);
  }

  function bestaetigeWahl(wahl, aufgabe) {
    zustand.wahl = null;
    zustand.datum = null;
    uebernimmStandOhneEntwurf(aufgabe);
    zustand.status = { feld: wahl.feld, text: wahl.erfolg };
    zeichneAbschnitt();
    fokussiere(wahlZiel(wahl.feld));
  }

  function weiseWahlAb(wahl, meldung) {
    wahl.sendet = false;
    kanbanE.aufgabenfenster.gibDenStandFrei();
    const istGetippterDatumstext = typeof wahl.datumstext === "string" && !wahl.konflikt;
    if (istGetippterDatumstext) {
      oeffneDatumstextWieder(wahl, meldung);
      return;
    }

    wahl.meldung = meldung;
    zeichneAbschnitt();
    fokussiere(wahlZiel(wahl.feld));
  }

  // Härtung (UX-Review #101): endet das Speichern eines getippten Datums ohne Konflikt erfolglos, steht der Text wieder im Feld.
  function oeffneDatumstextWieder(wahl, meldung) {
    zustand.wahl = null;
    let text = meldung;
    if (meldung === WORTLAUT.unbestaetigtWahl) {
      text = WORTLAUT.unbestaetigtEntwurf;
    }

    zustand.datum = { text: wahl.datumstext, meldung: text, ungueltig: meldung === WORTLAUT.datumUngueltig, kalender: false, monat: wahl.monat,
      basis: wahl.basis, basisVersion: wahl.version, geaendert: false };
    zeichneAbschnitt();
    fokussiere("aufgabe-felder-faelligfeld");
  }

  // Nach unbestätigtem Speichern liest das Fenster nach: steht die Wahl schon, gilt sie als gespeichert (PO #101 „Nachlesen“).
  async function liesNachDerWahl(wahl) {
    const neu = await liesAufgabe();
    if (neu === null || zustand === null || zustand.wahl !== wahl) {
      if (zustand !== null && zustand.wahl === wahl) {
        weiseWahlAb(wahl, WORTLAUT.unbestaetigtWahl);
      }

      return;
    }

    const stehtDieWahl = istUnveraendert(wahl.feld, neu, wahl.wert);
    if (stehtDieWahl) {
      bestaetigeWahl(wahl, neu);
      return;
    }

    uebernimmStandOhneEntwurf(neu);
    weiseWahlAb(wahl, WORTLAUT.unbestaetigtWahl);
  }

  async function loeseWahlkonflikt(wahl) {
    const neu = await liesAufgabe();
    if (neu === null || zustand === null || zustand.wahl !== wahl) {
      return;
    }

    const istFeldUnveraendert = istUnveraendert(wahl.feld, neu, wahl.basis);
    uebernimmStandOhneEntwurf(neu);
    const darfStillWiederholen = istFeldUnveraendert && !wahl.stillWiederholt;
    if (darfStillWiederholen) {
      wahl.stillWiederholt = true;
      wahl.version = neu.version;
      await sendeWahl(wahl);
      return;
    }

    wahl.konflikt = !istFeldUnveraendert;
    let meldung = WORTLAUT.unbestaetigtWahl;
    if (wahl.konflikt) {
      meldung = konflikttextDerWahl(wahl.feld) + " " + WORTLAUT.aktuellGespeichert + aktuellerWert(wahl.feld, neu);
    }

    weiseWahlAb(wahl, meldung);
  }

  function konflikttextDerWahl(feld) {
    if (feld === "klasse") {
      return WORTLAUT.klasseKonflikt;
    }

    return WORTLAUT.faelligkeitKonflikt;
  }

  function aktuellerWert(feld, aufgabe) {
    if (feld === "klasse") {
      return klassentext(aufgabe);
    }

    if (aufgabe.faellig === null) {
      return WORTLAUT.keineFaelligkeit;
    }

    return anzeigeDerFaelligkeit(aufgabe.faellig);
  }

  function speichereMeineWahl() {
    const wahl = zustand.wahl;
    wahl.sendet = true;
    wahl.meldung = "";
    wahl.konflikt = false;
    wahl.basis = istUnveraendertBasis(wahl.feld);
    wahl.version = zustand.aufgabe.version;
    sendeWahl(wahl);
  }

  function istUnveraendertBasis(feld) {
    if (feld === "klasse") {
      return klassenschluessel(zustand.aufgabe);
    }

    return zustand.aufgabe.faellig;
  }

  function verwirfWahl() {
    const feld = zustand.wahl.feld;
    zustand.wahl = null;
    zeichneAbschnitt();
    fokussiere(wahlZiel(feld));
  }

  // ---------- Spalte über bewegen ----------

  async function bewege(option) {
    const board = geladenesBoard();
    const platz = platzAufDemBoard(zustand.aufgabe, board.slug);
    const wahl = { feld: "spalte", wert: option.wert, anzeige: option.anzeige, sendet: true, meldung: "", konflikt: false, sendetText: WORTLAUT.spalteSendet };
    zustand.wahl = wahl;
    zustand.status = { feld: "", text: "" };
    zeichneAbschnitt();
    fokussiere("aufgabe-felder-spaltewahl");
    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    const adresse = "/api/boards/" + encodeURIComponent(board.slug) + "/bewegen";
    const antwort = await seite.frage(adresse, jsonAnfrage("POST", { aufgabe: zustand.kennung, spalte: option.wert }), FRIST);
    const istNochDieselbeWahl = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf && zustand.wahl === wahl;
    kanbanE.boardsicht.aktualisiereSpalte(platz.spalte.id);
    kanbanE.boardsicht.aktualisiereSpalte(option.wert);
    if (!istNochDieselbeWahl) {
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const istBewegt = antwort.status === 200 && typeof antwort.inhalt.bewegt === "boolean";
    if (istBewegt) {
      await bestaetigeZug(wahl, option);
      return;
    }

    if (antwort.status === 0 || antwort.status >= 500) {
      await liesNachDemZug(wahl, option);
      return;
    }

    weiseWahlAb(wahl, zugfehler(antwort));
  }

  async function bestaetigeZug(wahl, option) {
    const neu = await liesAufgabe();
    if (zustand === null || zustand.wahl !== wahl) {
      return;
    }

    if (neu !== null) {
      uebernimmStandOhneEntwurf(neu);
    }

    zustand.wahl = null;
    zustand.status = { feld: "spalte", text: "„" + zustand.aufgabe.titel + "“ liegt jetzt in „" + option.anzeige + "“ an Platz 1." };
    zeichneAbschnitt();
    fokussiere("aufgabe-felder-spaltewahl");
  }

  async function liesNachDemZug(wahl, option) {
    const neu = await liesAufgabe();
    if (zustand === null || zustand.wahl !== wahl) {
      return;
    }

    const board = geladenesBoard();
    let platz = null;
    if (neu !== null && board !== null) {
      platz = platzAufDemBoard(neu, board.slug);
    }

    const stehtDerZug = platz !== null && platz.spalte.id === option.wert;
    if (stehtDerZug) {
      await bestaetigeZug(wahl, option);
      return;
    }

    if (neu !== null) {
      uebernimmStandOhneEntwurf(neu);
    }

    weiseWahlAb(wahl, WORTLAUT.bewegtUnbestaetigt);
  }

  function zugfehler(antwort) {
    if (antwort.status === 403) {
      return WORTLAUT.bewegtKeinRecht;
    }

    if (antwort.status === 404) {
      return WORTLAUT.bewegtWeg;
    }

    if (antwort.status === 400 && antwort.inhalt.fehler === "spalte.ungueltig") {
      return WORTLAUT.bewegtSpalteWeg;
    }

    return WORTLAUT.bewegtFehler;
  }

  // ---------- Labels ----------

  function baueLabels() {
    const aufgabe = zustand.aufgabe;
    const gruppeDomElement = baueGruppe("labels", WORTLAUT.labels);
    if (zustand.labels !== null) {
      gruppeDomElement.append(baueLabeleditor());
      return gruppeDomElement;
    }

    if (aufgabe.labels.length === 0) {
      gruppeDomElement.append(baueMeldung("", WORTLAUT.keineLabels, "felder-hilfe felder-leer", ""));
    } else {
      const listeDomElement = document.createElement("ul");
      listeDomElement.className = "felder-liste";
      aufgabe.labels.forEach(function (label) {
        const chipDomElement = document.createElement("li");
        chipDomElement.className = "felder-chip";
        chipDomElement.textContent = label;
        listeDomElement.append(chipDomElement);
      });
      gruppeDomElement.append(listeDomElement);
    }

    if (aufgabe.darfBearbeiten === true) {
      const knopfDomElement = baueKnopf("aufgabe-felder-labelswahl", WORTLAUT.labelsBearbeiten, beginneLabels);
      knopfDomElement.classList.add("beschr-haupt");
      gruppeDomElement.append(knopfDomElement);
    }

    if (zustand.status.feld === "labels") {
      gruppeDomElement.append(baueMeldung("status", zustand.status.text, "felder-meldung beschr-hinweis", "aufgabe-felder-labelsstatus"));
    }

    return gruppeDomElement;
  }

  function beginneLabels() {
    zustand.status = { feld: "", text: "" };
    const text = zustand.aufgabe.labels.join("\n");
    zustand.labels = { text: text, start: text, basis: zustand.aufgabe.labels.slice(), basisVersion: zustand.aufgabe.version, sendet: false, meldung: "",
      ungueltig: false, konflikt: false, geaendert: false, stillWiederholt: false };
    ersetzeGruppe("labels", baueLabels());
    zeichneLabelzustand();
    fokussiere("aufgabe-felder-labelsfeld");
  }

  function baueLabeleditor() {
    const editorDomElement = document.createElement("div");
    editorDomElement.className = "felder-editor";
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = "aufgabe-felder-labelsfeld";
    labelDomElement.textContent = WORTLAUT.labels;
    const feldDomElement = document.createElement("textarea");
    feldDomElement.id = "aufgabe-felder-labelsfeld";
    feldDomElement.rows = 4;
    feldDomElement.value = zustand.labels.text;
    feldDomElement.setAttribute("aria-describedby", "aufgabe-felder-labelsmeldung aufgabe-felder-labelshilfe");
    feldDomElement.addEventListener("input", function () {
      zustand.labels.text = feldDomElement.value;
    });
    feldDomElement.addEventListener("keydown", function (ereignis) {
      const istEnterOhneUmschalt = ereignis.key === "Enter" && !ereignis.shiftKey;
      if (istEnterOhneUmschalt) {
        ereignis.preventDefault();
        speichereOhneKonflikt(zustand.labels, speichereLabels);
      }
    });
    const hilfeDomElement = baueMeldung("", WORTLAUT.labelsHilfe, "felder-hilfe", "aufgabe-felder-labelshilfe");
    editorDomElement.append(labelDomElement, feldDomElement, hilfeDomElement,
      baueMeldung("alert", "", "felder-meldung aufgabe-fehler", "aufgabe-felder-labelsmeldung"),
      baueMeldung("status", "", "felder-meldung beschr-hinweis", "aufgabe-felder-labelssendet"),
      baueAktionen("labels", verwirfLabels, speichereLabels));
    return editorDomElement;
  }

  function zeichneLabelzustand() {
    zeichneEntwurfszustand("labels", "aufgabe-felder-labelsfeld", "aufgabe-felder-labelsmeldung", "aufgabe-felder-labelssendet", zustand.labels,
      WORTLAUT.labelsSendet, WORTLAUT.labelsKonflikt, zustand.aufgabe.labels.join(", "));
  }

  // Leere und nur aus Leerzeichen bestehende Zeilen fallen vor dem Senden weg; getrennt wird nur an Zeilen, nie an Kommas.
  function labelsAusText(text) {
    return text.split(/\r\n|\r|\n/).filter(function (zeile) {
      return zeile.trim() !== "";
    });
  }

  async function speichereLabels() {
    const entwurf = zustand.labels;
    if (entwurf.sendet) {
      return;
    }

    entwurf.sendet = true;
    entwurf.meldung = "";
    zeichneLabelzustand();
    await sendeEntwurf("labels", entwurf, { labels: labelsAusText(entwurf.text) }, versionDesEntwurfs(entwurf));
  }

  function verwirfLabels() {
    if (zustand.labels.sendet) {
      return;
    }

    const warKonflikt = zustand.labels.konflikt || zustand.labels.geaendert;
    zustand.labels = null;
    zustand.rueckfrage = null;
    zeichneAbschnitt();
    fokussiere("aufgabe-felder-labelswahl");
    if (warKonflikt) {
      liesNach();
    }
  }

  // ---------- Fälligkeit ----------

  function baueFaelligkeit() {
    const aufgabe = zustand.aufgabe;
    const gruppeDomElement = baueGruppe("faellig", WORTLAUT.faelligkeit);
    gruppeDomElement.append(baueFaelligkeitswert(aufgabe));
    if (aufgabe.darfBearbeiten !== true) {
      return gruppeDomElement;
    }

    if (zustand.datum !== null) {
      gruppeDomElement.append(baueDatumseditor());
    } else {
      let text = WORTLAUT.datumWaehlen;
      if (aufgabe.faellig !== null) {
        text = WORTLAUT.datumAendern;
      }

      const knopfDomElement = baueKnopf("aufgabe-felder-faelligwahl", text, beginneDatum);
      knopfDomElement.classList.add("beschr-haupt");
      if (sendetEineWahl()) {
        knopfDomElement.setAttribute("aria-disabled", "true");
      }

      gruppeDomElement.append(knopfDomElement);
    }

    wahlmeldungen("faellig", gruppeDomElement);
    return gruppeDomElement;
  }

  function baueFaelligkeitswert(aufgabe) {
    if (aufgabe.faellig === null) {
      return baueMeldung("", WORTLAUT.keineFaelligkeit, "felder-leer", "aufgabe-felder-faelligwert");
    }

    const zeitDomElement = document.createElement("time");
    zeitDomElement.dateTime = aufgabe.faellig;
    zeitDomElement.textContent = anzeigeDerFaelligkeit(aufgabe.faellig);
    const absatzDomElement = document.createElement("p");
    absatzDomElement.className = "felder-wert";
    absatzDomElement.id = "aufgabe-felder-faelligwert";
    absatzDomElement.append(zeitDomElement);
    return absatzDomElement;
  }

  // Eine fremde Änderung bei offenem Datumsentwurf: der gespeicherte Wert und der Hinweis werden ersetzt, das Feld behält Text und Fokus.
  function zeichneDatumsstand() {
    const wertDomElement = document.getElementById("aufgabe-felder-faelligwert");
    if (wertDomElement !== null) {
      wertDomElement.replaceWith(baueFaelligkeitswert(zustand.aufgabe));
    }

    const hinweisDomElement = document.getElementById("aufgabe-felder-faelliggeaendert");
    if (hinweisDomElement !== null) {
      hinweisDomElement.textContent = WORTLAUT.geaendert;
      hinweisDomElement.hidden = false;
    }
  }

  function sendetEineWahl() {
    return zustand.wahl !== null && zustand.wahl.sendet;
  }

  function gespeicherterDatumstext() {
    if (zustand.aufgabe.faellig === null) {
      return "";
    }

    return deutschAusIso(zustand.aufgabe.faellig);
  }

  // Solange eine Wahl gespeichert wird, öffnet kein Datumsentwurf (UX M4): er ersetzte die laufende Wahl.
  function beginneDatum() {
    if (sendetEineWahl()) {
      return;
    }

    zustand.status = { feld: "", text: "" };
    zustand.wahl = null;
    const heute = new Date();
    let monat = { jahr: heute.getFullYear(), monat: heute.getMonth() + 1 };
    if (zustand.aufgabe.faellig !== null) {
      const tag = tagAusIso(zustand.aufgabe.faellig);
      monat = { jahr: tag.jahr, monat: tag.monat };
    }

    zustand.datum = { text: gespeicherterDatumstext(), meldung: "", ungueltig: false, kalender: false, monat: monat, basis: zustand.aufgabe.faellig,
      basisVersion: zustand.aufgabe.version, geaendert: false };
    ersetzeGruppe("faellig", baueFaelligkeit());
    fokussiere("aufgabe-felder-faelligfeld");
  }

  function baueDatumseditor() {
    const datum = zustand.datum;
    const editorDomElement = document.createElement("div");
    editorDomElement.className = "felder-editor";
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = "aufgabe-felder-faelligfeld";
    labelDomElement.textContent = WORTLAUT.datumFeld;
    const feldDomElement = document.createElement("input");
    feldDomElement.id = "aufgabe-felder-faelligfeld";
    feldDomElement.type = "text";
    feldDomElement.inputMode = "numeric";
    feldDomElement.value = datum.text;
    feldDomElement.setAttribute("aria-describedby", "aufgabe-felder-faelligfehler aufgabe-felder-faellighilfe");
    feldDomElement.setAttribute("aria-invalid", String(datum.ungueltig));
    feldDomElement.addEventListener("input", function () {
      datum.text = feldDomElement.value;
    });
    feldDomElement.addEventListener("keydown", function (ereignis) {
      if (ereignis.key === "Enter") {
        ereignis.preventDefault();
        bestaetigeDatumstext();
      }
    });
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "beschr-aktionen felder-aktionen";
    const kalenderDomElement = baueKnopf("aufgabe-felder-kalender-oeffnen", WORTLAUT.kalenderOeffnen, schalteKalender);
    kalenderDomElement.setAttribute("aria-expanded", String(datum.kalender));
    const speichernDomElement = baueKnopf("aufgabe-felder-faellig-speichern", WORTLAUT.speichern, bestaetigeDatumstext);
    speichernDomElement.classList.add("beschr-haupt");
    aktionenDomElement.append(kalenderDomElement, speichernDomElement);
    if (zustand.aufgabe.faellig !== null) {
      aktionenDomElement.append(baueKnopf("aufgabe-felder-faellig-entfernen", WORTLAUT.faelligkeitEntfernen, entferneFaelligkeit));
    }

    let hinweis = "";
    if (datum.geaendert) {
      hinweis = WORTLAUT.geaendert;
    }

    editorDomElement.append(labelDomElement, feldDomElement, baueMeldung("", WORTLAUT.datumHilfe, "felder-hilfe", "aufgabe-felder-faellighilfe"),
      baueMeldung("alert", datum.meldung, "felder-meldung aufgabe-fehler", "aufgabe-felder-faelligfehler"),
      baueMeldung("status", hinweis, "felder-meldung beschr-hinweis", "aufgabe-felder-faelliggeaendert"), aktionenDomElement);
    if (datum.kalender) {
      editorDomElement.append(baueKalender(datum.monat));
    }

    return editorDomElement;
  }

  function bestaetigeDatumstext() {
    const tag = tagAusDeutsch(zustand.datum.text);
    if (tag === null) {
      zustand.datum.meldung = WORTLAUT.datumUngueltig;
      zustand.datum.ungueltig = true;
      ersetzeGruppe("faellig", baueFaelligkeit());
      fokussiere("aufgabe-felder-faelligfeld");
      return;
    }

    waehleTag(tag, zustand.datum.text);
  }

  function waehleTag(tag, datumstext) {
    const iso = isoAusTag(tag);
    if (iso === zustand.aufgabe.faellig) {
      zustand.datum = null;
      zeichneAbschnitt();
      fokussiere("aufgabe-felder-faelligwahl");
      return;
    }

    sendeDatum(iso, anzeigeDerFaelligkeit(iso), datumstext);
  }

  function entferneFaelligkeit() {
    sendeDatum(null, WORTLAUT.keineFaelligkeit, null);
  }

  // Der Datumsentwurf sendet Ausgangswert und Stand seines Beginns (UX M1): eine inzwischen fremde Fälligkeit führt über 409 zur Konfliktwahl.
  function sendeDatum(wert, anzeige, datumstext) {
    const datum = zustand.datum;
    zustand.datum = null;
    sendeWahl({ feld: "faellig", wert: wert, anzeige: anzeige, basis: datum.basis, version: datum.basisVersion, datumstext: datumstext, monat: datum.monat,
      sendetText: WORTLAUT.faelligkeitSendet, erfolg: WORTLAUT.faelligkeitGespeichert, sendet: true, meldung: "", konflikt: false, stillWiederholt: false });
  }

  function schalteKalender() {
    zustand.datum.kalender = !zustand.datum.kalender;
    ersetzeGruppe("faellig", baueFaelligkeit());
    fokussiere("aufgabe-felder-kalender-oeffnen");
  }

  // Monatswechsel sendet nie; erst die Wahl eines Tages speichert (PO #101).
  function baueKalender(monat) {
    const kalenderDomElement = document.createElement("div");
    kalenderDomElement.className = "felder-kalender";
    kalenderDomElement.id = "aufgabe-felder-kalender";
    const kopfDomElement = document.createElement("div");
    kopfDomElement.className = "felder-kalenderkopf";
    const monatDomElement = document.createElement("span");
    monatDomElement.id = "aufgabe-felder-kalendermonat";
    monatDomElement.textContent = MONATE[monat.monat - 1] + " " + monat.jahr;
    kopfDomElement.append(baueKnopf("aufgabe-felder-voriger-monat", WORTLAUT.voriger, function () {
      blaettere(-1);
    }), monatDomElement, baueKnopf("aufgabe-felder-naechster-monat", WORTLAUT.naechster, function () {
      blaettere(1);
    }));
    const tageDomElement = document.createElement("div");
    tageDomElement.className = "felder-tage";
    tageDomElement.setAttribute("role", "group");
    tageDomElement.setAttribute("aria-labelledby", monatDomElement.id);
    for (let nummer = 1; nummer <= tageImMonat(monat.jahr, monat.monat); nummer++) {
      const tag = { jahr: monat.jahr, monat: monat.monat, tag: nummer };
      const tagDomElement = baueKnopf("", String(nummer), function () {
        waehleTag(tag, null);
      });
      tagDomElement.setAttribute("aria-label", wochentag(tag) + " " + deutschAusTag(tag));
      tageDomElement.append(tagDomElement);
    }

    kalenderDomElement.append(kopfDomElement, tageDomElement);
    return kalenderDomElement;
  }

  function blaettere(richtung) {
    const monat = zustand.datum.monat;
    let neuerMonat = monat.monat + richtung;
    let jahr = monat.jahr;
    if (neuerMonat < 1) {
      neuerMonat = 12;
      jahr -= 1;
    } else if (neuerMonat > 12) {
      neuerMonat = 1;
      jahr += 1;
    }

    zustand.datum.monat = { jahr: jahr, monat: neuerMonat };
    ersetzeGruppe("faellig", baueFaelligkeit());
    let ziel = "aufgabe-felder-naechster-monat";
    if (richtung < 0) {
      ziel = "aufgabe-felder-voriger-monat";
    }

    fokussiere(ziel);
  }

  // ---------- Rückfrage, Esc, Meldung „geändert“ ----------

  function hatGeaendertenEntwurf() {
    if (zustand === null) {
      return false;
    }

    const titelGeaendert = zustand.titel !== null && !zustand.titel.sendet && zustand.titel.text !== zustand.aufgabe.titel;
    const labelsGeaendert = zustand.labels !== null && !zustand.labels.sendet && zustand.labels.text !== zustand.labels.start;
    const datumGeaendert = zustand.datum !== null && zustand.datum.text.trim() !== gespeicherterDatumstext();
    return titelGeaendert || labelsGeaendert || datumGeaendert;
  }

  // ✕, Zurück-Taste und Adresswechsel: bei geändertem Entwurf hält der Abschnitt das Fenster mit einer Rückfrage auf (wie PO #102).
  function haeltAuf(weiter) {
    if (!hatGeaendertenEntwurf()) {
      return false;
    }

    zustand.rueckfrage = { weiter: weiter };
    const vorhandeneDomElement = zustand.platz.querySelector(".felder-entscheidung");
    if (vorhandeneDomElement === null) {
      zustand.platz.append(baueRueckfrage());
    }

    fokussiere("aufgabe-felder-weiter");
    return true;
  }

  function baueRueckfrage() {
    const entscheidungDomElement = document.createElement("div");
    entscheidungDomElement.className = "beschr-entscheidung felder-entscheidung";
    entscheidungDomElement.setAttribute("role", "group");
    entscheidungDomElement.setAttribute("aria-labelledby", "aufgabe-felder-rueckfrage");
    const frageDomElement = document.createElement("h4");
    frageDomElement.id = "aufgabe-felder-rueckfrage";
    frageDomElement.textContent = WORTLAUT.rueckfrage;
    const textDomElement = document.createElement("p");
    textDomElement.textContent = WORTLAUT.rueckfrageText;
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "beschr-aktionen";
    const weiterDomElement = baueKnopf("aufgabe-felder-weiter", WORTLAUT.weiter, bearbeiteWeiter);
    weiterDomElement.classList.add("beschr-haupt");
    aktionenDomElement.append(weiterDomElement, baueKnopf("aufgabe-felder-entwurf-verwerfen", WORTLAUT.entwurfVerwerfen, fuehreWunschAus));
    entscheidungDomElement.append(frageDomElement, textDomElement, aktionenDomElement);
    return entscheidungDomElement;
  }

  // „Weiter bearbeiten“ führt zurück in das Feld des Entwurfs (Titel vor Labels vor Datum).
  function bearbeiteWeiter() {
    zustand.rueckfrage = null;
    const entscheidungDomElement = zustand.platz.querySelector(".felder-entscheidung");
    if (entscheidungDomElement !== null) {
      entscheidungDomElement.remove();
    }

    if (zustand.titel !== null) {
      fokussiere("aufgabe-felder-titelfeld");
      return;
    }

    if (zustand.labels !== null) {
      fokussiere("aufgabe-felder-labelsfeld");
      return;
    }

    fokussiere("aufgabe-felder-faelligfeld");
  }

  function fuehreWunschAus() {
    const weiter = zustand.rueckfrage.weiter;
    zustand.titel = null;
    zustand.labels = null;
    zustand.datum = null;
    zustand.rueckfrage = null;
    zeichneAlles();
    weiter();
  }

  // Reihenfolge von Esc (PO #101): Rückfrage, offene Auswahl, dann Entwurf oder abgewiesene Wahl; erst danach schließt das Fenster.
  function beiEsc() {
    if (zustand === null) {
      return false;
    }

    if (zustand.rueckfrage !== null) {
      bearbeiteWeiter();
      return true;
    }

    if (zustand.offeneListe !== null) {
      schliesseListe();
      return true;
    }

    if (zustand.datum !== null && zustand.datum.kalender) {
      schalteKalender();
      return true;
    }

    return verwirfOffenes();
  }

  function verwirfOffenes() {
    if (zustand.titel !== null) {
      if (!zustand.titel.sendet) {
        verwirfTitel();
      }

      return true;
    }

    if (zustand.labels !== null) {
      if (!zustand.labels.sendet) {
        verwirfLabels();
      }

      return true;
    }

    if (zustand.datum !== null) {
      zustand.datum = null;
      zeichneAbschnitt();
      fokussiere("aufgabe-felder-faelligwahl");
      return true;
    }

    const hatAbgewieseneWahl = zustand.wahl !== null && !zustand.wahl.sendet;
    if (hatAbgewieseneWahl) {
      verwirfWahl();
      return true;
    }

    return false;
  }

  // Klasse und Fälligkeit zeigen die eigene Wahl erst mit der Antwort: bis dahin zeichnet das Nachlesen des Fensters nichts (Kopf und Felder gemeinsam).
  function haeltStandZurueck() {
    return zustand !== null && sendetEineWahl() && zustand.wahl.feld !== "spalte";
  }

  // Meldung „aufgabe.geaendert“: die Felder ohne Entwurf zeigen den neuen Stand, ein Entwurf bleibt Zeichen für Zeichen mit Hinweis.
  function beiNeuemStand(aufgabe) {
    if (zustand === null) {
      return;
    }

    // Ein Zug ändert die Version nicht, wohl aber die Spalte: auch sie gehört zum Stand (R00086 F0024).
    const standIstUnveraendert = aufgabe.version === zustand.aufgabe.version && istDieselbeKlasse(zustand.aufgabe.klasse, aufgabe.klasse)
      && sindDieselbenPlaetze(zustand.aufgabe.boards, aufgabe.boards);
    if (standIstUnveraendert) {
      return;
    }

    const hatEntwurf = zustand.titel !== null || zustand.labels !== null || zustand.datum !== null;
    const fokus = fokusschluessel();
    zustand.aufgabe = aufgabe;
    if (!hatEntwurf) {
      zeichneAlles();
      stelleFokusHer(fokus);
      return;
    }

    [zustand.titel, zustand.labels, zustand.datum].forEach(function (entwurf) {
      if (entwurf !== null) {
        entwurf.geaendert = true;
      }
    });
    if (zustand.titel !== null) {
      zeichneTitelzustand();
    }

    if (zustand.labels !== null) {
      zeichneLabelzustand();
    }

    ersetzeGruppe("spalte", baueSpalte());
    ersetzeGruppe("klasse", baueKlasse());
    if (zustand.labels === null) {
      ersetzeGruppe("labels", baueLabels());
    }

    if (zustand.datum === null) {
      ersetzeGruppe("faellig", baueFaelligkeit());
    } else {
      zeichneDatumsstand();
    }

    stelleFokusHer(fokus);
  }

  // Fokus beim Neuzeichnen über einen Inhaltsschlüssel, nie über die Position (Muster #102, UX M5): Id, sonst Liste und Wert der Option.
  function fokusschluessel() {
    const aktiv = document.activeElement;
    if (aktiv === null) {
      return null;
    }

    const istOption = aktiv.classList.contains("felder-option") && aktiv.parentElement !== null;
    if (istOption) {
      return { element: aktiv, id: "", liste: aktiv.parentElement.id, wert: aktiv.dataset.wert };
    }

    return { element: aktiv, id: aktiv.id, liste: "", wert: "" };
  }

  function stelleFokusHer(fokus) {
    const istNochDa = fokus === null || fokus.element.isConnected;
    if (istNochDa) {
      return;
    }

    if (fokus.liste === "") {
      if (fokus.id !== "") {
        fokussiere(fokus.id);
      }

      return;
    }

    const listeDomElement = document.getElementById(fokus.liste);
    if (listeDomElement === null) {
      return;
    }

    const optionen = Array.from(listeDomElement.querySelectorAll(".felder-option"));
    let ziel = optionen.find(function (option) {
      return option.dataset.wert === fokus.wert;
    });
    if (ziel === undefined) {
      ziel = listeDomElement.querySelector('.felder-option[aria-selected="true"]') || optionen[0];
    }

    ziel.focus();
  }

  // Eine Antwort mit kleinerer Version als der Stand der Felder kam verspätet an und zeichnet nichts (der jüngste Stand gewinnt).
  function uebernimmStandOhneEntwurf(aufgabe) {
    if (aufgabe.version < zustand.aufgabe.version) {
      return;
    }

    const klasseHatSichGeaendert = !istDieselbeKlasse(zustand.aufgabe.klasse, aufgabe.klasse);
    zustand.aufgabe = aufgabe;
    if (klasseHatSichGeaendert) {
      const fokus = fokusschluessel();
      ersetzeGruppe("klasse", baueKlasse());
      stelleFokusHer(fokus);
    }

    kanbanE.aufgabenfenster.uebernimmStand(aufgabe);
  }

  function sindDieselbenPlaetze(bisher, jetzt) {
    const schluessel = boards => JSON.stringify(boards.map(board => [board.slug, board.spalte?.id, board.spalte?.name]));
    return schluessel(bisher) === schluessel(jetzt);
  }

  function istDieselbeKlasse(bisher, jetzt) {
    return bisher?.schluessel === jetzt?.schluessel && bisher?.bezeichnung === jetzt?.bezeichnung && bisher?.farbe === jetzt?.farbe;
  }

  // Eigenes 200: Kopf und Abschnitt zeigen den bestätigten Wert, die Karte auf dem Board wird nachgelesen (ADR-0048 Festlegung 7).
  function uebernimmGespeichert(aufgabe, feld) {
    uebernimmStandOhneEntwurf(aufgabe);
    kanbanE.boardsicht.liesKarteNach(aufgabe);
    zustand[feld] = null;
    if (feld === "titel") {
      zustand.status = { feld: "titel", text: WORTLAUT.titelGespeichert };
      zeichneKopf();
      fokussiere("aufgabe-felder-titelstift");
      return;
    }

    zustand.status = { feld: "labels", text: WORTLAUT.labelsGespeichert };
    zeichneAbschnitt();
    fokussiere("aufgabe-felder-labelswahl");
  }

  // ---------- Server ----------

  function jsonAnfrage(methode, inhalt) {
    return { method: methode, headers: { Accept: "application/json", "Content-Type": "application/json" }, body: JSON.stringify(inhalt) };
  }

  function sendeFelder(felder) {
    return seite.frage("/api/aufgaben/" + zustand.kennung, jsonAnfrage("PATCH", felder), FRIST);
  }

  function istAufgabe(aufgabe) {
    return typeof aufgabe.titel === "string" && Array.isArray(aufgabe.labels) && Array.isArray(aufgabe.boards) && Number.isInteger(aufgabe.version);
  }

  async function liesAufgabe() {
    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    const antwort = await seite.frage("/api/aufgaben/" + zustand.kennung, undefined, FRIST);
    const istNochDieselbeAufgabe = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf;
    if (!istNochDieselbeAufgabe || antwort.status !== 200 || !istAufgabe(antwort.inhalt)) {
      return null;
    }

    return antwort.inhalt;
  }

  async function liesNach() {
    const neu = await liesAufgabe();
    if (neu === null) {
      return;
    }

    // Über das Fenster, damit Kopf und Felder denselben Stand aus derselben Antwort zeichnen.
    kanbanE.aufgabenfenster.uebernimmStand(neu);
  }

  function warnVorDemVerlassen(ereignis) {
    if (hatGeaendertenEntwurf()) {
      ereignis.preventDefault();
      ereignis.returnValue = "";
    }
  }

  window.addEventListener("beforeunload", warnVorDemVerlassen);
  // `kopf`: der Titeleditor steht im Kopfplatz des Fensters; Esc dort gehört diesem Abschnitt.
  kanbanE.aufgabenfenster.abschnitt({ name: "felder",
    kuerzel: { taste: "e", text: "Titel bearbeiten", aktion: beginneTitel,
      angeboten: () => zustand !== null && zustand.aufgabe.darfBearbeiten === true && zustand.titel === null },
    ort: "daten", kopf: true, reihenfolge: 10, zeige: zeige, vergiss: vergiss, beiEsc: beiEsc,
    haeltAuf: haeltAuf, beiNeuemStand: beiNeuemStand, haeltStandZurueck: haeltStandZurueck });
  kanbanE.aufgabeFelder = { tagAusDeutsch: tagAusDeutsch, anzeigeDerFaelligkeit: anzeigeDerFaelligkeit, deutschAusIso: deutschAusIso };
}());
