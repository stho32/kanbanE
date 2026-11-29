(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bereichDomElement = document.getElementById("board-bereich");
  const titelDomElement = document.getElementById("boardsicht-titel");
  const bahnenDomElement = document.getElementById("bahnen");
  const erneutDomElement = document.getElementById("board-erneut");
  const ansageDomElement = document.getElementById("board-ansage");
  const FRIST_IN_MILLISEKUNDEN = 15000;
  const zahlformat = new Intl.NumberFormat("de-DE");
  let istAngemeldet = false;
  let gefolgteAdresse = null;
  let fokusGehoertDerSicht = false;
  let ladeansageSteht = false;
  let laufendeKennung = 0;
  let juengsteMerknummer = 0;
  let merkkette = Promise.resolve();

  async function zeige() {
    istAngemeldet = true;
    await folgeDerAdresse(false);
    return istAngemeldet;
  }

  function verberge() {
    istAngemeldet = false;
    gefolgteAdresse = null;
    fokusGehoertDerSicht = false;
    laufendeKennung += 1;
    juengsteMerknummer += 1;
    leereLadeansage();
    zeigeZustand("", []);
  }

  // Hat ein Aufrufer (die Rückkehr von der Passwortseite) der Adresse schon gefolgt, liest dieser Zuhörer bei dem echten
  // Adresswechsel nicht noch einmal; ein selbst ausgelöstes Ereignis (Board angelegt unter derselben Adresse) folgt immer.
  function beiAdresswechsel(ereignis) {
    const hatDieAdresseSchonBedient = ereignis.isTrusted && window.location.hash === gefolgteAdresse;
    if (istAngemeldet && !hatDieAdresseSchonBedient) {
      folgeDerAdresse(false);
    }
  }

  async function folgeDerAdresse(fokusAufBoard) {
    laufendeKennung += 1;
    gefolgteAdresse = window.location.hash;
    merkeFokusInDerSicht();
    const kennung = laufendeKennung;
    // Die Region gehört dem jüngsten Laden: Die „Board wird geladen …“-Ansage eines früheren endet mit der neuen Adresse.
    leereLadeansage();
    const ziel = bestimmeZiel(window.location.hash);
    if (ziel.art === "start") {
      await oeffneZuletztBenutztes(kennung);
      return;
    }

    if (ziel.art === "board") {
      await ladeBoard(ziel.slug, kennung, fokusAufBoard);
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

    const boardadresse = /^#\/board\/([^/]+)$/.exec(hash);
    if (boardadresse === null) {
      return { art: "unbekannt" };
    }

    try {
      return { art: "board", slug: decodeURIComponent(boardadresse[1]) };
    } catch (fehler) {
      return { art: "unbekannt" };
    }
  }

  async function oeffneZuletztBenutztes(kennung) {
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
      zeigeHinweis("kein-board", "Noch kein Board", "Über den Board-Umschalter oben legst du ein Board an.", false, "");
      return;
    }

    window.location.replace("#/board/" + encodeURIComponent(boards[0].slug));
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
      zeigeHinweis("board-nicht-gefunden", "Board nicht gefunden", "Unter dieser Adresse gibt es kein Board, das du sehen kannst.", true, "Board nicht gefunden");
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
    kanbanE.boardAnlegen.nenneBoard(board.slug, board.titel);
    titelDomElement.textContent = board.titel;
    bahnenDomElement.replaceChildren(...board.spalten.map(baueBahn));
    zeigeZustand("board", ["boardsicht-titel", "bahnen"]);
    seite.setzeTitel(board.titel);
    if (sollFokussieren(fokusAufBoard)) {
      titelDomElement.focus();
    }
  }

  function baueBahn(spalte) {
    const kopfId = "bahn-" + spalte.id + "-kopf";
    const bahnDomElement = document.createElement("section");
    bahnDomElement.className = "bahn";
    bahnDomElement.setAttribute("aria-labelledby", kopfId);
    bahnDomElement.append(baueKopf(spalte, kopfId), baueKartenliste(spalte.karten, kopfId));
    if (typeof spalte.weiter === "string") {
      const fussDomElement = document.createElement("p");
      fussDomElement.className = "bahn-fuss";
      fussDomElement.textContent = zahlformat.format(spalte.karten.length) + " von " + zahlformat.format(spalte.anzahl) + " angezeigt";
      bahnDomElement.append(fussDomElement);
    }

    return bahnDomElement;
  }

  function baueKopf(spalte, kopfId) {
    const kopfDomElement = document.createElement("h2");
    kopfDomElement.className = "bahn-kopf";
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

  function baueKartenliste(karten, kopfId) {
    const listeDomElement = document.createElement("ol");
    listeDomElement.className = "karten";
    listeDomElement.tabIndex = 0;
    listeDomElement.setAttribute("aria-labelledby", kopfId);
    karten.forEach(function (karte) {
      const kuerzel = String(karte.aufgabe).slice(0, 8);
      const karteDomElement = document.createElement("li");
      karteDomElement.className = "ka-platz";
      karteDomElement.setAttribute("aria-label", "Karte " + kuerzel);
      karteDomElement.textContent = kuerzel;
      listeDomElement.append(karteDomElement);
    });
    return listeDomElement;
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
  function zeigeHinweis(zustand, ueberschrift, satz, mitStartseitenlink, seitentitel) {
    document.getElementById("hinweis-titel").textContent = ueberschrift;
    document.getElementById("hinweis-text").textContent = satz;
    document.getElementById("hinweis-link").hidden = !mitStartseitenlink;
    zeigeZustand(zustand, ["hinweisseite"]);
    seite.setzeTitel(seitentitel);
    if (sollFokussieren(false)) {
      document.getElementById("hinweis-titel").focus();
    }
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
    ["boardsicht-titel", "board-laedt", "bahnen", "hinweisseite", "board-ladefehler"].forEach(function (id) {
      seite.setzeSichtbar(id, sichtbare.includes(id));
    });
    if (zustand !== "laedt") {
      bereichDomElement.removeAttribute("aria-busy");
    }

    seite.setzeTitel("");
    bereichDomElement.dataset.zustand = zustand;
    bereichDomElement.hidden = zustand === "";
  }

  window.addEventListener("hashchange", beiAdresswechsel);
  erneutDomElement.addEventListener("click", function () {
    folgeDerAdresse(true);
  });
  kanbanE.boardsicht = { zeige: zeige, verberge: verberge, warteAufDasMerken: warteAufDasMerken };
}());
