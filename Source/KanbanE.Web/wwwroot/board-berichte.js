(function () {
  "use strict";

  // Einrichten · Berichte (I0080, R00130 F0096, Artboard D0008 #berichte): „Rechnen ab“ (ein Tag) und „Erledigt heißt“ (eine Spalte) des Boards setzen und zurücksetzen. Die Seite zeigt,
  // was gilt (ohne Wahl: die Abschlussspalte mit Namen). Spaltennamen stehen nur als Text im DOM. Jede Antwort und jeder Weckruf lesen den Stand nach, die jüngste Lesung gewinnt; was der
  // Mensch gerade eingibt, überschreibt kein Nachladen.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const boardTitel = kanbanE.boardTitel;
  const routenmuster = /^#\/board\/([^/]+)\/berichte$/;
  const element = id => document.getElementById("bb-" + id);
  const ueberschriftDomElement = element("ueberschrift");
  const datumDomElement = element("datum");
  const spalteDomElement = element("spalte");
  const rechnenFormularDomElement = element("rechnen-formular");
  const erledigtFormularDomElement = element("erledigt-formular");
  const FOLGT_DER_ABSCHLUSSSPALTE = "folgen";
  const FRUEHESTENS = Date.UTC(2000, 0, 1);
  const SPAETESTENS = Date.UTC(2100, 11, 31);
  const DATUMSFORM = /^[0-9]{2}\.[0-9]{2}\.[0-9]{4}$/;

  const TEXTE = {
    laedt: "Einstellungen werden geladen …",
    datum: "Einstellung wird gespeichert …",
    datumZurueck: "Einstellung wird zurückgesetzt …",
    spalte: "Einstellung wird gespeichert …",
    spalteZurueck: "Einstellung wird zurückgesetzt …",
    live: "Einstellungen aktualisiert.",
    nichtAktuell: "Die Einstellungen konnten nicht neu geladen werden. Die Anzeige ist möglicherweise nicht aktuell.",
    keinRecht: "Du hast kein Recht, die Berichte dieses Boards einzurichten.",
    boardWeg: "Das Board ist nicht verfügbar.",
    ladefehler: "Die Einstellungen konnten nicht geladen werden.",
    datumFormat: "Gib ein gültiges Datum im Format TT.MM.JJJJ ein.",
    datumBereich: "Gib ein Datum vom 01.01.2000 bis zum 31.12.2100 ein.",
    spalteWeg: "Die Spalte gibt es nicht mehr.",
    unbestaetigt: "Keine Bestätigung erhalten. Die Einstellung kann trotzdem gespeichert worden sein.",
    allgemein: "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut."
  };
  const KEINE_ENTWUERFE = { datum: false, auswahl: false };
  let ansicht = null;

  function istRoute() {
    return routenmuster.test(window.location.hash);
  }

  function liesSlug(roh) {
    try {
      return decodeURIComponent(roh);
    } catch (fehler) {
      return "";
    }
  }

  function gilt(kontext) {
    return ansicht === kontext && istRoute() && kontext.hash === window.location.hash;
  }

  function zeige() {
    const treffer = routenmuster.exec(window.location.hash);
    if (!treffer) return;

    verwirf();
    ansicht = { slug: liesSlug(treffer[1]), hash: window.location.hash, stand: null, spalten: null, sendet: null, lesung: 0, offeneLesungen: new Set(), uebernommen: 0, verwirftEntwuerfe: false, nichtAktuell: false,
      angezeigtesDatum: "", angezeigteAuswahl: FOLGT_DER_ABSCHLUSSSPALTE, schliesseStrom: null };
    seite.zeigeNur(["board-berichte"]);
    seite.setzeZustand("angemeldet");
    seite.setzeTitel("Berichte");
    kanbanE.boardAnlegen.nenneKeinBoard();
    document.getElementById("board-berichte").hidden = false;
    ueberschriftDomElement.textContent = "Berichte";
    ueberschriftDomElement.focus();
    lade(ansicht);
  }

  function verwirf() {
    // Der Verweis „Zum Board“ trägt den Slug; beim Sitzungsende verliert er ihn (jede Anzeige setzt ihn neu).
    element("zum-board").removeAttribute("href");
    ansicht?.schliesseStrom?.();
    kanbanE.boardFever.verwirf();
    // Wer die Seite während des Sendens verlässt, nimmt die Sperre nicht mit: die späte Antwort gehört der alten Ansicht und hebt sie nie auf (sende gibt dann null zurück).
    if (ansicht?.sendet) setzeSendesperre(false);
    ansicht = null;
    document.getElementById("board-berichte").hidden = true;
    for (const bereich of ["navigation", "inhalt", "sperre", "zum-board", "zur-startseite", "neuladen"]) element(bereich).hidden = true;
    element("unbestaetigt").hidden = true;
    setzeStatus("");
    element("fehler").textContent = "";
    leereFeldfehler();
    datumDomElement.value = "";
    spalteDomElement.replaceChildren();
    element("datum-zukunft").textContent = "";
  }

  async function lade(kontext) {
    setzeStatus(TEXTE.laedt);
    const [boardAntwort, standAntwort] = await Promise.all([boardTitel.lies(kontext.slug), liesStand(kontext.slug)]);
    if (!gilt(kontext)) return;

    setzeStatus("");
    if (!pruefeStand(kontext, boardAntwort, standAntwort)) return;

    kontext.titel = boardAntwort.inhalt.titel;
    boardTitel.zeigeEinrichtenNavigation(element("navigation"), kontext.slug, "berichte");
    kanbanE.boardAnlegen.nenneBoard(kontext.slug, boardAntwort.inhalt.titel, "administrator");
    seite.setzeTitel("Berichte – " + boardAntwort.inhalt.titel);
    uebernimm(kontext, standAntwort.inhalt, boardAntwort.inhalt.spalten, findeEntwuerfe(kontext));
    element("inhalt").hidden = false;
    setzeRueckwegZumBoard(kontext, true);
    abonniere(kontext);
    kanbanE.boardFever.zeige(feverHost(kontext), kontext.stand.rechnenAb);
  }

  // Was der Fever-Abschnitt von dieser Seite braucht: das Board, die Gültigkeit der Ansicht und die Zustände, in die er sie schicken darf.
  function feverHost(kontext) {
    return {
      slug: kontext.slug,
      gilt: () => gilt(kontext),
      setzeStatus,
      zeigeKeinRecht: () => zeigeSperre(kontext, "Kein Recht", TEXTE.keinRecht, true),
      zeigeBoardWeg: () => zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false),
      zeigeUnbestaetigt: text => {
        element("unbestaetigt-text").textContent = text;
        element("unbestaetigt").hidden = false;
        element("unbestaetigt").focus();
      },
      zeigeFehler: text => {
        element("fehler").textContent = text;
        element("fehler").focus();
      }
    };
  }

  function liesStand(slug) {
    return seite.frage("/api/boards/" + encodeURIComponent(slug) + "/berichtsbasis", { cache: "no-store" });
  }

  function istBerichtsstand(inhalt) {
    const erledigt = inhalt?.erledigtHeisst;
    return (inhalt?.rechnenAb === null || typeof inhalt?.rechnenAb === "string") && Number.isInteger(erledigt?.spalteId) && typeof erledigt?.name === "string" && typeof erledigt?.gesetzt === "boolean";
  }

  function istSpaltenliste(spalten) {
    return Array.isArray(spalten) && spalten.length > 0 && spalten.every(spalte => Number.isInteger(spalte?.id) && typeof spalte?.name === "string");
  }

  // 401, 404 und der Verlust des Rechts führen in den zugehörigen Fehlerzustand; ein nicht lesbarer Stand ist ein Ladefehler mit „Erneut laden“.
  function pruefeStand(kontext, boardAntwort, standAntwort) {
    if (boardAntwort.status === 401 || standAntwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return false;
    }

    if (boardAntwort.status === 404 || standAntwort.status === 404) {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return false;
    }

    const lesbar = boardTitel.istBoardstand(boardAntwort, kontext.slug) && istSpaltenliste(boardAntwort.inhalt.spalten) && standAntwort.status === 200 && istBerichtsstand(standAntwort.inhalt);
    if (!lesbar) {
      zeigeSperre(kontext, "Berichte", TEXTE.ladefehler, false, true);
      return false;
    }

    if (boardAntwort.inhalt.recht !== "administrator") {
      zeigeSperre(kontext, "Kein Recht", TEXTE.keinRecht, true);
      return false;
    }

    return true;
  }

  function zeigeSperre(kontext, titel, text, mitRueckwegZumBoard, mitNeuladen = false) {
    kontext.schliesseStrom?.();
    kontext.schliesseStrom = null;
    element("inhalt").hidden = true;
    element("navigation").hidden = true;
    element("unbestaetigt").hidden = true;
    ueberschriftDomElement.textContent = titel;
    element("sperrtext").textContent = text;
    setzeRueckwegZumBoard(kontext, mitRueckwegZumBoard);
    element("zur-startseite").hidden = mitRueckwegZumBoard || mitNeuladen;
    element("neuladen").hidden = !mitNeuladen;
    element("sperre").hidden = false;
    if (mitRueckwegZumBoard) {
      kanbanE.boardAnlegen.nenneBoard(kontext.slug, kontext.titel || kontext.slug, "");
    } else {
      kanbanE.boardAnlegen.nenneKeinBoard();
    }

    ueberschriftDomElement.focus();
  }

  function setzeRueckwegZumBoard(kontext, sichtbar) {
    element("sperre").after(element("zum-board"));
    element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);
    element("zum-board").hidden = !sichtbar;
  }

  function abonniere(kontext) {
    const leseNach = () => liesNach(kontext, { live: true });
    kontext.schliesseStrom = kanbanE.strom.oeffne(kontext.slug, leseNach, () => {}, {
      beiBerichte: leseNach, beiFever: leseNach, beiSpalten: leseNach, beiTitel: leseNach, beiRechten: leseNach, beiZugriffsende: leseNach
    });
  }

  // Die jüngste Lesung gewinnt; eine ältere Antwort, die später eintrifft, wird verworfen.
  async function liesNach(kontext, optionen = {}) {
    const lauf = liesEinmal(kontext, optionen);
    kontext.offeneLesungen.add(lauf);
    await lauf;
    kontext.offeneLesungen.delete(lauf);
    while (kontext.offeneLesungen.size > 0) await Promise.all([...kontext.offeneLesungen]);
  }

  async function liesEinmal(kontext, optionen) {
    if (!gilt(kontext)) return;

    kontext.lesung += 1;
    const kennung = kontext.lesung;
    const meldeLive = optionen.live && kontext.stand !== null && !kontext.sendet;
    // Der Fever-Abschnitt liest zugleich nach; „Einstellungen aktualisiert.“ gilt erst, wenn auch er übernommen hat.
    const [boardAntwort, standAntwort, feverGelesen] = await Promise.all([boardTitel.lies(kontext.slug), liesStand(kontext.slug), kanbanE.boardFever.liesNach()]);
    if (!gilt(kontext) || kennung !== kontext.lesung) return;

    const zuStand = [boardAntwort.status, standAntwort.status].some(status => status === 401 || status === 404) || (boardAntwort.status === 200 && boardAntwort.inhalt.recht !== "administrator");
    if (zuStand) {
      pruefeStand(kontext, boardAntwort, standAntwort);
      return;
    }

    const lesbar = boardTitel.istBoardstand(boardAntwort, kontext.slug) && istSpaltenliste(boardAntwort.inhalt.spalten) && standAntwort.status === 200 && istBerichtsstand(standAntwort.inhalt);
    if (!lesbar || !feverGelesen) {
      // Ein gescheitertes Lesen nach einem Weckruf lässt nie die Erfolgsmeldung eines früheren Lesens stehen: die Anzeige kann veraltet sein.
      if (optionen.live && !kontext.sendet) {
        kontext.nichtAktuell = true;
        setzeStatus(TEXTE.nichtAktuell);
      }

      return;
    }

    uebernimm(kontext, standAntwort.inhalt, boardAntwort.inhalt.spalten, kontext.verwirftEntwuerfe ? KEINE_ENTWUERFE : findeEntwuerfe(kontext));
    if (meldeLive) {
      kontext.nichtAktuell = false;
      setzeStatus(TEXTE.live);
    } else if (kontext.nichtAktuell && !kontext.sendet) {
      kontext.nichtAktuell = false;
      setzeStatus("");
    }
  }

  // Ein Feld, in dem der Mensch etwas anderes stehen hat als den zuletzt gezeigten Stand, trägt einen Entwurf.
  function findeEntwuerfe(kontext) {
    return { datum: datumDomElement.value !== kontext.angezeigtesDatum, auswahl: spalteDomElement.value !== kontext.angezeigteAuswahl && spalteDomElement.options.length > 0 };
  }

  // Übernimmt den vom Server bestätigten Stand und die Spalten. Ein Feld mit Entwurf, den die Aufrufer behalten wollen, bleibt stehen; jedes andere Feld folgt dem Stand.
  function uebernimm(kontext, stand, spalten, behalte) {
    const gewaehlt = spalteDomElement.value;
    kontext.uebernommen += 1;
    kontext.stand = { rechnenAb: stand.rechnenAb, spalteId: stand.erledigtHeisst.spalteId, name: stand.erledigtHeisst.name, gesetzt: stand.erledigtHeisst.gesetzt };
    kontext.spalten = spalten.map(spalte => ({ id: spalte.id, name: spalte.name, abschluss: spalte.abschluss === true }));
    kontext.angezeigtesDatum = anzeigeform(stand.rechnenAb);
    kanbanE.boardFever.setzeRechnenAb(stand.rechnenAb);
    if (!behalte.datum) datumDomElement.value = kontext.angezeigtesDatum;
    zeichneAuswahl(kontext, behalte.auswahl ? gewaehlt : null);
    zeichneZustand(kontext);
  }

  // Die Auswahl: zuerst „Abschlussspalte folgen (derzeit: …)“, dann alle Spalten in der Reihenfolge des Boards. Namen nur als Text.
  function zeichneAuswahl(kontext, entwurf) {
    const abschluss = kontext.spalten.find(spalte => spalte.abschluss) ?? kontext.spalten[kontext.spalten.length - 1];
    const optionen = [baueOption(FOLGT_DER_ABSCHLUSSSPALTE, "Abschlussspalte folgen (derzeit: " + abschluss.name + ")"),
      ...kontext.spalten.map(spalte => baueOption(String(spalte.id), spalte.name))];
    spalteDomElement.replaceChildren(...optionen);
    kontext.angezeigteAuswahl = kontext.stand.gesetzt ? String(kontext.stand.spalteId) : FOLGT_DER_ABSCHLUSSSPALTE;
    const entwurfGibtEs = entwurf !== null && optionen.some(option => option.value === entwurf);
    spalteDomElement.value = entwurfGibtEs ? entwurf : kontext.angezeigteAuswahl;
    if (entwurf !== null && !entwurfGibtEs) {
      element("spalte-fehler").textContent = TEXTE.spalteWeg;
      spalteDomElement.setAttribute("aria-invalid", "true");
    }
  }

  function baueOption(wert, text) {
    const option = document.createElement("option");
    option.value = wert;
    option.textContent = text;
    return option;
  }

  // „Speichern“ ist ohne Änderung, „Zurücksetzen“ ohne Wert aria-disabled (nicht disabled: der Fokus bleibt auf dem Knopf).
  function zeichneZustand(kontext) {
    setzeKnopfZustand(element("datum-senden"), datumDomElement.value === kontext.angezeigtesDatum);
    setzeKnopfZustand(element("datum-zurueck"), kontext.stand.rechnenAb === null);
    setzeKnopfZustand(element("spalte-senden"), spalteDomElement.value === kontext.angezeigteAuswahl);
    setzeKnopfZustand(element("spalte-zurueck"), !kontext.stand.gesetzt);
    zeigeZukunftshinweis();
  }

  function setzeKnopfZustand(knopf, ohneWirkung) {
    if (ohneWirkung) knopf.setAttribute("aria-disabled", "true");
    else knopf.removeAttribute("aria-disabled");
  }

  function istGesperrt(knopf) {
    return knopf.getAttribute("aria-disabled") === "true";
  }

  // ---- Datum: TT.MM.JJJJ im Feld, JJJJ-MM-TT auf dem Weg. Dieselbe Regel wie der Server (nur ASCII-Ziffern, echter Kalendertag, 01.01.2000 bis 31.12.2100).

  function anzeigeform(iso) {
    if (iso === null) return "";

    const [jahr, monat, tag] = iso.split("-");
    return tag + "." + monat + "." + jahr;
  }

  // Ergebnis: { iso } für einen gültigen Tag, { fehler } sonst.
  function pruefeDatum(eingabe) {
    if (!DATUMSFORM.test(eingabe)) return { fehler: TEXTE.datumFormat };

    const tag = Number(eingabe.slice(0, 2));
    const monat = Number(eingabe.slice(3, 5));
    const jahr = Number(eingabe.slice(6, 10));
    const zeitpunkt = new Date(Date.UTC(jahr, monat - 1, tag));
    // Bei einem Schaltjahr-Fehler oder 31. April rutscht Date in den Folgemonat: dann ist es kein Kalendertag.
    const istKalendertag = zeitpunkt.getUTCFullYear() === jahr && zeitpunkt.getUTCMonth() === monat - 1 && zeitpunkt.getUTCDate() === tag;
    if (!istKalendertag) return { fehler: TEXTE.datumFormat };

    if (zeitpunkt.getTime() < FRUEHESTENS || zeitpunkt.getTime() > SPAETESTENS) return { fehler: TEXTE.datumBereich };

    return { iso: eingabe.slice(6, 10) + "-" + eingabe.slice(3, 5) + "-" + eingabe.slice(0, 2) };
  }

  // Liegt der Tag nach heute (Ortszeit des Browsers), zeigen die Berichte vorher keine Tage.
  function zeigeZukunftshinweis() {
    const hinweis = element("datum-zukunft");
    const pruefung = DATUMSFORM.test(datumDomElement.value) ? pruefeDatum(datumDomElement.value) : { fehler: "" };
    const heute = new Date();
    const heuteTag = Date.UTC(heute.getFullYear(), heute.getMonth(), heute.getDate());
    const iso = pruefung.iso;
    const istZukunft = iso !== undefined && Date.UTC(Number(iso.slice(0, 4)), Number(iso.slice(5, 7)) - 1, Number(iso.slice(8, 10))) > heuteTag;
    hinweis.textContent = istZukunft ? "Vor dem " + datumDomElement.value + " zeigen die Berichte keine Tage." : "";
  }

  datumDomElement.addEventListener("input", () => {
    if (ansicht?.stand) zeichneZustand(ansicht);
  });
  spalteDomElement.addEventListener("change", () => {
    if (ansicht?.stand) zeichneZustand(ansicht);
  });

  // ---- Senden: beide Gruppen sind während des Sendens gesperrt, Eingaben und Fokus bleiben; „Zurücksetzen“ sendet direkt.

  rechnenFormularDomElement.addEventListener("submit", ereignis => {
    ereignis.preventDefault();
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.sendet || kontext.stand === null || istGesperrt(element("datum-senden"))) return;

    sendeDatum(kontext, datumDomElement.value.trim());
  });
  element("datum-senden").addEventListener("click", ereignis => {
    if (istGesperrt(element("datum-senden"))) ereignis.preventDefault();
  });
  element("datum-zurueck").addEventListener("click", () => {
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.sendet || kontext.stand === null || istGesperrt(element("datum-zurueck"))) return;

    sendeDatum(kontext, "", true);
  });

  async function sendeDatum(kontext, eingabe, zurueck = false) {
    leereFeldfehler();
    let rumpf = { datum: null };
    if (eingabe !== "") {
      const pruefung = pruefeDatum(eingabe);
      if (pruefung.iso === undefined) {
        zeigeFeldfehler("datum", datumDomElement, pruefung.fehler);
        return;
      }

      rumpf = { datum: pruefung.iso };
    }

    const antwort = await sende(kontext, zurueck ? "datumZurueck" : "datum", "/rechnen-ab", rumpf);
    if (antwort === null) return;

    if (antwort.status === 200 && istBerichtsstand(antwort.inhalt)) {
      uebernimmAntwort(kontext, antwort.inhalt, "datum");
      if (zurueck) datumDomElement.focus({ preventScroll: true });
      return;
    }

    await behandleFehler(kontext, antwort, "datum", datumDomElement);
  }

  erledigtFormularDomElement.addEventListener("submit", ereignis => {
    ereignis.preventDefault();
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.sendet || kontext.stand === null || istGesperrt(element("spalte-senden"))) return;

    sendeSpalte(kontext, spalteDomElement.value === FOLGT_DER_ABSCHLUSSSPALTE ? null : Number(spalteDomElement.value), false);
  });
  element("spalte-zurueck").addEventListener("click", () => {
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.sendet || kontext.stand === null || istGesperrt(element("spalte-zurueck"))) return;

    sendeSpalte(kontext, null, true);
  });

  async function sendeSpalte(kontext, spalteId, zurueck) {
    leereFeldfehler();
    const antwort = await sende(kontext, zurueck ? "spalteZurueck" : "spalte", "/erledigt-heisst", { spalteId });
    if (antwort === null) return;

    if (antwort.status === 200 && istBerichtsstand(antwort.inhalt)) {
      uebernimmAntwort(kontext, antwort.inhalt, "spalte");
      if (zurueck) spalteDomElement.focus({ preventScroll: true });
      return;
    }

    await behandleFehler(kontext, antwort, "spalte", spalteDomElement);
  }

  // Die bestätigte Antwort nennt den ganzen Stand: das gesendete Feld folgt ihm, auch wenn dort ein anderer Entwurf stand; der Entwurf des anderen Felds bleibt erhalten.
  function uebernimmAntwort(kontext, stand, gesendet) {
    const entwuerfe = findeEntwuerfe(kontext);
    uebernimm(kontext, stand, kontext.spalten, { datum: gesendet !== "datum" && entwuerfe.datum, auswahl: gesendet !== "spalte" && entwuerfe.auswahl });
    liesNach(kontext);
  }

  async function behandleFehler(kontext, antwort, feld, eingabeDomElement) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const code = antwort.inhalt?.fehler;
    if (antwort.status === 403 && code === "recht.fehlt") {
      zeigeSperre(kontext, "Kein Recht", TEXTE.keinRecht, true);
      return;
    }

    if (antwort.status === 404 && code === "board.nicht-gefunden") {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return;
    }

    if (antwort.status === 400 && code === "berichtsbasis.datum-ungueltig") {
      zeigeFeldfehler("datum", datumDomElement, TEXTE.datumBereich);
      return;
    }

    const spalteFehlt = (antwort.status === 404 && code === "spalte.nicht-gefunden") || (antwort.status === 400 && code === "berichtsbasis.spalte-ungueltig");
    if (spalteFehlt) {
      await liesNach(kontext);
      if (!gilt(kontext)) return;

      spalteDomElement.value = kontext.angezeigteAuswahl;
      zeichneZustand(kontext);
      zeigeFeldfehler("spalte", spalteDomElement, TEXTE.spalteWeg);
      return;
    }

    if (antwort.status === 0) {
      element("unbestaetigt-text").textContent = TEXTE.unbestaetigt;
      element("unbestaetigt").hidden = false;
      element("unbestaetigt").focus();
      return;
    }

    element("fehler").textContent = TEXTE.allgemein;
    element("fehler").focus();
    eingabeDomElement.setAttribute("data-fehler", feld);
  }

  element("neuer-stand").addEventListener("click", async () => {
    const kontext = ansicht;
    if (!kontext || !gilt(kontext)) return;

    // Erst der vom Server gelesene Stand ersetzt die Eingaben und nimmt die Warnung weg; scheitert das Lesen, bleibt beides stehen.
    const vorher = kontext.uebernommen;
    kontext.verwirftEntwuerfe = true;
    const [, feverGelesen] = await Promise.all([liesNach(kontext), kanbanE.boardFever.ladeNeu()]);
    kontext.verwirftEntwuerfe = false;
    if (!gilt(kontext) || kontext.uebernommen === vorher || !feverGelesen || kanbanE.boardFever.istUnbestaetigt()) return;

    element("unbestaetigt").hidden = true;
    ueberschriftDomElement.focus();
  });

  async function sende(kontext, art, pfad, rumpf) {
    if (kontext.sendet) return null;

    element("fehler").textContent = "";
    // Die Warnung gehört beiden Abschnitten: ein Speichern hier nimmt sie nicht weg, solange der Fever-Abschnitt gesperrt ist und nur „Neuen Stand laden“ ihn freigibt.
    if (!kanbanE.boardFever.istUnbestaetigt()) element("unbestaetigt").hidden = true;
    kontext.sendet = art;
    setzeSendesperre(true);
    setzeStatus(TEXTE[art]);
    const optionen = { method: "PUT", headers: { "Content-Type": "application/json", Accept: "application/json" }, body: JSON.stringify(rumpf) };
    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(kontext.slug) + pfad, optionen);
    if (!gilt(kontext)) return null;

    kontext.sendet = null;
    setzeSendesperre(false);
    setzeStatus("");
    return antwort;
  }

  function setzeSendesperre(sperren) {
    kanbanE.maskenbausteine.sperreBeimSenden(rechnenFormularDomElement, sperren);
    kanbanE.maskenbausteine.sperreBeimSenden(erledigtFormularDomElement, sperren);
    if (!sperren && ansicht?.stand) zeichneZustand(ansicht);
  }

  function zeigeFeldfehler(feld, eingabeDomElement, text) {
    element(feld + "-fehler").textContent = text;
    eingabeDomElement.setAttribute("aria-invalid", "true");
    eingabeDomElement.focus();
  }

  function leereFeldfehler() {
    for (const feld of ["datum", "spalte"]) element(feld + "-fehler").textContent = "";
    for (const eingabe of [datumDomElement, spalteDomElement]) {
      eingabe.removeAttribute("aria-invalid");
      eingabe.removeAttribute("data-fehler");
    }
  }

  function setzeStatus(text) {
    element("status").textContent = text;
  }

  element("neuladen").addEventListener("click", () => {
    if (ansicht) zeige();
  });

  kanbanE.boardBerichte = { istRoute, zeige, verwirf, pruefeDatum, anzeigeform };
  window.kanbanE.sitzungsende.registriere("boardBerichte", verwirf);
}());
