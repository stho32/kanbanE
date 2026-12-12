(function () {
  "use strict";

  // Einrichten · Klassen (I0077, R00123 F0088, Artboard D0008 #klassen): die Quelle der Klassen des Boards (Vorgabe, eigene, keine) mit Rückfrage vor dem Verlust
  // einer nicht leeren eigenen Liste, dazu die eigene Liste: Anlegen, Ändern, Entfernen. Bezeichnungen und Schlüssel stehen nur als Text im DOM, Farben erreichen
  // das Element nur über die geprüften Palettennamen oder Hexwerte. Die Seite kennt keine Grenze (50 Klassen, Schlüsselgrenzen): sie zeigt die Abweisung des Servers.
  // Jede Antwort und jeder Weckruf „klassen.*“/„klasse.*“ liest den Stand nach, die jüngste Lesung gewinnt.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const boardTitel = kanbanE.boardTitel;
  const routenmuster = /^#\/board\/([^/]+)\/klassen$/;
  const element = id => document.getElementById("bk-" + id);
  const ueberschriftDomElement = element("ueberschrift");
  const listeDomElement = element("liste");
  const formularDomElement = element("formular");
  const quellenformularDomElement = element("quellenformular");
  const rueckfrageDomElement = element("rueckfrage");
  const hexDomElement = element("hex");
  const eigeneFarbeDomElement = element("farbe-eigen");

  const QUELLENNAMEN = new Map([
    ["vorgabe", "Vorgabe der Instanz folgen"],
    ["eigene", "Eigene Klassen"],
    ["keine", "Keine Klassen"]
  ]);
  const TEXTE = {
    laedt: "Klassen werden geladen …",
    quelle: "Quelle wird übernommen …",
    anlegen: "Klasse wird angelegt …",
    aendern: "Änderung wird gespeichert …",
    entfernen: "Klasse wird entfernt …",
    live: "Klassen wurden in einer anderen Sitzung geändert. Die Liste wird aktualisiert …",
    keinRecht: "Du darfst die Klassen dieses Boards nicht einrichten.",
    boardWeg: "Das Board ist nicht verfügbar.",
    klasseWeg: "Klasse nicht gefunden. Die Liste wurde aktualisiert.",
    klasseGeaendert: "Die Klasse wurde inzwischen geändert und nicht entfernt. Die Liste wurde aktualisiert.",
    entwurfWieder: "Dein nicht gespeicherter Entwurf ist wieder eingesetzt. Die Klasse wurde inzwischen geändert; speichern oder abbrechen.",
    klasseAnderswoGeaendert: "Die Klasse wurde inzwischen geändert. Deine Änderung wurde nicht gespeichert. Die Liste wurde aktualisiert.",
    listeGeaendert: "Die Liste hat sich geändert.",
    vorgabeGilt: "Dieses Board folgt jetzt der Vorgabe. Wähle „Eigene Klassen“, um die Liste zu bearbeiten.",
    allgemein: "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut.",
    unbestaetigt: "Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem erfolgt sein; die Liste wird neu gelesen.",
    vorgabeLeer: "Die Instanz hat noch keine Klassen vorgegeben.",
    eigeneLeer: "Noch keine eigenen Klassen vorhanden.",
    schluesselHilfeNeu: "1 bis 24 Zeichen: Kleinbuchstaben, Ziffern und Bindestriche. Beginnt mit einem Buchstaben und endet nicht mit einem Bindestrich.",
    schluesselHilfeAlt: "Schlüssel bleibt unverändert."
  };
  // Fehlercode → [Feld, Text]; ohne Feld steht der Text über den Aktionen des Formulars. Für beide Schlüsselgrenzen derselbe Text (ADR-0082 N2).
  const FEHLER = new Map([
    ["klasse.schluessel-ungueltig", ["schluessel", "Gib einen gültigen Schlüssel ein. „none“ ist reserviert."]],
    ["klasse.schluessel-reserviert", ["schluessel", "Gib einen gültigen Schlüssel ein. „none“ ist reserviert."]],
    ["klasse.bezeichnung-ungueltig", ["bezeichnung", "Die Bezeichnung braucht 1 bis 60 Zeichen ohne Steuer- und Zeilenumbruchzeichen."]],
    ["klasse.farbe-ungueltig", ["farbe", "Die Farbe ist ungültig. Erlaubt ist ein Palettenname oder # mit sechs Hexziffern, zum Beispiel #b04a8c."]],
    ["klasse.farbe-kontrast", ["farbe", "Auf dieser Farbe ist Text in einem der beiden Themen schlecht lesbar. Wähle eine andere Farbe."]],
    ["klasse.schluessel-vergeben", ["schluessel", "Dieser Schlüssel ist auf diesem Board schon vergeben. Wähle einen anderen."]],
    ["klasse.bezeichnung-vergeben", ["bezeichnung", "Diese Bezeichnung ist auf diesem Board schon vergeben. Wähle eine andere."]],
    ["klasse.zu-viele", ["", "Auf diesem Board sind bereits 50 Klassen eingerichtet. Entferne eine, bevor du eine weitere anlegst."]],
    ["klasse.schluessel-erschoepft", ["", "Die Instanz hat die Grenze für neue Klassenschlüssel erreicht. Verwende einen bekannten Schlüssel."]],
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

  function zeige() {
    const treffer = routenmuster.exec(window.location.hash);
    if (!treffer) return;

    verwirf();
    ansicht = { slug: liesSlug(treffer[1]), hash: window.location.hash, quelle: null, auswahl: null, klassen: null, sendet: null, lesung: 0,
      formular: null, fokuswunsch: null, schliesseStrom: null };
    seite.zeigeNur(["board-klassen"]);
    seite.setzeZustand("angemeldet");
    seite.setzeTitel("Klassen");
    kanbanE.boardAnlegen.nenneKeinBoard();
    document.getElementById("board-klassen").hidden = false;
    ueberschriftDomElement.textContent = "Klassen";
    ueberschriftDomElement.focus();
    lade(ansicht);
  }

  function verwirf() {
    ansicht?.schliesseStrom?.();
    // Wer die Seite während des Sendens verlässt, nimmt die Sperre nicht mit: die späte Antwort gehört der alten Ansicht und hebt sie nie auf (sende gibt dann null zurück).
    if (ansicht?.sendet) setzeSendesperre(false);
    setzeStatus("");
    ansicht = null;
    document.getElementById("board-klassen").hidden = true;
    element("navigation").hidden = true;
    element("inhalt").hidden = true;
    element("sperre").hidden = true;
    element("zum-board").hidden = true;
    listeDomElement.replaceChildren();
    schliesseFormular();
    if (rueckfrageDomElement.open) rueckfrageDomElement.close();
    setzeStatus("");
    element("fehler").textContent = "";
    verbergeMeldung();
  }

  async function lade(kontext) {
    setzeStatus(TEXTE.laedt);
    const antwort = await boardTitel.lies(kontext.slug);
    if (!gilt(kontext)) return;

    setzeStatus("");
    if (!pruefeBoardstand(kontext, antwort)) return;

    kontext.titel = antwort.inhalt.titel;
    boardTitel.zeigeEinrichtenNavigation(element("navigation"), kontext.slug, "klassen");
    kanbanE.boardAnlegen.nenneBoard(kontext.slug, antwort.inhalt.titel, "administrator");
    seite.setzeTitel("Klassen – " + antwort.inhalt.titel);
    uebernimm(kontext, antwort.inhalt, undefined);
    element("inhalt").hidden = false;
    setzeRueckwegZumBoard(kontext, true);
    abonniere(kontext);
  }

  function istKlassenstand(inhalt) {
    return QUELLENNAMEN.has(inhalt?.klassenquelle) && Array.isArray(inhalt?.klassen);
  }

  // 401, 404 und der Verlust des Rechts führen in den zugehörigen Fehlerzustand; ein nicht lesbarer Stand ist ein Ladefehler mit „Erneut versuchen“.
  function pruefeBoardstand(kontext, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return false;
    }

    if (antwort.status === 404) {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return false;
    }

    if (!boardTitel.istBoardstand(antwort, kontext.slug) || !istKlassenstand(antwort.inhalt)) {
      zeigeSperre(kontext, "Klassen", "Die Klassen konnten nicht geladen werden.", false, true);
      return false;
    }

    if (antwort.inhalt.recht !== "administrator") {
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
    schliesseFormular();
    if (rueckfrageDomElement.open) rueckfrageDomElement.close();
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
      beiKlassen: leseNach, beiTitel: leseNach, beiRechten: leseNach, beiZugriffsende: leseNach
    });
  }

  // Die jüngste Lesung gewinnt; eine ältere Antwort, die später eintrifft, wird verworfen.
  async function liesNach(kontext, optionen = {}) {
    if (!gilt(kontext)) return;

    kontext.lesung += 1;
    const kennung = kontext.lesung;
    // Der Fokuswunsch überlebt eine jüngere Lesung (etwa den Weckruf auf die eigene Änderung): die erste angewandte Lesung erfüllt ihn.
    if (optionen.fokus) kontext.fokuswunsch = optionen.fokus;
    if (optionen.live && kontext.klassen !== null && !kontext.sendet) setzeStatus(TEXTE.live);
    const antwort = await boardTitel.lies(kontext.slug);
    if (!gilt(kontext) || kennung !== kontext.lesung) return;

    if (element("status").textContent === TEXTE.live) setzeStatus("");
    if (antwort.status === 401 || antwort.status === 404 || (antwort.status === 200 && antwort.inhalt.recht !== "administrator")) {
      pruefeBoardstand(kontext, antwort);
      return;
    }

    if (!boardTitel.istBoardstand(antwort, kontext.slug) || !istKlassenstand(antwort.inhalt)) return;

    uebernimm(kontext, antwort.inhalt, undefined);
  }

  // Übernimmt Quelle und Liste. Die Auswahl der Quelle folgt dem Stand, solange der Benutzer sie nicht verändert hat; ein Entwurf bleibt stehen.
  function uebernimm(kontext, stand, fokus) {
    const folgt = kontext.auswahl === null || kontext.auswahl === kontext.quelle;
    kontext.quelle = stand.klassenquelle;
    if (folgt) kontext.auswahl = kontext.quelle;
    kontext.klassen = stand.klassen.map(klasse => ({ schluessel: klasse.schluessel, bezeichnung: klasse.bezeichnung, farbe: klasse.farbe }));
    const fokusVorher = fokus ?? kontext.fokuswunsch ?? merkeFokus();
    kontext.fokuswunsch = null;
    if (kontext.formular && kontext.quelle !== "eigene") schliesseFormular();
    zeichne(kontext);
    stelleFokusWieder(fokusVorher);
  }

  function merkeFokus() {
    const aktiv = document.activeElement;
    const zeile = aktiv?.closest?.("#bk-liste [data-schluessel]");
    if (!zeile) return null;

    return { schluessel: zeile.dataset.schluessel, aktion: aktiv.dataset?.aktion ?? "" };
  }

  function stelleFokusWieder(fokus) {
    if (!fokus) return;

    if (fokus.anlegen) {
      zeigeFokusziel(element("anlegen").hidden ? ueberschriftDomElement : element("anlegen"));
      return;
    }

    const zeile = Array.from(listeDomElement.children).find(kandidat => kandidat.dataset.schluessel === fokus.schluessel);
    const ziel = zeile?.querySelector('[data-aktion="' + (fokus.aktion ?? "") + '"]') ?? zeile?.querySelector("[data-bk-name]");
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
    for (const radio of quellenformularDomElement.querySelectorAll('input[name="bk-quelle"]')) {
      radio.checked = radio.value === kontext.auswahl;
    }

    element("aktiv").textContent = QUELLENNAMEN.get(kontext.quelle);
    const istEigene = kontext.quelle === "eigene";
    const istKeine = kontext.quelle === "keine";
    element("listentitel").textContent = istEigene ? "Eigene Klassen" : istKeine ? "Keine Klassen" : "Vorgabe der Instanz · nur lesbar";
    element("keine-text").hidden = !istKeine;
    element("anlegen").hidden = !istEigene;
    const leerDomElement = element("leer");
    const istLeer = !istKeine && kontext.klassen.length === 0;
    leerDomElement.hidden = !istLeer;
    leerDomElement.textContent = istLeer ? (istEigene ? TEXTE.eigeneLeer : TEXTE.vorgabeLeer) : "";
    const zeilen = istKeine ? [] : kontext.klassen.map(klasse => baueZeile(klasse, istEigene));
    listeDomElement.replaceChildren(...zeilen);
    listeDomElement.hidden = zeilen.length === 0;
  }

  function baueZeile(klasse, mitAktionen) {
    const zeile = document.createElement("li");
    zeile.className = "bk-zeile";
    zeile.dataset.schluessel = klasse.schluessel;
    const daten = document.createElement("div");
    daten.className = "bk-daten";
    const name = document.createElement("strong");
    name.textContent = klasse.bezeichnung;
    name.dataset.bkName = "";
    name.tabIndex = -1;
    const schluessel = document.createElement("span");
    schluessel.className = "mono";
    schluessel.textContent = klasse.schluessel;
    const farbe = document.createElement("span");
    farbe.className = "hin";
    farbe.textContent = "Farbe: " + farbbezeichnung(klasse.farbe);
    daten.append(name, schluessel, farbe, baueVorschau(klasse.farbe));
    zeile.append(baueFarbpunkt(klasse.farbe), daten);
    if (mitAktionen) zeile.append(baueAktionen(klasse));
    return zeile;
  }

  function farbbezeichnung(farbe) {
    return kanbanE.klassen.farbnamen.get(farbe) ?? farbe;
  }

  function baueAktionen(klasse) {
    const aktionen = document.createElement("div");
    aktionen.className = "bk-aktionen";
    aktionen.append(
      baueKnopf(klasse, "aendern", "Ändern", " ändern", ausloeser => oeffneFormular(ansicht, klasse, ausloeser)),
      baueKnopf(klasse, "entfernen", "Entfernen", " entfernen", ausloeser => frageEntfernen(ansicht, klasse, ausloeser)));
    return aktionen;
  }

  function baueKnopf(klasse, aktion, text, beschriftung, beiKlick) {
    const knopf = document.createElement("button");
    knopf.type = "button";
    knopf.className = "btn";
    knopf.dataset.aktion = aktion;
    knopf.textContent = text;
    knopf.setAttribute("aria-label", "Klasse „" + klasse.bezeichnung + "“" + beschriftung);
    knopf.addEventListener("click", () => {
      if (knopf.getAttribute("aria-disabled") === "true" || ansicht?.sendet) return;
      beiKlick(knopf);
    });
    return knopf;
  }

  function baueFarbpunkt(farbe) {
    const punkt = document.createElement("span");
    punkt.className = "klasse-farbpunkt";
    punkt.setAttribute("aria-hidden", "true");
    kanbanE.klassen.setzeFarbe(punkt, farbe);
    return punkt;
  }

  function baueVorschau(farbe) {
    const vorschauen = document.createElement("div");
    vorschauen.className = "klasse-vorschauen";
    vorschauen.setAttribute("aria-hidden", "true");
    for (const [thema, name] of [["light", "hell"], ["dark", "dunkel"]]) {
      const karte = document.createElement("span");
      karte.className = "klasse-vorschau";
      karte.dataset.theme = thema;
      karte.textContent = "Login reparieren";
      kanbanE.klassen.setzeFarbe(karte, farbe);
      const thematisch = document.createElement("span");
      thematisch.className = "klasse-vorschauthema";
      const beschriftung = document.createElement("small");
      beschriftung.textContent = name;
      thematisch.append(beschriftung, karte);
      vorschauen.append(thematisch);
    }

    return vorschauen;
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

  // ---- Quelle: Auswahl ändert nichts, erst „Quelle übernehmen“ sendet; unveränderte Auswahl sendet nicht.

  function gewaehlteQuelle() {
    return quellenformularDomElement.querySelector('input[name="bk-quelle"]:checked')?.value ?? null;
  }

  quellenformularDomElement.addEventListener("change", ereignis => {
    if (ereignis.target.name !== "bk-quelle" || !ansicht) return;

    ansicht.auswahl = ereignis.target.value;
  });
  quellenformularDomElement.addEventListener("submit", ereignis => {
    ereignis.preventDefault();
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.sendet || kontext.klassen === null) return;

    const auswahl = gewaehlteQuelle();
    if (!QUELLENNAMEN.has(auswahl) || auswahl === kontext.quelle) return;

    kontext.auswahl = auswahl;
    // Wer von „eigene“ geht, bindet sich an den gesehenen Stand — auch an die leere Liste: legt eine zweite Sitzung inzwischen eine Klasse an, löscht der Wechsel sie nicht.
    if (kontext.quelle !== "eigene") {
      sendeQuelle(kontext, auswahl, undefined);
      return;
    }

    if (kontext.klassen.length === 0) {
      sendeQuelle(kontext, auswahl, []);
      return;
    }

    frageVerlust(kontext, auswahl, false);
  });

  // Die Rückfrage vor dem Verlust der eigenen Liste. Sie nennt, was der Mensch jetzt sieht, und merkt sich die Schlüssel dazu: nur diese Liste darf der Server verwerfen. Hat sie sich
  // inzwischen geändert (409), steht die Rückfrage mit dem neuen Verlust noch einmal da.
  function frageVerlust(kontext, auswahl, nachAenderung) {
    const gesehen = kontext.klassen.map(klasse => klasse.schluessel);
    const anzahl = gesehen.length;
    const vorsatz = nachAenderung ? TEXTE.listeGeaendert + " " : "";
    const verlust = vorsatz + (anzahl === 1 ? "Die eine eigene Klasse samt Bezeichnung und Farbe geht" : "Die " + anzahl + " eigenen Klassen samt Bezeichnungen und Farben gehen");
    if (auswahl === "vorgabe") {
      frage(kontext, "Zur Vorgabe wechseln?", verlust + " verloren. Karten behalten ihre Klasse. Fehlt der Schlüssel in der Vorgabe, erscheint er auf diesem Board als Text ohne Farbe.",
        "Zur Vorgabe wechseln", element("quelle-senden"), () => sendeQuelle(kontext, auswahl, gesehen));
    } else {
      frage(kontext, "Keine Klassen mehr führen?", verlust + " verloren. Karten behalten ihre Klasse. Sie erscheint auf diesem Board als Text ohne Farbe.",
        "Keine Klassen führen", element("quelle-senden"), () => sendeQuelle(kontext, auswahl, gesehen));
    }
  }

  async function sendeQuelle(kontext, quelle, gesehen) {
    const rumpf = { quelle, erwartet: gesehen };
    const antwort = await sende(kontext, "quelle", "PUT", "/klassenquelle", rumpf);
    if (antwort === null) return;

    if (antwort.status === 409 && antwort.inhalt?.fehler === "klasse.liste-geaendert") {
      await liesNach(kontext);
      if (!gilt(kontext)) return;

      const verliertNoch = kontext.quelle === "eigene" && kontext.klassen !== null && kontext.klassen.length > 0;
      if (verliertNoch) frageVerlust(kontext, quelle, true);
      else element("quelle-senden").focus({ preventScroll: true });
      return;
    }

    if (antwort.status === 200 && QUELLENNAMEN.has(antwort.inhalt?.quelle) && Array.isArray(antwort.inhalt.klassen)) {
      kontext.auswahl = antwort.inhalt.quelle;
      uebernimm(kontext, { klassenquelle: antwort.inhalt.quelle, klassen: antwort.inhalt.klassen }, { schluessel: "", aktion: "" });
      element("quelle-senden").focus({ preventScroll: true });
      return;
    }

    kontext.auswahl = kontext.quelle;
    zeichne(kontext);
    if (await behandleAllgemeinenFehler(kontext, antwort)) return;

    element("fehler").textContent = antwort.status === 0 ? TEXTE.unbestaetigt : TEXTE.allgemein;
    element("quelle-senden").focus({ preventScroll: true });
    if (antwort.status === 0) liesNach(kontext);
  }

  // ---- Rückfrage: modal, Startfokus auf „Abbrechen“, Escape und Abbrechen senden nichts und geben den Fokus zurück.

  function frage(kontext, titel, folge, knopftext, ausloeser, beiBestaetigt) {
    kontext.rueckfrage = { ausloeser, beiBestaetigt };
    element("rueckfrage-titel").textContent = titel;
    element("rueckfrage-folge").textContent = folge;
    element("rueckfrage-senden").textContent = knopftext;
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
    rueckfrage.beiBestaetigt();
  });

  // ---- Formular: Anlegen und Ändern der eigenen Liste; Eingaben und Fokus bleiben bei jeder Abweisung.

  function baueFarbwahl() {
    const behaelter = element("farben");
    for (const [farbe, name] of kanbanE.klassen.farbnamen) {
      const radio = document.createElement("input");
      radio.type = "radio";
      radio.name = "bk-farbe";
      radio.value = farbe;
      const wahl = document.createElement("label");
      wahl.className = "signal-farbwahl";
      wahl.append(radio, baueFarbpunkt(farbe), document.createTextNode(name));
      behaelter.append(wahl);
    }
  }

  function liesFarbwahl() {
    const auswahl = formularDomElement.querySelector('input[name="bk-farbe"]:checked')?.value ?? "";
    return auswahl === "eigen" ? hexDomElement.value : auswahl;
  }

  function zeigeFormularvorschau() {
    const farbe = liesFarbwahl().toLowerCase();
    const vorschau = element("formularvorschau");
    vorschau.replaceChildren();
    if (kanbanE.klassen.farbnamen.has(farbe) || /^#[0-9a-f]{6}$/.test(farbe)) vorschau.append(baueVorschau(farbe));
  }

  formularDomElement.addEventListener("input", ereignis => {
    if (ereignis.target === hexDomElement) eigeneFarbeDomElement.checked = true;
    zeigeFormularvorschau();
  });
  formularDomElement.addEventListener("change", zeigeFormularvorschau);

  function oeffneFormular(kontext, klasse, ausloeser) {
    if (!kontext || !gilt(kontext) || kontext.sendet || kontext.quelle !== "eigene") return;

    verbergeMeldung();
    formularDomElement.reset();
    leereFeldfehler();
    const istAendern = klasse !== null;
    kontext.formular = { art: istAendern ? "aendern" : "anlegen", klasse, ausloeser };
    element("formulartitel").textContent = istAendern ? "Klasse ändern" : "Klasse anlegen";
    element("senden").textContent = istAendern ? "Speichern" : "Anlegen";
    element("schluessel-hilfe").textContent = istAendern ? TEXTE.schluesselHilfeAlt : TEXTE.schluesselHilfeNeu;
    element("schluessel").readOnly = istAendern;
    if (istAendern) {
      element("schluessel").value = klasse.schluessel;
      element("bezeichnung").value = klasse.bezeichnung;
      if (kanbanE.klassen.farbnamen.has(klasse.farbe)) {
        formularDomElement.querySelector('input[name="bk-farbe"][value="' + klasse.farbe + '"]').checked = true;
      } else {
        hexDomElement.value = klasse.farbe;
        eigeneFarbeDomElement.checked = true;
      }

      setzeEntwurfWieder(kontext, klasse);
    }

    zeigeFormularvorschau();
    formularDomElement.hidden = false;
    element("anlegen").hidden = true;
    (istAendern ? element("bezeichnung") : element("schluessel")).focus();
  }

  // Nach einem 409 beim Ändern wird der eigene Entwurf (Bezeichnung, Farbe) einmal angeboten, wenn derselbe Mensch dieselbe Klasse wieder zum Ändern öffnet; die Felder zeigen ihn, gespeichert
  // wird erst mit „Speichern“ (gegen den frischen Stand, den die Seite beim Öffnen sieht).
  function setzeEntwurfWieder(kontext, klasse) {
    const entwurf = kontext.entwurf;
    kontext.entwurf = null;
    if (!entwurf || entwurf.schluessel !== klasse.schluessel) return;

    element("bezeichnung").value = entwurf.bezeichnung;
    const farbpunkt = kanbanE.klassen.farbnamen.has(entwurf.farbe) ? formularDomElement.querySelector('input[name="bk-farbe"][value="' + entwurf.farbe + '"]') : null;
    if (farbpunkt) {
      farbpunkt.checked = true;
    } else {
      hexDomElement.value = entwurf.farbe;
      eigeneFarbeDomElement.checked = true;
    }

    element("formularfehler").textContent = TEXTE.entwurfWieder;
  }

  function schliesseFormular(fokusZurueck) {
    const kontext = ansicht;
    const ausloeser = kontext?.formular?.ausloeser;
    if (kontext) kontext.formular = null;
    formularDomElement.hidden = true;
    leereFeldfehler();
    element("formularfehler").textContent = "";
    if (kontext?.quelle === "eigene") element("anlegen").hidden = false;
    if (fokusZurueck) {
      const ziel = ausloeser?.isConnected ? ausloeser : element("anlegen");
      if (!ziel.hidden) ziel.focus({ preventScroll: true });
    }
  }

  function leereFeldfehler() {
    for (const feld of ["schluessel", "bezeichnung", "farbe"]) {
      element(feld + "-fehler").textContent = "";
    }

    for (const eingabe of [element("schluessel"), element("bezeichnung"), hexDomElement]) {
      eingabe.removeAttribute("aria-invalid");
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

  async function sendeFormular(kontext, formular) {
    leereFeldfehler();
    element("formularfehler").textContent = "";
    const istAendern = formular.art === "aendern";
    const rumpf = { bezeichnung: element("bezeichnung").value, farbe: liesFarbwahl() };
    // Beim Ändern gehört dazu, was der Mensch beim Öffnen sah: der Server schreibt nur, was er geändert hat, und lässt ein Feld, das eine andere Sitzung inzwischen geändert hat, nicht blind überschreiben.
    if (istAendern) rumpf.erwartet = { bezeichnung: formular.klasse.bezeichnung, farbe: formular.klasse.farbe };
    else rumpf.schluessel = element("schluessel").value;
    const pfad = istAendern ? "/" + encodeURIComponent(formular.klasse.schluessel) : "";
    const antwort = await sende(kontext, formular.art, istAendern ? "PUT" : "POST", pfad, rumpf);
    if (antwort === null) return;

    if (antwort.status === (istAendern ? 200 : 201)) {
      const schluessel = istAendern ? formular.klasse.schluessel : antwort.inhalt?.schluessel;
      schliesseFormular(false);
      await liesNach(kontext, { fokus: { schluessel: String(schluessel ?? ""), aktion: "" } });
      return;
    }

    if (await behandleAllgemeinenFehler(kontext, antwort)) return;

    const code = antwort.inhalt?.fehler;
    if (antwort.status === 404 && code === "klasse.unbekannt") {
      schliesseFormular(false);
      zeigeMeldung(TEXTE.klasseWeg);
      await liesNach(kontext);
      if (gilt(kontext)) element("meldung").focus();
      return;
    }

    if (antwort.status === 409 && code === "klasse.geaendert") {
      if (istAendern) kontext.entwurf = { schluessel: formular.klasse.schluessel, bezeichnung: rumpf.bezeichnung, farbe: rumpf.farbe };
      schliesseFormular(false);
      zeigeMeldung(TEXTE.klasseAnderswoGeaendert);
      await liesNach(kontext);
      if (gilt(kontext)) element("meldung").focus();
      return;
    }

    if (antwort.status === 409 && code === "klasse.vorgabe-gilt") {
      schliesseFormular(false);
      zeigeMeldung(TEXTE.vorgabeGilt);
      await liesNach(kontext);
      if (gilt(kontext)) element("meldung").focus();
      return;
    }

    zeigeFormularfehler(antwort, code);
  }

  function zeigeFormularfehler(antwort, code) {
    const [feld, text] = FEHLER.get(code) ?? ["", antwort.status === 0 ? TEXTE.unbestaetigt : TEXTE.allgemein];
    if (feld !== "") {
      const eingabe = feld === "farbe" ? hexDomElement : element(feld);
      element(feld + "-fehler").textContent = text;
      eingabe.setAttribute("aria-invalid", "true");
      eingabe.focus();
      return;
    }

    element("formularfehler").textContent = text;
    element("formularfehler").focus();
    if (antwort.status === 0 && ansicht) liesNach(ansicht);
  }

  // ---- Entfernen: Rückfrage, danach der Fokus auf die nächste, sonst die vorige Zeile oder den stabilen Auslöser „Klasse anlegen“.

  function frageEntfernen(kontext, klasse, ausloeser) {
    if (!kontext || !gilt(kontext) || kontext.sendet || kontext.quelle !== "eigene") return;

    frage(kontext, "Klasse „" + klasse.bezeichnung + "“ entfernen?",
      "Die Klasse wird nur aus der Liste dieses Boards entfernt. Betroffene Karten zeigen hier weiterhin den Schlüssel „" + klasse.schluessel + "“, aber ohne Farbe.",
      "Klasse entfernen", ausloeser, () => entferne(kontext, klasse));
  }

  async function entferne(kontext, klasse) {
    const stelle = kontext.klassen.findIndex(kandidat => kandidat.schluessel === klasse.schluessel);
    const nachbar = kontext.klassen[stelle + 1] ?? kontext.klassen[stelle - 1];
    // Die Klasse, wie die Rückfrage sie genannt hat: eine inzwischen geänderte entfernt der Server nicht.
    const gesehen = "?bezeichnung=" + encodeURIComponent(klasse.bezeichnung) + "&farbe=" + encodeURIComponent(klasse.farbe);
    const antwort = await sende(kontext, "entfernen", "DELETE", "/" + encodeURIComponent(klasse.schluessel) + gesehen, undefined);
    if (antwort === null) return;

    if (antwort.status === 204) {
      await liesNach(kontext, { fokus: nachbar ? { schluessel: nachbar.schluessel, aktion: "" } : { anlegen: true } });
      return;
    }

    if (await behandleAllgemeinenFehler(kontext, antwort)) return;

    const code = antwort.inhalt?.fehler;
    const text = antwort.status === 404 && code === "klasse.unbekannt" ? TEXTE.klasseWeg
      : antwort.status === 409 && code === "klasse.vorgabe-gilt" ? TEXTE.vorgabeGilt
        : antwort.status === 409 && code === "klasse.geaendert" ? TEXTE.klasseGeaendert
          : antwort.status === 0 ? TEXTE.unbestaetigt : TEXTE.allgemein;
    zeigeMeldung(text);
    await liesNach(kontext);
    if (gilt(kontext)) element("meldung").focus();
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
    const url = "/api/boards/" + encodeURIComponent(kontext.slug) + (art === "quelle" ? "" : "/klassen") + pfad;
    const optionen = { method: methode };
    if (rumpf !== undefined) {
      optionen.headers = { "Content-Type": "application/json", Accept: "application/json" };
      optionen.body = JSON.stringify(rumpf);
    }

    const antwort = await seite.frage(url, optionen);
    if (!gilt(kontext)) return null;

    kontext.sendet = null;
    setzeSendesperre(false);
    setzeStatus("");
    return antwort;
  }

  function setzeSendesperre(sperren) {
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, sperren);
    kanbanE.maskenbausteine.sperreBeimSenden(quellenformularDomElement, sperren);
    for (const knopf of document.querySelectorAll("#bk-liste button, #bk-anlegen")) {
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

  element("neuladen").addEventListener("click", () => {
    if (ansicht) zeige();
  });

  baueFarbwahl();
  kanbanE.boardKlassen = { istRoute, zeige, verwirf };
}());
