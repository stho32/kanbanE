(function () {
  "use strict";

  // Abschnitt „Nummernkreise“ der Einstellungen der Instanz (R00100 K5–K6, ADR-0061 Entscheidung 8, A00109, Artboard D0004 #nummernkreise). Jede Handlung sendet genau eine
  // Anfrage; Stand und nächste Nummer kommen nur aus der gelesenen Liste. Fremdtext (Boardtitel, Präfix) steht nie als Markup, nur über textContent und setAttribute.
  // Die Wortlaute sind die vom PO freigegebenen (2026-12-08); ein unbestätigter Ausgang liest die Liste neu und sendet nie von selbst noch einmal.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const route = "#/instanz/nummernkreise";
  const pfad = "/api/nummernkreise";
  const fristInMillisekunden = 15000;
  const suchverzoegerung = 250;
  const trefferJeSeite = 20;
  const praefixFehler = "Beginne mit A–Z und verwende insgesamt 2 bis 8 Zeichen: nur A–Z und 0–9.";
  const praefixVergeben = "Dieses Präfix ist bereits vergeben.";
  const weitereLaedt = "Weitere Boards werden geladen …";
  const weitereFehler = "Weitere Boards konnten nicht geladen werden.";
  const weitereGeladen = "Weitere Boards geladen.";
  const nichtMehrVerfuegbar = "Das Board oder der Nummernkreis ist nicht mehr verfügbar.";
  const anlegenUnbestaetigt = "Das Anlegen konnte nicht bestätigt werden. Der Nummernkreis kann trotzdem angelegt worden sein.";
  const zuordnenUnbestaetigt = "Das Zuordnen konnte nicht bestätigt werden. Die Liste zeigt den aktuellen Stand.";
  const element = id => document.getElementById(id);
  let darfPflegen = false;
  let leseKennung = 0;
  let kreise = [];
  let sendet = false;
  let ausloeserKnopf = null;
  let suchKennung = 0;
  let suchTimer = null;
  let aktion = null;
  let treffer = [];
  let aktiv = -1;
  let gewaehlt = null;

  function init() {
    element("nummernkreis-neu").addEventListener("click", ereignis => oeffneAnlegen(ereignis.currentTarget));
    element("nummernkreise-erneut").addEventListener("click", () => lade(null));
    element("nummernkreis-anlegen-formular").addEventListener("submit", sendeAnlegen);
    element("nummernkreis-anlegen-abbrechen").addEventListener("click", schliesseAnlegen);
    element("nummernkreis-anlegen-dialog").addEventListener("cancel", ereignis => {
      ereignis.preventDefault();
      schliesseAnlegen();
    });
    element("nummernkreis-board-abbrechen").addEventListener("click", schliesseBoarddialog);
    element("nummernkreis-board-dialog").addEventListener("cancel", ereignis => {
      ereignis.preventDefault();
      schliesseBoarddialog();
    });
    element("nummernkreis-board-senden").addEventListener("click", gehWeiter);
    element("nummernkreis-board-suchfeld").addEventListener("input", plane);
    element("nummernkreis-board-suchfeld").addEventListener("keydown", bedienTrefferliste);
  }

  function istRoute() {
    return window.location.hash === route;
  }

  function setzePflegerecht(erlaubt) {
    darfPflegen = erlaubt;
    element("nummernkreis-neu").hidden = !erlaubt || (element("nummernkreise-liste").hidden && element("nummernkreise-leer").hidden);
  }

  function zeige() {
    kanbanE.signale.zeigeRahmen("nummernkreise");
    element("nummernkreise-titel").focus();
    lade(null);
  }

  function verwirf() {
    leseKennung += 1;
    sendet = false;
    kreise = [];
    schliesseDialoge();
    element("nummernkreise-liste").replaceChildren();
    for (const id of ["nummernkreise-liste", "nummernkreise-leer", "nummernkreise-ladefehler", "nummernkreise-laedt", "nummernkreise-meldung", "nummernkreis-neu"]) {
      element(id).hidden = true;
    }
  }

  function schliesseDialoge() {
    for (const dialog of [element("nummernkreis-anlegen-dialog"), element("nummernkreis-board-dialog")]) {
      if (dialog.open) {
        dialog.close();
      }
    }
  }

  // fokus: null (Titel bleibt), eine Kennung der Kreiszeile oder „anlegen“ mit dem Präfix der neuen Zeile.
  async function lade(fokus) {
    const kennung = ++leseKennung;
    zeigeNur("nummernkreise-laedt");
    const antwort = await seite.frage(pfad, { cache: "no-store" }, fristInMillisekunden);
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    const istLesbar = antwort.status === 200 && Array.isArray(antwort.inhalt.kreise);
    if (!istLesbar) {
      zeigeNur("nummernkreise-ladefehler");
      element("nummernkreise-erneut").focus();
      return;
    }

    kreise = antwort.inhalt.kreise.map(kreis => ({ ...kreis, boardseite: 1, laedtWeitere: false }));
    zeichne(fokus);
  }

  function zeigeNur(sichtbar) {
    for (const id of ["nummernkreise-liste", "nummernkreise-leer", "nummernkreise-ladefehler", "nummernkreise-laedt"]) {
      element(id).hidden = id !== sichtbar;
    }

    element("nummernkreis-neu").hidden = !darfPflegen || sichtbar === "nummernkreise-laedt" || sichtbar === "nummernkreise-ladefehler";
  }

  function zeichne(fokus) {
    const liste = element("nummernkreise-liste");
    liste.replaceChildren();
    for (const kreis of kreise) {
      liste.append(baueKreis(kreis));
    }

    zeigeNur(kreise.length === 0 ? "nummernkreise-leer" : "nummernkreise-liste");
    setzeFokus(fokus);
  }

  function setzeFokus(fokus) {
    const ziel = fokus === null || fokus === undefined ? null : document.querySelector(`[data-kreis="${CSS.escape(fokus)}"] .nk-zuordnen`);
    if (ziel !== null) {
      ziel.focus();
      return;
    }

    if (kreise.length === 0) {
      element("nummernkreis-neu").focus();
      return;
    }

    element("nummernkreise-titel").focus();
  }

  function code(text) {
    const knoten = document.createElement("code");
    knoten.textContent = text;
    return knoten;
  }

  function baueKreis(kreis) {
    const zeile = document.createElement("li");
    zeile.className = "nk-kreis";
    zeile.dataset.kreis = kreis.praefix;
    const kopf = document.createElement("div");
    kopf.className = "nk-kopf";
    const ueberschrift = document.createElement("h3");
    ueberschrift.append(code(kreis.praefix));
    kopf.append(ueberschrift, baueMeta(kreis));
    const zuordnen = document.createElement("button");
    zuordnen.type = "button";
    zuordnen.className = "btn nk-zuordnen";
    zuordnen.textContent = "Boards zuordnen";
    zuordnen.setAttribute("aria-label", `Boards zu ${kreis.praefix} zuordnen`);
    zuordnen.hidden = !darfPflegen;
    zuordnen.addEventListener("click", () => oeffneBoarddialog(kreis, zuordnen));
    kopf.append(zuordnen);
    zeile.append(kopf);
    if (kreis.boards.length > 0) {
      zeile.append(baueBoards(kreis));
    }

    if (kreis.weitere) {
      zeile.append(baueWeitere(kreis));
    }

    return zeile;
  }

  // „Weitere Boards“ nur bei Folgeseite; das Nachladen liest die nächste Boardseite aller Kreise und übernimmt nur die dieses Kreises. Sendesperre: aria-disabled, nie disabled.
  function baueWeitere(kreis) {
    const bereich = document.createElement("div");
    bereich.className = "nk-weitere";
    const knopf = document.createElement("button");
    knopf.type = "button";
    knopf.className = "btn nk-weitere-knopf";
    knopf.textContent = "Weitere Boards";
    knopf.setAttribute("aria-label", `Weitere Boards von ${kreis.praefix} laden`);
    knopf.addEventListener("click", () => ladeWeitere(kreis));
    const status = document.createElement("p");
    status.className = "nk-weitere-status";
    status.setAttribute("role", "status");
    status.hidden = true;
    const fehler = document.createElement("div");
    fehler.className = "nk-weitere-fehler";
    fehler.hidden = true;
    const text = document.createElement("p");
    text.className = "meldung";
    text.setAttribute("role", "alert");
    text.textContent = weitereFehler;
    const erneut = document.createElement("button");
    erneut.type = "button";
    erneut.className = "btn";
    erneut.textContent = "Erneut laden";
    erneut.addEventListener("click", () => ladeWeitere(kreis));
    fehler.append(text, erneut);
    bereich.append(knopf, status, fehler);
    return bereich;
  }

  function kreiszeile(kreis) {
    return document.querySelector(`li.nk-kreis[data-kreis="${CSS.escape(kreis.praefix)}"]`);
  }

  function zeigeWeitereZustand(kreis, zustand) {
    const bereich = kreiszeile(kreis)?.querySelector(".nk-weitere");
    if (bereich === null || bereich === undefined) {
      return null;
    }

    const status = bereich.querySelector(".nk-weitere-status");
    status.hidden = zustand !== "laedt";
    status.textContent = zustand === "laedt" ? weitereLaedt : "";
    bereich.querySelector(".nk-weitere-fehler").hidden = zustand !== "fehler";
    bereich.querySelector(".nk-weitere-knopf").setAttribute("aria-disabled", String(zustand === "laedt"));
    return bereich;
  }

  async function ladeWeitere(kreis) {
    if (kreis.laedtWeitere || !kreis.weitere) {
      return;
    }

    const kennung = leseKennung;
    kreis.laedtWeitere = true;
    zeigeWeitereZustand(kreis, "laedt");
    const antwort = await seite.frage(`${pfad}?seite=${kreis.boardseite + 1}`, { cache: "no-store" }, fristInMillisekunden);
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    kreis.laedtWeitere = false;
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    const neu = antwort.status === 200 && Array.isArray(antwort.inhalt.kreise) ? antwort.inhalt.kreise.find(gelesen => gelesen.praefix === kreis.praefix) : undefined;
    if (neu === undefined) {
      zeigeWeitereZustand(kreis, "fehler")?.querySelector(".nk-weitere-fehler .btn").focus();
      return;
    }

    uebernehmeWeitere(kreis, neu);
  }

  function uebernehmeWeitere(kreis, neu) {
    const bekannt = new Set(kreis.boards.map(board => board.slug));
    const hinzu = neu.boards.filter(board => !bekannt.has(board.slug));
    kreis.boards = [...kreis.boards, ...hinzu];
    kreis.boardseite += 1;
    kreis.weitere = neu.weitere;
    kreis.boardZahl = neu.boardZahl;
    kreis.letzte = neu.letzte;
    kreis.naechste = neu.naechste;
    kreiszeile(kreis).replaceWith(baueKreis(kreis));
    const ersteNeue = hinzu.length === 0 ? null : kreiszeile(kreis).querySelector(`li[data-slug="${CSS.escape(hinzu[0].slug)}"]`);
    ersteNeue?.querySelector(".nk-zurueck:not([hidden])")?.focus();
    if (ersteNeue !== null && document.activeElement !== ersteNeue.querySelector(".nk-zurueck")) {
      ersteNeue.tabIndex = -1;
      ersteNeue.focus();
    }

    sage(weitereGeladen);
  }

  function baueMeta(kreis) {
    const meta = document.createElement("p");
    meta.className = "nk-meta";
    const stand = document.createElement("span");
    stand.append("Stand: ", code(String(kreis.letzte)));
    const naechste = document.createElement("span");
    naechste.append("nächste: ", code(`${kreis.praefix}-${kreis.naechste}`));
    const zahl = document.createElement("span");
    zahl.textContent = kreis.boardZahl === 1 ? "1 Board" : `${kreis.boardZahl} Boards`;
    meta.append(stand, naechste, zahl);
    return meta;
  }

  function baueBoards(kreis) {
    const liste = document.createElement("ul");
    liste.className = "nk-boards";
    liste.setAttribute("aria-label", `${kreis.praefix} zugeordnete Boards`);
    for (const board of kreis.boards) {
      const eintrag = document.createElement("li");
      eintrag.dataset.slug = board.slug;
      const zeile = document.createElement("div");
      zeile.className = "nk-board";
      const text = document.createElement("span");
      text.className = "nk-board-text";
      text.append(board.titel, " ", code(board.slug));
      zeile.append(text);
      const zurueck = document.createElement("button");
      zurueck.type = "button";
      zurueck.className = "btn nk-zurueck";
      zurueck.textContent = "Auf eigenen Kreis zurück";
      zurueck.setAttribute("aria-label", `${board.titel} auf eigenen Kreis zurückstellen`);
      zurueck.hidden = !darfPflegen;
      zurueck.addEventListener("click", () => oeffneRueckkehr(kreis, board, zurueck));
      zeile.append(zurueck);
      eintrag.append(zeile);
      liste.append(eintrag);
    }

    return liste;
  }

  function sage(text) {
    const ansage = element("nummernkreise-ansage");
    ansage.textContent = "";
    window.setTimeout(() => {
      ansage.textContent = text;
    }, 30);
  }

  // Anlegen

  function oeffneAnlegen(ausloeser) {
    if (!darfPflegen || sendet) {
      return;
    }

    ausloeserKnopf = ausloeser;
    const feld = element("nummernkreis-praefix");
    feld.value = "";
    zeigeFeldfehler(null);
    zeigeAnlegenmeldung(null);
    zeigeAnlegenstatus(null);
    element("nummernkreis-anlegen-dialog").showModal();
    const hatTouch = window.matchMedia("(pointer: coarse)").matches;
    if (!hatTouch) {
      feld.focus();
    }
  }

  function schliesseAnlegen() {
    if (sendet) {
      return;
    }

    const dialog = element("nummernkreis-anlegen-dialog");
    if (dialog.open) {
      dialog.close();
    }

    if (ausloeserKnopf !== null && ausloeserKnopf.isConnected && !ausloeserKnopf.hidden) {
      ausloeserKnopf.focus();
    }
  }

  function zeigeFeldfehler(text) {
    const fehler = element("nummernkreis-praefix-fehler");
    const feld = element("nummernkreis-praefix");
    fehler.hidden = text === null;
    fehler.textContent = text ?? "";
    if (text === null) {
      feld.removeAttribute("aria-invalid");
    } else {
      feld.setAttribute("aria-invalid", "true");
    }
  }

  function zeigeAnlegenmeldung(text) {
    const meldung = element("nummernkreis-anlegen-meldung");
    meldung.hidden = text === null;
    meldung.textContent = text ?? "";
  }

  function zeigeAnlegenstatus(text) {
    const status = element("nummernkreis-anlegen-status");
    status.hidden = text === null;
    status.textContent = text ?? "";
  }

  async function sendeAnlegen(ereignis) {
    ereignis.preventDefault();
    if (!darfPflegen || sendet) {
      return;
    }

    const praefix = element("nummernkreis-praefix").value;
    sendet = true;
    setzeAnlegenGesperrt(true);
    zeigeFeldfehler(null);
    zeigeAnlegenmeldung(null);
    zeigeAnlegenstatus("Nummernkreis wird angelegt …");
    const antwort = await seite.frage(pfad, {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ praefix: praefix })
    }, fristInMillisekunden);
    if (!istRoute()) {
      return;
    }

    sendet = false;
    setzeAnlegenGesperrt(false);
    zeigeAnlegenstatus(null);
    wendeAnlegeantwortAn(antwort);
  }

  function setzeAnlegenGesperrt(gesperrt) {
    element("nummernkreis-anlegen-senden").setAttribute("aria-disabled", String(gesperrt));
    element("nummernkreis-anlegen-senden").dataset.gesperrt = String(gesperrt);
    element("nummernkreis-praefix").readOnly = gesperrt;
  }

  function wendeAnlegeantwortAn(antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 201) {
      const praefix = typeof antwort.inhalt.praefix === "string" ? antwort.inhalt.praefix : null;
      element("nummernkreis-anlegen-dialog").close();
      lade(praefix).then(() => sage("Nummernkreis angelegt."));
      return;
    }

    if (antwort.status === 400 && antwort.inhalt.fehler === "nummernkreis.praefix-ungueltig") {
      zeigeFeldfehler(praefixFehler);
      element("nummernkreis-praefix").focus();
      return;
    }

    if (antwort.status === 409 && antwort.inhalt.fehler === "nummernkreis.praefix-vergeben") {
      zeigeFeldfehler(praefixVergeben);
      element("nummernkreis-praefix").focus();
      return;
    }

    zeigeAnlegenmeldung(anlegenUnbestaetigt);
    element("nummernkreis-anlegen-meldung").tabIndex = -1;
    element("nummernkreis-anlegen-meldung").focus();
    lade(null);
  }

  // Zuordnen und Zurückstellen

  function oeffneBoarddialog(kreis, ausloeser) {
    if (!darfPflegen || sendet) {
      return;
    }

    ausloeserKnopf = ausloeser;
    aktion = { art: "zuordnen", kreis: kreis, board: null };
    gewaehlt = null;
    treffer = [];
    aktiv = -1;
    element("nummernkreis-board-titel").textContent = `Board für ${kreis.praefix} auswählen`;
    element("nummernkreis-board-suchfeld").value = "";
    element("nummernkreis-board-suche").hidden = false;
    element("nummernkreis-board-bestaetigung").hidden = true;
    element("nummernkreis-board-senden").textContent = "Zuordnen";
    markiereBoardSenden();
    zeigeBoardmeldung(null);
    zeigeBoardstatus(null);
    zeigeTreffer();
    element("nummernkreis-board-dialog").showModal();
    element("nummernkreis-board-suchfeld").focus();
  }

  function oeffneRueckkehr(kreis, board, ausloeser) {
    if (!darfPflegen || sendet) {
      return;
    }

    ausloeserKnopf = ausloeser;
    aktion = { art: "zurueck", kreis: kreis, board: board };
    element("nummernkreis-board-titel").textContent = `„${board.titel}“ auf eigenen Kreis zurückstellen`;
    zeigeBestaetigung();
    element("nummernkreis-board-dialog").showModal();
    element("nummernkreis-board-senden").focus();
  }

  function zeigeBestaetigung() {
    const folge = element("nummernkreis-board-folge");
    folge.replaceChildren();
    const titel = aktion.board.titel;
    if (aktion.art === "zuordnen") {
      folge.append(`Vorhandene Aufgaben behalten ihre Nummern. Neue Aufgaben auf „${titel}“ bekommen ab jetzt `, code(`${aktion.kreis.praefix}-n`), ".");
      element("nummernkreis-board-titel").textContent = `„${titel}“ ${aktion.kreis.praefix} zuordnen`;
      element("nummernkreis-board-senden").textContent = "Zuordnen";
    } else {
      folge.append(`Vorhandene Aufgaben behalten ihre Nummern. Neue Aufgaben auf „${titel}“ bekommen wieder Nummern aus dem eigenen Kreis. Die Zählung läuft dort weiter.`);
      element("nummernkreis-board-senden").textContent = "Zurückstellen";
    }

    element("nummernkreis-board-suche").hidden = true;
    element("nummernkreis-board-bestaetigung").hidden = false;
    markiereBoardSenden();
  }

  function schliesseBoarddialog() {
    if (sendet) {
      return;
    }

    suchKennung += 1;
    window.clearTimeout(suchTimer);
    const dialog = element("nummernkreis-board-dialog");
    if (dialog.open) {
      dialog.close();
    }

    if (ausloeserKnopf !== null && ausloeserKnopf.isConnected && !ausloeserKnopf.hidden) {
      ausloeserKnopf.focus();
    }
  }

  // Der Knopf ist gesperrt, solange gesendet wird oder in der Suche noch kein Board gewählt ist; gesperrt heißt aria-disabled, nie das native disabled (Sendewege).
  function markiereBoardSenden() {
    const istSuche = !element("nummernkreis-board-suche").hidden;
    const gesperrt = sendet || (istSuche && gewaehlt === null);
    element("nummernkreis-board-senden").setAttribute("aria-disabled", String(gesperrt));
  }

  function gehWeiter() {
    if (sendet) {
      return;
    }

    const istBestaetigung = !element("nummernkreis-board-bestaetigung").hidden;
    if (istBestaetigung) {
      sendeZuordnung();
      return;
    }

    if (gewaehlt === null) {
      return;
    }

    aktion.board = gewaehlt;
    zeigeBestaetigung();
    element("nummernkreis-board-senden").focus();
  }

  function plane() {
    window.clearTimeout(suchTimer);
    suchTimer = window.setTimeout(suche, suchverzoegerung);
  }

  async function suche() {
    const text = element("nummernkreis-board-suchfeld").value.trim();
    const kennung = ++suchKennung;
    gewaehlt = null;
    markiereBoardSenden();
    if (text === "") {
      treffer = [];
      zeigeBoardstatus(null);
      zeigeTreffer();
      return;
    }

    zeigeBoardstatus("Boards werden gesucht …");
    const antwort = await seite.frage(`/api/boards?q=${encodeURIComponent(text)}&proSeite=${trefferJeSeite}`, { cache: "no-store" }, fristInMillisekunden);
    if (kennung !== suchKennung || !element("nummernkreis-board-dialog").open) {
      return;
    }

    if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.boards)) {
      treffer = [];
      zeigeTreffer();
      zeigeBoardstatus("Die Boardsuche ist gerade nicht erreichbar.");
      return;
    }

    treffer = antwort.inhalt.boards.slice(0, trefferJeSeite);
    aktiv = treffer.length > 0 ? 0 : -1;
    zeigeBoardstatus(treffer.length === 0 ? "Keine Boards gefunden." : null);
    zeigeTreffer();
  }

  function istSchonZugeordnet(board) {
    return aktion.kreis.boards.some(zugeordnet => zugeordnet.slug === board.slug);
  }

  function zeigeTreffer() {
    const liste = element("nummernkreis-board-treffer");
    liste.replaceChildren();
    treffer.forEach((board, index) => {
      const eintrag = document.createElement("li");
      eintrag.className = "nk-option";
      eintrag.id = `nummernkreis-treffer-${index}`;
      eintrag.setAttribute("role", "option");
      eintrag.setAttribute("aria-selected", String(index === aktiv));
      const text = document.createElement("span");
      text.append(board.titel, " ", code(board.slug));
      eintrag.append(text);
      if (istSchonZugeordnet(board)) {
        eintrag.setAttribute("aria-disabled", "true");
        eintrag.append(` · Bereits ${aktion.kreis.praefix} zugeordnet`);
      } else {
        eintrag.addEventListener("click", () => waehle(index));
      }

      liste.append(eintrag);
    });

    liste.hidden = treffer.length === 0;
    const feld = element("nummernkreis-board-suchfeld");
    feld.setAttribute("aria-expanded", String(treffer.length > 0));
    if (aktiv >= 0 && treffer.length > 0) {
      feld.setAttribute("aria-activedescendant", `nummernkreis-treffer-${aktiv}`);
    } else {
      feld.removeAttribute("aria-activedescendant");
    }
  }

  function waehle(index) {
    const board = treffer[index];
    if (board === undefined || istSchonZugeordnet(board)) {
      return;
    }

    aktiv = index;
    gewaehlt = board;
    markiereBoardSenden();
    zeigeTreffer();
    gehWeiter();
  }

  function bedienTrefferliste(ereignis) {
    if (treffer.length === 0) {
      return;
    }

    if (ereignis.key === "ArrowDown") {
      aktiv = (aktiv + 1) % treffer.length;
    } else if (ereignis.key === "ArrowUp") {
      aktiv = (aktiv - 1 + treffer.length) % treffer.length;
    } else if (ereignis.key === "Enter") {
      ereignis.preventDefault();
      waehle(aktiv);
      return;
    } else if (ereignis.key === "Escape") {
      ereignis.preventDefault();
      ereignis.stopPropagation();
      treffer = [];
      aktiv = -1;
    } else {
      return;
    }

    ereignis.preventDefault();
    zeigeTreffer();
  }

  function zeigeBoardstatus(text) {
    const status = element("nummernkreis-board-suchstatus");
    status.hidden = text === null;
    status.textContent = text ?? "";
  }

  function zeigeBoardmeldung(text) {
    const meldung = element("nummernkreis-board-meldung");
    meldung.hidden = text === null;
    meldung.textContent = text ?? "";
  }

  async function sendeZuordnung() {
    if (!darfPflegen || sendet || aktion === null || aktion.board === null) {
      return;
    }

    const empfaenger = aktion;
    const wort = empfaenger.art === "zuordnen" ? "zugeordnet" : "zurückgestellt";
    sendet = true;
    markiereBoardSenden();
    zeigeBoardmeldung(null);
    const status = element("nummernkreis-board-status");
    status.textContent = `Board wird ${wort} …`;
    status.hidden = false;
    const kreis = empfaenger.art === "zuordnen" ? empfaenger.kreis.praefix : "eigen";
    const antwort = await seite.frage(`/api/boards/${encodeURIComponent(empfaenger.board.slug)}/nummernkreis`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ kreis: kreis })
    }, fristInMillisekunden);
    if (!istRoute()) {
      return;
    }

    sendet = false;
    markiereBoardSenden();
    status.hidden = true;
    status.textContent = "";
    wendeZuordnungsantwortAn(antwort, empfaenger);
  }

  function wendeZuordnungsantwortAn(antwort, empfaenger) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    const dialog = element("nummernkreis-board-dialog");
    if (antwort.status === 200) {
      dialog.close();
      lade(empfaenger.kreis.praefix).then(() => sage(empfaenger.art === "zuordnen" ? "Board zugeordnet." : "Board zurückgestellt."));
      return;
    }

    dialog.close();
    const meldung = element("nummernkreise-meldung");
    const ist404 = antwort.status === 404;
    meldung.textContent = ist404 ? nichtMehrVerfuegbar : zuordnenUnbestaetigt;
    meldung.hidden = false;
    lade(null).then(() => meldung.focus());
  }

  kanbanE.nummernkreise = { istRoute, zeige, setzePflegerecht, verwirf };
  init();
  window.kanbanE.sitzungsende.registriere("nummernkreise", verwirf);
}());
