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
    ["benutzer.kuerzel-vergeben", ["kuerzel", `Das Kürzel ist schon vergeben; ${vergebenHinweis}`]],
    ["benutzer.anmeldename-vergeben", ["anmeldename", `Der Anmeldename ist schon vergeben; ${vergebenHinweis}`]],
    ["recht.fehlt", ["", "Nur der Superadmin darf Benutzer verwalten."]]
  ]);
  const zustandstexte = new Map([["aktiv", "aktiv"], ["muss-passwort-aendern", "muss Passwort ändern"]]);
  const felder = ["anmeldename", "kuerzel", "name", "passwort"];
  const element = id => document.getElementById(id);
  const dialogDomElement = element("benutzer-anlegen-dialog");
  const formularDomElement = dialogDomElement.querySelector("form");
  const passwortDomElement = element("benutzer-passwort");
  let darfVerwalten = false;
  let leseKennung = 0;
  let gezeigteAdresse = "";
  let sendet = false;
  let suchzeitgeber = 0;

  function init() {
    element("benutzer-erneut").addEventListener("click", () => ladeListe());
    element("benutzer-suchfeld").addEventListener("input", beiSuchEingabe);
    element("benutzer-neu").addEventListener("click", oeffneAnlegen);
    element("benutzer-abbrechen").addEventListener("click", brichAb);
    element("benutzer-vorschlag-erzeugen").addEventListener("click", erzeugeVorschlag);
    element("benutzer-vorschlag-kopieren").addEventListener("click", kopiereVorschlag);
    dialogDomElement.addEventListener("cancel", brichAb);
    formularDomElement.addEventListener("submit", sende);
    bausteine.halteFokusImDialog(dialogDomElement);
    window.addEventListener("hashchange", folgeDerAdresse);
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
    ladeListe();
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
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    seite.setzeSichtbar("benutzer-ohne-recht", false);
  }

  function folgeDerAdresse() {
    const istNeueAdresseDerListe = istRoute() && darfVerwalten && window.location.hash !== gezeigteAdresse && gezeigteAdresse !== "";
    if (istNeueAdresseDerListe) {
      ladeListe();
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

  async function ladeListe() {
    const stand = liesAdresse();
    const adresse = bildeAdresse(stand);
    if (window.location.hash !== adresse) {
      history.replaceState(null, "", window.location.pathname + window.location.search + adresse);
    }

    gezeigteAdresse = adresse;
    const suchfeldDomElement = element("benutzer-suchfeld");
    if (document.activeElement !== suchfeldDomElement) {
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
    if (liste.eintraege.length === 0) {
      zeigeListenbereich("benutzer-leer");
      return;
    }

    element("benutzer-zeilen").replaceChildren(...liste.eintraege.map(baueZeile));
    const seitenstand = { seite: stand.seitennummer, proSeite: liste.proSeite, gesamt: liste.gesamt, einheit: "Benutzern" };
    bausteine.baueSeitenwaehler(element("benutzer-seiten"), seitenstand,
      neueSeite => wechsleAdresse({ suchtext: stand.suchtext, seitennummer: neueSeite }, true));
    zeigeListenbereich("benutzer-liste");
  }

  function zeigeListenbereich(sichtbar) {
    for (const id of ["benutzer-laedt", "benutzer-leer", "benutzer-ladefehler", "benutzer-liste"]) {
      element(id).hidden = id !== sichtbar;
    }

    element("benutzer-laedt").setAttribute("aria-busy", String(sichtbar === "benutzer-laedt"));
  }

  function baueZeile(eintrag) {
    const zeileDomElement = neuesElement("div", "benutzer-zeile");
    zeileDomElement.setAttribute("role", "row");
    zeileDomElement.dataset.kuerzel = eintrag.kuerzel;
    zeileDomElement.append(
      zelle("benutzer-name", "", eintrag.name, ""),
      zelle("", "Kürzel", eintrag.kuerzel, "mono"),
      zelle("", "Anmeldename", eintrag.anmeldename, "mono"),
      zelle("", "Zustand", zustandstext(eintrag.zustand), ""),
      zelle("", "Angelegt am", datumstext(eintrag.angelegtAm), ""));
    return zeileDomElement;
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

    const istFormfehler = antwort.status === 400;
    if (!istFormfehler) {
      leerePasswort();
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
    formularDomElement.setAttribute("aria-busy", String(laeuft));
    element("benutzer-anlegen").disabled = laeuft;
    if (laeuft) {
      element("benutzer-sendestatus").textContent = "Benutzer wird angelegt …";
      return;
    }

    element("benutzer-sendestatus").textContent = "";
  }

  function leerePasswort() {
    passwortDomElement.value = "";
    verdeckePasswort();
  }

  function verdeckePasswort() {
    passwortDomElement.type = "password";
    passwortDomElement.classList.remove("mono");
    element("benutzer-passwort-hilfe").textContent = "12 bis 128 Zeichen.";
    element("benutzer-vorschlag-kopieren").hidden = true;
    element("benutzer-vorschlag-status").textContent = "";
  }

  function erzeugeVorschlag() {
    const vorschlag = kanbanE.passwortvorschlag.erzeuge();
    if (vorschlag === "") {
      element("benutzer-vorschlag-status").textContent = "Kein Vorschlag möglich. Bitte erneut versuchen.";
      return;
    }

    passwortDomElement.value = vorschlag;
    passwortDomElement.type = "text";
    passwortDomElement.classList.add("mono");
    element("benutzer-passwort-hilfe").textContent = "20 Zeichen erzeugt. Gib das Passwort dem Benutzer weiter; es wird danach nicht mehr angezeigt.";
    element("benutzer-vorschlag-kopieren").hidden = false;
    element("benutzer-vorschlag-status").textContent = "";
  }

  async function kopiereVorschlag() {
    const statusDomElement = element("benutzer-vorschlag-status");
    try {
      await navigator.clipboard.writeText(passwortDomElement.value);
      statusDomElement.textContent = "Kopiert.";
    } catch (fehler) {
      statusDomElement.textContent = "Kopieren ging nicht. Markiere das Passwort und kopiere es von Hand.";
    }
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
