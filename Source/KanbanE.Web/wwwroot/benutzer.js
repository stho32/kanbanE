(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const route = "#/instanz/benutzer";
  const pfad = "/api/benutzer";
  const proSeite = 40;
  const hoechsteSuchlaenge = 64;
  const vergebenHinweis = "auch gelöschte Namen bleiben vergeben.";
  const meldungen = new Map([
    ["anmeldename.ungueltig", ["anmeldename", "Verwende 1 bis 64 Zeichen: A–Z, a–z, 0–9, Punkt, Unterstrich oder Bindestrich. Beginne und ende mit einem Buchstaben oder einer Ziffer."]],
    ["kuerzel.ungueltig", ["kuerzel", "Verwende 1 bis 8 Kleinbuchstaben (a–z) oder Ziffern."]],
    ["name.ungueltig", ["name", "Gib einen Namen mit 1 bis 200 Zeichen ohne Steuerzeichen ein."]],
    ["passwort.zu-kurz", ["passwort", "Das Passwort ist zu kurz. Verwende mindestens 12 Zeichen."]],
    ["passwort.zu-lang", ["passwort", "Das Passwort ist zu lang. Verwende höchstens 128 Zeichen."]],
    ["anfrage.zu-langsam", ["", "Die Übertragung hat zu lange gedauert. Sende die Benutzerdaten erneut."]],
    ["benutzer.kuerzel-vergeben", ["kuerzel", "Das Kürzel ist schon vergeben. Auch frühere Kürzel und Kürzel gelöschter Benutzer bleiben vergeben."]],
    ["benutzer.anmeldename-vergeben", ["anmeldename", `Der Anmeldename ist schon vergeben; ${vergebenHinweis}`]],
    ["recht.fehlt", ["", "Nur der Superadmin darf Benutzer verwalten."]]
  ]);
  const zustandstexte = new Map([["aktiv", "aktiv"], ["muss-passwort-aendern", "muss Passwort ändern"], ["geloescht", "gelöscht, Person stillgelegt"]]);
  const felder = ["anmeldename", "kuerzel", "name", "passwort"];
  const element = id => document.getElementById(id);
  const dialogDomElement = element("benutzer-anlegen-dialog");
  const formularDomElement = dialogDomElement.querySelector("form");
  const passwortDomElement = element("benutzer-passwort");
  const passwortfeld = bausteine.baueVorschlagsfeld({
    feldDomElement: passwortDomElement,
    hilfeDomElement: element("benutzer-passwort-hilfe"),
    erzeugenDomElement: element("benutzer-vorschlag-erzeugen"),
    kopierenDomElement: element("benutzer-vorschlag-kopieren"),
    statusDomElement: element("benutzer-vorschlag-status")
  });
  let darfVerwalten = false;
  let leseKennung = 0;
  let gezeigteAdresse = "";
  let sendet = false;
  let suchzeitgeber = 0;
  let letzteSeite = 1;
  let fokusNachDemLaden = null;

  function init() {
    element("benutzer-erneut").addEventListener("click", () => ladeListe());
    element("benutzer-suchfeld").addEventListener("input", beiSuchEingabe);
    element("benutzer-neu").addEventListener("click", oeffneAnlegen);
    element("benutzer-abbrechen").addEventListener("click", brichAb);
    element("benutzer-zur-letzten").addEventListener("click", wechsleZurLetztenSeite);
    dialogDomElement.addEventListener("cancel", brichAb);
    formularDomElement.addEventListener("submit", sende);
    bausteine.halteFokusImDialog(dialogDomElement);
    window.addEventListener("hashchange", folgeDerAdresse);
    // Ein Passwort im Klartext (Vorschlag) darf nicht aus dem Rückwärts-Cache zurückkehren: vor dem Einfrieren der Seite ist es weg,
    // in beiden Dialogen (verwirf schließt auch „Passwort neu setzen“).
    window.addEventListener("pagehide", verwirf);
  }

  function istRoute() {
    const hash = window.location.hash;
    return hash === route || hash.startsWith(route + "?");
  }

  function setzeVerwaltungsrecht(erlaubt) {
    darfVerwalten = erlaubt;
  }

  function zeige() {
    if (!darfVerwalten) {
      zeigeOhneRecht();
      return;
    }

    kanbanE.signale.zeigeRahmen("benutzer");
    element("benutzer-erfolg").textContent = "";
    element("benutzer-titel").focus();
    ladeListe(true);
  }

  function zeigeOhneRecht() {
    leseKennung += 1;
    seite.zeigeNur(["benutzer-ohne-recht"]);
    seite.setzeTitel("Benutzer");
    seite.setzeZustand("angemeldet");
    element("benutzer-ohne-recht-titel").focus();
  }

  function verwirf() {
    leseKennung += 1;
    gezeigteAdresse = "";
    window.clearTimeout(suchzeitgeber);
    fokusNachDemLaden = null;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    kanbanE.passwortNeuSetzen.verwirf();
    kanbanE.benutzerverlauf.verwirf();
    kanbanE.benutzerLoeschen.verwirf();
    kanbanE.kuerzelAendern.verwirf();
    seite.setzeSichtbar("benutzer-ohne-recht", false);
  }

  function folgeDerAdresse() {
    const istNeueAdresseDerListe = istRoute() && darfVerwalten && window.location.hash !== gezeigteAdresse && gezeigteAdresse !== "";
    if (istNeueAdresseDerListe) {
      window.clearTimeout(suchzeitgeber);
      ladeListe(true);
    }
  }

  function liesAdresse() {
    const abfrageteil = window.location.hash.slice(route.length + 1);
    const werte = new URLSearchParams(abfrageteil);
    let suchtext = "";
    const suchtexte = werte.getAll("q");
    const istSuchtextZulaessig = suchtexte.length === 1 && suchtexte[0].length <= hoechsteSuchlaenge && !/\p{Cc}/u.test(suchtexte[0]);
    if (istSuchtextZulaessig) {
      suchtext = suchtexte[0];
    }

    let seitennummer = 1;
    const seiten = werte.getAll("seite");
    const istSeiteZulaessig = seiten.length === 1 && /^[1-9][0-9]{0,8}$/.test(seiten[0]);
    if (istSeiteZulaessig) {
      seitennummer = Number(seiten[0]);
    }

    return { suchtext, seitennummer };
  }

  function bildeAdresse(stand) {
    const werte = new URLSearchParams();
    if (stand.suchtext !== "") {
      werte.set("q", stand.suchtext);
    }

    if (stand.seitennummer > 1) {
      werte.set("seite", String(stand.seitennummer));
    }

    const abfrageteil = werte.toString();
    if (abfrageteil === "") {
      return route;
    }

    return `${route}?${abfrageteil}`;
  }

  function wechsleAdresse(stand, alsNeuerVerlaufseintrag) {
    const adresse = window.location.pathname + window.location.search + bildeAdresse(stand);
    if (alsNeuerVerlaufseintrag) {
      history.pushState(null, "", adresse);
    } else {
      history.replaceState(null, "", adresse);
    }

    ladeListe();
  }

  function beiSuchEingabe(ereignis) {
    const suchtext = ereignis.currentTarget.value;
    window.clearTimeout(suchzeitgeber);
    suchzeitgeber = window.setTimeout(() => wechsleAdresse({ suchtext, seitennummer: 1 }, false), 250);
  }

  // Das Suchfeld folgt der Adresse, wenn sie von außen kam (Zurück, Vor, Aufruf); nach eigener Eingabe bleibt der Text, den der Mensch gerade tippt.
  async function ladeListe(folgtDerAdresse = false) {
    const stand = liesAdresse();
    const adresse = bildeAdresse(stand);
    if (window.location.hash !== adresse) {
      history.replaceState(null, "", window.location.pathname + window.location.search + adresse);
    }

    gezeigteAdresse = adresse;
    const suchfeldDomElement = element("benutzer-suchfeld");
    if (folgtDerAdresse || document.activeElement !== suchfeldDomElement) {
      suchfeldDomElement.value = stand.suchtext;
    }

    zeigeListenbereich("benutzer-laedt");
    const kennung = ++leseKennung;
    const werte = new URLSearchParams({ seite: String(stand.seitennummer), proSeite: String(proSeite) });
    if (stand.suchtext.trim() !== "") {
      werte.set("q", stand.suchtext);
    }

    const antwort = await seite.frage(`${pfad}?${werte}`, { cache: "no-store" });
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    wendeListenantwortAn(antwort, stand);
  }

  function wendeListenantwortAn(antwort, stand) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 403) {
      setzeVerwaltungsrecht(false);
      zeigeOhneRecht();
      return;
    }

    const istListe = antwort.status === 200 && Array.isArray(antwort.inhalt.eintraege);
    if (!istListe) {
      zeigeListenbereich("benutzer-ladefehler");
      return;
    }

    zeigeEintraege(antwort.inhalt, stand);
  }

  function zeigeEintraege(liste, stand) {
    if (liste.eintraege.length === 0 && liste.gesamt > 0) {
      zeigeHinterDerLetztenSeite(liste, stand);
      return;
    }

    if (liste.eintraege.length === 0) {
      zeigeListenbereich("benutzer-leer");
      fokussiereNachDemLaden(stand, false);
      return;
    }

    element("benutzer-zeilen").replaceChildren(...liste.eintraege.map(baueZeile));
    const seitenstand = { seite: stand.seitennummer, proSeite: liste.proSeite, gesamt: liste.gesamt, einheit: "Benutzern" };
    bausteine.baueSeitenwaehler(element("benutzer-seiten"), seitenstand,
      neueSeite => wechsleAdresse({ suchtext: stand.suchtext, seitennummer: neueSeite }, true));
    zeigeListenbereich("benutzer-liste");
    fokussiereNachDemLaden(stand, true);
  }

  function zeigeHinterDerLetztenSeite(liste, stand) {
    letzteSeite = Math.max(1, Math.ceil(liste.gesamt / liste.proSeite));
    let seitenwort = "Seiten";
    if (letzteSeite === 1) {
      seitenwort = "Seite";
    }

    element("benutzer-ausserhalb-text").textContent = `Seite ${stand.seitennummer} gibt es nicht. Es gibt ${letzteSeite} ${seitenwort}.`;
    zeigeListenbereich("benutzer-ausserhalb");
    fokussiereNachDemLaden(stand, false);
  }

  function wechsleZurLetztenSeite() {
    wechsleAdresse({ suchtext: liesAdresse().suchtext, seitennummer: letzteSeite }, false);
  }

  function zeigeListenbereich(sichtbar) {
    for (const id of ["benutzer-laedt", "benutzer-leer", "benutzer-ausserhalb", "benutzer-ladefehler", "benutzer-liste"]) {
      element(id).hidden = id !== sichtbar;
    }

    element("benutzer-laedt").setAttribute("aria-busy", String(sichtbar === "benutzer-laedt"));
  }

  function baueZeile(eintrag) {
    const zeileDomElement = neuesElement("div", "benutzer-zeile");
    zeileDomElement.setAttribute("role", "row");
    zeileDomElement.tabIndex = -1;
    zeileDomElement.dataset.kuerzel = eintrag.kuerzel;
    const istGeloescht = eintrag.zustand === "geloescht";
    if (istGeloescht) {
      zeileDomElement.classList.add("benutzer-zeile-geloescht");
    }

    zeileDomElement.append(
      zelle("benutzer-name", "", eintrag.name, ""),
      zelle("", "Kürzel", eintrag.kuerzel, "mono"),
      zelle("", "Anmeldename", eintrag.anmeldename, "mono"),
      zustandszelle(eintrag),
      zelle("", "Angelegt am", datumstext(eintrag.angelegtAm), ""),
      aktionszelle(eintrag, istGeloescht));
    return zeileDomElement;
  }

  // Der Hinweis steht nur, solange das Board noch keinen Administrator hat; die Liste liefert nur solche Boards.
  function zustandszelle(eintrag) {
    const zelleDomElement = zelle("", "Zustand", zustandstext(eintrag.zustand), "");
    let verwaiste = [];
    if (Array.isArray(eintrag.verwaisteBoards)) {
      verwaiste = eintrag.verwaisteBoards;
    }

    for (const board of verwaiste) {
      zelleDomElement.append(neuesElement("span", "benutzer-hinweis", `Board „${board.titel}“ verwaltest du, bis ein Admin benannt ist.`));
    }

    return zelleDomElement;
  }

  // Das Passwort des Superadmin setzt nur er selbst oder der Notweg am Server; den Verlauf gibt es bei jedem Benutzer.
  // Den Superadmin und bereits Gelöschte kann niemand löschen, und ein Gelöschter bekommt kein neues Passwort.
  // Den Superadmin erkennt die Liste am Feld istSuperadmin, nie am Kürzel: es ist änderbar (R00052).
  function aktionszelle(eintrag, istGeloescht) {
    const zelleDomElement = neuesElement("span", "benutzer-aktionen");
    zelleDomElement.setAttribute("role", "cell");
    const istSuperadmin = eintrag.istSuperadmin === true;
    if (!istGeloescht) {
      zelleDomElement.append(aktionsknopf("kuerzel", "Kürzel ändern", eintrag, oeffneKuerzelAendern));
    }

    if (!istSuperadmin && !istGeloescht) {
      zelleDomElement.append(aktionsknopf("passwort", "Passwort setzen", eintrag, oeffnePasswortSetzen));
    }

    zelleDomElement.append(aktionsknopf("verlauf", "Verlauf", eintrag, oeffneVerlauf));
    if (!istSuperadmin && !istGeloescht) {
      zelleDomElement.append(aktionsknopf("loeschen", "Löschen", eintrag, oeffneLoeschen));
    }

    return zelleDomElement;
  }

  function aktionsknopf(aktion, text, eintrag, beimKlick) {
    const knopfDomElement = neuesElement("button", "btn", text);
    knopfDomElement.type = "button";
    knopfDomElement.dataset.aktion = aktion;
    // Der Name steht nur als vorgelesener Text im Knopf, nie in einem Attribut (Fremdtext bleibt Text).
    knopfDomElement.append(neuesElement("span", "benutzer-vorgelesen", ` · ${eintrag.name} (${eintrag.kuerzel})`));
    knopfDomElement.addEventListener("click", ereignis => beimKlick(eintrag, ereignis.currentTarget));
    return knopfDomElement;
  }

  function oeffnePasswortSetzen(eintrag, knopfDomElement) {
    kanbanE.passwortNeuSetzen.oeffne({
      kuerzel: eintrag.kuerzel,
      name: eintrag.name,
      ausloeserDomElement: knopfDomElement,
      nachErfolg: name => {
        element("benutzer-erfolg").textContent = `Das Passwort von ${name} wurde neu gesetzt.`;
        ladeNachAktion({ kuerzel: eintrag.kuerzel, aktion: "passwort" });
      },
      nachUnbekannt: () => ladeListe(),
      nachAbgelaufenerSitzung: () => kanbanE.anmeldung.zeigeSitzungAbgelaufen()
    });
  }

  function oeffneKuerzelAendern(eintrag, knopfDomElement) {
    element("benutzer-erfolg").textContent = "";
    kanbanE.personen.oeffnePersonenkuerzel({
      kuerzel: eintrag.kuerzel,
      name: eintrag.name,
      ausloeserDomElement: knopfDomElement,
      nachErfolg: (kuerzel, name) => {
        element("benutzer-erfolg").textContent = `„${name}“ heißt jetzt ${kuerzel}.`;
        ladeNachAktion({ kuerzel, aktion: "kuerzel" });
      },
      nachNeuLaden: () => {
        ladeNachAktion({ kuerzel: eintrag.kuerzel, aktion: "kuerzel" });
      },
      nachAbgelaufenerSitzung: () => kanbanE.anmeldung.zeigeSitzungAbgelaufen()
    });
  }

  function oeffneVerlauf(eintrag, knopfDomElement) {
    kanbanE.benutzerverlauf.oeffne({
      kuerzel: eintrag.kuerzel,
      name: eintrag.name,
      ausloeserDomElement: knopfDomElement,
      nachAbgelaufenerSitzung: () => kanbanE.anmeldung.zeigeSitzungAbgelaufen()
    });
  }

  function oeffneLoeschen(eintrag, knopfDomElement) {
    kanbanE.benutzerLoeschen.oeffne({
      kuerzel: eintrag.kuerzel,
      name: eintrag.name,
      ausloeserDomElement: knopfDomElement,
      nachErfolg: name => {
        element("benutzer-erfolg").textContent = `${name} wurde gelöscht.`;
        ladeNachAktion({ kuerzel: eintrag.kuerzel, aktion: null });
      },
      nachBereitsGeloescht: () => {
        ladeNachAktion({ kuerzel: eintrag.kuerzel, aktion: null });
      },
      nachUnbekannt: () => ladeListe(),
      nachAbgelaufenerSitzung: () => kanbanE.anmeldung.zeigeSitzungAbgelaufen()
    });
  }

  // Der Dialog ist zu, die Liste lädt: der Fokus wartet auf der Überschrift, nie auf BODY (WCAG 2.4.3).
  function ladeNachAktion(ziel) {
    fokusNachDemLaden = ziel;
    element("benutzer-titel").focus();
    ladeListe();
  }

  // Der Fokus folgt dem Benutzer über sein Kürzel, nicht über die Position: die neu geladene Liste kann anders geordnet sein.
  // Fehlt die Zeile, weil die Suche sie ausblendet oder die Liste leer ist, steht er im Suchfeld; fehlt sie nur auf dieser Seite, auf dem Titel.
  function fokussiereNachDemLaden(stand, hatZeilen) {
    const gemerkt = fokusNachDemLaden;
    fokusNachDemLaden = null;
    if (gemerkt === null) {
      return;
    }

    const zeilen = Array.from(element("benutzer-zeilen").children);
    const zeileDomElement = hatZeilen ? zeilen.find(kandidatDomElement => kandidatDomElement.dataset.kuerzel === gemerkt.kuerzel) : undefined;
    if (zeileDomElement === undefined) {
      if (!hatZeilen || stand.suchtext.trim() !== "") {
        element("benutzer-suchfeld").focus();
        return;
      }

      element("benutzer-titel").focus();
      return;
    }

    // Nach einer Aktion mit Knopf zurück auf diesen Knopf; nach dem Löschen gibt es keinen Knopf mehr, dann auf die Zeile.
    if (gemerkt.aktion === null) {
      zeileDomElement.focus({ preventScroll: false });
      return;
    }

    const knopfDomElement = zeileDomElement.querySelector(`button[data-aktion="${gemerkt.aktion}"]`);
    knopfDomElement.focus({ preventScroll: false });
  }

  function zelle(klasse, feldname, wert, wertklasse) {
    const zelleDomElement = neuesElement("span", klasse);
    zelleDomElement.setAttribute("role", "cell");
    if (feldname !== "") {
      const feldnameDomElement = neuesElement("span", "benutzer-feldname", feldname);
      feldnameDomElement.setAttribute("aria-hidden", "true");
      zelleDomElement.append(feldnameDomElement);
    }

    zelleDomElement.append(neuesElement("span", wertklasse, wert));
    return zelleDomElement;
  }

  function zustandstext(zustand) {
    const text = zustandstexte.get(zustand);
    if (text === undefined) {
      return String(zustand);
    }

    return text;
  }

  function datumstext(zeitpunkt) {
    const datum = new Date(zeitpunkt);
    if (Number.isNaN(datum.getTime())) {
      return "";
    }

    return datum.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
  }

  function oeffneAnlegen() {
    if (!darfVerwalten || dialogDomElement.open) {
      return;
    }

    leereDialog();
    element("benutzer-erfolg").textContent = "";
    bausteine.oeffneDialog(dialogDomElement, element("benutzer-anmeldename"));
  }

  function leereDialog() {
    formularDomElement.reset();
    verdeckePasswort();
    leereMeldungen();
    setzeSendend(false);
    element("benutzer-anlegen").hidden = false;
    element("benutzer-abbrechen").textContent = "Abbrechen";
  }

  function brichAb(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, element("benutzer-neu"));
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    leereMeldungen();
    const eingaben = Object.fromEntries(felder.map(feld => [feld, element(`benutzer-${feld}`).value]));
    setzeSendend(true);
    const antwort = await seite.frage(pfad, {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify(eingaben)
    });
    setzeSendend(false);
    if (!dialogDomElement.open || !istRoute()) {
      return;
    }

    wendeAnlegeantwortAn(antwort, eingaben.name);
  }

  function wendeAnlegeantwortAn(antwort, name) {
    if (antwort.status === 201) {
      leereDialog();
      bausteine.schliesseDialog(dialogDomElement, element("benutzer-neu"));
      element("benutzer-erfolg").textContent = `${name.trim()} wurde angelegt.`;
      ladeListe();
      return;
    }

    if (antwort.status === 401) {
      leereDialog();
      bausteine.schliesseDialog(dialogDomElement, null);
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    const behaeltPasswort = antwort.status === 400 || antwort.status === 408;
    if (!behaeltPasswort) {
      leerePasswort();
    }

    if (antwort.status === 403) {
      element("benutzer-anlegen").hidden = true;
      element("benutzer-abbrechen").textContent = "Schließen";
    }

    zeigeAbweisung(antwort);
  }

  function zeigeAbweisung(antwort) {
    if (antwort.status === 0) {
      zeigeDialogmeldung("Anlegen fehlgeschlagen. Der Benutzer kann trotzdem angelegt worden sein. Prüfe die Liste nach dem Schließen oder gib das Passwort für einen neuen Versuch erneut ein.");
      return;
    }

    let code = antwort.inhalt.fehler;
    if (typeof code !== "string" || code === "") {
      code = `http-${antwort.status}`;
    }

    const meldung = bausteine.bildeFehlermeldung(meldungen, code, "Der Benutzer konnte nicht angelegt werden.");
    if (meldung.feld === "") {
      zeigeDialogmeldung(meldung.text);
      return;
    }

    zeigeFeldfehler(meldung.feld, meldung.text);
  }

  function zeigeDialogmeldung(text) {
    const meldungDomElement = element("benutzer-dialogmeldung");
    meldungDomElement.textContent = text;
    meldungDomElement.hidden = false;
    meldungDomElement.focus();
  }

  function zeigeFeldfehler(feld, text) {
    const fehlerDomElement = element(`benutzer-${feld}-fehler`);
    fehlerDomElement.textContent = text;
    fehlerDomElement.hidden = false;
    const eingabeDomElement = element(`benutzer-${feld}`);
    eingabeDomElement.setAttribute("aria-invalid", "true");
    eingabeDomElement.focus();
  }

  function leereMeldungen() {
    element("benutzer-dialogmeldung").hidden = true;
    for (const feld of felder) {
      element(`benutzer-${feld}-fehler`).hidden = true;
      element(`benutzer-${feld}`).removeAttribute("aria-invalid");
    }
  }

  function setzeSendend(laeuft) {
    sendet = laeuft;
    bausteine.sperreBeimSenden(formularDomElement, laeuft);
    passwortfeld.sperre(laeuft);
    if (laeuft) {
      element("benutzer-sendestatus").textContent = "Benutzer wird angelegt …";
      return;
    }

    element("benutzer-sendestatus").textContent = "";
  }

  function leerePasswort() {
    passwortfeld.leere();
  }

  function verdeckePasswort() {
    passwortfeld.verdecke();
  }

  function neuesElement(tag, klasse, text = "") {
    const domElement = document.createElement(tag);
    if (klasse !== "") {
      domElement.className = klasse;
    }

    domElement.textContent = text;
    return domElement;
  }

  kanbanE.benutzer = { istRoute, setzeVerwaltungsrecht, zeige, verwirf };
  init();
}());
