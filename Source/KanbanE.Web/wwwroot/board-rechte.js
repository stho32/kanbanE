(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const routenmuster = /^#\/board\/([^/]+)\/rechte$/;
  const STUFEN = ["eingeladen", "bearbeiten", "administrator"];
  const STUFENTEXT = new Map([["eingeladen", "eingeladen"], ["bearbeiten", "bearbeiten"], ["administrator", "Administrator"]]);
  const texte = {
    letzterAdministrator: "Das Board braucht mindestens einen Administrator. Gib zuerst einer weiteren Person die Stufe Administrator.",
    superadmin: "Der Superadmin hat auf allen Boards Zugriff. Du kannst ihm kein eigenes Boardrecht geben oder entziehen.",
    keinRecht: "Du darfst die Rechte dieses Boards nicht mehr ändern.",
    benutzerUnbekannt: "Dieser Benutzer ist nicht mehr verfügbar. Wähle einen anderen Treffer.",
    stufeUngueltig: "Diese Stufe ist ungültig. Wähle eingeladen, bearbeiten oder Administrator.",
    nurImBrowser: "Melde dich im Browser an, um Boardrechte zu verwalten.",
    herkunft: "Die Aktion wurde abgewiesen. Öffne kanbanE direkt und versuche es dort erneut.",
    allgemein: "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut.",
    vergabeUnbestaetigt: "Die Vergabe konnte nicht bestätigt werden. Deine Auswahl bleibt erhalten.",
    aenderungUnbestaetigt: "Die Änderung konnte nicht bestätigt werden. Die zuletzt bestätigte Stufe bleibt sichtbar.",
    zugriffVerloren: "Du hast keinen Zugriff mehr auf dieses Board.",
    boardFehlt: "Unter dieser Adresse gibt es kein Board, das du sehen kannst.",
    letzteZeile: "Letzter Administrator, du kannst dir das Recht nicht nehmen oder deine Stufe senken.",
    letzteFremdeZeile: "Letzter Administrator.",
    aktualisiert: "Die Liste wurde aktualisiert."
  };
  const fehlertexte = new Map([
    ["recht.letzter-administrator", texte.letzterAdministrator],
    ["recht.superadmin", texte.superadmin],
    ["benutzer.unbekannt", texte.benutzerUnbekannt],
    ["stufe.ungueltig", texte.stufeUngueltig],
    ["anmeldung.sitzung-erforderlich", texte.nurImBrowser],
    ["herkunft.unzulaessig", texte.herkunft]
  ]);
  const datumsformat = new Intl.DateTimeFormat("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
  const element = id => document.getElementById(id);
  const sucheDomElement = element("rechte-suche");
  const trefferDomElement = element("rechte-treffer");
  const stufeDomElement = element("rechte-stufe");
  const gebenDomElement = element("rechte-geben");
  const listeDomElement = element("rechte-liste");
  const dialogDomElement = element("rechte-selbst-dialog");
  let ansicht = null;

  function init() {
    sucheDomElement.addEventListener("input", () => sucheJetzt());
    sucheDomElement.addEventListener("keydown", beiTasteInDerSuche);
    element("rechte-suche-erneut").addEventListener("click", () => sucheJetzt());
    gebenDomElement.addEventListener("click", gibRecht);
    element("rechte-vergabe-erneut").addEventListener("click", pruefeStandNachFehler);
    element("rechte-erneut").addEventListener("click", () => ladeSeite(ansicht));
    element("rechte-sperre-auswahl").addEventListener("click", ereignis => kanbanE.boardAnlegen.oeffneAuswahl(ereignis));
    element("rechte-selbst-abbrechen").addEventListener("click", brichSelbstentzugAb);
    element("rechte-selbst-entziehen").addEventListener("click", bestaetigeSelbstentzug);
    dialogDomElement.addEventListener("cancel", function (ereignis) {
      ereignis.preventDefault();
      brichSelbstentzugAb();
    });
    bausteine.halteFokusImDialog(dialogDomElement);
  }

  function istRoute() {
    return routenmuster.test(window.location.hash);
  }

  function slugAusDerAdresse() {
    const treffer = routenmuster.exec(window.location.hash);
    try {
      return decodeURIComponent(treffer[1]);
    } catch (fehler) {
      return "";
    }
  }

  function zeige() {
    verwirf();
    ansicht = {
      slug: slugAusDerAdresse(), liste: [], leseKennung: 0, suchKennung: 0, treffer: [], aktiverTreffer: -1,
      auswahl: null, vergabeSendet: false, zeilenSendend: new Set(), zeilenfehler: new Map(), schliesseStrom: () => {}, selbstEntzug: null
    };
    seite.zeigeNur(["rechte"]);
    element("rechte").hidden = false;
    seite.setzeTitel("Rechte");
    seite.setzeZustand("angemeldet");
    element("rechte-titel").focus();
    ladeSeite(ansicht);
  }

  function verwirf() {
    // Der Rückweg der Sperre trägt den Slug; beim Sitzungsende verliert er ihn (jede Sperre setzt ihn neu). Hier ist `element` die globale Suche ohne Präfix:
    // „zum-board“ wäre der Verweis „Board“ im Kopf, den jede Seite braucht.
    element("rechte-sperre-board").removeAttribute("href");
    if (ansicht) {
      ansicht.schliesseStrom();
    }

    ansicht = null;
    bausteine.sperreBeimSenden(dialogDomElement, false);
    bausteine.schliesseDialog(dialogDomElement, null);
    listeDomElement.replaceChildren();
    leereSuche();
    leereVergabefehler();
    element("rechte-vergabestatus").textContent = "";
    element("rechte-aktualisiert").textContent = "";
    element("rechte-titel").textContent = "Rechte";
    zeigeBereich("");
    element("rechte").hidden = true;
    element("rechte-navigation").hidden = true;
  }

  function istAktuell(kontext) {
    return ansicht !== null && ansicht === kontext;
  }

  async function ladeSeite(kontext) {
    if (!istAktuell(kontext)) {
      return;
    }

    zeigeBereich("rechte-laedt");
    const board = await seite.frage("/api/boards/" + encodeURIComponent(kontext.slug) + "?kartenProSpalte=1");
    if (!istAktuell(kontext)) {
      return;
    }

    const istSichtbaresBoard = board.status === 200 && typeof board.inhalt.titel === "string";
    if (!istSichtbaresBoard) {
      wendeLesefehlerAn(board);
      return;
    }

    element("rechte-titel").textContent = "Rechte auf " + board.inhalt.titel;
    seite.setzeTitel("Rechte – " + board.inhalt.titel);
    if (board.inhalt.recht !== "administrator") {
      zeigeSperre("Rechte", texte.keinRecht, true);
      return;
    }

    kanbanE.boardTitel.zeigeEinrichtenNavigation(element("rechte-navigation"), kontext.slug, "rechte");
    // „Erneut versuchen“ ruft ladeSeite noch einmal: der Strom des ersten Versuchs wird zuerst geschlossen, es bleibt einer offen.
    kontext.schliesseStrom();
    kontext.schliesseStrom = kanbanE.strom.oeffne(kontext.slug, () => {}, () => {}, {
      beiRechten: () => ladeListe(kontext, true),
      beiZugriffsende: istSchlussrahmen => beendeZugriff(kontext, istSchlussrahmen)
    });
    await ladeListe(kontext, false);
  }

  async function ladeListe(kontext, nachEreignis) {
    if (!istAktuell(kontext)) {
      return;
    }

    const kennung = ++kontext.leseKennung;
    if (kontext.liste.length === 0 && !nachEreignis) {
      zeigeBereich("rechte-laedt");
    }

    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(kontext.slug) + "/rechte", { cache: "no-store" });
    if (!istAktuell(kontext) || kennung !== kontext.leseKennung) {
      return;
    }

    const rechte = antwort.inhalt.rechte;
    const istListe = antwort.status === 200 && Array.isArray(rechte) && rechte.every(istEintrag);
    if (!istListe) {
      wendeLesefehlerAn(antwort);
      return;
    }

    kontext.liste = rechte;
    zeichneListe(kontext);
    listeDomElement.dataset.lesung = String(kennung);
    zeigeBereich("rechte-bereich");
    if (nachEreignis) {
      element("rechte-aktualisiert").textContent = texte.aktualisiert;
    }
  }

  function istEintrag(eintrag) {
    return eintrag !== null && typeof eintrag.kuerzel === "string" && typeof eintrag.name === "string" && STUFEN.includes(eintrag.stufe);
  }

  function wendeLesefehlerAn(antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 404) {
      zeigeSperre("Board nicht gefunden", texte.boardFehlt, false);
      return;
    }

    if (antwort.status === 403) {
      zeigeSperre("Rechte", fehlertexte.get(antwort.inhalt.fehler) || texte.keinRecht, antwort.inhalt.fehler === "recht.fehlt");
      return;
    }

    zeigeBereich("rechte-ladefehler");
    element("rechte-erneut").focus();
  }

  // Der Schlussrahmen „zugriff.beendet“ heißt: das Recht ist weg. Ein sonst endgültig geschlossener Strom kann auch das Ende der
  // Sitzung bedeuten; erst die Antwort des Boards entscheidet (404 Zugriff verloren, 401 Sitzung abgelaufen).
  async function beendeZugriff(kontext, istSchlussrahmen) {
    if (!istAktuell(kontext)) {
      return;
    }

    if (istSchlussrahmen) {
      zeigeZugriffVerloren(kontext);
      return;
    }

    const board = await seite.frage("/api/boards/" + encodeURIComponent(kontext.slug) + "?kartenProSpalte=1");
    if (!istAktuell(kontext)) {
      return;
    }

    if (board.status === 401) {
      kontext.schliesseStrom();
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (board.status === 404) {
      zeigeZugriffVerloren(kontext);
    }
  }

  function zeigeZugriffVerloren(kontext) {
    if (!istAktuell(kontext)) {
      return;
    }

    kontext.schliesseStrom();
    listeDomElement.replaceChildren();
    leereSuche();
    element("rechte-titel").textContent = "Rechte";
    seite.setzeTitel("Zugriff verloren");
    zeigeSperre("Zugriff verloren", texte.zugriffVerloren, false);
  }

  // Eine Sperre zeigt weder Liste noch Suche; der Weg führt zum Board (403) oder zur Boardauswahl (404, Zugriff verloren).
  function zeigeSperre(titel, text, mitWegZumBoard) {
    element("rechte-navigation").hidden = true;
    const kontext = ansicht;
    element("rechte-sperre-titel").textContent = titel;
    element("rechte-sperre-text").textContent = text;
    const boardDomElement = element("rechte-sperre-board");
    boardDomElement.hidden = !mitWegZumBoard;
    boardDomElement.href = "#/board/" + encodeURIComponent(kontext.slug);
    element("rechte-sperre-auswahl").hidden = mitWegZumBoard;
    listeDomElement.replaceChildren();
    zeigeBereich("rechte-sperre");
    element("rechte-sperre-titel").focus();
  }

  function zeigeBereich(sichtbar) {
    for (const id of ["rechte-laedt", "rechte-ladefehler", "rechte-sperre", "rechte-bereich"]) {
      element(id).hidden = id !== sichtbar;
    }
  }

  function zeichneListe(kontext) {
    const fokus = merkeFokusInDerListe();
    const administratoren = kontext.liste.filter(eintrag => eintrag.stufe === "administrator").length;
    const kopfDomElement = document.createElement("div");
    kopfDomElement.className = "rechte-zeile rechte-spalten spaltenkopf-nur-vorgelesen";
    kopfDomElement.setAttribute("role", "row");
    for (const titel of ["Name", "Kürzel", "Stufe", "Seit", "Aktion"]) {
      const zelleDomElement = document.createElement("span");
      zelleDomElement.setAttribute("role", "columnheader");
      zelleDomElement.textContent = titel;
      kopfDomElement.append(zelleDomElement);
    }

    const zeilen = kontext.liste.map(eintrag => baueZeile(kontext, eintrag, eintrag.stufe === "administrator" && administratoren <= 1));
    listeDomElement.replaceChildren(kopfDomElement, ...zeilen);
    bringeZeilenfehlerWiederAn(kontext);
    stelleFokusWiederHer(fokus);
  }

  // Ein Hinweis an einer Zeile gehört zum Stand, in dem er entstand: das Nachlesen baut die Zeilen neu, der Hinweis bleibt,
  // bis die Person die Zeile wieder bedient oder die Zeile aus der Liste verschwindet.
  function bringeZeilenfehlerWiederAn(kontext) {
    for (const [kuerzel, fehler] of Array.from(kontext.zeilenfehler)) {
      if (zeileVon(kuerzel)) {
        zeichneZeilenfehler(kuerzel, fehler.text, fehler.mitErneut);
      } else {
        kontext.zeilenfehler.delete(kuerzel);
      }
    }
  }

  function baueZeile(kontext, eintrag, istLetzterAdministrator) {
    const zeileDomElement = document.createElement("div");
    zeileDomElement.className = "rechte-zeile";
    zeileDomElement.setAttribute("role", "row");
    zeileDomElement.dataset.kuerzel = eintrag.kuerzel;
    zeileDomElement.append(baueNamenszelle(eintrag), baueKuerzelzelle(eintrag), baueStufenwahl(kontext, eintrag, istLetzterAdministrator),
      baueSeitzelle(eintrag), baueAktionszelle(kontext, eintrag, istLetzterAdministrator));
    return zeileDomElement;
  }

  function baueNamenszelle(eintrag) {
    const zelleDomElement = document.createElement("span");
    zelleDomElement.className = "rechte-name";
    zelleDomElement.setAttribute("role", "rowheader");
    const nameDomElement = document.createElement("bdi");
    nameDomElement.textContent = eintrag.name;
    zelleDomElement.append(nameDomElement);
    if (eintrag.ich === true) {
      const chipDomElement = document.createElement("span");
      chipDomElement.className = "chip";
      chipDomElement.textContent = "du";
      zelleDomElement.append(" ", chipDomElement);
    }

    return zelleDomElement;
  }

  function baueKuerzelzelle(eintrag) {
    const zelleDomElement = baueZelle("Kürzel");
    const kuerzelDomElement = document.createElement("bdi");
    kuerzelDomElement.className = "mono";
    kuerzelDomElement.textContent = eintrag.kuerzel;
    zelleDomElement.append(kuerzelDomElement);
    return zelleDomElement;
  }

  function baueZelle(feldname) {
    const zelleDomElement = document.createElement("span");
    zelleDomElement.setAttribute("role", "cell");
    const nameDomElement = document.createElement("span");
    nameDomElement.className = "rechte-feldname";
    nameDomElement.setAttribute("aria-hidden", "true");
    nameDomElement.textContent = feldname;
    zelleDomElement.append(nameDomElement);
    return zelleDomElement;
  }

  function baueStufenwahl(kontext, eintrag, istLetzterAdministrator) {
    const zelleDomElement = baueZelle("Stufe");
    const gruppeDomElement = document.createElement("fieldset");
    gruppeDomElement.className = "rechte-stufenwahl";
    const legendeDomElement = document.createElement("legend");
    legendeDomElement.className = "nur-screen";
    legendeDomElement.textContent = "Stufe für " + eintrag.name;
    gruppeDomElement.append(legendeDomElement);
    for (const stufe of STUFEN) {
      const beschriftungDomElement = document.createElement("label");
      const optionDomElement = document.createElement("input");
      optionDomElement.type = "radio";
      optionDomElement.name = "rechte-stufe-" + eintrag.kuerzel;
      optionDomElement.value = stufe;
      optionDomElement.checked = stufe === eintrag.stufe;
      optionDomElement.disabled = istLetzterAdministrator && stufe !== "administrator";
      optionDomElement.addEventListener("change", () => wechsleStufe(kontext, eintrag, stufe));
      beschriftungDomElement.append(optionDomElement, STUFENTEXT.get(stufe));
      gruppeDomElement.append(beschriftungDomElement);
    }

    zelleDomElement.append(gruppeDomElement);
    return zelleDomElement;
  }

  function baueSeitzelle(eintrag) {
    const zelleDomElement = baueZelle("Seit");
    const zeitDomElement = document.createElement("time");
    const seit = new Date(eintrag.seit);
    if (!Number.isNaN(seit.getTime())) {
      zeitDomElement.dateTime = seit.toISOString();
      zeitDomElement.textContent = datumsformat.format(seit);
    }

    zelleDomElement.append(zeitDomElement);
    return zelleDomElement;
  }

  function baueAktionszelle(kontext, eintrag, istLetzterAdministrator) {
    const zelleDomElement = document.createElement("div");
    zelleDomElement.className = "rechte-aktion";
    zelleDomElement.setAttribute("role", "cell");
    if (istLetzterAdministrator) {
      const hinweisDomElement = document.createElement("p");
      hinweisDomElement.className = "hin";
      if (eintrag.ich === true) {
        hinweisDomElement.textContent = texte.letzteZeile;
      } else {
        hinweisDomElement.textContent = texte.letzteFremdeZeile;
      }

      zelleDomElement.append(hinweisDomElement);
    } else {
      const knopfDomElement = document.createElement("button");
      knopfDomElement.type = "button";
      knopfDomElement.className = "btn rechte-entziehen";
      knopfDomElement.textContent = "Entziehen";
      knopfDomElement.setAttribute("aria-label", "Recht entziehen: " + eintrag.name);
      knopfDomElement.addEventListener("click", () => beginneEntzug(kontext, eintrag));
      zelleDomElement.append(knopfDomElement);
    }

    const meldungDomElement = document.createElement("p");
    meldungDomElement.className = "rechte-zeilenfehler meldung";
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.hidden = true;
    zelleDomElement.append(meldungDomElement);
    return zelleDomElement;
  }

  // Der Fokus folgt dem Kürzel, nicht der Position: nach dem Nachlesen kann die Zeile umsortiert sein.
  function merkeFokusInDerListe() {
    const fokusDomElement = document.activeElement;
    const liegtInDerListe = fokusDomElement !== null && listeDomElement.contains(fokusDomElement);
    if (!liegtInDerListe) {
      return null;
    }

    const zeileDomElement = fokusDomElement.closest(".rechte-zeile");
    if (zeileDomElement === null) {
      return null;
    }

    const position = Array.from(listeDomElement.querySelectorAll(".rechte-zeile:not(.rechte-spalten)")).indexOf(zeileDomElement);
    return { kuerzel: zeileDomElement.dataset.kuerzel, istEntziehen: fokusDomElement.classList.contains("rechte-entziehen"), position: position };
  }

  function stelleFokusWiederHer(fokus) {
    if (fokus === null) {
      return;
    }

    const zeileDomElement = zeileVon(fokus.kuerzel);
    if (!zeileDomElement) {
      fokussiereNachbarzeile(fokus.position);
      return;
    }

    let zielDomElement = zeileDomElement.querySelector("input:checked");
    if (fokus.istEntziehen && zeileDomElement.querySelector(".rechte-entziehen")) {
      zielDomElement = zeileDomElement.querySelector(".rechte-entziehen");
    }

    zielDomElement.focus({ preventScroll: true });
  }

  // Eine Zeile, die ein anderer Weg entfernt hat, nimmt den Fokus nicht mit in den Body: er geht an die Zeile, die nachgerückt ist.
  function fokussiereNachbarzeile(position) {
    const zeilen = Array.from(listeDomElement.querySelectorAll(".rechte-zeile:not(.rechte-spalten)"));
    if (zeilen.length === 0) {
      element("rechte-titel").focus({ preventScroll: true });
      return;
    }

    zeilen[Math.min(position, zeilen.length - 1)].querySelector("input:checked").focus({ preventScroll: true });
  }

  function zeileVon(kuerzel) {
    return Array.from(listeDomElement.querySelectorAll(".rechte-zeile")).find(zeile => zeile.dataset.kuerzel === kuerzel) || null;
  }

  async function wechsleStufe(kontext, eintrag, stufe) {
    if (kontext.zeilenSendend.has(eintrag.kuerzel)) {
      stelleBestaetigteStufeHer(eintrag);
      return;
    }

    kontext.zeilenSendend.add(eintrag.kuerzel);
    zeigeZeilenfehler(eintrag.kuerzel, "", false);
    const antwort = await sendeStufe(kontext.slug, eintrag.kuerzel, stufe);
    kontext.zeilenSendend.delete(eintrag.kuerzel);
    if (!istAktuell(kontext)) {
      return;
    }

    if (antwort.status === 200) {
      await ladeListe(kontext, false);
      return;
    }

    stelleBestaetigteStufeHer(eintrag);
    wendeZeilenfehlerAn(kontext, eintrag.kuerzel, antwort);
  }

  function stelleBestaetigteStufeHer(eintrag) {
    const zeileDomElement = zeileVon(eintrag.kuerzel);
    if (zeileDomElement) {
      zeileDomElement.querySelector('input[value="' + eintrag.stufe + '"]').checked = true;
    }
  }

  function sendeStufe(slug, kuerzel, stufe) {
    return seite.frage("/api/boards/" + encodeURIComponent(slug) + "/rechte/" + encodeURIComponent(kuerzel), {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ stufe: stufe })
    });
  }

  function beginneEntzug(kontext, eintrag) {
    if (kontext.zeilenSendend.has(eintrag.kuerzel)) {
      return;
    }

    if (eintrag.ich === true) {
      kontext.selbstEntzug = eintrag;
      bausteine.oeffneDialog(dialogDomElement, element("rechte-selbst-abbrechen"));
      return;
    }

    entziehe(kontext, eintrag);
  }

  function brichSelbstentzugAb() {
    const eintrag = ansicht?.selbstEntzug;
    if (!eintrag || ansicht.zeilenSendend.has(eintrag.kuerzel)) {
      return;
    }

    schliesseSelbstentzug(ansicht, entziehknopfVon(eintrag.kuerzel));
  }

  async function bestaetigeSelbstentzug() {
    const kontext = ansicht;
    const eintrag = kontext?.selbstEntzug;
    if (!eintrag || kontext.zeilenSendend.has(eintrag.kuerzel)) {
      return;
    }

    bausteine.sperreBeimSenden(dialogDomElement, true);
    const wurdeEntzogen = await entziehe(kontext, eintrag);
    if (!istAktuell(kontext)) {
      return;
    }

    if (!wurdeEntzogen) {
      schliesseSelbstentzug(kontext, entziehknopfVon(eintrag.kuerzel));
      return;
    }
    schliesseSelbstentzug(kontext, null);
    kanbanE.boardsicht.merkeZugriffVerloren();
    window.location.hash = "#/";
  }

  function schliesseSelbstentzug(kontext, rueckkehrDomElement) {
    kontext.selbstEntzug = null;
    bausteine.sperreBeimSenden(dialogDomElement, false);
    bausteine.schliesseDialog(dialogDomElement, rueckkehrDomElement);
  }

  function entziehknopfVon(kuerzel) {
    return zeileVon(kuerzel)?.querySelector(".rechte-entziehen");
  }

  async function entziehe(kontext, eintrag) {
    kontext.zeilenSendend.add(eintrag.kuerzel);
    zeigeZeilenfehler(eintrag.kuerzel, "", false);
    const zeileDomElement = zeileVon(eintrag.kuerzel);
    if (zeileDomElement) {
      zeileDomElement.setAttribute("aria-busy", "true");
    }

    element("rechte-vergabestatus").textContent = "Recht wird entzogen …";
    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(kontext.slug) + "/rechte/" + encodeURIComponent(eintrag.kuerzel), {
      method: "DELETE",
      headers: { Accept: "application/json" }
    });
    kontext.zeilenSendend.delete(eintrag.kuerzel);
    if (!istAktuell(kontext)) {
      return false;
    }

    element("rechte-vergabestatus").textContent = "";
    if (zeileDomElement) {
      zeileDomElement.removeAttribute("aria-busy");
    }

    if (antwort.status === 204) {
      if (eintrag.ich !== true) {
        await ladeListe(kontext, false);
      }

      return true;
    }

    wendeZeilenfehlerAn(kontext, eintrag.kuerzel, antwort);
    return false;
  }

  function wendeZeilenfehlerAn(kontext, kuerzel, antwort) {
    const fehler = bewerteFehler(kontext, antwort);
    if (fehler === null) {
      return;
    }

    zeigeZeilenfehler(kuerzel, fehler.text, fehler.erneut);
    if (fehler.nachlesen) {
      ladeListe(kontext, false);
    }
  }

  function zeigeZeilenfehler(kuerzel, text, mitErneut) {
    if (ansicht) {
      if (text === "") {
        ansicht.zeilenfehler.delete(kuerzel);
      } else {
        ansicht.zeilenfehler.set(kuerzel, { text: text, mitErneut: mitErneut });
      }
    }

    zeichneZeilenfehler(kuerzel, text, mitErneut);
  }

  function zeichneZeilenfehler(kuerzel, text, mitErneut) {
    const zeileDomElement = zeileVon(kuerzel);
    if (!zeileDomElement) {
      return;
    }

    const meldungDomElement = zeileDomElement.querySelector(".rechte-zeilenfehler");
    meldungDomElement.textContent = text;
    meldungDomElement.hidden = text === "";
    if (mitErneut) {
      const erneutDomElement = document.createElement("button");
      erneutDomElement.type = "button";
      erneutDomElement.className = "btn";
      erneutDomElement.textContent = "Erneut versuchen";
      erneutDomElement.addEventListener("click", () => {
        ansicht.zeilenfehler.delete(kuerzel);
        ladeListe(ansicht, false);
      });
      meldungDomElement.append(" ", erneutDomElement);
    }
  }

  // Liefert null, wenn der Fehler die Seite selbst betrifft (Anmeldung, Sperre); sonst Text und ob nachgelesen wird.
  function bewerteFehler(kontext, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return null;
    }

    const code = antwort.inhalt.fehler;
    if (antwort.status === 404 && code === "board.nicht-gefunden") {
      zeigeZugriffVerloren(kontext);
      return null;
    }

    if (antwort.status === 403 && code === "recht.fehlt") {
      kontext.schliesseStrom();
      zeigeSperre("Rechte", texte.keinRecht, true);
      return null;
    }

    const istUnbestaetigt = antwort.status === 0 || antwort.status >= 500;
    if (istUnbestaetigt) {
      return { text: texte.aenderungUnbestaetigt, erneut: true, nachlesen: false };
    }

    const bekannt = fehlertexte.get(code);
    if (bekannt) {
      return { text: bekannt, erneut: code === "recht.letzter-administrator", nachlesen: true };
    }

    return { text: texte.allgemein, erneut: false, nachlesen: false };
  }

  function sucheJetzt() {
    const kontext = ansicht;
    if (!kontext) {
      return;
    }

    kontext.auswahl = null;
    element("rechte-auswahl").hidden = true;
    setzeGebenBereit(false);
    leereVergabefehler();
    const suchtext = sucheDomElement.value.trim();
    const kennung = ++kontext.suchKennung;
    zeigeTreffer(kontext, []);
    element("rechte-suchfehler").hidden = true;
    if (suchtext === "") {
      element("rechte-suchstatus").textContent = "";
      return;
    }

    element("rechte-suchstatus").textContent = "Benutzer werden gesucht …";
    seite.frage("/api/benutzer-suche?q=" + encodeURIComponent(suchtext)).then(antwort => wendeSuchantwortAn(kontext, kennung, antwort));
  }

  function wendeSuchantwortAn(kontext, kennung, antwort) {
    if (!istAktuell(kontext) || kennung !== kontext.suchKennung) {
      return;
    }

    const treffer = antwort.inhalt.treffer;
    const istTrefferliste = antwort.status === 200 && Array.isArray(treffer) && treffer.every(eintrag => eintrag !== null &&
      typeof eintrag.kuerzel === "string" && typeof eintrag.name === "string");
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 400) {
      element("rechte-suchstatus").textContent = "Gib einen gültigen Namen oder ein Kürzel ein.";
      return;
    }

    if (!istTrefferliste) {
      element("rechte-suchstatus").textContent = "";
      element("rechte-suchfehler-text").textContent = "Die Suche konnte nicht geladen werden.";
      element("rechte-suchfehler").hidden = false;
      return;
    }

    element("rechte-suchstatus").textContent = bildeSuchstatus(treffer.length, antwort.inhalt.mehr === true);
    zeigeTreffer(kontext, treffer);
  }

  function bildeSuchstatus(anzahl, gibtEsMehr) {
    if (anzahl === 0) {
      return "Keine Benutzer gefunden. Suche nach einem anderen Namen oder Kürzel.";
    }

    if (gibtEsMehr) {
      return "Mehr als 20 Treffer. Die ersten 20 werden angezeigt. Grenze die Suche ein.";
    }

    return anzahl + " Treffer. Bereits Berechtigte führen zu ihrer Zeile.";
  }

  function zeigeTreffer(kontext, treffer) {
    kontext.treffer = treffer;
    kontext.aktiverTreffer = -1;
    const eintraege = treffer.map((eintrag, index) => baueTreffer(kontext, eintrag, index));
    trefferDomElement.replaceChildren(...eintraege);
    trefferDomElement.hidden = treffer.length === 0;
    sucheDomElement.setAttribute("aria-expanded", String(treffer.length > 0));
    sucheDomElement.removeAttribute("aria-activedescendant");
  }

  function baueTreffer(kontext, eintrag, index) {
    const trefferDomElement = document.createElement("li");
    trefferDomElement.id = "rechte-treffer-" + index;
    trefferDomElement.setAttribute("role", "option");
    trefferDomElement.setAttribute("aria-selected", "false");
    const nameDomElement = document.createElement("bdi");
    nameDomElement.textContent = eintrag.name;
    const kuerzelDomElement = document.createElement("bdi");
    kuerzelDomElement.className = "mono";
    kuerzelDomElement.textContent = eintrag.kuerzel;
    trefferDomElement.append(nameDomElement, " ", kuerzelDomElement);
    const berechtigt = kontext.liste.find(recht => recht.kuerzel === eintrag.kuerzel);
    if (berechtigt) {
      const chipDomElement = document.createElement("span");
      chipDomElement.className = "chip";
      chipDomElement.textContent = "hat " + STUFENTEXT.get(berechtigt.stufe);
      trefferDomElement.append(chipDomElement);
    }

    trefferDomElement.addEventListener("mousedown", ereignis => ereignis.preventDefault());
    trefferDomElement.addEventListener("click", () => waehleTreffer(kontext, index));
    return trefferDomElement;
  }

  function beiTasteInDerSuche(ereignis) {
    const kontext = ansicht;
    if (!kontext || kontext.treffer.length === 0) {
      return;
    }

    const schritte = new Map([["ArrowDown", 1], ["ArrowUp", -1]]);
    if (schritte.has(ereignis.key)) {
      ereignis.preventDefault();
      const schritt = schritte.get(ereignis.key);
      markiereTreffer(kontext, (kontext.aktiverTreffer + schritt + kontext.treffer.length) % kontext.treffer.length);
      return;
    }

    if (ereignis.key === "Enter" && kontext.aktiverTreffer >= 0) {
      ereignis.preventDefault();
      waehleTreffer(kontext, kontext.aktiverTreffer);
      return;
    }

    if (ereignis.key === "Escape") {
      zeigeTreffer(kontext, []);
    }
  }

  function markiereTreffer(kontext, index) {
    kontext.aktiverTreffer = index;
    trefferDomElement.querySelectorAll("[role=option]").forEach((optionDomElement, position) => {
      optionDomElement.setAttribute("aria-selected", String(position === index));
    });
    sucheDomElement.setAttribute("aria-activedescendant", "rechte-treffer-" + index);
  }

  function waehleTreffer(kontext, index) {
    const eintrag = kontext.treffer[index];
    const berechtigt = kontext.liste.find(recht => recht.kuerzel === eintrag.kuerzel);
    zeigeTreffer(kontext, []);
    if (berechtigt) {
      leereSuche();
      const zeileDomElement = zeileVon(eintrag.kuerzel);
      zeileDomElement.querySelector("input:checked").focus();
      return;
    }

    kontext.auswahl = eintrag;
    const auswahlDomElement = element("rechte-auswahl");
    const nameDomElement = document.createElement("bdi");
    nameDomElement.textContent = eintrag.name;
    const kuerzelDomElement = document.createElement("bdi");
    kuerzelDomElement.className = "mono";
    kuerzelDomElement.textContent = eintrag.kuerzel;
    auswahlDomElement.replaceChildren("Ausgewählt: ", nameDomElement, " ", kuerzelDomElement);
    auswahlDomElement.hidden = false;
    element("rechte-suchstatus").textContent = "";
    stufeDomElement.value = "eingeladen";
    setzeGebenBereit(true);
  }

  function setzeGebenBereit(istBereit) {
    gebenDomElement.setAttribute("aria-disabled", String(!istBereit));
  }

  async function gibRecht() {
    const kontext = ansicht;
    if (!kontext || !kontext.auswahl || kontext.vergabeSendet) {
      return;
    }

    kontext.vergabeSendet = true;
    setzeGebenBereit(false);
    leereVergabefehler();
    element("rechte-vergabestatus").textContent = "Recht wird vergeben …";
    const antwort = await sendeStufe(kontext.slug, kontext.auswahl.kuerzel, stufeDomElement.value);
    kontext.vergabeSendet = false;
    if (!istAktuell(kontext)) {
      return;
    }

    element("rechte-vergabestatus").textContent = "";
    if (antwort.status === 200) {
      leereSuche();
      kontext.auswahl = null;
      await ladeListe(kontext, false);
      sucheDomElement.focus();
      return;
    }

    setzeGebenBereit(true);
    wendeVergabefehlerAn(kontext, antwort);
  }

  function wendeVergabefehlerAn(kontext, antwort) {
    const istUnbestaetigt = antwort.status === 0 || antwort.status >= 500;
    if (istUnbestaetigt) {
      zeigeVergabefehler(texte.vergabeUnbestaetigt, true);
      return;
    }

    const fehler = bewerteFehler(kontext, antwort);
    if (fehler !== null) {
      zeigeVergabefehler(fehler.text, false);
    }
  }

  function zeigeVergabefehler(text, mitErneut) {
    element("rechte-vergabefehler-text").textContent = text;
    element("rechte-vergabe-erneut").hidden = !mitErneut;
    element("rechte-vergabefehler").hidden = false;
  }

  function leereVergabefehler() {
    element("rechte-vergabefehler").hidden = true;
    element("rechte-vergabefehler-text").textContent = "";
  }

  // Nach einem nicht bestätigten Senden erst den Stand des Servers lesen; die Auswahl bleibt für eine bewusste Wiederholung stehen.
  async function pruefeStandNachFehler() {
    const kontext = ansicht;
    if (!kontext) {
      return;
    }

    leereVergabefehler();
    await ladeListe(kontext, false);
    const istSchonVergeben = kontext.auswahl && kontext.liste.some(recht => recht.kuerzel === kontext.auswahl.kuerzel);
    if (istSchonVergeben) {
      leereSuche();
      kontext.auswahl = null;
    }

    // Der Knopf „Erneut versuchen“ ist mit dem Hinweis verschwunden; der Fokus geht dorthin, wo die Person weitermacht.
    if (!element("rechte-bereich").hidden && istAktuell(kontext)) {
      (istSchonVergeben ? sucheDomElement : gebenDomElement).focus({ preventScroll: true });
    }
  }

  function leereSuche() {
    sucheDomElement.value = "";
    trefferDomElement.replaceChildren();
    trefferDomElement.hidden = true;
    sucheDomElement.setAttribute("aria-expanded", "false");
    sucheDomElement.removeAttribute("aria-activedescendant");
    element("rechte-suchstatus").textContent = "";
    element("rechte-suchfehler").hidden = true;
    element("rechte-auswahl").hidden = true;
    stufeDomElement.value = "eingeladen";
    setzeGebenBereit(false);
    if (ansicht) {
      ansicht.suchKennung += 1;
      ansicht.treffer = [];
      ansicht.auswahl = null;
    }
  }

  kanbanE.boardRechte = { istRoute, zeige, verwirf };
  init();
  window.kanbanE.sitzungsende.registriere("boardRechte", verwirf);
}());
