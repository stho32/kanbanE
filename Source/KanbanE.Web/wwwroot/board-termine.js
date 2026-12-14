(function () {
  "use strict";

  // Einrichten · Termine (I0079, R00129 F0094, Artboard D0008 #termine): die Termine des Boards — Liste, Anlegen, Ändern, Entfernen mit Rückfrage. Namen stehen nur als Text im DOM,
  // Farben erreichen das Element nur über die Palettennamen (termin-linie.js). Der Stand steht erst nach der Antwort (nichts wird vorab gezeigt); jede Antwort und jeder Weckruf
  // „board.termin-*“ liest den Stand nach, die jüngste Lesung gewinnt. Die Seite kennt keine Grenzen außer der Anzeige: sie zeigt die Abweisungen des Servers.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const boardTitel = kanbanE.boardTitel;
  const linie = kanbanE.terminLinie;
  const routenmuster = /^#\/board\/([^/]+)\/termine$/;
  const HOECHSTZAHL = 20;
  const element = id => document.getElementById("bt-" + id);
  const ueberschriftDomElement = element("ueberschrift");
  const listeDomElement = element("liste");
  const formularDomElement = element("formular");
  const rueckfrageDomElement = element("rueckfrage");

  const TEXTE = {
    laedt: "Termine werden geladen …",
    anlegen: "Termin wird gespeichert …",
    aendern: "Termin wird gespeichert …",
    entfernen: "Termin wird entfernt …",
    live: "Termine wurden in einer anderen Sitzung geändert. Die Liste wird aktualisiert …",
    aktualisiert: "Termine aktualisiert.",
    keinRecht: "Du hast kein Recht, die Termine dieses Boards einzurichten.",
    boardWeg: "Das Board ist nicht verfügbar.",
    leer: "Noch keine Termine.",
    grenze: "Pro Board sind höchstens 20 Termine möglich.",
    terminWeg: "Der Termin wurde bereits entfernt.",
    terminGeaendert: "Der Termin wurde inzwischen geändert. Er wurde nicht entfernt. Prüfe den neuen Stand und entferne ihn bei Bedarf erneut.",
    zuViele: "Termin nicht angelegt. Das Board hat inzwischen 20 Termine.",
    veraltet: "Der Termin wurde inzwischen geändert. Deine Änderung wurde nicht gespeichert. Beim Laden wird dein Entwurf ersetzt.",
    allgemein: "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut.",
    unbestaetigt: "Keine Bestätigung erhalten. Der Termin kann trotzdem gespeichert worden sein.",
    unbestaetigtEntfernen: "Keine Bestätigung erhalten. Der Termin kann trotzdem entfernt worden sein.",
    ladefehler: "Die Termine konnten nicht geladen werden."
  };
  // Fehlercode → [Feld, Text]; ohne Feld steht der Text über den Aktionen des Formulars.
  const FEHLER = new Map([
    ["termin.name-leer", ["name", "Gib einen Namen ein."]],
    ["termin.name-ungueltig", ["name", "Der Name darf keine Zeilenumbrüche und Steuerzeichen enthalten."]],
    ["termin.name-zu-lang", ["name", "Kürze den Namen auf höchstens 100 Zeichen."]],
    ["termin.name-vergeben", ["name", "Diesen Namen gibt es auf diesem Board schon. Wähle einen anderen."]],
    ["termin.datum-ungueltig", ["datum", "Gib ein gültiges Datum zwischen 01.01.2000 und 31.12.2100 ein (TT.MM.JJJJ)."]],
    ["termin.farbe-ungueltig", ["", "Wähle eine Farbe aus der Liste."]],
    ["termin.linie-ungueltig", ["", "Wähle eine Linie aus der Liste."]],
    ["termin.staerke-ungueltig", ["", "Wähle eine Stärke aus der Liste."]],
    ["anfrage.ungueltig", ["", "Die Eingabe war unvollständig. Bitte prüfe sie und versuche es erneut."]]
  ]);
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

  // ---- Datum: gespeichert als Kalendertag „JJJJ-MM-TT“, angezeigt und eingegeben als „TT.MM.JJJJ“; nie über Date geparst.

  function anzeigeDatum(text) {
    const teile = /^(\d{4})-(\d{2})-(\d{2})$/.exec(text);
    return teile ? teile[3] + "." + teile[2] + "." + teile[1] : String(text);
  }

  function eingabeZuDatum(text) {
    const teile = /^(\d{2})\.(\d{2})\.(\d{4})$/.exec(text.trim());
    return teile ? teile[3] + "-" + teile[2] + "-" + teile[1] : text.trim();
  }

  // Heute als Kalendertag in Ortszeit des Browsers; „vergangen“ heißt: der Tag liegt davor (Vergleich als Text, gleiche Länge).
  function heute() {
    const jetzt = new Date();
    const zweistellig = zahl => String(zahl).padStart(2, "0");
    return jetzt.getFullYear() + "-" + zweistellig(jetzt.getMonth() + 1) + "-" + zweistellig(jetzt.getDate());
  }

  function zeige() {
    const treffer = routenmuster.exec(window.location.hash);
    if (!treffer) return;

    verwirf();
    ansicht = { slug: liesSlug(treffer[1]), hash: window.location.hash, termine: null, sendet: null, lesung: 0, offeneLesungen: new Set(), formular: null, fokuswunsch: null,
      schliesseStrom: null, rueckfrage: null };
    seite.zeigeNur(["board-termine"]);
    seite.setzeZustand("angemeldet");
    seite.setzeTitel("Termine");
    kanbanE.boardAnlegen.nenneKeinBoard();
    document.getElementById("board-termine").hidden = false;
    ueberschriftDomElement.textContent = "Termine";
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
    document.getElementById("board-termine").hidden = true;
    for (const name of ["navigation", "inhalt", "sperre", "zum-board", "laedt", "ladefehler"]) element(name).hidden = true;
    listeDomElement.replaceChildren();
    element("anzahl").textContent = "";
    schliesseFormular();
    if (rueckfrageDomElement.open) rueckfrageDomElement.close();
    setzeStatus("");
    element("fehler").textContent = "";
    verbergeMeldung();
  }

  async function lade(kontext) {
    setzeStatus(TEXTE.laedt);
    const [board, liste] = await Promise.all([boardTitel.lies(kontext.slug), seite.frage(listenadresse(kontext))]);
    if (!gilt(kontext)) return;

    setzeStatus("");
    if (!pruefeBoardstand(kontext, board)) return;

    kontext.titel = board.inhalt.titel;
    boardTitel.zeigeEinrichtenNavigation(element("navigation"), kontext.slug, "termine");
    kanbanE.boardAnlegen.nenneBoard(kontext.slug, board.inhalt.titel, "administrator");
    seite.setzeTitel("Termine – " + board.inhalt.titel);
    setzeRueckwegZumBoard(kontext, true);
    if (!istTerminstand(liste)) {
      zeigeLadefehler(kontext);
      return;
    }

    element("ladefehler").hidden = true;
    uebernimm(kontext, liste.inhalt.termine, undefined);
    element("inhalt").hidden = false;
    abonniere(kontext);
  }

  function listenadresse(kontext) {
    return "/api/boards/" + encodeURIComponent(kontext.slug) + "/termine";
  }

  function istTerminstand(antwort) {
    return antwort?.status === 200 && Array.isArray(antwort.inhalt?.termine)
      && antwort.inhalt.termine.every(termin => Number.isInteger(termin?.id) && typeof termin.name === "string" && typeof termin.datum === "string" && Number.isInteger(termin.version));
  }

  // 401, 404 und der Verlust des Rechts führen in den zugehörigen Fehlerzustand.
  function pruefeBoardstand(kontext, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return false;
    }

    if (antwort.status === 404) {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return false;
    }

    if (!boardTitel.istBoardstand(antwort, kontext.slug)) {
      zeigeLadefehler(kontext);
      return false;
    }

    if (antwort.inhalt.recht !== "administrator") {
      zeigeSperre(kontext, "Kein Recht", TEXTE.keinRecht, true);
      return false;
    }

    return true;
  }

  function zeigeLadefehler(kontext) {
    element("inhalt").hidden = true;
    element("ladefehler").hidden = false;
    element("ladefehler-erneut").focus({ preventScroll: true });
    setzeRueckwegZumBoard(kontext, true);
  }

  function zeigeSperre(kontext, titel, text, mitRueckwegZumBoard) {
    kontext.schliesseStrom?.();
    kontext.schliesseStrom = null;
    element("inhalt").hidden = true;
    element("navigation").hidden = true;
    schliesseFormular();
    if (rueckfrageDomElement.open) rueckfrageDomElement.close();
    ueberschriftDomElement.textContent = titel;
    element("sperrtext").textContent = text;
    setzeRueckwegZumBoard(kontext, mitRueckwegZumBoard);
    element("zur-startseite").hidden = mitRueckwegZumBoard;
    element("sperre").hidden = false;
    if (mitRueckwegZumBoard) {
      kanbanE.boardAnlegen.nenneBoard(kontext.slug, kontext.titel || kontext.slug, "");
      element("zum-board").focus();
    } else {
      kanbanE.boardAnlegen.nenneKeinBoard();
      ueberschriftDomElement.focus();
    }
  }

  function setzeRueckwegZumBoard(kontext, sichtbar) {
    element("sperre").after(element("zum-board"));
    element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);
    element("zum-board").hidden = !sichtbar;
  }

  function abonniere(kontext) {
    if (kontext.schliesseStrom) return;

    const leseNach = () => liesNach(kontext, { live: true });
    kontext.schliesseStrom = kanbanE.strom.oeffne(kontext.slug, leseNach, () => {}, {
      beiTermine: leseNach, beiTitel: leseNach, beiRechten: leseNach, beiZugriffsende: leseNach
    });
  }

  // Die jüngste Lesung gewinnt; eine ältere Antwort, die später eintrifft, wird verworfen. Das Ergebnis ist erst fertig, wenn keine Lesung mehr offen ist.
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
    // Der Fokuswunsch überlebt eine jüngere Lesung (etwa den Weckruf auf die eigene Änderung): die erste angewandte Lesung erfüllt ihn.
    if (optionen.fokus) kontext.fokuswunsch = optionen.fokus;
    if (optionen.live && kontext.termine !== null && !kontext.sendet) setzeStatus(TEXTE.live);
    const [board, liste] = await Promise.all([boardTitel.lies(kontext.slug), seite.frage(listenadresse(kontext))]);
    if (!gilt(kontext) || kennung !== kontext.lesung) return;

    if (element("status").textContent === TEXTE.live) setzeStatus("");
    if (board.status === 401 || board.status === 404 || (board.status === 200 && board.inhalt.recht !== "administrator")) {
      pruefeBoardstand(kontext, board);
      return;
    }

    if (liste.status === 401 || liste.status === 404) {
      pruefeBoardstand(kontext, liste);
      return;
    }

    if (!istTerminstand(liste)) return;

    uebernimm(kontext, liste.inhalt.termine, undefined);
  }

  // Übernimmt die Liste; der Entwurf des Formulars und seine Version bleiben (der Server entscheidet beim Speichern).
  function uebernimm(kontext, termine, fokus) {
    kontext.termine = termine.map(termin => ({ id: termin.id, name: termin.name, datum: termin.datum, farbe: termin.farbe, linie: termin.linie, staerke: termin.staerke, version: termin.version }));
    const fokusVorher = fokus ?? kontext.fokuswunsch ?? merkeFokus();
    kontext.fokuswunsch = null;
    zeichne(kontext);
    stelleFokusWieder(fokusVorher);
    pruefeRueckfrage(kontext);
  }

  // Die Rückfrage zum Entfernen gilt dem Stand, den der Mensch sah: ist der Termin inzwischen geändert oder weg, schließt sie und sagt es — entfernt wird nichts (Befund Muss, Datenverlust).
  function pruefeRueckfrage(kontext) {
    const rueckfrage = kontext.rueckfrage;
    if (!rueckfrage) return;

    const aktuell = kontext.termine.find(termin => termin.id === rueckfrage.termin.id);
    if (aktuell?.version === rueckfrage.termin.version) return;

    schliesseRueckfrage(false);
    zeigeMeldung(aktuell ? TEXTE.terminGeaendert : TEXTE.terminWeg).focus();
  }

  function merkeFokus() {
    const aktiv = document.activeElement;
    const zeile = aktiv?.closest?.("#bt-liste [data-id]");
    if (!zeile) return null;

    return { id: zeile.dataset.id, aktion: aktiv.dataset?.aktion ?? "" };
  }

  function stelleFokusWieder(fokus) {
    if (!fokus) return;

    if (fokus.anlegen) {
      zeigeFokusziel(element("anlegen").hidden ? ueberschriftDomElement : element("anlegen"));
      return;
    }

    const zeile = Array.from(listeDomElement.children).find(kandidat => kandidat.dataset.id === fokus.id);
    const ziel = zeile?.querySelector('[data-aktion="' + (fokus.aktion ?? "") + '"]') ?? zeile?.querySelector("[data-bt-name]");
    if (ziel) {
      zeigeFokusziel(ziel);
      return;
    }

    if (document.activeElement === document.body) ueberschriftDomElement.focus();
  }

  function zeigeFokusziel(ziel) {
    ziel.focus({ preventScroll: true });
    ziel.scrollIntoView({ block: "nearest", inline: "nearest" });
  }

  function zeichne(kontext) {
    const anzahl = kontext.termine.length;
    element("anzahl").textContent = "(" + anzahl + ")";
    const istVoll = anzahl >= HOECHSTZAHL;
    const anlegenDomElement = element("anlegen");
    anlegenDomElement.hidden = istVoll || kontext.formular !== null;
    element("grenze").hidden = !istVoll;
    element("grenze").textContent = istVoll ? TEXTE.grenze : "";
    element("leer").hidden = anzahl > 0;
    element("leer").textContent = anzahl > 0 ? "" : TEXTE.leer;
    const tag = heute();
    listeDomElement.replaceChildren(...kontext.termine.map(termin => baueZeile(termin, tag)));
    listeDomElement.hidden = anzahl === 0;
  }

  function baueZeile(termin, tag) {
    const zeile = document.createElement("li");
    zeile.className = "bt-zeile";
    zeile.dataset.id = String(termin.id);
    const daten = document.createElement("div");
    daten.className = "bt-daten";
    const name = document.createElement("bdi");
    name.textContent = termin.name;
    name.id = "bt-zeile-name-" + termin.id;
    name.dataset.btName = "";
    name.tabIndex = -1;
    const datum = document.createElement("time");
    datum.textContent = anzeigeDatum(termin.datum);
    daten.append(name, datum);
    if (termin.datum < tag) {
      const vergangen = document.createElement("small");
      vergangen.className = "bt-vergangen";
      vergangen.textContent = "Vergangen";
      daten.append(vergangen);
    }

    daten.append(baueFarbe(termin), baueMuster(termin));
    zeile.append(daten, baueAktionen(termin, name.id));
    return zeile;
  }

  function baueFarbe(termin) {
    const farbe = document.createElement("span");
    const punkt = document.createElement("i");
    punkt.className = "bt-farbpunkt";
    punkt.setAttribute("aria-hidden", "true");
    linie.setzeLinie(punkt, termin.farbe, termin.linie, termin.staerke);
    farbe.append(punkt, document.createTextNode(" " + (kanbanE.klassen.farbnamen.get(termin.farbe) ?? "")));
    return farbe;
  }

  function baueMuster(termin) {
    const muster = document.createElement("span");
    const strich = document.createElement("i");
    strich.className = "bt-strich";
    strich.setAttribute("aria-hidden", "true");
    linie.setzeLinie(strich, termin.farbe, termin.linie, termin.staerke);
    muster.append(strich, document.createTextNode(" " + (linie.LINIENNAMEN.get(termin.linie) ?? "") + " · " + (linie.STAERKENNAMEN.get(termin.staerke) ?? "")));
    return muster;
  }

  function baueAktionen(termin, nameId) {
    const aktionen = document.createElement("div");
    aktionen.className = "bt-aktionen";
    aktionen.append(
      baueKnopf(nameId, "aendern", "Ändern", ausloeser => oeffneFormular(ansicht, termin, ausloeser)),
      baueKnopf(nameId, "entfernen", "Entfernen …", ausloeser => frageEntfernen(ansicht, termin, ausloeser)));
    return aktionen;
  }

  function baueKnopf(nameId, aktion, text, beiKlick) {
    const knopf = document.createElement("button");
    knopf.type = "button";
    knopf.className = "btn";
    knopf.dataset.aktion = aktion;
    knopf.textContent = text;
    knopf.setAttribute("aria-describedby", nameId);
    knopf.addEventListener("click", () => {
      if (knopf.getAttribute("aria-disabled") === "true" || ansicht?.sendet) return;
      beiKlick(knopf);
    });
    return knopf;
  }

  function setzeStatus(text) {
    element("status").textContent = text;
  }

  function zeigeMeldung(text) {
    const meldung = element("meldung");
    meldung.textContent = text;
    meldung.hidden = false;
    return meldung;
  }

  function verbergeMeldung() {
    element("meldung").hidden = true;
    element("meldung").textContent = "";
  }

  // ---- Rückfrage vor dem Entfernen: modal, Startfokus auf „Abbrechen“, Escape und Abbrechen senden nichts und geben den Fokus zurück.

  function frageEntfernen(kontext, termin, ausloeser) {
    if (!kontext || !gilt(kontext) || kontext.sendet) return;

    kontext.rueckfrage = { ausloeser, termin };
    element("rueckfrage-name").textContent = termin.name;
    element("rueckfrage-datum").textContent = anzeigeDatum(termin.datum);
    rueckfrageDomElement.showModal();
    element("rueckfrage-abbrechen").focus();
  }

  function schliesseRueckfrage(fokusZurueck) {
    const rueckfrage = ansicht?.rueckfrage;
    if (ansicht) ansicht.rueckfrage = null;
    if (rueckfrageDomElement.open) rueckfrageDomElement.close();
    if (fokusZurueck && rueckfrage?.ausloeser?.isConnected) rueckfrage.ausloeser.focus({ preventScroll: true });
  }

  kanbanE.maskenbausteine.halteFokusImDialog(rueckfrageDomElement);
  element("rueckfrage-abbrechen").addEventListener("click", () => schliesseRueckfrage(true));
  rueckfrageDomElement.addEventListener("cancel", ereignis => {
    ereignis.preventDefault();
    schliesseRueckfrage(true);
  });
  element("rueckfrage-senden").addEventListener("click", () => {
    const kontext = ansicht;
    const rueckfrage = kontext?.rueckfrage;
    if (!kontext || !gilt(kontext) || kontext.sendet || !rueckfrage) return;

    schliesseRueckfrage(false);
    entferne(kontext, rueckfrage.termin);
  });

  async function entferne(kontext, termin) {
    const stelle = kontext.termine.findIndex(kandidat => kandidat.id === termin.id);
    const nachbar = kontext.termine[stelle + 1] ?? kontext.termine[stelle - 1];
    const antwort = await sende(kontext, "entfernen", "DELETE", "/" + termin.id + "?version=" + termin.version, undefined);
    if (antwort === null) return;

    if (antwort.status === 204) {
      await liesNach(kontext, { fokus: nachbar ? { id: String(nachbar.id), aktion: "" } : { anlegen: true } });
      return;
    }

    if (await behandleAllgemeinenFehler(kontext, antwort)) return;

    const code = antwort.inhalt?.fehler;
    const istVeraltet = antwort.status === 409 && code === "termin.veraltet";
    const text = antwort.status === 404 && code === "termin.nicht-gefunden" ? TEXTE.terminWeg : istVeraltet ? TEXTE.terminGeaendert : antwort.status === 0 ? TEXTE.unbestaetigtEntfernen : TEXTE.allgemein;
    zeigeMeldung(text);
    await liesNach(kontext);
    if (gilt(kontext)) element("meldung").focus();
  }

  // ---- Formular: Anlegen und Ändern; Eingaben und Fokus bleiben bei jeder Abweisung.

  function baueFarbwahl() {
    const behaelter = element("farben");
    for (const [farbe, name] of kanbanE.klassen.farbnamen) behaelter.append(baueOption("farbe", farbe, name, farbe));
    baueGruppe("linien", "linie", linie.LINIENNAMEN);
    baueGruppe("staerken", "staerke", linie.STAERKENNAMEN);
  }

  function baueGruppe(behaelterName, gruppe, namen) {
    for (const [wert, name] of namen) element(behaelterName).append(baueOption(gruppe, wert, name, null));
  }

  function baueOption(gruppe, wert, name, farbe) {
    const radio = document.createElement("input");
    radio.type = "radio";
    radio.name = "bt-" + gruppe;
    radio.value = wert;
    const wahl = document.createElement("label");
    wahl.className = "bt-wahl";
    wahl.append(radio);
    if (farbe !== null) {
      const punkt = document.createElement("i");
      punkt.className = "bt-farbpunkt";
      punkt.setAttribute("aria-hidden", "true");
      linie.setzeLinie(punkt, farbe, "durchgezogen", "mittel");
      wahl.append(punkt);
    }

    wahl.append(document.createTextNode(name));
    return wahl;
  }

  function liesWahl(gruppe) {
    return formularDomElement.querySelector('input[name="bt-' + gruppe + '"]:checked')?.value ?? "";
  }

  function setzeWahl(gruppe, wert) {
    for (const radio of formularDomElement.querySelectorAll('input[name="bt-' + gruppe + '"]')) radio.checked = radio.value === wert;
  }

  // Die Probe folgt sofort der Auswahl, ohne zu speichern.
  function zeigeVorschau() {
    linie.setzeLinie(element("vorschau"), liesWahl("farbe"), liesWahl("linie"), liesWahl("staerke"));
  }

  formularDomElement.addEventListener("change", zeigeVorschau);

  function oeffneFormular(kontext, termin, ausloeser) {
    if (!kontext || !gilt(kontext) || kontext.sendet) return;

    verbergeMeldung();
    formularDomElement.reset();
    leereFeldfehler();
    element("neuer-stand-laden").hidden = true;
    const istAendern = termin !== null;
    // Der Entwurf bindet sich an den Stand, den der Mensch beim Öffnen sah (Version); eine Lesung im Hintergrund ändert ihn nicht.
    kontext.formular = { art: istAendern ? "aendern" : "anlegen", termin, ausloeser };
    element("formulartitel").textContent = istAendern ? "Termin ändern" : "Termin anlegen";
    element("name").value = istAendern ? termin.name : "";
    element("datum").value = istAendern ? anzeigeDatum(termin.datum) : "";
    setzeWahl("farbe", istAendern ? termin.farbe : "red");
    setzeWahl("linie", istAendern ? termin.linie : "durchgezogen");
    setzeWahl("staerke", istAendern ? termin.staerke : "mittel");
    zeigeVorschau();
    formularDomElement.hidden = false;
    element("anlegen").hidden = true;
    element("name").focus();
  }

  function schliesseFormular(fokusZurueck) {
    const kontext = ansicht;
    const ausloeser = kontext?.formular?.ausloeser;
    if (kontext) kontext.formular = null;
    formularDomElement.hidden = true;
    leereFeldfehler();
    element("formularfehler").textContent = "";
    element("neuer-stand-laden").hidden = true;
    if (kontext?.termine && kontext.termine.length < HOECHSTZAHL) element("anlegen").hidden = false;
    if (fokusZurueck) {
      const ziel = ausloeser?.isConnected ? ausloeser : element("anlegen");
      if (!ziel.hidden) ziel.focus({ preventScroll: true });
    }
  }

  function leereFeldfehler() {
    for (const feld of ["name", "datum"]) {
      element(feld + "-fehler").textContent = "";
      element(feld).removeAttribute("aria-invalid");
    }
  }

  element("anlegen").addEventListener("click", ereignis => {
    if (element("anlegen").getAttribute("aria-disabled") === "true") return;

    oeffneFormular(ansicht, null, ereignis.currentTarget);
  });
  element("abbrechen").addEventListener("click", () => {
    if (!ansicht?.sendet) schliesseFormular(true);
  });
  formularDomElement.addEventListener("keydown", ereignis => {
    if (ereignis.key !== "Escape" || ansicht?.sendet) return;

    ereignis.preventDefault();
    schliesseFormular(true);
  });
  formularDomElement.addEventListener("submit", ereignis => {
    ereignis.preventDefault();
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.sendet || !kontext.formular) return;

    sendeFormular(kontext, kontext.formular);
  });
  element("neuer-stand-laden").addEventListener("click", async () => {
    const kontext = ansicht;
    const formular = kontext?.formular;
    if (!kontext || !gilt(kontext) || kontext.sendet || !formular) return;

    // „Neuen Stand laden“ ersetzt den Entwurf durch den aktuellen Termin; ist er inzwischen weg, schließt das Formular.
    await liesNach(kontext);
    if (!gilt(kontext) || kontext.formular !== formular) return;

    const aktuell = kontext.termine.find(kandidat => kandidat.id === formular.termin.id);
    if (!aktuell) {
      schliesseFormular(false);
      zeigeMeldung(TEXTE.terminWeg);
      element("meldung").focus();
      return;
    }

    oeffneFormular(kontext, aktuell, formular.ausloeser);
    setzeStatus(TEXTE.aktualisiert);
  });

  async function sendeFormular(kontext, formular) {
    leereFeldfehler();
    element("formularfehler").textContent = "";
    element("neuer-stand-laden").hidden = true;
    const istAendern = formular.art === "aendern";
    const rumpf = { name: element("name").value, datum: eingabeZuDatum(element("datum").value), farbe: liesWahl("farbe"), linie: liesWahl("linie"), staerke: liesWahl("staerke") };
    if (istAendern) rumpf.version = formular.termin.version;
    const antwort = await sende(kontext, formular.art, istAendern ? "PUT" : "POST", istAendern ? "/" + formular.termin.id : "", rumpf);
    if (antwort === null) return;

    if (antwort.status === (istAendern ? 200 : 201)) {
      const id = antwort.inhalt?.id ?? formular.termin?.id;
      schliesseFormular(false);
      await liesNach(kontext, { fokus: { id: String(id ?? ""), aktion: "" } });
      return;
    }

    if (await behandleAllgemeinenFehler(kontext, antwort)) return;

    const code = antwort.inhalt?.fehler;
    if (antwort.status === 404 && code === "termin.nicht-gefunden") {
      schliesseFormular(false);
      zeigeMeldung(TEXTE.terminWeg);
      await liesNach(kontext);
      if (gilt(kontext)) element("meldung").focus();
      return;
    }

    if (antwort.status === 409 && code === "termin.veraltet") {
      element("formularfehler").textContent = TEXTE.veraltet;
      element("neuer-stand-laden").hidden = false;
      element("neuer-stand-laden").focus();
      return;
    }

    if (antwort.status === 409 && code === "termin.zu-viele") {
      schliesseFormular(false);
      zeigeMeldung(TEXTE.zuViele);
      await liesNach(kontext);
      if (gilt(kontext)) element("meldung").focus();
      return;
    }

    zeigeFormularfehler(antwort, code);
  }

  function zeigeFormularfehler(antwort, code) {
    const [feld, text] = FEHLER.get(code) ?? ["", antwort.status === 0 ? TEXTE.unbestaetigt : TEXTE.allgemein];
    if (feld !== "") {
      element(feld + "-fehler").textContent = text;
      element(feld).setAttribute("aria-invalid", "true");
      element(feld).focus();
      return;
    }

    element("formularfehler").textContent = text;
    element("formularfehler").focus();
    if (antwort.status === 0 && ansicht) liesNach(ansicht);
  }

  // 401, 403 und 404 des Boards gelten für jede Handlung gleich.
  async function behandleAllgemeinenFehler(kontext, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return true;
    }

    if (antwort.status === 403 && antwort.inhalt?.fehler === "recht.fehlt") {
      zeigeSperre(kontext, "Kein Recht", TEXTE.keinRecht, true);
      return true;
    }

    if (antwort.status === 404 && antwort.inhalt?.fehler === "board.nicht-gefunden") {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return true;
    }

    return false;
  }

  // ---- Senden: Eingabe und Fokus bleiben sichtbar, schreibende Bedienelemente sind aria-disabled, kein zweites Auslösen.

  async function sende(kontext, art, methode, pfad, rumpf) {
    if (kontext.sendet) return null;

    verbergeMeldung();
    element("fehler").textContent = "";
    kontext.sendet = art;
    setzeSendesperre(true);
    setzeStatus(TEXTE[art]);
    const optionen = { method: methode };
    if (rumpf !== undefined) {
      optionen.headers = { "Content-Type": "application/json", Accept: "application/json" };
      optionen.body = JSON.stringify(rumpf);
    }

    const antwort = await seite.frage(listenadresse(kontext) + pfad, optionen);
    if (!gilt(kontext)) return null;

    kontext.sendet = null;
    setzeSendesperre(false);
    setzeStatus("");
    return antwort;
  }

  function setzeSendesperre(sperren) {
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, sperren);
    for (const knopf of document.querySelectorAll("#bt-liste button, #bt-anlegen")) {
      if (sperren) {
        knopf.dataset.vorherGesperrt = knopf.getAttribute("aria-disabled") ?? "";
        knopf.setAttribute("aria-disabled", "true");
      } else if (knopf.dataset.vorherGesperrt !== undefined) {
        if (knopf.dataset.vorherGesperrt === "") knopf.removeAttribute("aria-disabled");
        else knopf.setAttribute("aria-disabled", knopf.dataset.vorherGesperrt);
        delete knopf.dataset.vorherGesperrt;
      }
    }
  }

  element("ladefehler-erneut").addEventListener("click", () => {
    if (ansicht) zeige();
  });

  baueFarbwahl();
  kanbanE.boardTermine = { istRoute, zeige, verwirf };
  window.kanbanE.sitzungsende.registriere("boardTermine", verwirf);
}());
