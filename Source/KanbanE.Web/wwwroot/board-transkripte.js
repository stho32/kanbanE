(function () {
  "use strict";

  // Einrichten · Transkripte (I0082, R00135 F0100, Artboard D0008 #transkripte): die Wahl „an · aus · Vorgabe“ der Transkripterfassung dieses Boards. Eine Wahl sendet genau einmal
  // („an“ und „aus“ per PUT, „Vorgabe“ per DELETE); bis zur Antwort bleibt der bestätigte Stand stehen und die ganze Gruppe ist gesperrt. Jede Lesung (Öffnen, Fensterfokus, Weckruf) ersetzt
  // den Stand; die jüngste Lesung gewinnt. Wörter und Zahlen aus der Antwort stehen nur als Text im DOM.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const boardTitel = kanbanE.boardTitel;
  const routenmuster = /^#\/board\/([^/]+)\/transkripte$/;
  const element = id => document.getElementById("btr-" + id);
  const ueberschriftDomElement = element("ueberschrift");
  const formularDomElement = element("formular");
  const radioDomElemente = Array.from(formularDomElement.querySelectorAll("input[name=btr-wahl]"));
  const WAHLEN = ["an", "aus", "vorgabe"];
  const TEXTE = {
    laedt: "Einstellung wird geladen …",
    live: "Einstellung aktualisiert.",
    nichtAktuell: "Die Einstellung konnte nicht neu geladen werden. Die Anzeige ist möglicherweise nicht aktuell.",
    keinRecht: "Du hast kein Recht, die Transkripterfassung für dieses Board einzurichten.",
    boardWeg: "Unter dieser Adresse gibt es kein Board, das du sehen kannst.",
    ladefehler: "Die Einstellung konnte nicht geladen werden.",
    abgelehnt: "Die Einstellung konnte nicht gespeichert werden. Wähle erneut.",
    unbestaetigt: "Keine Bestätigung erhalten. Die Einstellung kann trotzdem gespeichert worden sein."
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
    ansicht = { slug: liesSlug(treffer[1]), hash: window.location.hash, stand: null, sendet: null, lesung: 0, nichtAktuell: false, unbestaetigt: false, schliesseStrom: null };
    seite.zeigeNur(["board-transkripte"]);
    seite.setzeZustand("angemeldet");
    seite.setzeTitel("Transkripte");
    kanbanE.boardAnlegen.nenneKeinBoard();
    document.getElementById("board-transkripte").hidden = false;
    ueberschriftDomElement.textContent = "Transkripte";
    ueberschriftDomElement.focus();
    lade(ansicht);
  }

  function verwirf() {
    // Der Verweis „Zum Board“ trägt den Slug; beim Sitzungsende verliert er ihn (jede Anzeige setzt ihn neu).
    element("zum-board").removeAttribute("href");
    ansicht?.schliesseStrom?.();
    // Wer die Seite verlässt, nimmt keine Sperre mit — weder die des laufenden Sendens (die späte Antwort gehört der alten Ansicht und hebt sie nie auf) noch die nach ausgebliebener
    // Bestätigung: das Formular wird weiterverwendet und kommt frei zurück.
    setzeSendesperre(false);
    ansicht = null;
    document.getElementById("board-transkripte").hidden = true;
    for (const bereich of ["navigation", "inhalt", "sperre", "zum-board", "zur-auswahl", "ladefehler", "laedt", "unbestaetigt"]) element(bereich).hidden = true;
    setzeStatus("");
    element("fehler").textContent = "";
    for (const radioDomElement of radioDomElemente) radioDomElement.checked = false;
  }

  async function lade(kontext) {
    element("ladefehler").hidden = true;
    element("laedt").hidden = false;
    const [boardAntwort, standAntwort] = await Promise.all([boardTitel.lies(kontext.slug), liesStand(kontext.slug)]);
    if (!gilt(kontext)) return;

    element("laedt").hidden = true;
    if (!pruefeStand(kontext, boardAntwort, standAntwort)) return;

    kontext.titel = boardAntwort.inhalt.titel;
    boardTitel.zeigeEinrichtenNavigation(element("navigation"), kontext.slug, "transkripte");
    kanbanE.boardAnlegen.nenneBoard(kontext.slug, boardAntwort.inhalt.titel, "administrator");
    seite.setzeTitel("Transkripte – " + boardAntwort.inhalt.titel);
    uebernimm(kontext, standAntwort.inhalt);
    element("inhalt").hidden = false;
    abonniere(kontext);
  }

  function liesStand(slug) {
    return seite.frage("/api/boards/" + encodeURIComponent(slug) + "/transkripte", { cache: "no-store" });
  }

  function istStand(inhalt) {
    return typeof inhalt?.erfassen === "boolean" && typeof inhalt?.vorgabe === "boolean" && (inhalt?.quelle === "board" || inhalt?.quelle === "vorgabe");
  }

  // 401, 404 und der Verlust des Rechts führen in den zugehörigen Zustand; ein nicht lesbarer Stand ist ein Ladefehler mit „Erneut laden“.
  function pruefeStand(kontext, boardAntwort, standAntwort) {
    if (boardAntwort.status === 401 || standAntwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return false;
    }

    if (boardAntwort.status === 404 || standAntwort.status === 404) {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return false;
    }

    if (!boardTitel.istBoardstand(boardAntwort, kontext.slug) || standAntwort.status !== 200 || !istStand(standAntwort.inhalt)) {
      zeigeLadefehler(kontext);
      return false;
    }

    if (boardAntwort.inhalt.recht !== "administrator") {
      zeigeSperre(kontext, "Kein Recht", TEXTE.keinRecht, true);
      return false;
    }

    return true;
  }

  function zeigeLadefehler(kontext) {
    kontext.schliesseStrom?.();
    kontext.schliesseStrom = null;
    element("inhalt").hidden = true;
    element("navigation").hidden = true;
    element("ladefehler").hidden = false;
    ueberschriftDomElement.focus();
  }

  function zeigeSperre(kontext, titel, text, mitRueckwegZumBoard) {
    kontext.schliesseStrom?.();
    kontext.schliesseStrom = null;
    element("inhalt").hidden = true;
    element("navigation").hidden = true;
    element("ladefehler").hidden = true;
    ueberschriftDomElement.textContent = titel;
    element("sperrtext").textContent = text;
    element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);
    element("zum-board").hidden = !mitRueckwegZumBoard;
    element("zur-auswahl").hidden = mitRueckwegZumBoard;
    element("sperre").hidden = false;
    if (mitRueckwegZumBoard) {
      kanbanE.boardAnlegen.nenneBoard(kontext.slug, kontext.titel || kontext.slug, "");
    } else {
      kanbanE.boardAnlegen.nenneKeinBoard();
    }

    ueberschriftDomElement.focus();
  }

  function abonniere(kontext) {
    const leseNach = () => liesNach(kontext, { live: true });
    kontext.schliesseStrom = kanbanE.strom.oeffne(kontext.slug, leseNach, () => {}, {
      beiTranskripten: leseNach, beiTitel: leseNach, beiRechten: leseNach, beiZugriffsende: leseNach
    });
  }

  // Die jüngste Lesung gewinnt; eine ältere Antwort, die später eintrifft, wird verworfen. Der Fensterfokus liest ebenfalls nach: ein Wechsel der Vorgabe weckt kein Board.
  async function liesNach(kontext, optionen = {}) {
    if (!gilt(kontext) || kontext.unbestaetigt) return;

    kontext.lesung += 1;
    const kennung = kontext.lesung;
    const [boardAntwort, standAntwort] = await Promise.all([boardTitel.lies(kontext.slug), liesStand(kontext.slug)]);
    if (!gilt(kontext) || kennung !== kontext.lesung) return;

    const zuStand = [boardAntwort.status, standAntwort.status].some(status => status === 401 || status === 404) || (boardAntwort.status === 200 && boardAntwort.inhalt.recht !== "administrator");
    if (zuStand) {
      pruefeStand(kontext, boardAntwort, standAntwort);
      return;
    }

    const lesbar = boardTitel.istBoardstand(boardAntwort, kontext.slug) && standAntwort.status === 200 && istStand(standAntwort.inhalt);
    if (!lesbar) {
      // Ein gescheitertes Lesen nach einem Weckruf lässt nie die Erfolgsmeldung eines früheren Lesens stehen: die Anzeige kann veraltet sein.
      if (optionen.live && !kontext.sendet) {
        kontext.nichtAktuell = true;
        setzeStatus(TEXTE.nichtAktuell);
      }

      return;
    }

    // Eine Lesung, die während des Sendens oder bei ungewissem Ausgang eintrifft, gehört nicht mehr zum Stand der Anzeige: die Antwort bzw. „Neuen Stand laden“ entscheidet.
    if (kontext.sendet || kontext.unbestaetigt) return;

    const vorher = kontext.stand;
    uebernimm(kontext, standAntwort.inhalt);
    const geaendert = vorher !== null && (vorher.erfassen !== kontext.stand.erfassen || vorher.quelle !== kontext.stand.quelle || vorher.vorgabe !== kontext.stand.vorgabe);
    if (vorher !== null && vorher.vorgabe !== kontext.stand.vorgabe) {
      kontext.nichtAktuell = false;
      setzeStatus("Die Vorgabe wurde geändert: derzeit " + wort(kontext.stand.vorgabe) + ".");
    } else if (optionen.live && geaendert) {
      kontext.nichtAktuell = false;
      setzeStatus(TEXTE.live);
    } else if (kontext.nichtAktuell) {
      kontext.nichtAktuell = false;
      setzeStatus("");
    }
  }

  function wort(erfassen) {
    return erfassen ? "an" : "aus";
  }

  function wahlVon(stand) {
    return stand.quelle === "vorgabe" ? "vorgabe" : wort(stand.erfassen);
  }

  // Übernimmt den vom Server bestätigten Stand: genau eine Option ist gewählt, die Quelle steht als Text darunter, die Vorgabe in der Beschriftung.
  function uebernimm(kontext, stand) {
    kontext.stand = { erfassen: stand.erfassen, quelle: stand.quelle, vorgabe: stand.vorgabe };
    const gewaehlt = wahlVon(kontext.stand);
    for (const radioDomElement of radioDomElemente) radioDomElement.checked = radioDomElement.value === gewaehlt;
    element("vorgabe-text").textContent = "Vorgabe (derzeit " + wort(kontext.stand.vorgabe) + ")";
    element("folgt").hidden = kontext.stand.quelle !== "vorgabe";
    element("eigen").hidden = kontext.stand.quelle === "vorgabe";
  }

  // ---- Senden: eine Wahl, ein Aufruf; der bestätigte Stand bleibt bis zur Antwort stehen.

  formularDomElement.addEventListener("change", ereignis => {
    const kontext = ansicht;
    const ziel = ereignis.target;
    if (!kontext || !gilt(kontext) || kontext.stand === null || !WAHLEN.includes(ziel.value)) return;

    const bestaetigt = wahlVon(kontext.stand);
    // Die Anzeige folgt erst der Antwort: die angeklickte Option wird sofort wieder auf den bestätigten Stand gestellt.
    for (const radioDomElement of radioDomElemente) radioDomElement.checked = radioDomElement.value === bestaetigt;
    if (kontext.sendet || kontext.unbestaetigt || ziel.value === bestaetigt) return;

    sendeWahl(kontext, ziel.value);
  });
  formularDomElement.addEventListener("submit", ereignis => ereignis.preventDefault());

  async function sendeWahl(kontext, wahl) {
    const antwort = await sende(kontext, wahl);
    if (antwort === null) return;

    if (antwort.status === 200 && istStand(antwort.inhalt)) {
      const vorgabeVorher = kontext.stand.vorgabe;
      kontext.lesung += 1;
      uebernimm(kontext, antwort.inhalt);
      if (vorgabeVorher !== kontext.stand.vorgabe) setzeStatus("Die Vorgabe wurde geändert: derzeit " + wort(kontext.stand.vorgabe) + ".");
      radioDomElemente.find(radioDomElement => radioDomElement.checked)?.focus({ preventScroll: true });
      return;
    }

    behandleFehler(kontext, antwort);
  }

  function behandleFehler(kontext, antwort) {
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

    if (antwort.status === 0) {
      // Der Ausgang ist ungewiss: kein zweites Senden, nur „Neuen Stand laden“ gibt die Gruppe wieder frei. Die Auswahl ist gesperrt, der Ausweg bekommt den Fokus, und Tab
      // bleibt frei (WCAG 2.1.2): die Sperre ist keine Tastaturfalle. Der Absatz meldet sich als Warnung, der Fokus gehört dem Knopf.
      kontext.unbestaetigt = true;
      setzeSendesperre(true, true);
      element("unbestaetigt-text").textContent = TEXTE.unbestaetigt;
      element("unbestaetigt").hidden = false;
      element("neuer-stand").focus();
      return;
    }

    element("fehler").textContent = TEXTE.abgelehnt;
    element("fehler").focus();
    radioDomElemente.find(radioDomElement => radioDomElement.checked)?.focus({ preventScroll: true });
  }

  element("neuer-stand").addEventListener("click", async () => {
    const kontext = ansicht;
    if (!kontext || !gilt(kontext)) return;

    // Erst der vom Server gelesene Stand nimmt die Warnung weg; scheitert das Lesen, bleiben Warnung und Sperre stehen.
    kontext.lesung += 1;
    const kennung = kontext.lesung;
    const [boardAntwort, standAntwort] = await Promise.all([boardTitel.lies(kontext.slug), liesStand(kontext.slug)]);
    if (!gilt(kontext) || kennung !== kontext.lesung) return;

    if (boardAntwort.status !== 200 || standAntwort.status !== 200 || !istStand(standAntwort.inhalt)) {
      pruefeStand(kontext, boardAntwort, standAntwort);
      return;
    }

    if (boardAntwort.inhalt.recht !== "administrator") {
      pruefeStand(kontext, boardAntwort, standAntwort);
      return;
    }

    uebernimm(kontext, standAntwort.inhalt);
    kontext.unbestaetigt = false;
    setzeSendesperre(false);
    element("unbestaetigt").hidden = true;
    radioDomElemente.find(radioDomElement => radioDomElement.checked)?.focus({ preventScroll: true });
  });

  async function sende(kontext, wahl) {
    element("fehler").textContent = "";
    kontext.sendet = wahl;
    setzeSendesperre(true);
    setzeStatus("„" + (wahl === "vorgabe" ? "Vorgabe" : wahl) + "“ wird gespeichert …");
    const optionen = wahl === "vorgabe"
      ? { method: "DELETE", headers: { Accept: "application/json" } }
      : { method: "PUT", headers: { "Content-Type": "application/json", Accept: "application/json" }, body: JSON.stringify({ erfassen: wahl === "an" }) };
    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(kontext.slug) + "/transkripte", optionen);
    if (!gilt(kontext)) return null;

    kontext.sendet = null;
    setzeSendesperre(false);
    setzeStatus("");
    return antwort;
  }

  function setzeSendesperre(sperren, tabVerlaesstErlaubt = false) {
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, sperren, tabVerlaesstErlaubt);
  }

  function setzeStatus(text) {
    element("status").textContent = text;
  }

  element("neu-laden").addEventListener("click", () => {
    if (ansicht) zeige();
  });

  // Rückkehr zum Fenster: ein Wechsel der Vorgabe weckt kein Board, die Seite liest deshalb beim Fokus nach.
  window.addEventListener("focus", () => {
    if (ansicht) liesNach(ansicht);
  });
  document.addEventListener("visibilitychange", () => {
    if (!document.hidden && ansicht) liesNach(ansicht);
  });

  kanbanE.boardTranskripte = { istRoute, zeige, verwirf };
  window.kanbanE.sitzungsende.registriere("boardTranskripte", verwirf);
}());
