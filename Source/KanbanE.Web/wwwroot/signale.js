(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const weg = "/api/signale";
  const route = "#/instanz/signale";
  const farbnamen = new Map([
    ["yellow", "Gelb"], ["amber", "Bernstein"], ["orange", "Orange"], ["red", "Rot"],
    ["rose", "Rosé"], ["pink", "Pink"], ["magenta", "Magenta"], ["violet", "Violett"],
    ["indigo", "Indigo"], ["blue", "Blau"], ["sky", "Himmelblau"], ["cyan", "Türkis"],
    ["teal", "Petrol"], ["green", "Grün"], ["lime", "Limette"], ["grey", "Grau"]
  ]);
  const abweisungen = new Map([
    ["signal.schluessel-ungueltig", ["schluessel", "Der Schlüssel ist ungültig. Erlaubt sind Kleinbuchstaben, Ziffern und Bindestriche, 1 bis 24 Zeichen; er beginnt mit einem Buchstaben."]],
    ["signal.schluessel-reserviert", ["schluessel", "Der Schlüssel ist reserviert. „due“ und „any“ vergibt die Anwendung selbst."]],
    ["signal.bezeichnung-ungueltig", ["bezeichnung", "Die Bezeichnung braucht 1 bis 60 Zeichen ohne Steuer- und Zeilenumbruchzeichen."]],
    ["signal.farbe-ungueltig", ["farbe", "Die Farbe gibt es nicht. Wähle eine der 16 Farben."]],
    ["anfrage.ungueltig", ["", "Die Anfrage war unvollständig. Bitte erneut versuchen."]],
    ["anfrage.kein-json", ["", "Die Anfrage war unvollständig. Bitte erneut versuchen."]],
    ["signal.schluessel-vergeben", ["schluessel", "Den Schlüssel gibt es schon. Wähle einen anderen."]],
    ["signal.bezeichnung-vergeben", ["bezeichnung", "Die Bezeichnung ist schon vergeben. Groß- und Kleinschreibung zählt nicht."]],
    ["signal.zu-viele", ["", "Es sind schon 50 Signale eingerichtet. Mehr gehen nicht; entferne zuerst eines."]],
    ["signal.eingebaut", ["", "„Fällig“ ist eingebaut und lässt sich nicht ändern oder entfernen."]]
  ]);
  const vorgaenge = {
    anlegen: { methode: "POST", status: 201, getan: "angelegt", knopf: "Signal anlegen", sendet: "Wird angelegt …", ansage: "Signal wird angelegt …" },
    aendern: { methode: "PUT", status: 200, getan: "geändert", knopf: "Änderung speichern", sendet: "Wird gespeichert …", ansage: "Änderung wird gespeichert …" },
    entfernen: { methode: "DELETE", status: 204, getan: "entfernt", knopf: "Entfernen", sendet: "Wird entfernt …", ansage: "Signal wird entfernt …" }
  };
  const element = id => document.getElementById(id);
  const formulardialog = element("signal-formulardialog");
  const entferndialog = element("signal-entfernen-dialog");
  const farbgruppe = formulardialog.querySelector(".signal-farbgruppe");
  let darfPflegen = false;
  let leseKennung = 0;
  let offeneAktion = null;

  function init() {
    element("signale-bereich").addEventListener("change", wechsleBereich);
    element("signale-erneut").addEventListener("click", () => ladeListe());
    element("signal-neu").addEventListener("click", ereignis => oeffneFormular("anlegen", ereignis.currentTarget));
    for (const dialog of [formulardialog, entferndialog]) {
      dialog.querySelector("form").addEventListener("submit", sende);
      dialog.querySelector("[data-signal-abbrechen]").addEventListener("click", brichAb);
      dialog.addEventListener("cancel", brichAb);
    }

    baueFarbwahl();
  }

  function wechsleBereich(ereignis) {
    switch (ereignis.currentTarget.value) {
      case "#/instanz/anwendungen":
        element("instanz-anwendungen-link").click();
        return;
      case "#/instanz/git-remotes":
        element("instanz-git-remotes-link").click();
        return;
      case "#/instanz/transkripte":
        element("instanz-transkripte-link").click();
        return;
      case "#/instanz/nummernkreise":
        element("instanz-nummernkreise-link").click();
        return;
      case "#/instanz/klassen":
        element("instanz-klassen-link").click();
        return;
      case "#/benutzer":
        element("instanz-benutzer-link").click();
        return;
      case "#/instanz/ablage":
        element("instanz-ablageordner-link").click();
        return;
      case route:
        element("instanz-signale-link").click();
        return;
      default:
        return;
    }
  }

  function istRoute() {
    return window.location.hash === route;
  }

  function setzePflegerecht(erlaubt) {
    darfPflegen = erlaubt;
    element("signale-kontoeintrag").hidden = !erlaubt;
    element("signale-superadmin").hidden = !erlaubt || element("instanz-signale").hidden;
    aktualisierePflegeknoepfe();
  }

  function aktualisierePflegeknoepfe() {
    element("signal-neu").hidden = !darfPflegen || element("signale-liste").hidden;
    element("signal-zeilen").querySelectorAll(".signal-zeile-aktionen").forEach(aktionen => {
      aktionen.hidden = !darfPflegen;
    });
  }

  function zeige() {
    zeigeRahmen("signale");
    verbergeMeldungen();
    fokussiereTitel();
    ladeListe();
  }

  function zeigeRahmen(bereich) {
    seite.zeigeNur(["instanz-signale"]);
    seite.setzeTitel("Einstellungen der Instanz");
    seite.setzeZustand("angemeldet");
    element("signale-hauptnavigation").hidden = false;
    element("signale-superadmin").hidden = !darfPflegen;
    for (const abschnitt of ["signale", "klassen", "anwendungen", "git-remotes", "transkripte", "nummernkreise", "ablageordner"]) {
      element(`${abschnitt}-inhalt`).hidden = abschnitt !== bereich;
      element(`instanz-${abschnitt}-link`).removeAttribute("aria-current");
    }

    const aktiv = element(`instanz-${bereich}-link`);
    aktiv.setAttribute("aria-current", "page");
    element("signale-bereich").value = aktiv.getAttribute("href");
  }

  function fokussiereTitel() {
    element("signale-titel").focus();
  }

  function verwirf() {
    leseKennung += 1;
    schliesseAktion(false);
    element("signale-hauptnavigation").hidden = true;
    element("signale-superadmin").hidden = true;
  }

  async function ladeListe(fokusSchluessel) {
    const kennung = ++leseKennung;
    zeigeListenbereich("signale-laedt");
    const antwort = await seite.frage(weg, { cache: "no-cache" });
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.signale)) {
      zeigeListenbereich("signale-ladefehler");
      element("signale-erneut").focus();
      return;
    }

    const signale = antwort.inhalt.signale;
    const zeilen = signale.map(baueZeile);
    element("signal-zeilen").replaceChildren(...zeilen);
    const anzahl = signale.filter(signal => !signal.eingebaut).length;
    element("signal-anzahl").textContent = `${anzahl} von höchstens 50 eingerichtet. „Fällig“ zählt nicht mit.`;
    zeigeListenbereich("signale-liste");
    if (fokusSchluessel !== undefined) {
      fokussiereZeile(zeilen, fokusSchluessel);
    }
  }

  function zeigeListenbereich(sichtbar) {
    for (const id of ["signale-laedt", "signale-ladefehler", "signale-liste"]) {
      element(id).hidden = id !== sichtbar;
    }

    element("signale-laedt").setAttribute("aria-busy", String(sichtbar === "signale-laedt"));
    aktualisierePflegeknoepfe();
  }

  function fokussiereZeile(zeilen, schluessel) {
    const zeile = zeilen.find(kandidat => kandidat.dataset.schluessel === schluessel);
    if (zeile) {
      zeile.querySelector("[data-signalname]").focus();
      return;
    }

    if (darfPflegen) {
      element("signal-neu").focus();
    }
  }

  function baueZeile(signal) {
    const zeile = neuesElement("li", "signal-zeile");
    zeile.dataset.schluessel = signal.schluessel;
    const inhalt = neuesElement("div", "signal-zeile-inhalt");
    const bezeichnung = document.createElement("strong");
    bezeichnung.dataset.signalname = "";
    bezeichnung.tabIndex = -1;
    bezeichnung.textContent = signal.bezeichnung;
    const schluessel = neuesElement("span", "mono");
    schluessel.textContent = signal.schluessel;
    inhalt.append(bezeichnung, schluessel);
    zeile.append(farbpunkt(signal.farbe), inhalt);
    if (signal.eingebaut) {
      const hinweis = neuesElement("span", "lbl");
      hinweis.textContent = "eingebaut";
      inhalt.append(hinweis);
    } else {
      baueZeilenauswahl(zeile, signal);
    }

    return zeile;
  }

  function baueZeilenauswahl(zeile, signal) {
    const aktionen = neuesElement("div", "signal-zeile-aktionen");
    const aendern = aktionsknopf("Ändern", ausloeser => oeffneFormular("aendern", ausloeser, signal));
    const entfernen = aktionsknopf("Entfernen", ausloeser => bestaetigeEntfernen(ausloeser, signal));
    aendern.setAttribute("aria-label", `Signal „${signal.bezeichnung}“ ändern`);
    entfernen.setAttribute("aria-label", `Signal „${signal.bezeichnung}“ entfernen`);
    aktionen.append(aendern, entfernen);
    zeile.append(aktionen);
  }

  function aktionsknopf(text, beimKlick) {
    const knopf = neuesElement("button", "btn");
    knopf.type = "button";
    knopf.textContent = text;
    knopf.addEventListener("click", ereignis => beimKlick(ereignis.currentTarget));
    return knopf;
  }

  function baueFarbwahl() {
    for (const [farbe, name] of farbnamen) {
      const wahl = neuesElement("label", "signal-farbwahl");
      const radio = document.createElement("input");
      radio.type = "radio";
      radio.name = "farbe";
      radio.value = farbe;
      radio.setAttribute("aria-describedby", "signal-farbe-fehler");
      wahl.append(radio, farbpunkt(farbe), document.createTextNode(name));
      element("signal-farben").append(wahl);
    }
  }

  function neuesElement(tag, klasse) {
    const domElement = document.createElement(tag);
    domElement.className = klasse;
    return domElement;
  }

  function farbpunkt(farbe) {
    const punkt = neuesElement("span", "signal-farbpunkt");
    punkt.setAttribute("aria-hidden", "true");
    if (farbnamen.has(farbe)) {
      punkt.style.setProperty("--signal-linienfarbe", `var(--kd-c-${farbe}-line)`);
    }

    return punkt;
  }

  function oeffneFormular(art, ausloeser, signal) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    const istAendern = art === "aendern";
    element("signal-formular").reset();
    leereFeldfehler();
    element("signal-formularfehler").hidden = true;
    const schluessel = element("signal-schluessel");
    const bezeichnung = element("signal-bezeichnung");
    schluessel.readOnly = istAendern;
    let fokus = schluessel;
    let titel = "Signal anlegen";
    if (istAendern) {
      schluessel.value = signal.schluessel;
      bezeichnung.value = signal.bezeichnung;
      element("signal-formular").elements.farbe.value = signal.farbe;
      fokus = bezeichnung;
      titel = "Signal ändern";
    }

    element("signal-formulartitel").textContent = titel;
    oeffneAktion({ art, ausloeser, signal, dialog: formulardialog, knopf: element("signal-speichern"),
      fehler: element("signal-formularfehler") }, fokus);
  }

  function bestaetigeEntfernen(ausloeser, signal) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    element("signal-entfernen-titel").textContent = `Signal „${signal.bezeichnung}“ entfernen?`;
    element("signal-entfernen-schluessel").textContent = signal.schluessel;
    element("signal-entfernen-fehler").hidden = true;
    oeffneAktion({ art: "entfernen", ausloeser, signal, dialog: entferndialog, knopf: element("signal-entfernen-absenden"),
      fehler: element("signal-entfernen-fehler") }, element("signal-entfernen-abbrechen"));
  }

  function oeffneAktion(aktion, fokus) {
    verbergeMeldungen();
    offeneAktion = aktion;
    zeigeSendend(aktion, false);
    aktion.dialog.showModal();
    fokus.focus();
  }

  function brichAb(ereignis) {
    ereignis.preventDefault();
    if (offeneAktion && !offeneAktion.sendet) {
      schliesseAktion(true);
    }
  }

  function schliesseAktion(fokusZurueck) {
    const aktion = offeneAktion;
    if (!aktion) {
      return;
    }

    if (aktion.sendet) {
      zeigeSendend(aktion, false);
    }
    offeneAktion = null;
    aktion.dialog.close();
    if (fokusZurueck) {
      aktion.ausloeser.focus();
    }
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    const aktion = offeneAktion;
    if (!aktion || aktion.sendet) {
      return;
    }

    leereFeldfehler();
    aktion.fehler.hidden = true;
    const anfrage = baueAnfrage(aktion);
    if (!anfrage) {
      zeigeAbweisung(aktion, "signal.schluessel-reserviert");
      return;
    }

    zeigeSendend(aktion, true);
    const antwort = await seite.frage(anfrage.pfad, anfrage.optionen);
    if (offeneAktion !== aktion || !istRoute()) {
      return;
    }

    zeigeSendend(aktion, false);
    wendeAntwortAn(aktion, antwort);
  }

  function baueAnfrage(aktion) {
    const optionen = { method: vorgaenge[aktion.art].methode };
    if (aktion.art === "entfernen") {
      return { pfad: pfadFuer(aktion.signal), optionen };
    }

    const felder = element("signal-formular").elements;
    const inhalt = { bezeichnung: felder.bezeichnung.value, farbe: felder.farbe.value };
    let pfad = weg;
    if (aktion.art === "anlegen") {
      const schluessel = felder.schluessel.value;
      if (schluessel === "any" || schluessel === "due") {
        return null;
      }

      inhalt.schluessel = schluessel;
    } else {
      pfad = pfadFuer(aktion.signal);
    }

    optionen.headers = { "Content-Type": "application/json", Accept: "application/json" };
    optionen.body = JSON.stringify(inhalt);
    return { pfad, optionen };
  }

  function pfadFuer(signal) {
    return `${weg}/${encodeURIComponent(signal.schluessel)}`;
  }

  function zeigeSendend(aktion, sendet) {
    aktion.sendet = sendet;
    const formular = aktion.dialog.querySelector("form");
    kanbanE.maskenbausteine.sperreBeimSenden(formular, sendet);

    const vorgang = vorgaenge[aktion.art];
    const ansage = aktion.dialog.querySelector("[data-signal-sendestatus]");
    if (sendet) {
      ansage.textContent = vorgang.ansage;
      aktion.knopf.textContent = vorgang.sendet;
      return;
    }

    ansage.textContent = "";
    aktion.knopf.textContent = vorgang.knopf;
  }

  function wendeAntwortAn(aktion, antwort) {
    const vorgang = vorgaenge[aktion.art];
    if (antwort.status === vorgang.status) {
      let signal = antwort.inhalt;
      if (aktion.art === "entfernen") {
        signal = aktion.signal;
      }

      schliesseAktion(false);
      zeigeMeldung("signale-erfolg", `Signal „${signal.bezeichnung}“ ${vorgang.getan}.`);
      ladeListe(signal.schluessel);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 403 && antwort.inhalt.fehler === "recht.fehlt") {
      schliesseAktion(false);
      setzePflegerecht(false);
      const meldung = element("signale-fehler-403");
      meldung.hidden = false;
      meldung.focus();
      return;
    }

    if (antwort.status === 404 && antwort.inhalt.fehler === "signal.unbekannt") {
      schliesseAktion(false);
      zeigeMeldung("signale-meldung", "Das Signal gibt es nicht mehr.").focus();
      ladeListe();
      return;
    }

    zeigeAbweisung(aktion, antwort.inhalt.fehler);
  }

  function zeigeAbweisung(aktion, code) {
    const [feld, text] = abweisungen.get(code) ||
      ["", `Das Signal konnte nicht ${vorgaenge[aktion.art].getan} werden. Bitte erneut versuchen.`];
    if (feld && aktion.art !== "entfernen") {
      zeigeFeldfehler(feld, text);
      return;
    }

    aktion.fehler.textContent = text;
    aktion.fehler.hidden = false;
    aktion.fehler.focus();
  }

  function zeigeFeldfehler(feld, text) {
    zeigeMeldung(`signal-${feld}-fehler`, text);
    if (feld === "farbe") {
      farbgruppe.setAttribute("aria-invalid", "true");
      const radio = farbgruppe.querySelector(":checked") || farbgruppe.querySelector("input");
      radio.focus();
      return;
    }

    const eingabe = element(`signal-${feld}`);
    eingabe.setAttribute("aria-invalid", "true");
    eingabe.focus();
  }

  function leereFeldfehler() {
    for (const feld of ["schluessel", "bezeichnung", "farbe"]) {
      element(`signal-${feld}-fehler`).hidden = true;
    }

    element("signal-schluessel").removeAttribute("aria-invalid");
    element("signal-bezeichnung").removeAttribute("aria-invalid");
    farbgruppe.removeAttribute("aria-invalid");
  }

  function zeigeMeldung(id, text) {
    const meldung = element(id);
    meldung.hidden = false;
    meldung.textContent = text;
    return meldung;
  }

  function verbergeMeldungen() {
    for (const id of ["signale-erfolg", "signale-meldung", "signale-fehler-403"]) {
      element(id).hidden = true;
    }
  }

  kanbanE.signale = { istRoute, setzePflegerecht, darfOeffnen: () => darfPflegen, zeige, zeigeRahmen, fokussiereTitel, verwirf };
  init();
}());
