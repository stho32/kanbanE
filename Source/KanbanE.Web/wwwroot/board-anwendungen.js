(function () {
  "use strict";

  // Einrichten · Anwendungen (I0078, R00132 F0091, Artboard D0008 #anwendungen): die Anwendungen des Registers als Kreuzkästchen, ein Haken bindet das Board, kein Haken löst die Bindung.
  // Kürzel und Namen stehen nur als Text im DOM. Der Stand des Servers gilt erst nach der bestätigten Antwort; jede Antwort und jeder Weckruf lesen nach, die jüngste Lesung gewinnt;
  // eine unbestätigte Eingabe bleibt stehen, bis der Mensch den Stand neu lädt.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const boardTitel = kanbanE.boardTitel;
  const routenmuster = /^#\/board\/([^/]+)\/anwendungen$/;
  const element = id => document.getElementById("ba-" + id);
  const ueberschriftDomElement = element("ueberschrift");
  const listeDomElement = element("liste");

  const TEXTE = {
    laedt: "Anwendungen werden geladen …",
    sendet: "Bindung wird gespeichert …",
    live: "Anwendungen aktualisiert.",
    keinRecht: "Du darfst die Anwendungen dieses Boards nicht ändern.",
    keinRechtMehr: "Du darfst die Anwendungen dieses Boards nicht mehr ändern.",
    boardWeg: "Das Board ist nicht verfügbar.",
    ladefehler: "Die Anwendungen konnten nicht geladen werden.",
    anwendungWeg: "Die Anwendung gibt es unter diesem Kürzel nicht mehr. Die Liste wurde aktualisiert.",
    ausgetauscht: "Unter diesem Kürzel steht jetzt eine andere Anwendung. Die Liste wurde aktualisiert.",
    unbestaetigt: "Keine Bestätigung erhalten. Die Bindung kann trotzdem gespeichert worden sein.",
    allgemein: "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut."
  };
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
    ansicht = { slug: liesSlug(treffer[1]), hash: window.location.hash, titel: "", register: null, gebunden: null, sendet: null, lesung: 0, offeneLesungen: new Set(), uebernommen: 0,
      verwirftEntwuerfe: false, hatEntwurf: false, schliesseStrom: null };
    seite.zeigeNur(["board-anwendungen"]);
    seite.setzeZustand("angemeldet");
    seite.setzeTitel("Anwendungen");
    kanbanE.boardAnlegen.nenneKeinBoard();
    document.getElementById("board-anwendungen").hidden = false;
    ueberschriftDomElement.textContent = "Anwendungen";
    ueberschriftDomElement.focus();
    lade(ansicht);
  }

  function verwirf() {
    // Der Verweis „Zum Board“ trägt den Slug; beim Sitzungsende verliert er ihn (jede Anzeige setzt ihn neu).
    element("zum-board").removeAttribute("href");
    ansicht?.schliesseStrom?.();
    // Wer die Seite während des Sendens verlässt, nimmt die Sperre nicht mit: die späte Antwort gehört der alten Ansicht und hebt sie nie auf (sende gibt dann null zurück).
    if (ansicht?.sendet) setzeSendesperre(false);
    ansicht = null;
    document.getElementById("board-anwendungen").hidden = true;
    for (const bereich of ["navigation", "inhalt", "sperre", "zum-board", "zur-startseite", "neuladen", "unbestaetigt", "leer"]) element(bereich).hidden = true;
    setzeStatus("");
    element("fehler").textContent = "";
    listeDomElement.replaceChildren();
  }

  async function lade(kontext) {
    setzeStatus(TEXTE.laedt);
    const [boardAntwort, registerAntwort] = await Promise.all([boardTitel.lies(kontext.slug), liesRegister()]);
    if (!gilt(kontext)) return;

    setzeStatus("");
    if (!pruefeStand(kontext, boardAntwort, registerAntwort)) return;

    kontext.titel = boardAntwort.inhalt.titel;
    boardTitel.zeigeEinrichtenNavigation(element("navigation"), kontext.slug, "anwendungen");
    kanbanE.boardAnlegen.nenneBoard(kontext.slug, boardAntwort.inhalt.titel, "administrator");
    seite.setzeTitel("Anwendungen – " + boardAntwort.inhalt.titel);
    uebernimm(kontext, registerAntwort.inhalt.anwendungen, boardAntwort.inhalt.anwendungen, false);
    element("inhalt").hidden = false;
    setzeRueckwegZumBoard(kontext, true);
    abonniere(kontext);
  }

  function liesRegister() {
    return seite.frage("/api/anwendungen", { cache: "no-store" });
  }

  function istEintrag(eintrag) {
    return typeof eintrag?.kuerzel === "string" && typeof eintrag?.name === "string";
  }

  function istListe(liste) {
    return Array.isArray(liste) && liste.every(istEintrag);
  }

  function istLesbar(kontext, boardAntwort, registerAntwort) {
    return boardTitel.istBoardstand(boardAntwort, kontext.slug) && istListe(boardAntwort.inhalt.anwendungen) && registerAntwort.status === 200 && istListe(registerAntwort.inhalt?.anwendungen);
  }

  // 401, 404 und der Verlust des Rechts führen in den zugehörigen Fehlerzustand; ein nicht lesbarer Stand ist ein Ladefehler mit „Erneut laden“.
  function pruefeStand(kontext, boardAntwort, registerAntwort) {
    if (boardAntwort.status === 401 || registerAntwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return false;
    }

    if (boardAntwort.status === 404) {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return false;
    }

    if (!istLesbar(kontext, boardAntwort, registerAntwort)) {
      zeigeSperre(kontext, "Anwendungen", TEXTE.ladefehler, false, true);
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
      beiAnwendungen: leseNach, beiSpalten: leseNach, beiTitel: leseNach, beiRechten: leseNach, beiZugriffsende: leseNach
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
    const meldeLive = optionen.live && kontext.gebunden !== null && !kontext.sendet;
    const [boardAntwort, registerAntwort] = await Promise.all([boardTitel.lies(kontext.slug), liesRegister()]);
    if (!gilt(kontext) || kennung !== kontext.lesung) return;

    const zuStand = [boardAntwort.status, registerAntwort.status].some(status => status === 401 || status === 404) || (boardAntwort.status === 200 && boardAntwort.inhalt.recht !== "administrator");
    if (zuStand) {
      pruefeStand(kontext, boardAntwort, registerAntwort);
      return;
    }

    if (!istLesbar(kontext, boardAntwort, registerAntwort)) return;

    uebernimm(kontext, registerAntwort.inhalt.anwendungen, boardAntwort.inhalt.anwendungen, kontext.hatEntwurf && !kontext.verwirftEntwuerfe);
    if (meldeLive) setzeStatus(TEXTE.live);
  }

  // Je Zeile merkt sich die Seite den Stand der Anwendung, den das Register nannte; er geht beim Binden und Lösen mit (If-Match), damit der Haken nie eine andere Anwendung meint als die gezeigte.
  // Übernimmt den vom Server bestätigten Stand. Mit unbestätigtem Entwurf bleibt der Haken stehen, den der Mensch gesetzt hat; sonst folgt jede Zeile dem Stand.
  function uebernimm(kontext, register, gebunden, behalteEntwurf) {
    const entwurf = behalteEntwurf ? new Map([...listeDomElement.querySelectorAll("input")].map(eingabe => [eingabe.value, eingabe.checked])) : new Map();
    kontext.uebernommen += 1;
    kontext.register = register.map(eintrag => ({ kuerzel: eintrag.kuerzel, name: eintrag.name, stand: typeof eintrag.stand === "string" ? eintrag.stand : null }));
    kontext.gebunden = new Set(gebunden.map(eintrag => eintrag.kuerzel));
    zeichneListe(kontext, entwurf);
  }

  // Ein Feld pro Anwendung: <label><input type=checkbox><code>Kürzel</code> <bdi>Name</bdi></label>. Der Fokus bleibt auf dem Kürzel, das ihn hatte; nichts außer textContent.
  function zeichneListe(kontext, entwurf) {
    const fokussiert = document.activeElement instanceof HTMLInputElement && listeDomElement.contains(document.activeElement) ? document.activeElement.value : null;
    const zeilen = kontext.register.map(eintrag => baueZeile(eintrag, entwurf.has(eintrag.kuerzel) ? entwurf.get(eintrag.kuerzel) : kontext.gebunden.has(eintrag.kuerzel)));
    listeDomElement.replaceChildren(...zeilen);
    element("leer").hidden = kontext.register.length > 0;
    element("registerhinweis").hidden = kontext.register.length === 0;
    if (fokussiert !== null) {
      const eingabe = [...listeDomElement.querySelectorAll("input")].find(kandidat => kandidat.value === fokussiert);
      eingabe?.focus({ preventScroll: true });
    }
  }

  function baueZeile(eintrag, gesetzt) {
    const zeile = document.createElement("label");
    zeile.className = "ba-zeile";
    const eingabe = document.createElement("input");
    eingabe.type = "checkbox";
    eingabe.value = eintrag.kuerzel;
    eingabe.checked = gesetzt;
    const kuerzel = document.createElement("code");
    kuerzel.textContent = eintrag.kuerzel;
    const name = document.createElement("bdi");
    name.textContent = eintrag.name;
    zeile.append(eingabe, kuerzel, " ", name);
    return zeile;
  }

  // ---- Senden: ein Haken sendet sofort; während des Sendens ist die ganze Liste gesperrt, Fokus und Eingabe bleiben.

  listeDomElement.addEventListener("change", ereignis => {
    const eingabe = ereignis.target;
    const kontext = ansicht;
    if (!(eingabe instanceof HTMLInputElement) || !kontext || !gilt(kontext) || kontext.gebunden === null) return;

    if (kontext.sendet) {
      eingabe.checked = !eingabe.checked;
      return;
    }

    sendeBindung(kontext, eingabe);
  });

  async function sendeBindung(kontext, eingabe) {
    const kuerzel = eingabe.value;
    const bindet = eingabe.checked;
    const antwort = await sende(kontext, kuerzel, bindet);
    if (antwort === null) return;

    if (bindet && antwort.status === 200 && istListe(antwort.inhalt?.anwendungen)) {
      uebernimmAntwort(kontext, antwort.inhalt.anwendungen.map(eintrag => eintrag.kuerzel));
      return;
    }

    if (!bindet && antwort.status === 204) {
      const rest = [...kontext.gebunden].filter(vorhanden => vorhanden !== kuerzel);
      uebernimmAntwort(kontext, rest);
      return;
    }

    await behandleFehler(kontext, antwort, eingabe);
  }

  // Die bestätigte Antwort nennt den ganzen Stand der Bindungen; die Liste folgt ihm und liest danach den Rest (Register, Namen) nach.
  function uebernimmAntwort(kontext, kuerzel) {
    kontext.hatEntwurf = false;
    kontext.gebunden = new Set(kuerzel);
    zeichneListe(kontext, new Map());
    liesNach(kontext);
  }

  async function behandleFehler(kontext, antwort, eingabe) {
    // Eine abgelehnte Handlung ändert nichts: der Haken kehrt zum Stand des Servers zurück, ehe die Meldung erscheint.
    const setzeZurueck = () => {
      eingabe.checked = kontext.gebunden.has(eingabe.value);
    };
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const code = antwort.inhalt?.fehler;
    if (antwort.status === 403 && code === "recht.fehlt") {
      zeigeSperre(kontext, "Kein Recht", TEXTE.keinRechtMehr, true);
      return;
    }

    if (antwort.status === 404 && code === "board.nicht-gefunden") {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return;
    }

    if (antwort.status === 400 && code === "bindung.anwendung-unbekannt") {
      await meldeVeralteteZeile(kontext, setzeZurueck, TEXTE.anwendungWeg);
      return;
    }

    if (antwort.status === 409 && code === "anwendung.ausgetauscht") {
      await meldeVeralteteZeile(kontext, setzeZurueck, TEXTE.ausgetauscht);
      return;
    }

    if (antwort.status === 0) {
      kontext.hatEntwurf = true;
      element("unbestaetigt-text").textContent = TEXTE.unbestaetigt;
      element("unbestaetigt").hidden = false;
      element("unbestaetigt").focus();
      return;
    }

    setzeZurueck();
    element("fehler").textContent = TEXTE.allgemein;
    element("fehler").focus();
  }

  // Die gezeigte Zeile stimmt nicht mehr mit dem Register überein: nichts wurde gespeichert, der Haken kehrt zurück, die Liste folgt dem Register, dann erst steht die Meldung.
  async function meldeVeralteteZeile(kontext, setzeZurueck, text) {
    setzeZurueck();
    await liesNach(kontext);
    if (!gilt(kontext)) return;

    element("fehler").textContent = text;
    element("fehler").focus();
  }

  element("neuer-stand").addEventListener("click", async () => {
    const kontext = ansicht;
    if (!kontext || !gilt(kontext)) return;

    // Erst der vom Server gelesene Stand ersetzt die Haken und nimmt die Warnung weg; scheitert das Lesen, bleibt beides stehen.
    const vorher = kontext.uebernommen;
    kontext.verwirftEntwuerfe = true;
    await liesNach(kontext);
    kontext.verwirftEntwuerfe = false;
    if (!gilt(kontext) || kontext.uebernommen === vorher) return;

    kontext.hatEntwurf = false;
    element("unbestaetigt").hidden = true;
    ueberschriftDomElement.focus();
  });

  async function sende(kontext, kuerzel, bindet) {
    if (kontext.sendet) return null;

    element("fehler").textContent = "";
    element("unbestaetigt").hidden = true;
    kontext.sendet = kuerzel;
    setzeSendesperre(true);
    setzeStatus(TEXTE.sendet);
    const headers = { Accept: "application/json" };
    const stand = kontext.register.find(eintrag => eintrag.kuerzel === kuerzel)?.stand;
    if (stand) headers["If-Match"] = stand;
    const optionen = { method: bindet ? "PUT" : "DELETE", headers };
    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(kontext.slug) + "/anwendungen/" + encodeURIComponent(kuerzel), optionen);
    if (!gilt(kontext)) return null;

    kontext.sendet = null;
    setzeSendesperre(false);
    setzeStatus("");
    return antwort;
  }

  function setzeSendesperre(sperren) {
    kanbanE.maskenbausteine.sperreBeimSenden(listeDomElement, sperren, true);
  }

  function setzeStatus(text) {
    element("status").textContent = text;
  }

  element("neuladen").addEventListener("click", () => {
    if (ansicht) zeige();
  });

  kanbanE.boardAnwendungen = { istRoute, zeige, verwirf };
  window.kanbanE.sitzungsende.registriere("boardAnwendungen", verwirf);
}());
