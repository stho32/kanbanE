(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bereichDomElement = document.getElementById("board-bereich");
  const titelDomElement = document.getElementById("boardsicht-titel");
  const bahnenDomElement = document.getElementById("bahnen");
  const boardIstSchmal = window.matchMedia("(width < 600px)");
  const erneutDomElement = document.getElementById("board-erneut");
  const ansageDomElement = document.getElementById("board-ansage");
  const neueAufgabeDomElement = document.getElementById("aufgabe-neu-knopf");
  const spaltenfehlerDomElement = document.getElementById("board-spalte-fehler");
  const spaltenfehlerTextDomElement = document.getElementById("board-spalte-fehler-text");
  const spaltenfehlerAnlageDomElement = document.getElementById("board-spalte-fehler-anlage");
  const spaltenNeuDomElement = document.getElementById("board-spalte-neu");
  const ordnungsfehlerDomElement = document.createElement("div");
  ordnungsfehlerDomElement.className = "meldung board-spaltenordnung-fehler";
  ordnungsfehlerDomElement.setAttribute("role", "alert");
  // Die Ansageregion bedient auch den Umschalter. Nur ihr Abschlusshinweis erscheint zusätzlich im Board.
  const abschlusshinweisDomElement = document.createElement("div");
  abschlusshinweisDomElement.className = "board-abschluss-hinweis";
  abschlusshinweisDomElement.setAttribute("aria-hidden", "true");
  document.getElementById("board-titelzeile").after(ordnungsfehlerDomElement, abschlusshinweisDomElement);
  const FRIST_IN_MILLISEKUNDEN = 15000;
  const TIPP_ABSTAND_IN_PIXELN = 5;
  const TIPP_DAUER_IN_MILLISEKUNDEN = 400;
  const zahlformat = new Intl.NumberFormat("de-DE");
  let istAngemeldet = false;
  let gefolgteAdresse = null;
  let fokusGehoertDerSicht = false;
  let startNachLoeschung = null;
  let fokuszielBeiKopie = null;
  let ladeansageSteht = false;
  let laufendeKennung = 0;
  let juengsteMerknummer = 0;
  let merkkette = Promise.resolve();
  let gezeigtesBoard = null;
  let signalzeichenZaehler = 0;
  // Je Spalte die Nummer des jüngsten Nachlesens: nur dessen Antwort darf die Spalte zeichnen, eine ältere kommt zu spät.
  const juengsteSpaltenlesung = new Map();
  const fehlgeschlageneSpalten = new Map();
  const bewegungsfehlerDomElement = document.getElementById("board-bewegungsfehler");
  const zugketten = new Map();
  const LESUNG_GELESEN = "gelesen";
  const LESUNG_GESCHEITERT = "gescheitert";
  const LESUNG_VERALTET = "veraltet";
  let zugende = null;
  // Verlässt die Karte mit dem Fokus ihre Bahn (fremder Zug), steht der Fokus bis zur Zeichnung ihrer neuen Bahn auf der Liste und folgt ihr dann.
  let folgenderFokus = null;
  let gewollteBewegungsmeldung = null;
  let zugriffVerlorenFuerDieStartseite = false;
  const rechteLinkDomElement = document.getElementById("rechte-link");
  const chipsDomElement = document.getElementById("board-kopf-chips");
  const LANGER_NAME = 32;
  const fenster = kanbanE.aufgabenfenster;
  let slugDesGezeigtenBoards = "";
  let offeneAufgabe = "";
  let fensterEintragIstVonUns = false;
  let klickOeffnetFenster = false;
  let druck = null;

  async function zeige() {
    istAngemeldet = true;
    await folgeDerAdresse(false);
    return istAngemeldet;
  }

  // Das Sitzungsende (I0255, ADR-0095 Entscheidung 2): die Sicht verliert ihren Inhalt, nicht nur ihre Sichtbarkeit — sie ist danach so leer wie nach dem ersten Laden.
  function verberge() {
    vergissDasFenster();
    slugDesGezeigtenBoards = "";
    kanbanE.infoBereich.verwirf();
    ziehen.brichAb();
    setzeBewegungsfehler(null);
    kanbanE.aufgabeNeu.vergiss();
    istAngemeldet = false;
    gefolgteAdresse = null;
    fokusGehoertDerSicht = false;
    laufendeKennung += 1;
    juengsteMerknummer += 1;
    leereLadeansage();
    zeigeZustand("", []);
    leereDieSicht();
  }

  // Das Sitzungsende (und nur es): Anfragen der alten Sitzung kehren nie zurück (seite.js); die Ketten, die auf sie warten, gehören ihr und halten die Aufträge der nächsten
  // nicht fest. Beim gewöhnlichen Seitenwechsel (`verberge`) bleiben sie: der Server datiert die Verarbeitung, ein späterer Auftrag darf den früheren nicht überholen.
  function beendeDieSitzung() {
    verberge();
    merkkette = Promise.resolve();
    zugketten.clear();
  }

  function leereDieSicht() {
    bahnenDomElement.replaceChildren();
    titelDomElement.textContent = "";
    chipsDomElement.replaceChildren();
    chipsDomElement.hidden = true;
    ordnungsfehlerDomElement.textContent = "";
    abschlusshinweisDomElement.textContent = "";
    bewegungsfehlerDomElement.textContent = "";
    ansageDomElement.textContent = "";
    spaltenfehlerAnlageDomElement.textContent = "";
    spaltenfehlerTextDomElement.textContent = "";
    fehlgeschlageneSpalten.clear();
    document.getElementById("hinweis-titel").textContent = "";
    document.getElementById("hinweis-text").textContent = "";
    document.getElementById("archiv-hinweistext").textContent = "";
    rechteLinkDomElement.removeAttribute("href");
    spaltenWaehler.leere();
  }

  // Hat ein Aufrufer (die Rückkehr von der Passwortseite) der Adresse schon gefolgt, liest dieser Zuhörer bei dem echten
  // Adresswechsel nicht noch einmal; ein selbst ausgelöstes Ereignis (Board angelegt unter derselben Adresse) folgt immer.
  function beiAdresswechsel(ereignis) {
    const hatDieAdresseSchonBedient = ereignis.isTrusted && window.location.hash === gefolgteAdresse;
    if (istAngemeldet && !hatDieAdresseSchonBedient) {
      folgeDerAdresse(false);
    }
  }

  function oeffneAusUmschalter(ziel, fokussiereKopie = false) {
    fokusGehoertDerSicht = true;
    if (fokussiereKopie) fokuszielBeiKopie = ziel;
    window.location.hash = ziel;
    if (!istAngemeldet && fokussiereKopie) return;
    return folgeDerAdresse(false);
  }

  async function folgeDerAdresse(fokusAufBoard) {
    const ziel = bestimmeZiel(window.location.hash);
    const fokussiereKopie = fokuszielBeiKopie === window.location.hash;
    fokuszielBeiKopie = null;
    const wechseltNurDasFenster = ziel.art === "board" && ziel.slug === slugDesGezeigtenBoards;
    if (wechseltNurDasFenster) {
      gefolgteAdresse = window.location.hash;
      folgeDemFenster(ziel);
      return;
    }

    kanbanE.menue.schliesse(true, bahnenDomElement);
    const aktivesDomElement = document.activeElement;
    const infoKnopfDomElement = document.getElementById("info-knopf");
    const fokusFolgtDemBoard = aktivesDomElement === rechteLinkDomElement
      || aktivesDomElement === document.getElementById("zum-board")
      || aktivesDomElement === infoKnopfDomElement;
    if (fokusFolgtDemBoard) {
      document.getElementById("board-umschalter").focus({ preventScroll: true });
    }

    vergissDasFenster();
    slugDesGezeigtenBoards = "";
    kanbanE.infoBereich.schliesse();
    ziehen.brichAb();
    setzeBewegungsfehler(null);
    laufendeKennung += 1;
    gefolgteAdresse = window.location.hash;
    merkeFokusInDerSicht();
    const kennung = laufendeKennung;
    // Die Region gehört dem jüngsten Laden: Die „Board wird geladen …“-Ansage eines früheren endet mit der neuen Adresse.
    leereLadeansage();
    if (ziel.art === "start" && zugriffVerlorenFuerDieStartseite) {
      zugriffVerlorenFuerDieStartseite = false;
      zeigeZugriffVerloren(true);
      return;
    }

    if (ziel.art === "start") {
      await oeffneZuletztBenutztes(kennung);
      return;
    }

    if (ziel.art === "board") {
      await ladeBoard(ziel.slug, kennung, fokusAufBoard || fokussiereKopie);
      return;
    }

    kanbanE.boardAnlegen.nenneKeinBoard();
    zeigeHinweis("seite-nicht-gefunden", "Seite nicht gefunden", "Diese Adresse führt zu keiner Seite.", true, "Seite nicht gefunden");
  }

  function bestimmeZiel(hash) {
    const istStart = hash === "" || hash === "#" || hash === "#/";
    if (istStart) {
      return { art: "start" };
    }

    const boardadresse = /^#\/board\/([^/]+)(?:\/aufgabe\/([^/]*))?$/.exec(hash);
    if (boardadresse === null) {
      return { art: "unbekannt" };
    }

    let slug = "";
    try {
      slug = decodeURIComponent(boardadresse[1]);
    } catch (fehler) {
      return { art: "unbekannt" };
    }

    const nenntKeineAufgabe = boardadresse[2] === undefined;
    if (nenntKeineAufgabe) {
      return { art: "board", slug: slug, aufgabe: "" };
    }

    const aufgabe = fenster.pruefeKennung(boardadresse[2]);
    if (aufgabe === "") {
      return { art: "unbekannt" };
    }

    return { art: "board", slug: slug, aufgabe: aufgabe };
  }

  // Wechselt nur die Aufgabe der Adresse, bleiben Board, Strom und Info-Bereich stehen; das Fenster folgt der Adresse.
  function folgeDemFenster(ziel) {
    const wechseltWeg = offeneAufgabe !== "" && ziel.aufgabe !== offeneAufgabe;
    if (wechseltWeg && haeltDasFensterDieAdresse()) {
      return;
    }

    const istVonUns = klickOeffnetFenster;
    klickOeffnetFenster = false;
    if (ziel.aufgabe === "") {
      schliesseDasFenster();
      return;
    }

    const wechseltDieAufgabe = offeneAufgabe !== ziel.aufgabe;
    if (wechseltDieAufgabe) {
      fensterEintragIstVonUns = istVonUns;
    }

    offeneAufgabe = ziel.aufgabe;
    fenster.oeffne(ziel.slug, ziel.aufgabe, wuenscheSchliessen);
  }

  // Die Adresse bleibt die der Aufgabe, solange die Rückfrage steht; „Entwurf verwerfen“ folgt danach der gewünschten Adresse.
  function haeltDasFensterDieAdresse() {
    const gewuenscht = window.location.hash;
    const fensterAdresse = "#/board/" + encodeURIComponent(slugDesGezeigtenBoards) + "/aufgabe/" + offeneAufgabe;
    const wirdAufgehalten = fenster.haeltAuf(function () {
      gefolgteAdresse = null;
      window.location.hash = gewuenscht;
    });
    if (!wirdAufgehalten) {
      return false;
    }

    klickOeffnetFenster = false;
    gefolgteAdresse = fensterAdresse;
    window.history.pushState(window.history.state, "", fensterAdresse);
    return true;
  }

  // Öffnete ein Klick das Fenster, gehört der Verlaufseintrag uns und „Zurück“ entfernt ihn; sonst ersetzt die Board-Adresse ihn.
  function wuenscheSchliessen() {
    if (fensterEintragIstVonUns) {
      window.history.back();
      return;
    }

    window.location.replace("#/board/" + encodeURIComponent(slugDesGezeigtenBoards));
  }

  function schliesseDasFenster() {
    const geschlosseneAufgabe = offeneAufgabe;
    const spalteId = fenster.spalteAuf(slugDesGezeigtenBoards);
    vergissDasFenster();
    if (geschlosseneAufgabe !== "") {
      if (fokussiereZugeklappteSpalte(spalteId)) return;
      fokussiereKarteDerAufgabe(geschlosseneAufgabe);
    }
  }

  function vergissDasFenster() {
    offeneAufgabe = "";
    fensterEintragIstVonUns = false;
    klickOeffnetFenster = false;
    fenster.schliesse();
  }

  // Der Fokus kehrt zum Kartenlink der Aufgabe zurück; der Vergleich läuft über die geprüfte Kennung, nie über einen Selektor aus der Adresse.
  // `sichtbarMachen`: der Fokus ist in eine andere Bahn gewandert; der Kartenlink kommt dort ins Bild, aber nur so weit wie nötig (WCAG 2.4.7, 2.4.11).
  function fokussiereKarteDerAufgabe(aufgabe, fokusoptionen = {}, sichtbarMachen = false) {
    const kartenlinks = Array.from(bahnenDomElement.querySelectorAll("a.karte-link"));
    const kartenlinkDomElement = kartenlinks.find(function (linkDomElement) {
      return linkDomElement.dataset.aufgabeLink === aufgabe;
    });
    if (kartenlinkDomElement === undefined) {
      const board = aktuellesBoard();
      const spalte = board && spalteDerGezeigtenKarte(board, aufgabe);
      if (fokussiereZugeklappteSpalte(spalte?.id)) return;
      titelDomElement.focus();
      return;
    }

    kartenlinkDomElement.focus(fokusoptionen);
    if (sichtbarMachen) {
      kartenlinkDomElement.scrollIntoView({ block: "nearest", inline: "nearest" });
    }
  }

  function fokussiereZugeklappteSpalte(spalteId) {
    if (!gezeigtesBoard?.zugeklappteSpalten.has(spalteId)) return false;
    const schalterDomElement = spaltenlageschalter(spalteId);
    if (schalterDomElement === null) return false;
    schalterDomElement.focus({ preventScroll: true });
    schalterDomElement.scrollIntoView({ block: "nearest", inline: "nearest" });
    return true;
  }

  function spaltenlageschalter(spalteId) {
    return bahnenDomElement.querySelector('section.bahn[data-spalte="' + spalteId + '"] .spaltenlage-knopf');
  }

  async function oeffneZuletztBenutztes(kennung) {
    const loeschwechsel = startNachLoeschung;
    startNachLoeschung = null;
    zeigeZustand("start", []);
    const antwort = await seite.frage("/api/boards?sortierung=zuletzt&proSeite=1", undefined, FRIST_IN_MILLISEKUNDEN);
    if (kennung !== laufendeKennung) {
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const boards = antwort.inhalt.boards;
    const istListe = antwort.status === 200 && Array.isArray(boards);
    if (!istListe) {
      zeigeLadefehler();
      return;
    }

    if (boards.length === 0 || typeof boards[0].slug !== "string") {
      kanbanE.boardAnlegen.nenneKeinBoard();
      const fokusFolgt = loeschwechsel?.fokusFolgt === true;
      zeigeHinweis("kein-board", "Noch kein Board", "Über den Board-Umschalter oben legst du ein Board an.", false, "", fokusFolgt);
      return;
    }

    if (loeschwechsel !== null) {
      await ladeBoard(boards[0].slug, kennung, loeschwechsel.fokusFolgt);
      return;
    }

    window.location.replace("#/board/" + encodeURIComponent(boards[0].slug));
  }

  function merkeStartNachLoeschung(fokusFolgt) {
    startNachLoeschung = { fokusFolgt };
  }

  async function ladeBoard(slug, kennung, fokusAufBoard) {
    // Direkt nach dem Anlegen nennt der Umschalter das Board schon, und die Ansage „angelegt“ bleibt stehen.
    const istSchonGenannt = kanbanE.boardAnlegen.genannterSlug() === slug;
    if (!istSchonGenannt) {
      kanbanE.boardAnlegen.nenneKeinBoard();
      ansageDomElement.textContent = "Board wird geladen …";
      ladeansageSteht = true;
    }

    zeigeLaden();
    if (fokusAufBoard) document.getElementById("board-laedt").focus({ preventScroll: true });
    const adresse = "/api/boards/" + encodeURIComponent(slug) + "?kartenProSpalte=50";
    const antwort = await seite.frage(adresse, undefined, FRIST_IN_MILLISEKUNDEN);
    if (kennung !== laufendeKennung) {
      return;
    }

    leereLadeansage();
    zeigeLeseausgang(slug, antwort, fokusAufBoard);
  }

  // Die Sicht ersetzt ihren Inhalt: Stand der Fokus darin, fiele er auf BODY; er folgt dem neuen Inhalt, solange er nirgends sonst gelandet ist.
  function merkeFokusInDerSicht() {
    if (bereichDomElement.contains(document.activeElement)) {
      fokusGehoertDerSicht = true;
    }
  }

  function sollFokussieren(fokusAufBoard) {
    const istVerloren = document.activeElement === document.body || bereichDomElement.contains(document.activeElement);
    const folgtDemInhalt = fokusGehoertDerSicht && istVerloren;
    fokusGehoertDerSicht = false;
    return fokusAufBoard || folgtDemInhalt;
  }

  // Leert nur die eigene Ansage; die „angelegt“-Ansage des Umschalters bleibt stehen.
  function leereLadeansage() {
    if (ladeansageSteht) {
      ansageDomElement.textContent = "";
      ladeansageSteht = false;
    }
  }

  function zeigeLeseausgang(slug, antwort, fokusAufBoard) {
    if (antwort.status === 200 && istBoard(antwort.inhalt)) {
      zeigeBoard(antwort.inhalt, fokusAufBoard);
      merke(slug);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    kanbanE.boardAnlegen.nenneKeinBoard();
    if (antwort.status === 404) {
      zeigeBoardNichtGefunden();
      return;
    }

    zeigeLadefehler();
  }

  function istBoard(board) {
    return typeof board.slug === "string" && typeof board.titel === "string" && Array.isArray(board.spalten);
  }

  function zeigeLaden() {
    zeigeZustand("laedt", ["board-laedt"]);
    bereichDomElement.setAttribute("aria-busy", "true");
  }

  function zeigeBoard(board, fokusAufBoard) {
    kanbanE.boardAnlegen.nenneBoard(board.slug, board.titel, board.recht);
    titelDomElement.textContent = board.titel;
    const darfAnlegen = board.recht !== "eingeladen";
    neueAufgabeDomElement.hidden = !darfAnlegen;
    const zugeklappteSpalten = gespeicherteSpaltenlage(board);
    gezeigtesBoard = { ...board, kennung: laufendeKennung, offeneZuege: [], eigeneZuege: 0, spaltenlaeufe: new Map(),
      anlagelesungen: new Map(), zugeklappteSpalten };
    const sicht = gezeigtesBoard;
    const liesTitelNach = kanbanE.boardTitel.nachlesen(board.slug, () => sichtGilt(sicht), antwort => uebernimmNeuenTitel(sicht, antwort));
    slugDesGezeigtenBoards = board.slug;
    bahnenDomElement.replaceChildren(...board.spalten.map(function (spalte) {
      return baueBahn(spalte, sicht);
    }));
    zeigeZustand("board", ["board-titelzeile", "bahnen"]);
    spaltenWaehler.zeichne();
    aktualisiereStreifenhinweise();
    kanbanE.tasten.setzeOrt("board", "Board");
    folgenderFokus = null;
    kanbanE.infoBereich.oeffne(board.slug, darfAnlegen, (istSchlussrahmen, ohneGrund) => beiZugriffsende(board.slug, istSchlussrahmen, ohneGrund),
      { beiAufgabe: beiAufgabenaenderung, beiAufgabenmenge: beiAllenSpaltenUndReservierungen, beiZug: beiFremdemZug, beiAnlage: beiFremderAnlage, beiTitel: liesTitelNach,
        beiSpalten: () => liesSpaltenstrukturNach(sicht), beiKlassen: () => liesKlassenNach(sicht), beiAnwendungen: () => liesAnwendungenNach(sicht) });
    zeichneAnwendungen(board.anwendungen);
    zeigeRechteeintrag(board);
    kanbanE.boardReservierungen.oeffneBoard({ slug: board.slug, liesRecht: () => sicht.recht, nummerAlsText: nummer => nummerAlsText(nummer, board.slug), liesSpaltenNach: liesAlleSpaltenNach });
    seite.setzeTitel(board.titel);
    if (sollFokussieren(fokusAufBoard)) {
      titelDomElement.focus();
    }

    folgeDemFenster(bestimmeZiel(window.location.hash));
  }

  function ordneSpalte(sicht, spalteId, schritt) {
    if (!sichtGilt(sicht) || sicht.recht !== "administrator") return;
    return kanbanE.sendeSpaltenzug(sicht, spalteId, schritt,
      (antwort, alterAbschluss) => uebernimmSpaltenzug(sicht, spalteId, antwort, alterAbschluss));
  }

  async function liesSpaltenstrukturNach(sicht) {
    if (!sichtGilt(sicht)) return false;
    sicht.spaltenNeuLesen = true;
    if (!sicht.spaltenlesung) sicht.spaltenlesung = liesBisZurJuengstenSpaltenstruktur(sicht);
    return sicht.spaltenlesung;
  }

  async function liesBisZurJuengstenSpaltenstruktur(sicht) {
    const pfad = "/api/boards/" + encodeURIComponent(sicht.slug) + "?kartenProSpalte=50";
    try {
      while (sichtGilt(sicht) && sicht.spaltenNeuLesen) {
        sicht.spaltenNeuLesen = false;
        const antwort = await seite.frage(pfad, undefined, FRIST_IN_MILLISEKUNDEN);
        const istNochSichtbar = await warteAufRuheDerSicht(sicht);
        if (!istNochSichtbar || sicht.spaltenNeuLesen) continue;
        return uebernimmSpaltenstruktur(sicht, antwort);
      }
      return false;
    } finally {
      sicht.spaltenlesung = null;
    }
  }

  function uebernimmSpaltenstruktur(sicht, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return false;
    }
    if (antwort.status === 404) {
      zeigeZugriffVerloren();
      return false;
    }
    if (antwort.status !== 200 || !istBoard(antwort.inhalt)) return false;

    const eigenerZug = sicht.eigenerSpaltenzug;
    const hatNeuenStand = spaltenstrukturWeichtAb(sicht, antwort.inhalt);
    if (!eigenerZug?.bestaetigt && !hatNeuenStand) {
      if (eigenerZug) kanbanE.menue.schliesse(true, bahnenDomElement);
      return true;
    }

    zeichneGeleseneSpalten(sicht, antwort.inhalt);
    if (eigenerZug?.bestaetigt) {
      sageSpaltenzugAn(sicht, eigenerZug);
    } else if (hatNeuenStand) {
      ansageDomElement.textContent = "Die Spalten wurden geändert.";
    }
    return true;
  }

  function spaltenstrukturWeichtAb(sicht, stand) {
    if (sicht.recht !== stand.recht || sicht.spalten.length !== stand.spalten.length) return true;
    return stand.spalten.some((spalte, stelle) => {
      const bisherigeSpalte = sicht.spalten[stelle];
      return bisherigeSpalte.id !== spalte.id || bisherigeSpalte.name !== spalte.name;
    });
  }

  function zeichneGeleseneSpalten(sicht, stand) {
    ziehen.brichAb();
    kanbanE.menue.schliesse(true, bahnenDomElement);
    const alteBahnDomElement = document.activeElement?.closest(".bahn");
    const fokus = alteBahnDomElement && merkeFokusInDerBahn(alteBahnDomElement);
    sicht.recht = stand.recht;
    sicht.spalten = stand.spalten;
    sicht.zugeklappteSpalten = gespeicherteSpaltenlage(sicht);
    sicht.offeneZuege = [];
    sicht.spaltenlaeufe = new Map();
    sicht.anlagelesungen = new Map();
    bahnenDomElement.replaceChildren(...sicht.spalten.map(spalte => baueBahn(spalte, sicht)));
    neueAufgabeDomElement.hidden = sicht.recht === "eingeladen";
    zeigeRechteeintrag(sicht);
    kanbanE.boardAnlegen.nenneBoard(sicht.slug, sicht.titel, sicht.recht);
    spaltenWaehler.zeichne();
    aktualisiereStreifenhinweise();
    if (fokus) stelleSpaltenstrukturfokusWiederHer(alteBahnDomElement.dataset.spalte, fokus);
  }

  function stelleSpaltenstrukturfokusWiederHer(spalteId, fokus) {
    const bahnDomElement = bahnenDomElement.querySelector('.bahn[data-spalte="' + spalteId + '"]');
    if (fokus.selektor === ".spaltenmenue-knopf") {
      const zielDomElement = bahnDomElement?.querySelector(fokus.selektor) || titelDomElement;
      zielDomElement.focus({ preventScroll: true });
      zielDomElement.scrollIntoView({ block: "nearest", inline: "nearest" });
    } else if (bahnDomElement) {
      stelleFokusWiederHer(bahnDomElement, fokus);
    } else {
      titelDomElement.focus();
    }
  }

  async function uebernimmSpaltenzug(sicht, spalteId, antwort, alterAbschluss) {
    if (!sichtGilt(sicht)) return;
    const ergebnis = kanbanE.spaltenzugErgebnis(antwort);
    if (ergebnis.art === "anmelden") {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }
    if (ergebnis.art === "zugriff-verloren") {
      zeigeZugriffVerloren();
      return;
    }

    sicht.eigenerSpaltenzug = { spalteId, alterAbschluss, bestaetigt: ergebnis.art === "geordnet" };
    const hatGelesen = await liesSpaltenstrukturNach(sicht);
    sicht.eigenerSpaltenzug = null;
    if (!sichtGilt(sicht)) return;

    if (!hatGelesen) kanbanE.menue.schliesse(true, bahnenDomElement);
    if (hatGelesen || ergebnis.text) {
      ordnungsfehlerDomElement.textContent = ergebnis.text;
    } else {
      ordnungsfehlerDomElement.textContent = "Die Spaltenfolge konnte nicht neu gelesen werden.";
    }
  }

  function sageSpaltenzugAn(sicht, zug) {
    const stelle = sicht.spalten.findIndex(spalte => spalte.id === zug.spalteId);
    if (stelle < 0) {
      ansageDomElement.textContent = "Die Spalten wurden geändert.";
      return;
    }

    const ansage = sicht.spalten[stelle].name + " an Stelle " + (stelle + 1) + " von " + sicht.spalten.length;
    const abschlusshinweis = kanbanE.abschlussNachSpaltenzug(zug.alterAbschluss, sicht.spalten);
    if (!abschlusshinweis) {
      ansageDomElement.textContent = ansage;
      return;
    }

    const zusatzDomElement = document.createElement("span");
    zusatzDomElement.className = "board-abschluss-ansage";
    zusatzDomElement.textContent = abschlusshinweis;
    abschlusshinweisDomElement.textContent = abschlusshinweis;
    ansageDomElement.replaceChildren(ansage + ". ", zusatzDomElement);
  }

  function uebernimmNeuenTitel(sicht, antwort) {
    if (antwort.status === 404) {
      zeigeZugriffVerloren();
      return;
    }

    if (!kanbanE.boardTitel.istBoardstand(antwort, sicht.slug)) return;
    const { titel, recht } = antwort.inhalt;
    if (sicht.recht !== recht) {
      sicht.recht = recht;
      zeichneNachRechtewechsel(sicht, titel);
    }
    if (sicht.titel === titel) return;

    sicht.titel = titel;
    kanbanE.boardAnlegen.nenneBoard(sicht.slug, titel, recht);
    titelDomElement.textContent = titel;
    seite.setzeTitel(titel);
    ansageDomElement.textContent = "Das Board heißt jetzt „" + titel + "“.";
  }

  function zeichneNachRechtewechsel(sicht, titel) {
    neueAufgabeDomElement.hidden = sicht.recht === "eingeladen";
    zeigeRechteeintrag(sicht);
    kanbanE.boardAnlegen.nenneBoard(sicht.slug, titel, sicht.recht);
    zeichneProjektion(sicht, sicht.spalten.map(spalte => spalte.id));
  }

  function baueBahn(spalte, board) {
    const kopfId = "bahn-" + spalte.id + "-kopf";
    const bahnDomElement = document.createElement("section");
    bahnDomElement.className = "bahn";
    bahnDomElement.dataset.spalte = String(spalte.id);
    bahnDomElement.setAttribute("aria-labelledby", kopfId);
    if (!boardIstSchmal.matches && board.zugeklappteSpalten.has(spalte.id)) {
      zeichneStreifen(bahnDomElement, board, spalte, kopfId);
      return bahnDomElement;
    }

    const kopfzeileDomElement = document.createElement("div");
    kopfzeileDomElement.className = "bahn-kopf";
    kopfzeileDomElement.append(baueKopf(spalte, kopfId));
    if (board.recht !== "eingeladen") {
      kopfzeileDomElement.append(bauePlus(spalte));
    }
    kanbanE.fuegeSpaltenmenueAn(kopfzeileDomElement, board, spalte, (spalteId, schritt) => ordneSpalte(board, spalteId, schritt));
    const listeDomElement = baueKartenliste(spalte.karten, kopfId, board.slug);
    const schalterDomElement = baueSpaltenlageschalter(board, spalte, false);
    schalterDomElement.setAttribute("aria-controls", listeDomElement.id);
    kopfzeileDomElement.append(schalterDomElement);
    bahnDomElement.append(kopfzeileDomElement, listeDomElement);
    const fussDomElement = baueFuss(spalte);
    if (fussDomElement !== null) {
      bahnDomElement.append(fussDomElement);
    }

    return bahnDomElement;
  }

  function gespeicherteSpaltenlage(board) {
    if (boardIstSchmal.matches) return new Set();
    return kanbanE.spaltenlage.lade(board.slug, board.spalten.map(spalte => spalte.id));
  }

  function wechsleDarstellungDerSpalten() {
    const board = gezeigtesBoard;
    if (board === null) return;
    const aktiveBahnDomElement = document.activeElement.closest(".bahn");
    const schalterHatFokus = document.activeElement.matches(".spaltenlage-knopf");
    if (boardIstSchmal.matches && schalterHatFokus) {
      titelDomElement.focus({ preventScroll: true });
    }
    ziehen.brichAb();
    const neueLage = gespeicherteSpaltenlage(board);
    const geaenderteSpalten = new Set([...board.zugeklappteSpalten, ...neueLage]);
    board.zugeklappteSpalten = neueLage;
    if (!boardIstSchmal.matches) spaltenWaehler.verberge();
    zeichneProjektion(board, geaenderteSpalten);
    if (boardIstSchmal.matches && schalterHatFokus && aktiveBahnDomElement !== null) {
      const id = aktiveBahnDomElement.dataset.spalte;
      const kopfDomElement = document.getElementById("bahn-" + id + "-kopf");
      kopfDomElement?.focus({ preventScroll: true });
      kopfDomElement?.scrollIntoView({ block: "nearest", inline: "nearest" });
    }
  }

  function zeichneStreifen(bahnDomElement, board, spalte, kopfId) {
    bahnDomElement.classList.add("spaltenlage-zu");
    const kopfDomElement = document.createElement("h2");
    kopfDomElement.className = "nur-screen";
    kopfDomElement.id = kopfId;
    kopfDomElement.textContent = spalte.name;
    const schalterDomElement = baueSpaltenlageschalter(board, spalte, true);
    const zahlDomElement = document.createElement("span");
    zahlDomElement.className = "spaltenlage-zahl";
    zahlDomElement.textContent = zahlformat.format(spalte.anzahl);
    const nameDomElement = document.createElement("span");
    nameDomElement.className = "spaltenlage-name";
    nameDomElement.textContent = spalte.name;
    schalterDomElement.append(zahlDomElement, nameDomElement);
    bahnDomElement.append(kopfDomElement, schalterDomElement);
  }

  function baueSpaltenlageschalter(board, spalte, istZugeklappt) {
    const schalterDomElement = document.createElement("button");
    schalterDomElement.type = "button";
    schalterDomElement.className = "spaltenlage-knopf";
    schalterDomElement.setAttribute("aria-expanded", String(!istZugeklappt));
    beschrifteSpaltenlageschalter(schalterDomElement, spalte, istZugeklappt);
    schalterDomElement.addEventListener("keydown", ereignis => {
      if (ereignis.repeat && ereignis.key === "Enter") ereignis.preventDefault();
    });
    schalterDomElement.addEventListener("click", ereignis => {
      schalteSpaltenlage(board, spalte.id, !istZugeklappt, ereignis.currentTarget);
    });
    return schalterDomElement;
  }

  function beschrifteSpaltenlageschalter(schalterDomElement, spalte, istZugeklappt) {
    let name = "Spalte „" + spalte.name + "“";
    let pfeil = "M14 7l-5 5 5 5";
    schalterDomElement.title = "Spalte zuklappen";
    if (istZugeklappt) {
      pfeil = "M10 7l5 5-5 5";
      schalterDomElement.title = "Spalte aufklappen";
      let einheit = " Karten";
      if (spalte.anzahl === 1) einheit = " Karte";
      name += ", " + zahlformat.format(spalte.anzahl) + einheit;
    }
    schalterDomElement.setAttribute("aria-label", name);
    schalterDomElement.append(baueSpaltenlagepfeil(pfeil));
  }

  function baueSpaltenlagepfeil(pfeil) {
    const svgNamensraum = "http://www.w3.org/2000/svg";
    const symbolDomElement = document.createElementNS(svgNamensraum, "svg");
    symbolDomElement.setAttribute("viewBox", "0 0 24 24");
    symbolDomElement.setAttribute("aria-hidden", "true");
    symbolDomElement.setAttribute("focusable", "false");
    const pfadDomElement = document.createElementNS(svgNamensraum, "path");
    pfadDomElement.setAttribute("d", pfeil);
    symbolDomElement.append(pfadDomElement);
    return symbolDomElement;
  }

  function schalteSpaltenlage(board, spalteId, zuklappen, schalterDomElement) {
    if (!sichtGilt(board)) return;
    schalterDomElement.focus({ preventScroll: true });
    kanbanE.spaltenlage.setze(board.slug, spalteId, zuklappen);
    zeichneProjektion(board, [spalteId]);
    spaltenlageschalter(spalteId)?.scrollIntoView({ block: "nearest", inline: "nearest" });
  }

  function aktualisiereStreifenhinweise() {
    bahnenDomElement.querySelectorAll(".spaltenlage-name").forEach(setzeStreifenhinweis);
  }

  function setzeStreifenhinweis(nameDomElement) {
    let hinweis = "Spalte aufklappen";
    if (nameDomElement.scrollHeight > nameDomElement.clientHeight) {
      hinweis += ": " + nameDomElement.textContent;
    }
    nameDomElement.parentElement.title = hinweis;
  }

  function baueFuss(spalte) {
    if (typeof spalte.weiter !== "string") {
      return null;
    }

    const fussDomElement = document.createElement("p");
    fussDomElement.className = "bahn-fuss";
    fussDomElement.textContent = zahlformat.format(spalte.karten.length) + " von " + zahlformat.format(spalte.anzahl) + " angezeigt";
    return fussDomElement;
  }

  function bauePlus(spalte) {
    const plusDomElement = document.createElement("button");
    plusDomElement.type = "button";
    plusDomElement.className = "plus";
    plusDomElement.setAttribute("aria-label", "Neue Aufgabe in " + spalte.name);
    plusDomElement.innerHTML = '<svg viewBox="0 0 14 14" aria-hidden="true" focusable="false"><path d="M7 2v10M2 7h10"/></svg>';
    plusDomElement.addEventListener("click", function () {
      kanbanE.aufgabeNeu.oeffne(spalte.id);
    });
    return plusDomElement;
  }

  function baueKopf(spalte, kopfId) {
    const kopfDomElement = document.createElement("h2");
    kopfDomElement.className = "bahn-kopf-titel";
    kopfDomElement.tabIndex = -1;
    kopfDomElement.id = kopfId;
    const nameDomElement = document.createElement("span");
    nameDomElement.className = "name";
    nameDomElement.textContent = spalte.name;
    const zahlDomElement = document.createElement("span");
    zahlDomElement.className = "n";
    const einheitDomElement = document.createElement("span");
    einheitDomElement.className = "nur-screen";
    einheitDomElement.textContent = spalte.anzahl === 1 ? " Karte" : " Karten";
    zahlDomElement.append(zahlformat.format(spalte.anzahl), einheitDomElement);
    kopfDomElement.append(nameDomElement, " ", zahlDomElement);
    return kopfDomElement;
  }

  function baueKartenliste(karten, kopfId, slug) {
    const listeDomElement = document.createElement("ol");
    listeDomElement.className = "karten";
    listeDomElement.id = kopfId + "-karten";
    listeDomElement.tabIndex = 0;
    listeDomElement.setAttribute("aria-labelledby", kopfId);
    karten.forEach(function (karte) {
      listeDomElement.append(baueKarte(karte, slug));
    });
    return listeDomElement;
  }

  function baueKarte(karte, slug) {
    const karteDomElement = document.createElement("li");
    karteDomElement.className = "ka";
    if (typeof karte.aufgabe === "string" && gezeigtesBoard?.recht !== "eingeladen") {
      karteDomElement.dataset.aufgabe = karte.aufgabe;
    }
    const kopfzeileDomElement = baueKopfzeile(fenster.pruefeKennung(karte.aufgabe), slug);
    if (karte.nummer !== null && typeof karte.nummer === "object") {
      const nummerDomElement = document.createElement("span");
      nummerDomElement.className = "nr";
      nummerDomElement.textContent = nummerAlsText(karte.nummer, slug);
      kopfzeileDomElement.append(nummerDomElement);
    }

    const titelDerKarteDomElement = document.createElement("span");
    titelDerKarteDomElement.className = "titel";
    titelDerKarteDomElement.textContent = karte.titel;
    kopfzeileDomElement.append(titelDerKarteDomElement);
    karteDomElement.append(kopfzeileDomElement);
    const signale = signaleDerKarte(karte);
    if (signale.length > 0) {
      const zeichenDomElement = baueSignalzeichen(signale, karte.aufgabe);
      karteDomElement.append(zeichenDomElement);
      kopfzeileDomElement.setAttribute("aria-describedby", zeichenDomElement.id);
    }

    kanbanE.boardReservierungen.fuegeSchlossAn(karteDomElement, karte.reservierung);
    fuegeKlasseAn(karteDomElement, karte.klasse);
    nenneDieKlasseImLinknamen(kopfzeileDomElement, karte.klasse);
    if (Array.isArray(karte.zustaendige) && karte.zustaendige.length > 0) {
      karteDomElement.append(baueZustaendige(karte.zustaendige));
    }

    fuegeMetadatenAn(karteDomElement, karte);
    kanbanE.fortschrittsanzeige.fuegeDerKarteAn(karteDomElement, karte.fortschritt);
    return karteDomElement;
  }

  // Der Kartenlink heißt Nummer, Titel und Klasse: bekannt mit ihrer Bezeichnung, fremd mit ihrem Schlüssel, ohne Klasse bleibt der Name wie er ist.
  function nenneDieKlasseImLinknamen(kopfzeileDomElement, schluessel) {
    if (!kopfzeileDomElement.matches("a") || typeof schluessel !== "string" || schluessel === "") {
      return;
    }

    const bekannt = (gezeigtesBoard?.klassen || []).find(klasse => klasse.schluessel === schluessel);
    const klassenname = bekannt === undefined ? schluessel : bekannt.bezeichnung;
    const textteile = Array.from(kopfzeileDomElement.children, teil => teil.textContent);
    kopfzeileDomElement.setAttribute("aria-label", textteile.join(" ") + ", Klasse: " + klassenname);
  }

  function fuegeKlasseAn(karteDomElement, schluessel) {
    if (typeof schluessel !== "string" || schluessel === "") {
      return;
    }

    karteDomElement.dataset.klasse = schluessel;
    karteDomElement.append(baueKlassenzeile(karteDomElement, schluessel));
  }

  // Die Zeile mit der Klasse der Karte: bekannt mit Farbe und Bezeichnung, fremd (das Board führt sie nicht) als Text ohne Farbe.
  function baueKlassenzeile(karteDomElement, schluessel) {
    const klassen = gezeigtesBoard?.klassen || [];
    const bekannt = klassen.find(klasse => klasse.schluessel === schluessel);
    const chipDomElement = document.createElement("span");
    chipDomElement.className = "karte-klasse";
    chipDomElement.setAttribute("role", "group");
    if (bekannt === undefined) {
      chipDomElement.classList.add("karte-klasse-fremd");
      chipDomElement.textContent = schluessel;
    } else {
      karteDomElement.classList.add("karte-mit-klasse");
      kanbanE.klassen.setzeFarbe(karteDomElement, bekannt.farbe);
      chipDomElement.classList.add("karte-chip", "karte-klasse-bekannt");
      const farbfeldDomElement = document.createElement("span");
      farbfeldDomElement.className = "karte-klassenfarbe";
      farbfeldDomElement.setAttribute("aria-hidden", "true");
      chipDomElement.append(farbfeldDomElement, metadatentext("", bekannt.bezeichnung));
    }

    chipDomElement.setAttribute("aria-label", "Klasse: " + chipDomElement.textContent);
    const zeileDomElement = neueMetadatenzeile();
    zeileDomElement.append(chipDomElement);
    return zeileDomElement;
  }

  // Weckruf „klassen.*“/„klasse.*“: die Klassen des Boards neu lesen (die jüngste Lesung gewinnt) und die Chips der gezeigten Karten ersetzen.
  async function liesKlassenNach(sicht) {
    if (!sichtGilt(sicht)) return;

    sicht.klassenlesung = (sicht.klassenlesung || 0) + 1;
    const kennung = sicht.klassenlesung;
    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(sicht.slug) + "?kartenProSpalte=0", undefined, FRIST_IN_MILLISEKUNDEN);
    if (!sichtGilt(sicht) || kennung !== sicht.klassenlesung) return;

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 404) {
      zeigeZugriffVerloren();
      return;
    }

    if (antwort.status !== 200 || !Array.isArray(antwort.inhalt?.klassen)) return;

    sicht.klassen = antwort.inhalt.klassen;
    for (const karteDomElement of bahnenDomElement.querySelectorAll(".ka[data-klasse]")) {
      ersetzeKlassenzeile(karteDomElement);
    }
  }

  // Die Anwendungen des Boards im Kopf: ein Weckruf liest nach, der Fokus bleibt, wo er war (ein langer Name ist erreichbar und trägt ihn).
  async function liesAnwendungenNach(sicht) {
    if (!sichtGilt(sicht)) return;

    sicht.anwendungslesung = (sicht.anwendungslesung || 0) + 1;
    const kennung = sicht.anwendungslesung;
    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(sicht.slug) + "?kartenProSpalte=0", undefined, FRIST_IN_MILLISEKUNDEN);
    if (!sichtGilt(sicht) || kennung !== sicht.anwendungslesung) return;

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 404) {
      zeigeZugriffVerloren();
      return;
    }

    if (antwort.status !== 200) return;

    zeichneAnwendungen(antwort.inhalt?.anwendungen);
  }

  function zeichneAnwendungen(anwendungen) {
    const gueltig = Array.isArray(anwendungen) ? anwendungen.filter(eintrag => typeof eintrag?.kuerzel === "string" && typeof eintrag?.name === "string") : [];
    const fokussiert = chipsDomElement.contains(document.activeElement) ? document.activeElement.dataset.kuerzel : null;
    chipsDomElement.replaceChildren(...gueltig.map(baueAnwendungschip));
    chipsDomElement.hidden = gueltig.length === 0;
    if (fokussiert) {
      [...chipsDomElement.children].find(chip => chip.dataset.kuerzel === fokussiert)?.focus({ preventScroll: true });
    }
  }

  function baueAnwendungschip(eintrag) {
    const chip = document.createElement("li");
    chip.dataset.kuerzel = eintrag.kuerzel;
    const kuerzel = document.createElement("code");
    kuerzel.textContent = eintrag.kuerzel + ":";
    const name = document.createElement("bdi");
    name.textContent = eintrag.name;
    chip.append(kuerzel, " ", name);
    if ([...eintrag.name].length > LANGER_NAME) {
      chip.className = "lang";
      chip.tabIndex = 0;
      chip.title = eintrag.name;
    }

    return chip;
  }

  function ersetzeKlassenzeile(karteDomElement) {
    const schluessel = karteDomElement.dataset.klasse;
    const alteZeileDomElement = karteDomElement.querySelector(".karte-klasse")?.parentElement;
    karteDomElement.classList.remove("karte-mit-klasse");
    karteDomElement.style.removeProperty("--klasse-grund");
    karteDomElement.style.removeProperty("--klasse-linie");
    const neueZeileDomElement = baueKlassenzeile(karteDomElement, schluessel);
    if (alteZeileDomElement) alteZeileDomElement.replaceWith(neueZeileDomElement);
    else karteDomElement.append(neueZeileDomElement);
    nenneDieKlasseImLinknamen(karteDomElement.firstElementChild, schluessel);
  }

  function fuegeMetadatenAn(karteDomElement, karte) {
    const labels = (karte.labels || []).map(label => metadatentext("karte-label karte-chip", label));
    fuegeMetadatenzeileAn(karteDomElement, "Label: ", labels);
    fuegeFaelligkeitAn(karteDomElement, karte.faellig);
    const herkunft = (karte.herkunft || []).map(eintrag =>
      metadatentext("karte-herkunft", eintrag.anwendung + ":" + eintrag.verweis));
    fuegeMetadatenzeileAn(karteDomElement, "Herkunft: ", herkunft);
  }

  function fuegeFaelligkeitAn(karteDomElement, iso) {
    const deutsch = kanbanE.aufgabeFelder.deutschAusIso(iso);
    if (deutsch === "") {
      return;
    }

    const datumDomElement = document.createElement("time");
    datumDomElement.className = "karte-faellig";
    datumDomElement.dateTime = iso;
    datumDomElement.textContent = deutsch;
    const zeileDomElement = neueMetadatenzeile();
    zeileDomElement.append("Fällig: ", datumDomElement);
    karteDomElement.append(zeileDomElement);
  }

  function fuegeMetadatenzeileAn(karteDomElement, vorspann, werte) {
    if (werte.length === 0) {
      return;
    }

    const zeileDomElement = neueMetadatenzeile();
    for (const wertDomElement of werte) {
      const eintragDomElement = document.createElement("span");
      eintragDomElement.append(metadatentext("nur-screen", vorspann), wertDomElement);
      zeileDomElement.append(eintragDomElement);
    }

    karteDomElement.append(zeileDomElement);
  }

  function neueMetadatenzeile() {
    const zeileDomElement = document.createElement("div");
    zeileDomElement.className = "r1 karte-metadaten";
    return zeileDomElement;
  }

  function metadatentext(klasse, text) {
    const textDomElement = document.createElement("span");
    textDomElement.className = klasse;
    textDomElement.textContent = text;
    return textDomElement;
  }

  // Signale der Karte in der Reihenfolge der Antwort; Bezeichnung und Farbe kommen einmal je Board-Antwort, ein entferntes Signal steht
  // mit seinem Schlüssel und ohne Farbe (R00050, PO #22). Nur Namen aus der festen Palette werden Farbe (Angriffsmatrix I0110 O2).
  function signaleDerKarte(karte) {
    if (!Array.isArray(karte.signale)) {
      return [];
    }

    const eingerichtete = eingerichteteSignale();
    return karte.signale.filter(schluessel => typeof schluessel === "string").map(function (schluessel) {
      const eingerichtet = eingerichtete.get(schluessel);
      if (eingerichtet === undefined) {
        return { name: schluessel, farbe: null };
      }

      return { name: eingerichtet.bezeichnung, farbe: kanbanE.aufgabeSignale.palettenfarbe(eingerichtet.farbe) };
    });
  }

  function eingerichteteSignale() {
    const nachSchluessel = new Map();
    const liste = gezeigtesBoard?.signale;
    if (!Array.isArray(liste)) {
      return nachSchluessel;
    }

    liste.forEach(function (signal) {
      const istVollstaendig = signal !== null && typeof signal.schluessel === "string" && typeof signal.bezeichnung === "string";
      if (istVollstaendig) {
        nachSchluessel.set(signal.schluessel, signal);
      }
    });
    return nachSchluessel;
  }

  // Ruhende Fackel in der Farbe des ersten Signals mit den ausgeschriebenen Namen; sichtbar höchstens zwei Zeilen, der zugängliche
  // Name nennt alle. Alles als Text, nie als Markup.
  function baueSignalzeichen(signale, aufgabe) {
    const zeichenDomElement = document.createElement("p");
    zeichenDomElement.className = "signal-zeichen";
    zeichenDomElement.id = "signal-" + fenster.pruefeKennung(aufgabe) + "-" + zaehleSignalzeichen();
    zeichenDomElement.setAttribute("role", "img");
    const namen = signale.map(signal => signal.name).join(", ");
    let vorsatz = "Signale: ";
    if (signale.length === 1) {
      vorsatz = "Signal: ";
    }

    zeichenDomElement.setAttribute("aria-label", vorsatz + namen);
    const ersteFarbe = signale[0].farbe;
    if (ersteFarbe !== null) {
      zeichenDomElement.classList.add("signal-farbig");
      zeichenDomElement.style.setProperty("--signal-linie", "var(--kd-c-" + ersteFarbe + "-line)");
    }

    zeichenDomElement.append(baueFackel(), baueNamen(signale));
    return zeichenDomElement;
  }

  // Der äußere Block kürzt auf zwei Zeilen, der Fluss darin trägt je Namen ein eigenes bdi: ein Steuerzeichen in einem Namen dreht die
  // Nachbarn nicht um (Angriffsmatrix I0110 O7).
  function baueNamen(signale) {
    const blockDomElement = document.createElement("span");
    blockDomElement.className = "signal-namen";
    const flussDomElement = document.createElement("span");
    signale.forEach(function (signal, stelle) {
      if (stelle > 0) {
        flussDomElement.append(", ");
      }

      const nameDomElement = document.createElement("bdi");
      nameDomElement.textContent = signal.name;
      flussDomElement.append(nameDomElement);
    });
    blockDomElement.append(flussDomElement);
    return blockDomElement;
  }

  function zaehleSignalzeichen() {
    signalzeichenZaehler += 1;
    return signalzeichenZaehler;
  }

  function baueFackel() {
    const SVG = "http://www.w3.org/2000/svg";
    const bildDomElement = document.createElementNS(SVG, "svg");
    bildDomElement.setAttribute("width", "16");
    bildDomElement.setAttribute("height", "16");
    bildDomElement.setAttribute("viewBox", "0 0 24 24");
    bildDomElement.setAttribute("fill", "none");
    bildDomElement.setAttribute("stroke", "currentColor");
    bildDomElement.setAttribute("stroke-width", "2");
    bildDomElement.setAttribute("stroke-linecap", "square");
    bildDomElement.setAttribute("aria-hidden", "true");
    const pfadDomElement = document.createElementNS(SVG, "path");
    pfadDomElement.setAttribute("d", "M12 3c1 4 5 6 5 11a5 5 0 0 1-10 0c0-3 2-4 2-7 1.5 1 2 2.5 2 4");
    bildDomElement.append(pfadDomElement);
    return bildDomElement;
  }

  // Nummer und Titel bilden den Link zum Aufgabenfenster, wenn die Karte eine gültige Kennung trägt; sonst bleiben sie Text.
  function baueKopfzeile(aufgabe, slug) {
    if (aufgabe === "") {
      const textzeileDomElement = document.createElement("span");
      textzeileDomElement.className = "r0";
      return textzeileDomElement;
    }

    const linkDomElement = document.createElement("a");
    linkDomElement.className = "r0 karte-link";
    linkDomElement.href = "#/board/" + encodeURIComponent(slug) + "/aufgabe/" + aufgabe;
    linkDomElement.draggable = false;
    linkDomElement.dataset.aufgabeLink = aufgabe;
    linkDomElement.addEventListener("pointerdown", merkeDenDruck);
    linkDomElement.addEventListener("click", merkeKlickAufDieKarte);
    return linkDomElement;
  }

  // Nur ein Tipp öffnet das Fenster: Wer die Karte zieht (auch ohne Ziehrecht) oder länger hält, hat sie nicht angetippt.
  function merkeDenDruck(ereignis) {
    if (!ereignis.isPrimary || ereignis.button !== 0) {
      druck = null;
      return;
    }

    druck = { x: ereignis.clientX, y: ereignis.clientY, beginn: ereignis.timeStamp, dauer: 0, wanderte: false };
    window.addEventListener("pointermove", verfolgeDenDruck);
    window.addEventListener("pointerup", beendeDenDruck);
    window.addEventListener("pointercancel", beendeDenDruck);
  }

  function verfolgeDenDruck(ereignis) {
    if (druck === null) {
      return;
    }

    const abstandInPixeln = Math.hypot(ereignis.clientX - druck.x, ereignis.clientY - druck.y);
    if (abstandInPixeln >= TIPP_ABSTAND_IN_PIXELN) {
      druck.wanderte = true;
    }
  }

  function beendeDenDruck(ereignis) {
    window.removeEventListener("pointermove", verfolgeDenDruck);
    window.removeEventListener("pointerup", beendeDenDruck);
    window.removeEventListener("pointercancel", beendeDenDruck);
    if (druck !== null) {
      druck.dauer = ereignis.timeStamp - druck.beginn;
    }
  }

  // Ein Klick ohne Zeigerdruck (Enter, Skript) ist immer ein Tipp.
  function istEinTipp(ereignis) {
    const gesetzterDruck = druck;
    druck = null;
    const kamVonDerTastatur = ereignis.detail === 0;
    if (kamVonDerTastatur || gesetzterDruck === null) {
      return true;
    }

    return !gesetzterDruck.wanderte && gesetzterDruck.dauer < TIPP_DAUER_IN_MILLISEKUNDEN;
  }

  function merkeKlickAufDieKarte(ereignis) {
    if (!istEinTipp(ereignis)) {
      ereignis.preventDefault();
      return;
    }

    const oeffnetEinenNeuenTab = ereignis.ctrlKey || ereignis.metaKey || ereignis.shiftKey || ereignis.button !== 0;
    if (!ereignis.defaultPrevented && !oeffnetEinenNeuenTab) {
      klickOeffnetFenster = true;
    }
  }

  function baueZustaendige(zustaendige) {
    const zeileDomElement = document.createElement("span");
    zeileDomElement.className = "r1";
    const vorspannDomElement = document.createElement("span");
    vorspannDomElement.className = "nur-screen";
    vorspannDomElement.textContent = "Zuständig: ";
    zeileDomElement.append(vorspannDomElement);
    zustaendige.forEach(function (kuerzel) {
      const kuerzelDomElement = document.createElement("span");
      kuerzelDomElement.className = "zust";
      kuerzelDomElement.textContent = kuerzel;
      zeileDomElement.append(kuerzelDomElement);
    });
    return zeileDomElement;
  }

  // Ist das Board selbst der eigene Kreis, kürzt die Karte die Nummer auf „#12“; ein globaler Kreis wird nie gekürzt, auch wenn seine Kennung zufällig dem Slug gleicht.
  function nummerAlsText(nummer, slug) {
    if (nummer.art === "eigen" && nummer.kreis === slug) {
      return "#" + nummer.nummer;
    }

    return nummer.anzeige;
  }

  function aktuellesBoard() {
    return gezeigtesBoard;
  }

  // Die eine Wache jeder Fortsetzung einer Lesung (Strom, Anlage, Signale, eigene Felder): `board` ist die Sicht, die gelesen hat. Sie gilt, solange
  // genau diese Sicht gezeigt wird; wer sie verlassen hat, verwirft sich und berührt weder ihren noch den Zustand der neuen Sicht.
  function sichtGilt(board) {
    return gezeigtesBoard === board && board.kennung === laufendeKennung;
  }

  // Vor jedem Zeichnen einer Lesung: bis zum Loslassen einer gehaltenen Karte tauscht keine Bahn aus. Antwortet, ob die Sicht danach noch gilt.
  async function warteAufRuheDerSicht(board) {
    while (sichtGilt(board) && ziehen.haeltZug()) {
      await warteBisZugende();
    }

    return sichtGilt(board);
  }

  // Die Karten kennen Bezeichnung und Farbe eines Signals aus der Antwort beim Laden des Boards. Wurde ein Signal danach eingerichtet und
  // trägt eine Aufgabe es jetzt, kommt es mit den Signaldaten der Aufgabe hinzu; die Bahnen mit dieser Karte zeichnen sich neu.
  function uebernimmSignale(signale, ausserSpalte = null) {
    if (gezeigtesBoard === null || !Array.isArray(signale)) {
      return;
    }

    const bekannte = Array.isArray(gezeigtesBoard.signale) ? gezeigtesBoard.signale : [];
    const geaenderte = new Set();
    signale.filter(signal => signal.bezeichnung !== null).forEach(function (signal) {
      const stelle = bekannte.findIndex(eintrag => eintrag.schluessel === signal.schluessel);
      const istGleich = stelle >= 0 && bekannte[stelle].bezeichnung === signal.bezeichnung && bekannte[stelle].farbe === signal.farbe;
      if (istGleich) {
        return;
      }

      const eintrag = { schluessel: signal.schluessel, bezeichnung: signal.bezeichnung, farbe: signal.farbe };
      if (stelle >= 0) {
        bekannte[stelle] = eintrag;
      } else {
        bekannte.push(eintrag);
      }

      geaenderte.add(signal.schluessel);
    });
    if (geaenderte.size === 0) {
      return;
    }

    gezeigtesBoard.signale = bekannte;
    const betroffene = gezeigtesBoard.spalten.filter(spalte => spalte.id !== ausserSpalte && spalte.karten.some(karte => Array.isArray(karte.signale) &&
      karte.signale.some(schluessel => geaenderte.has(schluessel)))).map(spalte => spalte.id);
    zeichneProjektion(gezeigtesBoard, betroffene);
  }

  // Nach dem Anlegen (nachAnlage) wird nur die betroffene Spalte einmal neu gelesen; Fokus und Ansagen der Sicht bleiben. Nur dann darf ein
  // gescheitertes Lesen sagen, die Aufgabe sei angelegt.
  // Antwortet true, wenn die Sicht stimmt (gezeichnet oder von einem jüngeren Nachlesen überholt), false, wenn das Lesen scheiterte.
  function aktualisiereSpalte(spalteId, nachAnlage = false) {
    const board = aktuellesBoard();
    if (board === null) {
      return Promise.resolve(true);
    }

    if (nachAnlage) {
      return liesNachAnlage(board, spalteId);
    }

    return liesSpalte(board, spalteId, { zeichnen: true });
  }

  // Jede Anlage liest für sich: zwei Anlagen in einer Spalte lesen gleichzeitig, ihre Antworten dürfen in jeder Reihenfolge ankommen,
  // und nur die jüngste Lesung zeichnet (Nacharbeit I0094). Ein bestätigter eigener Zug, der dazwischen kam, verlangt eine neue Lesung.
  // Mit jeder anderen Lesung derselben Spalte (Strommeldung, eigener Zug) liest sie nie zugleich: läuft deren Lesung, wartet die Anlage auf
  // ihr Ende und liest dann für sich (eine nochmals gewünschte Lesung der anderen wartet wiederum auf die Anlagen).
  async function liesNachAnlage(board, spalteId) {
    beginneAnlagelesung(board, spalteId);
    try {
      const lauf = board.spaltenlaeufe.get(spalteId);
      if (lauf !== undefined && lauf.aktuelleLesung !== null) {
        await lauf.aktuelleLesung.then(() => {}, () => {});
      }

      let ausgang;
      do {
        ausgang = await liesSpalteNeu(board, spalteId, { zeichnen: true, nachAnlage: true });
      } while (ausgang === LESUNG_VERALTET && sichtGilt(board));

      return ausgang !== LESUNG_GESCHEITERT;
    } finally {
      beendeAnlagelesung(board, spalteId);
    }
  }

  function beginneAnlagelesung(board, spalteId) {
    let gruppe = board.anlagelesungen.get(spalteId);
    if (gruppe === undefined) {
      let meldeEnde;
      const ende = new Promise(fertig => { meldeEnde = fertig; });
      gruppe = { anzahl: 0, ende, meldeEnde };
      board.anlagelesungen.set(spalteId, gruppe);
    }

    gruppe.anzahl += 1;
  }

  function beendeAnlagelesung(board, spalteId) {
    const gruppe = board.anlagelesungen.get(spalteId);
    gruppe.anzahl -= 1;
    if (gruppe.anzahl === 0) {
      board.anlagelesungen.delete(spalteId);
      gruppe.meldeEnde();
    }
  }

  // Der Weckruf eines Sammelaufrufs: jede gezeigte Spalte wird einmal neu gelesen, ein Entwurf im Aufgabenfenster bleibt (das Fenster liest nur seinen Stand nach).
  function liesAlleSpaltenNach() {
    const board = aktuellesBoard();
    if (board === null) return;
    board.spalten.forEach(spalte => liesSpalte(board, spalte.id, { zeichnen: true }));
  }

  function beiAllenSpaltenUndReservierungen() {
    liesAlleSpaltenNach();
    kanbanE.boardReservierungen.beiWeckruf();
  }

  function beiAufgabenaenderung(kennung) {
    const board = aktuellesBoard();
    if (board === null) return;

    const spalte = spalteDerGezeigtenKarte(board, kennung);
    if (spalte !== undefined) liesSpalte(board, spalte.id, { zeichnen: true });
    kanbanE.boardReservierungen.beiWeckruf();
  }

  // Ein fremder Zug (Spaltenwechsel oder Umsortieren) nennt Nach- und Von-Spalte: gelesen werden nur die, die diese Sicht zeigt (Matrix N4);
  // die Werte sind schon an der Tür des Stroms geprüft (`kanbanE.strom`) und erreichen Adresse und Selektor nur über die Spalte des Modells.
  function beiFremdemZug(zug) {
    liesGezeigteSpalten(zug.spalte, zug.vonSpalte);
  }

  function beiFremderAnlage(anlage) {
    liesGezeigteSpalten(anlage.spalte);
  }

  function liesGezeigteSpalten(...spaltenIds) {
    const board = aktuellesBoard();
    if (board === null) return;

    const gezeigte = new Set(spaltenIds.filter(id => board.spalten.some(spalte => spalte.id === id)));
    gezeigte.forEach(id => liesSpalte(board, id, { zeichnen: true }));
  }

  function spalteDerGezeigtenKarte(board, kennung) {
    let spalten = board.spalten;
    if (board.offeneZuege.length > 0) spalten = projiziereSpalten(board);
    return spalten.find(spalte => spalte.karten.some(karte => karte.aufgabe === kennung));
  }

  function liesKarteNach(aufgabe) {
    const board = aktuellesBoard();
    if (board === null || !Array.isArray(aufgabe.boards)) {
      return;
    }

    const platz = aufgabe.boards.find(eintrag => eintrag?.slug === board.slug);
    if (Number.isInteger(platz?.spalte?.id)) {
      liesSpalte(board, platz.spalte.id, { zeichnen: true });
    }
  }

  // Je Spalte läuft höchstens eine Lesung, gleich wer sie wünscht (Weckruf, eigenes Feld, Anlage, eigener Zug). Wer währenddessen liest,
  // bekommt nach dem Ende genau eine weitere, deren Stand jünger ist als sein Wunsch; seine Antwort ist das Ergebnis der letzten Lesung.
  function liesSpalte(board, spalteId, wunsch) {
    const laeufe = board.spaltenlaeufe;
    const lauf = laeufe.get(spalteId);
    if (lauf !== undefined) {
      lauf.nochmals = true;
      lauf.wunsch = vereinigeWuensche(lauf.wunsch, wunsch);
      return lauf.ergebnis;
    }

    const neuerLauf = { nochmals: false, wunsch, ergebnis: null, aktuelleLesung: null };
    laeufe.set(spalteId, neuerLauf);
    neuerLauf.ergebnis = fuehreLesungenAus(board, spalteId, neuerLauf);
    return neuerLauf.ergebnis;
  }

  function vereinigeWuensche(bisher, neu) {
    return {
      zeichnen: bisher.zeichnen === true || neu.zeichnen === true,
      nachAnlage: bisher.nachAnlage === true || neu.nachAnlage === true
    };
  }

  async function fuehreLesungenAus(board, spalteId, lauf) {
    let gelungen = true;
    try {
      do {
        // Ohne Atempause zwischen dem letzten Blick auf die Anlagen und dem Start der Lesung: eine Anlage, die danach kommt, sieht sie laufen.
        while (board.anlagelesungen.has(spalteId)) {
          await board.anlagelesungen.get(spalteId).ende;
        }

        if (!sichtGilt(board)) {
          break;
        }

        lauf.nochmals = false;
        lauf.aktuelleLesung = liesSpalteNeu(board, spalteId, lauf.wunsch);
        const ausgang = await lauf.aktuelleLesung;
        gelungen = ausgang !== LESUNG_GESCHEITERT;
        if (ausgang === LESUNG_VERALTET) {
          lauf.nochmals = true;
        }
      } while (lauf.nochmals && sichtGilt(board));
    } finally {
      lauf.aktuelleLesung = null;
      board.spaltenlaeufe.delete(spalteId);
    }

    return gelungen;
  }

  async function liesSpalteNeu(board, spalteId, { zeichnen, nachAnlage = false }) {
    if (!sichtGilt(board)) {
      return LESUNG_GELESEN;
    }

    const slug = board.slug;
    const stand = board.eigeneZuege;
    const nummer = (juengsteSpaltenlesung.get(spalteId) || 0) + 1;
    juengsteSpaltenlesung.set(spalteId, nummer);
    const adresse = "/api/boards/" + encodeURIComponent(slug) + "/spalten/" + spalteId + "/karten?limit=50";
    const antwort = await seite.frage(adresse, undefined, FRIST_IN_MILLISEKUNDEN);
    const istListe = antwort.status === 200 && Array.isArray(antwort.inhalt.karten);
    let nachgeladeneSignale = [];
    if (istListe) {
      nachgeladeneSignale = await holeUnbekannteSignale(board, antwort.inhalt.karten);
    }

    const istNochDieseSicht = zeichnen ? await warteAufRuheDerSicht(board) : sichtGilt(board);
    const istDasJuengsteLesen = juengsteSpaltenlesung.get(spalteId) === nummer;
    if (!istNochDieseSicht || !istDasJuengsteLesen) {
      return LESUNG_GELESEN;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return LESUNG_GELESEN;
    }

    // Ein bestätigter eigener Zug ist neuer als diese Lesung, die vor ihm begann: ihr Stand zeichnet die Karte nicht an ihren alten Platz.
    if (board.eigeneZuege !== stand) {
      return LESUNG_VERALTET;
    }

    const bahnDomElement = bahnenDomElement.querySelector('section.bahn[data-spalte="' + spalteId + '"]');
    const spalte = board.spalten.find(function (eintrag) {
      return eintrag.id === spalteId;
    });
    if (bahnDomElement === null || spalte === undefined) {
      return LESUNG_GELESEN;
    }

    if (!istListe) {
      zeigeSpaltenfehler(spalteId, spalte.name, nachAnlage);
      return LESUNG_GESCHEITERT;
    }

    // Die Signale kommen erst jetzt in die Sicht: dieselben Prüfungen wie für die Bahn (Zugende, jüngste Lesung, dieselbe Sicht) gelten auch für sie.
    uebernimmSignale(nachgeladeneSignale, spalteId);
    const gelesen = { anzahl: antwort.inhalt.anzahl, karten: antwort.inhalt.karten, weiter: antwort.inhalt.weiter };
    const aendertDieSpalte = !gleicherInhalt(gelesen, { anzahl: spalte.anzahl, karten: spalte.karten, weiter: spalte.weiter });
    Object.assign(spalte, gelesen);
    // Derselbe Stand, den die Bahn schon zeigt (etwa die zweite Lesung nach eigener Antwort und Weckruf), ersetzt sie nicht noch einmal.
    if (zeichnen && aendertDieSpalte) {
      zeichneProjektion(board, [spalteId]);
    }
    vergissSpaltenfehler(spalteId);
    return LESUNG_GELESEN;
  }

  function gleicherInhalt(a, b) {
    if (a === b) {
      return true;
    }

    const sindObjekte = a !== null && b !== null && typeof a === "object" && typeof b === "object";
    if (!sindObjekte || Array.isArray(a) !== Array.isArray(b)) {
      return false;
    }

    const schluesselA = Object.keys(a);
    return schluesselA.length === Object.keys(b).length && schluesselA.every(schluessel => gleicherInhalt(a[schluessel], b[schluessel]));
  }

  // Eine Karte kann ein Signal tragen, das nach dem Laden des Boards eingerichtet wurde: Bezeichnung und Farbe kommen dann von der Instanz,
  // bevor die Spalte zeichnet, damit die Karte gleich so aussieht wie nach F5. Scheitert das Lesen, zeichnet die Karte mit dem Schlüssel.
  // Geholt wird hier nur; übernommen (und gezeichnet) wird erst, wenn die Lesung selbst zeichnen darf. `board` ist die Sicht, die gelesen hat.
  async function holeUnbekannteSignale(board, karten) {
    const bekannte = new Set(Array.from(eingerichteteSignale().keys()));
    const traegtUnbekanntes = karten.some(karte => Array.isArray(karte.signale) &&
      karte.signale.some(schluessel => typeof schluessel === "string" && !bekannte.has(schluessel)));
    if (!traegtUnbekanntes || !sichtGilt(board)) {
      return [];
    }

    const antwort = await seite.frage("/api/signale", { cache: "no-cache" }, FRIST_IN_MILLISEKUNDEN);
    if (!sichtGilt(board) || antwort.status !== 200 || !Array.isArray(antwort.inhalt.signale)) {
      return [];
    }

    return antwort.inhalt.signale.filter(signal => signal !== null && signal.eingebaut !== true &&
      typeof signal.schluessel === "string" && typeof signal.bezeichnung === "string" && typeof signal.farbe === "string");
  }

  function warteBisZugende() {
    if (zugende === null) {
      let meldeEnde;
      const erreicht = new Promise(fertig => { meldeEnde = fertig; });
      zugende = { erreicht, meldeEnde };
    }
    return zugende.erreicht;
  }

  function beimZugende() {
    spaltenWaehler.zeichne();
    spaltenWaehler.meldeWechsel();
    zeichneBewegungsfehler();
    if (zugende === null) return;
    zugende.meldeEnde();
    zugende = null;
  }

  // Die neue Bahn ersetzt die alte samt ihren Knöpfen: wer den Fokus in der Bahn hatte (Spaltenknopf, Kartenliste), behält ihn am gleichen Platz der neuen.
  function merkeFokusInDerBahn(bahnDomElement) {
    const aktiv = document.activeElement;
    if (aktiv === null || !bahnDomElement.contains(aktiv)) {
      return null;
    }

    if (aktiv.matches("a.karte-link")) {
      return { aufgabe: aktiv.dataset.aufgabeLink };
    }

    const kopfselektor = [".spaltenmenue-knopf", ".plus", ".bahn-kopf-titel", ".spaltenlage-knopf"].find(selektor => aktiv.matches(selektor));
    return { selektor: kopfselektor || ".karten" };
  }

  function stelleFokusWiederHer(bahnDomElement, stelle) {
    if (stelle === null) {
      return;
    }

    // Die Bahn zeichnet sich neu, ohne dass der Mensch gescrollt hat: der Fokus kehrt zurück, die Spalte bleibt, wo sie ist.
    if (stelle.aufgabe !== undefined) {
      if (zeigtEineBahnDieKarte(stelle.aufgabe)) {
        // Bleibt die Karte in dieser Bahn, bleibt die Spalte, wo sie ist; wandert der Fokus in eine andere Bahn, kommt sie dort ins Bild.
        const bleibtInDerBahn = bahnDomElement.querySelector('a.karte-link[data-aufgabe-link="' + stelle.aufgabe + '"]') !== null;
        fokussiereKarteDerAufgabe(stelle.aufgabe, { preventScroll: true }, !bleibtInDerBahn);
        return;
      }

      // Die Karte hat die Bahn verlassen und ist noch nicht in ihrer neuen gezeichnet: bis dahin hält die Liste den Fokus, nie `body`.
      folgenderFokus = { aufgabe: stelle.aufgabe, spalte: bahnDomElement.dataset.spalte };
      bahnDomElement.querySelector(".karten, .spaltenlage-zu .spaltenlage-knopf")?.focus({ preventScroll: true });
      return;
    }

    const ziel = bahnDomElement.querySelector(stelle.selektor) || bahnDomElement.querySelector(".bahn-kopf-titel, .spaltenlage-knopf");
    if (ziel !== null) {
      ziel.focus({ preventScroll: true });
    }
  }

  function zeigtEineBahnDieKarte(aufgabe) {
    return Array.from(bahnenDomElement.querySelectorAll("a.karte-link")).some(link => link.dataset.aufgabeLink === aufgabe);
  }

  // Der Fokus folgt der Karte, solange er noch auf der Liste steht, die ihn übernommen hat; hat der Mensch ihn inzwischen anderswohin gesetzt
  // (auch auf die Liste einer anderen Spalte), bleibt er dort.
  function folgeDerKarteMitDemFokus() {
    if (folgenderFokus === null || !zeigtEineBahnDieKarte(folgenderFokus.aufgabe)) {
      return;
    }

    const aktiv = document.activeElement;
    const stehtNochAufDerListe = aktiv === null || aktiv === document.body ||
      (aktiv.classList.contains("karten") && aktiv.closest("section.bahn")?.dataset.spalte === folgenderFokus.spalte);
    if (stehtNochAufDerListe) {
      // Kommt die Karte in die Bahn zurück, deren Liste den Fokus hielt, bleibt die Spalte, wo sie ist; nur ein Bahnwechsel holt sie ins Bild.
      const kartenlink = bahnenDomElement.querySelector('a.karte-link[data-aufgabe-link="' + folgenderFokus.aufgabe + '"]');
      const bahnWechselt = kartenlink.closest("section.bahn")?.dataset.spalte !== folgenderFokus.spalte;
      fokussiereKarteDerAufgabe(folgenderFokus.aufgabe, { preventScroll: true }, bahnWechselt);
    }

    folgenderFokus = null;
  }

  function fokussiereKartenliste(spalteId) {
    const listeDomElement = bahnenDomElement.querySelector('section.bahn[data-spalte="' + spalteId + '"] .karten');
    if (listeDomElement !== null) {
      listeDomElement.focus({ preventScroll: true });
    }
  }

  // Kehrt die Karte an ihre alte Stelle zurück, kehrt der Fokus mit ihr zurück — wenn er noch in der Zielspalte liegt, wo ihn das Ablegen hinsetzte.
  function bringeFokusMitDerKarteZurueck(zug) {
    const aktiv = document.activeElement;
    const liegtInDerZielliste = aktiv !== null && aktiv.classList.contains("karten") && aktiv.closest("section.bahn")?.dataset.spalte === String(zug.nach);
    if (liegtInDerZielliste && zug.von !== zug.nach) {
      fokussiereKartenliste(zug.von);
    }
  }

  function fokussiereAnlegeausloeser(spalteId, bisherigerAusloeserDomElement) {
    const bahnDomElement = bahnenDomElement.querySelector('section.bahn[data-spalte="' + spalteId + '"]');
    if (bahnDomElement === null) return;

    let selektor = ".plus";
    if (bisherigerAusloeserDomElement.matches(".spaltenmenue-knopf")) selektor = ".spaltenmenue-knopf";
    stelleFokusWiederHer(bahnDomElement, { selektor });
  }

  // Nach einer Anlage ist diese bestätigt, die Spalte zeigt sie aber noch nicht: der Mensch sieht es und kann das Nachlesen ohne neue
  // Anlage wiederholen. Scheitert ein anderes Nachlesen (fremde Änderung, eigenes Feld), steht nur, dass die Spalte nicht neu geladen wurde.
  function zeigeSpaltenfehler(spalteId, name, nachAnlage) {
    fehlgeschlageneSpalten.set(spalteId, { name, nachAnlage: nachAnlage || fehlgeschlageneSpalten.get(spalteId)?.nachAnlage === true });
    const eintraege = Array.from(fehlgeschlageneSpalten.values());
    spaltenfehlerAnlageDomElement.textContent = eintraege.some(eintrag => eintrag.nachAnlage) ? "Die Aufgabe ist angelegt." : "";
    const namen = eintraege.map(function (eintrag) {
      return "„" + eintrag.name + "“";
    });
    if (namen.length === 1) {
      spaltenfehlerTextDomElement.textContent = "Die Spalte " + namen[0] + " konnte nicht neu geladen werden.";
    } else {
      spaltenfehlerTextDomElement.textContent = "Die Spalten " + namen.join(", ") + " konnten nicht neu geladen werden.";
    }

    spaltenfehlerDomElement.hidden = false;
  }

  function vergissSpaltenfehler(spalteId) {
    if (!fehlgeschlageneSpalten.delete(spalteId)) {
      return;
    }

    if (fehlgeschlageneSpalten.size > 0) {
      const [erste, eintrag] = Array.from(fehlgeschlageneSpalten)[0];
      zeigeSpaltenfehler(erste, eintrag.name, eintrag.nachAnlage);
      return;
    }

    verbergeSpaltenfehler();
  }

  function verbergeSpaltenfehler() {
    fehlgeschlageneSpalten.clear();
    const hatteDenFokus = spaltenfehlerDomElement.contains(document.activeElement);
    spaltenfehlerDomElement.hidden = true;
    if (hatteDenFokus) {
      titelDomElement.focus();
    }
  }

  function ladeFehlgeschlageneSpaltenNeu() {
    Array.from(fehlgeschlageneSpalten).forEach(([spalteId, eintrag]) => aktualisiereSpalte(spalteId, eintrag.nachAnlage));
  }

  // Der Server datiert die Verarbeitung, nicht die Anzeige: Merk-Anfragen gehen nacheinander in Anzeige-Reihenfolge
  // hinaus, und eine, die hinter einer späteren Anzeige noch wartet, entfällt.
  function merke(slug) {
    juengsteMerknummer += 1;
    const nummer = juengsteMerknummer;
    merkkette = merkkette.then(function () {
      if (nummer !== juengsteMerknummer) {
        return undefined;
      }

      return seite.frage("/api/boards/" + encodeURIComponent(slug) + "/benutzt", { method: "POST" }, FRIST_IN_MILLISEKUNDEN);
    });
  }

  // Vor dem Abmelden geht der jüngste Merk-Wunsch noch hinaus (danach fehlt die Sitzung); ältere sind schon verworfen.
  function warteAufDasMerken() {
    return merkkette;
  }

  // Die Startansicht „Noch kein Board“ heißt wie die Anwendung (Titel leer); Fehlerseiten nennen sich im Seitentitel.
  function zeigeHinweis(zustand, ueberschrift, satz, mitStartseitenlink, seitentitel, fokusErzwingen = false) {
    document.getElementById("hinweis-boardauswahl").hidden = true;
    document.getElementById("hinweis-text").removeAttribute("role");
    document.getElementById("hinweis-titel").textContent = ueberschrift;
    document.getElementById("hinweis-text").textContent = satz;
    document.getElementById("hinweis-link").hidden = !mitStartseitenlink;
    zeigeZustand(zustand, ["hinweisseite"]);
    seite.setzeTitel(seitentitel);
    const folgtDemInhalt = sollFokussieren(false);
    if (fokusErzwingen || folgtDemInhalt) {
      document.getElementById("hinweis-titel").focus();
    }
  }

  // Der Eintrag „Rechte“ steht nur für Administratoren des Boards; der Superadmin liest „administrator“ ohne eigene Zeile.
  function zeigeRechteeintrag(board) {
    kanbanE.navigation.setzeBoard(board);
    const verwaltetDasBoard = board.recht === "administrator";
    rechteLinkDomElement.href = "#/board/" + encodeURIComponent(board.slug) + "/rechte";
    rechteLinkDomElement.hidden = !verwaltetDasBoard;
  }

  // Schlussrahmen „zugriff.beendet“ sofort; ein sonst endgültig geschlossener Strom erst nach bestätigter 404 des Boards.
  async function beiZugriffsende(slug, istSchlussrahmen, ohneGrund) {
    const gehoertZumGezeigtenBoard = gezeigtesBoard !== null && gezeigtesBoard.slug === slug;
    if (!gehoertZumGezeigtenBoard) {
      return;
    }

    if (istSchlussrahmen && !ohneGrund) {
      zeigeZugriffVerloren();
      return;
    }

    const kennung = laufendeKennung;
    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(slug) + "?kartenProSpalte=0", undefined, FRIST_IN_MILLISEKUNDEN);
    const istNochDasselbe = kennung === laufendeKennung && gezeigtesBoard !== null && gezeigtesBoard.slug === slug;
    // Der Strom riss ab, und die Sitzung ist auf dem Server beendet (Widerruf, R00036): kein Hinweis auf dem Board, sondern das Sitzungsende durchs Tor.
    if (istNochDasselbe && antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (istNochDasselbe && antwort.status === 404) {
      if (ohneGrund) {
        vergissDasFenster();
        slugDesGezeigtenBoards = "";
        gezeigtesBoard = null;
        kanbanE.boardReservierungen.schliesseBoard();
        kanbanE.infoBereich.schliesse();
        ziehen.brichAb();
        setzeBewegungsfehler(null);
        laufendeKennung += 1;
        kanbanE.menue.schliesse(false, bahnenDomElement);
        bahnenDomElement.replaceChildren();
        kanbanE.boardAnlegen.nenneKeinBoard();
        zeigeBoardNichtGefunden(true);
      } else {
        zeigeZugriffVerloren();
      }
    }
  }

  function zeigeBoardNichtGefunden(fokusErzwingen = false) {
    kanbanE.navigation.setzeBoard({});
    zeigeHinweis("board-nicht-gefunden", "Board nicht gefunden", "Unter dieser Adresse gibt es kein Board, das du sehen kannst.", true,
      "Board nicht gefunden", fokusErzwingen);
  }

  // `nachEigenemEntzug`: der Mensch hat sich das Recht selbst entzogen, sein Fokus (Dialog, Entziehknopf) gehört der alten Ansicht nicht mehr.
  function zeigeZugriffVerloren(nachEigenemEntzug = false) {
    kanbanE.navigation.setzeBoard({});
    kanbanE.infoBereich.schliesse();
    ziehen.brichAb();
    setzeBewegungsfehler(null);
    laufendeKennung += 1;
    kanbanE.menue.schliesse(false, bahnenDomElement);
    bahnenDomElement.replaceChildren();
    titelDomElement.textContent = "";
    kanbanE.boardAnlegen.nenneKeinBoard();
    fokusGehoertDerSicht = true;
    zeigeHinweis("zugriff-verloren", "Zugriff verloren", "Du hast keinen Zugriff mehr auf dieses Board.", false, "Zugriff verloren", nachEigenemEntzug);
    document.getElementById("hinweis-text").setAttribute("role", "status");
    document.getElementById("hinweis-boardauswahl").hidden = false;
  }

  function merkeZugriffVerloren() {
    zugriffVerlorenFuerDieStartseite = true;
  }

  function zeigeLadefehler() {
    kanbanE.boardAnlegen.nenneKeinBoard();
    fokusGehoertDerSicht = false;
    zeigeZustand("ladefehler", ["board-ladefehler"]);
    // Tippt der Mensch gerade im Umschalter-Popover, bleibt der Fokus dort, sonst ginge der getippte Titel verloren.
    const popoverDomElement = document.getElementById("board-popover");
    if (!popoverDomElement.contains(document.activeElement)) {
      erneutDomElement.focus();
    }
  }

  function zeigeZustand(zustand, sichtbare) {
    juengsteSpaltenlesung.clear();
    verbergeSpaltenfehler();
    if (zustand !== "board") {
      ordnungsfehlerDomElement.textContent = "";
      if (ansageDomElement.querySelector(".board-abschluss-ansage")) ansageDomElement.textContent = "";
      spaltenWaehler.verberge();
      kanbanE.menue.schliesse(false, bahnenDomElement);
      vergissDasFenster();
      slugDesGezeigtenBoards = "";
      gezeigtesBoard = null;
      kanbanE.boardReservierungen.schliesseBoard();
      rechteLinkDomElement.hidden = true;
      kanbanE.tasten.setzeOrt("");
    }

    ["board-titelzeile", "board-laedt", "bahnen", "hinweisseite", "board-ladefehler"].forEach(function (id) {
      seite.setzeSichtbar(id, sichtbare.includes(id));
    });
    if (zustand !== "laedt") {
      bereichDomElement.removeAttribute("aria-busy");
    }

    seite.setzeTitel("");
    bereichDomElement.dataset.zustand = zustand;
    bereichDomElement.hidden = zustand === "";
  }

  function bewegeKarte(aufgabe, spalte, index) {
    const board = gezeigtesBoard;
    if (board === null || board.recht === "eingeladen") {
      return;
    }
    const sichtbareSpalten = projiziereSpalten(board);
    const von = sichtbareSpalten.find(eintrag => eintrag.karten.some(karte => karte.aufgabe === aufgabe));
    const nach = sichtbareSpalten.find(eintrag => eintrag.id === spalte);
    if (von === undefined || nach === undefined) {
      return;
    }

    const karte = von.karten.find(eintrag => eintrag.aufgabe === aufgabe);
    const zug = { karte, von: von.id, nach: nach.id, index, spaltenname: nach.name };
    setzeBewegungsfehler(null);
    board.offeneZuege.push(zug);
    zeichneProjektion(board, [zug.von, zug.nach]);
    // Der Fokus folgt der Karte: Nach dem Ablegen in einer anderen Spalte, die das Randscrollen ins Bild geholt hat, läge er sonst außerhalb.
    fokussiereKartenliste(zug.nach);
    const vorheriger = zugketten.get(board.slug) || Promise.resolve();
    const kette = vorheriger.then(() => sendeZug(board, zug)).catch(function (fehler) {
      console.error("karte.bewegen-fehlgeschlagen", fehler);
    });
    zugketten.set(board.slug, kette);
    kette.finally(function () {
      if (zugketten.get(board.slug) === kette) {
        zugketten.delete(board.slug);
      }
    });
  }

  async function sendeZug(board, zug) {
    const adresse = "/api/boards/" + encodeURIComponent(board.slug) + "/bewegen";
    const inhalt = { aufgabe: zug.karte.aufgabe, spalte: zug.nach, index: zug.index };
    // keepalive: Lädt die Seite neu, solange die Antwort aussteht, bricht der Browser eine gewöhnliche Anfrage ab, und der Zug ginge verloren.
    const antwort = await seite.frage(adresse, { ...jsonPost(inhalt), keepalive: true }, FRIST_IN_MILLISEKUNDEN);
    if (!sichtGilt(board)) {
      return;
    }

    board.offeneZuege.shift();
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const betroffeneSpalten = new Set([zug.von, zug.nach]);
    const gespeicherteHerkunft = board.spalten.find(spalte => spalte.karten.some(karte => karte.aufgabe === zug.karte.aufgabe));
    if (gespeicherteHerkunft !== undefined) {
      betroffeneSpalten.add(gespeicherteHerkunft.id);
    }
    const istBestaetigt = antwort.status === 200 && typeof antwort.inhalt.bewegt === "boolean" && Number.isInteger(antwort.inhalt.von?.id);
    if (istBestaetigt) {
      wendeZugAn(board.spalten, zug);
      board.eigeneZuege += 1;
      betroffeneSpalten.add(antwort.inhalt.von.id);
      setzeBewegungsfehler(null);
      meldeBewegung(zug, antwort.inhalt.bewegt);
    } else {
      meldeBewegungsfehler(antwort);
    }

    zeichneProjektion(board, betroffeneSpalten);
    if (!istBestaetigt) {
      bringeFokusMitDerKarteZurueck(zug);
    }

    if (istBestaetigt || antwort.status === 0) {
      await Promise.all(Array.from(betroffeneSpalten, id => liesSpalte(board, id, { zeichnen: false })));
      if (sichtGilt(board)) {
        zeichneProjektion(board, betroffeneSpalten);
      }
    }
  }

  function jsonPost(inhalt) {
    return { method: "POST", headers: { Accept: "application/json", "Content-Type": "application/json" }, body: JSON.stringify(inhalt) };
  }

  function meldeBewegung(zug, wurdeBewegt) {
    let aussage = " bleibt in ";
    if (wurdeBewegt) {
      aussage = " liegt jetzt in ";
    }

    ansageDomElement.textContent = "„" + zug.karte.titel + "“" + aussage + "„" + zug.spaltenname + "“ an Platz " + (zug.index + 1) + ".";
  }

  function meldeBewegungsfehler(antwort) {
    const meldung = bewegungsfehler(antwort.status, antwort.inhalt.fehler);
    setzeBewegungsfehler({ text: meldung.text, unbestaetigt: antwort.status === 0 });
    ansageDomElement.textContent = meldung.ansage;
  }

  // Die Meldung steht im Fluss über den Bahnen: Erschiene oder verschwände sie unter einem gehaltenen Zeiger, rutschten die Ablageziele
  // um ihre Höhe. Solange eine Karte gehalten wird, wird nur der gewollte Stand gemerkt; gezeichnet wird er mit dem Ende des Zugs.
  function setzeBewegungsfehler(meldung) {
    gewollteBewegungsmeldung = meldung;
    if (!ziehen.haeltZug()) {
      zeichneBewegungsfehler();
    }
  }

  function zeichneBewegungsfehler() {
    const meldung = gewollteBewegungsmeldung;
    if (meldung === null) {
      bewegungsfehlerDomElement.hidden = true;
      return;
    }

    bewegungsfehlerDomElement.textContent = meldung.text;
    bewegungsfehlerDomElement.classList.toggle("meldung-unbestaetigt", meldung.unbestaetigt);
    bewegungsfehlerDomElement.hidden = false;
  }

  function bewegungsfehler(status, grund) {
    const nichtBestaetigt = "Die Bewegung konnte nicht bestätigt werden.";
    switch (status) {
      case 0: return { text: nichtBestaetigt, ansage: nichtBestaetigt + " Die Spalten werden neu gelesen." };
      case 403: return abgewiesen("Du darfst auf diesem Board keine Karten bewegen.");
      case 404: return abgewiesen("Diese Karte gibt es auf dem Board nicht mehr.");
    }

    if (status === 400 && grund === "spalte.ungueltig") {
      return abgewiesen("Diese Spalte gibt es nicht mehr.");
    }

    const text = "Die Karte konnte nicht bewegt werden.";
    return { text, ansage: "Bewegen fehlgeschlagen: " + text };
  }

  function abgewiesen(text) {
    return { text, ansage: "Bewegen abgewiesen: " + text };
  }

  function zeichneProjektion(board, spaltenIds) {
    const sichtbareSpalten = projiziereSpalten(board);
    for (const id of new Set(spaltenIds)) {
      const spalte = sichtbareSpalten.find(eintrag => eintrag.id === id);
      const alteBahnDomElement = bahnenDomElement.querySelector('section.bahn[data-spalte="' + id + '"]');
      if (spalte !== undefined && alteBahnDomElement !== null) {
        ersetzeBahn(board, spalte, alteBahnDomElement);
      }
    }

    ziehen.nachNeuzeichnen();
    spaltenWaehler.zeichne();
  }

  function ersetzeBahn(board, spalte, alteBahnDomElement) {
    kanbanE.menue.schliesse(true, alteBahnDomElement);
    const fokusUndStelle = merkeFokusInDerBahn(alteBahnDomElement);
    const alteListeDomElement = alteBahnDomElement.querySelector(".karten");
    let zuletztOben = 0;
    if (alteListeDomElement !== null) zuletztOben = alteListeDomElement.scrollTop;
    const anker = merkeAnkerkarte(alteListeDomElement);
    const neueBahnDomElement = baueBahn(spalte, board);
    alteBahnDomElement.replaceWith(neueBahnDomElement);
    const neueListeDomElement = neueBahnDomElement.querySelector(".karten");
    if (neueListeDomElement !== null) {
      neueListeDomElement.scrollTop = zuletztOben;
    }
    stelleFokusWiederHer(neueBahnDomElement, fokusUndStelle);
    if (neueListeDomElement !== null) haltAnkerkarteAmPlatz(neueListeDomElement, anker);
    const streifennameDomElement = neueBahnDomElement.querySelector(".spaltenlage-name");
    if (streifennameDomElement !== null) setzeStreifenhinweis(streifennameDomElement);
    folgeDerKarteMitDemFokus();
  }

  // Wächst oder schrumpft eine Karte über der gezeigten, soll die gezeigte nicht wandern: die Karte mit dem Fokus, sonst die oberste sichtbare,
  // hält ihren Abstand zur Oberkante der Liste. Ganz oben gescrollt bleibt es beim Platz oben, dort darf Neues über allem erscheinen.
  function merkeAnkerkarte(listeDomElement) {
    if (listeDomElement === null || listeDomElement.scrollTop === 0) {
      return null;
    }

    const listenOben = listeDomElement.getBoundingClientRect().top;
    const listenUnten = listeDomElement.getBoundingClientRect().bottom;
    const istSichtbar = karteDomElement => karteDomElement.getBoundingClientRect().bottom > listenOben + 1 &&
      karteDomElement.getBoundingClientRect().top < listenUnten;
    const karten = Array.from(listeDomElement.querySelectorAll("a.karte-link")).map(linkDomElement => linkDomElement.closest("li"));
    const mitFokus = karten.find(karteDomElement => karteDomElement.contains(document.activeElement));
    const ankerDomElement = mitFokus !== undefined && istSichtbar(mitFokus) ? mitFokus : karten.find(istSichtbar);
    if (ankerDomElement === undefined) {
      return null;
    }

    return { aufgabe: ankerDomElement.querySelector("a.karte-link").dataset.aufgabeLink, abstand: ankerDomElement.getBoundingClientRect().top - listenOben };
  }

  function haltAnkerkarteAmPlatz(listeDomElement, anker) {
    if (anker === null) {
      return;
    }

    const linkDomElement = Array.from(listeDomElement.querySelectorAll("a.karte-link")).find(eintrag => eintrag.dataset.aufgabeLink === anker.aufgabe);
    if (linkDomElement === undefined) {
      return;
    }

    const abstandJetzt = linkDomElement.closest("li").getBoundingClientRect().top - listeDomElement.getBoundingClientRect().top;
    listeDomElement.scrollTop += abstandJetzt - anker.abstand;
  }

  function projiziereSpalten(board) {
    const sichtbar = board.spalten.map(spalte => ({ ...spalte, karten: [...spalte.karten] }));
    board.offeneZuege.forEach(zug => wendeZugAn(sichtbar, zug));
    return sichtbar;
  }

  function wendeZugAn(spalten, zug) {
    const istGezogeneKarte = karte => karte.aufgabe === zug.karte.aufgabe;
    const enthaeltKarte = spalte => spalte.karten.some(istGezogeneKarte);
    const von = spalten.find(spalte => spalte.id === zug.von && enthaeltKarte(spalte)) || spalten.find(enthaeltKarte);
    const nach = spalten.find(spalte => spalte.id === zug.nach);
    if (von === undefined || nach === undefined) {
      return;
    }

    const karteImZiel = nach.karten.find(istGezogeneKarte);
    const karte = karteImZiel || von.karten.find(istGezogeneKarte);
    entferneGezogeneKarte(von, istGezogeneKarte);
    // Nach einer Live-Lesung kann das Ziel den Zug schon kennen, bevor seine Antwort ankommt.
    if (von !== nach && karteImZiel !== undefined) entferneGezogeneKarte(nach, istGezogeneKarte);
    nach.karten.splice(zug.index, 0, karte);
    nach.anzahl += 1;
  }

  function entferneGezogeneKarte(spalte, istGezogeneKarte) {
    spalte.karten = spalte.karten.filter(karte => !istGezogeneKarte(karte));
    spalte.anzahl -= 1;
  }

  const spaltenWaehler = kanbanE.spaltenWaehler.bindeSicht(bahnenDomElement, document.getElementById("spalten-waehler"), boardIstSchmal);
  const ziehen = kanbanE.karteZiehen.bindeSicht(bahnenDomElement, bereichDomElement, ansageDomElement, bewegeKarte, beimZugende, spaltenWaehler.zeigeAblage);
  boardIstSchmal.addEventListener("change", wechsleDarstellungDerSpalten);
  new ResizeObserver(aktualisiereStreifenhinweise).observe(bahnenDomElement);
  window.addEventListener("hashchange", beiAdresswechsel);
  erneutDomElement.addEventListener("click", function () {
    folgeDerAdresse(true);
  });
  spaltenNeuDomElement.addEventListener("click", ladeFehlgeschlageneSpaltenNeu);
  neueAufgabeDomElement.addEventListener("click", function () {
    kanbanE.aufgabeNeu.oeffne(null);
  });
  document.getElementById("hinweis-boardauswahl-knopf").addEventListener("click", function (ereignis) {
    kanbanE.boardAnlegen.oeffneAuswahl(ereignis);
  });
  kanbanE.boardsicht = {
    zeige: zeige,
    verberge: verberge,
    oeffneAusUmschalter: oeffneAusUmschalter,
    warteAufDasMerken: warteAufDasMerken,
    aktuellesBoard: aktuellesBoard,
    uebernimmSignale: uebernimmSignale,
    aktualisiereSpalte: aktualisiereSpalte,
    liesKarteNach: liesKarteNach,
    fokussiereAnlegeausloeser: fokussiereAnlegeausloeser,
    fokussiereZugeklappteSpalte: fokussiereZugeklappteSpalte,
    nummerAlsText: nummerAlsText,
    bestimmeZiel: bestimmeZiel,
    merkeZugriffVerloren: merkeZugriffVerloren,
    merkeStartNachLoeschung: merkeStartNachLoeschung
  };
  window.kanbanE.sitzungsende.registriere("boardsicht", beendeDieSitzung);
}());
