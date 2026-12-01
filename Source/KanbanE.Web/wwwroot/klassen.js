(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const route = "#/instanz/klassen";
  const pfad = "/api/klassen";
  const farbnamen = new Map([
    ["yellow", "Gelb"], ["amber", "Bernstein"], ["orange", "Orange"], ["red", "Rot"],
    ["rose", "Rosé"], ["pink", "Pink"], ["magenta", "Magenta"], ["violet", "Violett"],
    ["indigo", "Indigo"], ["blue", "Blau"], ["sky", "Himmelblau"], ["cyan", "Türkis"],
    ["teal", "Petrol"], ["green", "Grün"], ["lime", "Limette"], ["grey", "Grau"]
  ]);
  const meldungen = new Map([
    ["klasse.schluessel-ungueltig", ["schluessel", "Der Schlüssel ist ungültig. Erlaubt sind Kleinbuchstaben, Ziffern und Bindestriche, 1 bis 24 Zeichen; er beginnt mit einem Buchstaben."]],
    ["klasse.schluessel-reserviert", ["schluessel", "Der Schlüssel ist reserviert. „none“ steht für „ohne Klasse“."]],
    ["klasse.bezeichnung-ungueltig", ["bezeichnung", "Die Bezeichnung braucht 1 bis 60 Zeichen ohne Steuer- und Zeilenumbruchzeichen."]],
    ["klasse.farbe-ungueltig", ["farbe", "Die Farbe ist ungültig. Erlaubt ist ein Palettenname oder # mit sechs Hexziffern, zum Beispiel #b04a8c."]],
    ["klasse.farbe-kontrast", ["farbe", "Auf dieser Farbe ist Text in einem der beiden Themen schlecht lesbar. Wähle eine andere Farbe."]],
    ["anfrage.ungueltig", ["", "Die Anfrage war unvollständig. Bitte erneut versuchen."]],
    ["anfrage.kein-json", ["", "Die Anfrage war unvollständig. Bitte erneut versuchen."]],
    ["klasse.schluessel-vergeben", ["schluessel", "Den Schlüssel gibt es schon. Wähle einen anderen."]],
    ["klasse.bezeichnung-vergeben", ["bezeichnung", "Die Bezeichnung ist schon vergeben. Groß- und Kleinschreibung zählt nicht."]],
    ["klasse.zu-viele", ["", "Es sind schon 50 Klassen eingerichtet. Mehr gehen nicht; entferne zuerst eine."]]
  ]);
  const vorgaenge = {
    anlegen: { methode: "POST", status: 201, getan: "angelegt", knopf: "Klasse anlegen", sendet: "Wird angelegt …", ansage: "Klasse wird angelegt …" },
    aendern: { methode: "PUT", status: 200, getan: "geändert", knopf: "Änderung speichern", sendet: "Wird gespeichert …", ansage: "Änderung wird gespeichert …" },
    entfernen: { methode: "DELETE", status: 204, getan: "entfernt", knopf: "Entfernen", sendet: "Wird entfernt …", ansage: "Klasse wird entfernt …" }
  };
  const element = id => document.getElementById(id);
  const formularDialogDomElement = element("klasse-formulardialog");
  const formularDomElement = formularDialogDomElement.querySelector("form");
  const entfernenDialogDomElement = element("klasse-entfernen-dialog");
  const hexDomElement = element("klasse-farbe");
  const waehlerDomElement = element("klasse-farbwaehler");
  let darfPflegen = false;
  let leseKennung = 0;
  let offeneAktion = null;

  function init() {
    element("klasse-neu").addEventListener("click", ereignis => oeffneFormular(ereignis.currentTarget));
    element("klassen-erneut").addEventListener("click", () => ladeListe());
    element("signale-bereich").addEventListener("change", ereignis => {
      window.location.hash = ereignis.currentTarget.value;
    });
    for (const dialogDomElement of [formularDialogDomElement, entfernenDialogDomElement]) {
      dialogDomElement.querySelector("form").addEventListener("submit", sende);
      dialogDomElement.querySelector("[data-klasse-abbrechen]").addEventListener("click", brichAb);
      dialogDomElement.addEventListener("cancel", brichAb);
    }

    baueFarbwahl();
    formularDomElement.addEventListener("input", aktualisiereFarbwahl);
  }

  function istRoute() {
    return window.location.hash === route;
  }

  function setzePflegerecht(erlaubt) {
    darfPflegen = erlaubt;
    aktualisierePflegeknoepfe();
  }

  function zeige() {
    kanbanE.signale.zeigeRahmen("klassen");
    element("signale-superadmin").hidden = !darfPflegen;
    verbergeMeldungen();
    element("klassen-titel").focus();
    ladeListe();
  }

  function verwirf() {
    leseKennung += 1;
    schliesseAktion(false);
  }

  async function ladeListe(fokusSchluessel) {
    zeigeListenbereich("klassen-laedt");
    const kennung = ++leseKennung;
    const antwort = await seite.frage(pfad, { cache: "no-cache" });
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.klassen)) {
      zeigeListenbereich("klassen-ladefehler");
      element("klassen-erneut").focus();
      return;
    }

    zeigeKlassen(antwort.inhalt.klassen, fokusSchluessel);
  }

  function zeigeKlassen(klassen, fokusSchluessel) {
    const zeilen = klassen.map(baueZeile);
    const istLeer = zeilen.length === 0;
    element("klasse-zeilen").replaceChildren(...zeilen);
    element("klasse-zeilen").hidden = istLeer;
    element("klassen-leer").hidden = !istLeer;
    element("klasse-anzahl").textContent = `${zeilen.length} von höchstens 50 eingerichtet.`;
    zeigeListenbereich("klassen-liste");
    if (fokusSchluessel !== undefined) {
      fokussiereZeile(zeilen, fokusSchluessel);
    }
  }

  function zeigeListenbereich(sichtbar) {
    for (const id of ["klassen-laedt", "klassen-ladefehler", "klassen-liste"]) {
      element(id).hidden = id !== sichtbar;
    }

    element("klassen-laedt").setAttribute("aria-busy", String(sichtbar === "klassen-laedt"));
    aktualisierePflegeknoepfe();
  }

  function aktualisierePflegeknoepfe() {
    element("klasse-neu").hidden = !darfPflegen || element("klassen-liste").hidden;
    element("klasse-zeilen").querySelectorAll(".signal-zeile-aktionen").forEach(aktionenDomElement => {
      aktionenDomElement.hidden = !darfPflegen;
    });
  }

  function fokussiereZeile(zeilen, schluessel) {
    const zeileDomElement = zeilen.find(kandidat => kandidat.dataset.schluessel === schluessel);
    if (zeileDomElement) {
      zeileDomElement.querySelector("[data-klassename]").focus();
    } else if (darfPflegen) {
      element("klasse-neu").focus();
    }
  }

  function baueZeile(klasse) {
    const zeileDomElement = neuesElement("li", "signal-zeile klasse-zeile");
    zeileDomElement.dataset.schluessel = klasse.schluessel;
    const inhaltDomElement = neuesElement("div", "signal-zeile-inhalt");
    const nameDomElement = neuesElement("strong", "", klasse.bezeichnung);
    nameDomElement.dataset.klassename = "";
    nameDomElement.tabIndex = -1;
    inhaltDomElement.append(nameDomElement, neuesElement("span", "mono", klasse.schluessel));
    zeileDomElement.append(farbpunkt(klasse.farbe), inhaltDomElement, vorschau(klasse.farbe), zeilenaktionen(klasse));
    return zeileDomElement;
  }

  function zeilenaktionen(klasse) {
    const aktionenDomElement = neuesElement("div", "signal-zeile-aktionen");
    const aendernDomElement = aktionsknopf("Ändern", ausloeser => oeffneFormular(ausloeser, klasse));
    const entfernenDomElement = aktionsknopf("Entfernen", ausloeser => bestaetigeEntfernen(ausloeser, klasse));
    aendernDomElement.setAttribute("aria-label", `Klasse „${klasse.bezeichnung}“ ändern`);
    entfernenDomElement.setAttribute("aria-label", `Klasse „${klasse.bezeichnung}“ entfernen`);
    aktionenDomElement.append(aendernDomElement, entfernenDomElement);
    return aktionenDomElement;
  }

  function aktionsknopf(text, beimKlick) {
    const knopfDomElement = neuesElement("button", "btn", text);
    knopfDomElement.type = "button";
    knopfDomElement.addEventListener("click", ereignis => beimKlick(ereignis.currentTarget));
    return knopfDomElement;
  }

  function vorschau(farbe) {
    const vorschauDomElement = neuesElement("div", "klasse-vorschauen");
    vorschauDomElement.setAttribute("aria-hidden", "true");
    for (const [thema, name] of [["light", "hell"], ["dark", "dunkel"]]) {
      const karteDomElement = neuesElement("span", "klasse-vorschau", "Login reparieren");
      karteDomElement.dataset.theme = thema;
      setzeFarbe(karteDomElement, farbe);
      const themaDomElement = neuesElement("span", "klasse-vorschauthema");
      themaDomElement.append(neuesElement("small", "", name), karteDomElement);
      vorschauDomElement.append(themaDomElement);
    }

    return vorschauDomElement;
  }

  function farbpunkt(farbe) {
    const punktDomElement = neuesElement("span", "klasse-farbpunkt");
    punktDomElement.setAttribute("aria-hidden", "true");
    setzeFarbe(punktDomElement, farbe);
    return punktDomElement;
  }

  function setzeFarbe(domElement, farbe) {
    if (farbnamen.has(farbe)) {
      domElement.style.setProperty("--klasse-grund", `var(--kd-c-${farbe})`);
      domElement.style.setProperty("--klasse-linie", `var(--kd-c-${farbe}-line)`);
      return;
    }

    if (istHexfarbe(farbe)) {
      domElement.style.setProperty("--klasse-grund", `color-mix(in srgb, ${farbe} var(--kd-klasse-anteil), var(--kd-surface))`);
      domElement.style.setProperty("--klasse-linie", farbe);
    }
  }

  function istHexfarbe(farbe) {
    return typeof farbe === "string" && farbe.length === 7 && /^#[0-9a-f]{6}$/.test(farbe);
  }

  function baueFarbwahl() {
    const farbenDomElement = element("klasse-farben");
    for (const [farbe, name] of farbnamen) {
      const radioDomElement = neuesElement("input", "");
      radioDomElement.type = "radio";
      radioDomElement.name = "farbe";
      radioDomElement.value = farbe;
      radioDomElement.setAttribute("aria-describedby", "klasse-farbe-fehler");
      const wahlDomElement = neuesElement("label", "signal-farbwahl");
      wahlDomElement.append(radioDomElement, farbpunkt(farbe), document.createTextNode(name));
      farbenDomElement.append(wahlDomElement);
    }
  }

  function aktualisiereFarbwahl(ereignis) {
    if (ereignis.target === waehlerDomElement) {
      hexDomElement.value = waehlerDomElement.value;
    }

    if (ereignis.target === hexDomElement || ereignis.target === waehlerDomElement) {
      element("klasse-eigen").checked = true;
    }

    zeigeFormularvorschau();
  }

  function zeigeFormularvorschau() {
    const farbe = liesFarbwahl().toLowerCase();
    if (istHexfarbe(farbe)) {
      waehlerDomElement.value = farbe;
    }

    const vorschauDomElement = element("klasse-formularvorschau");
    vorschauDomElement.replaceChildren();
    if (farbnamen.has(farbe) || istHexfarbe(farbe)) {
      vorschauDomElement.append(vorschau(farbe));
    }
  }

  function liesFarbwahl() {
    const auswahl = formularDomElement.elements.farbe.value;
    if (auswahl === "eigen") {
      return hexDomElement.value;
    }

    return auswahl;
  }

  function oeffneFormular(ausloeserDomElement, klasse) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    formularDomElement.reset();
    leereFeldfehler();
    const schluesselDomElement = element("klasse-schluessel");
    schluesselDomElement.readOnly = Boolean(klasse);
    if (klasse) {
      fuelleKlasse(klasse);
      element("klasse-formulartitel").textContent = "Klasse ändern";
      oeffneAktion({ art: "aendern", klasse, ausloeserDomElement, dialogDomElement: formularDialogDomElement },
        element("klasse-bezeichnung"));
      return;
    }

    zeigeFormularvorschau();
    element("klasse-formulartitel").textContent = "Klasse anlegen";
    oeffneAktion({ art: "anlegen", ausloeserDomElement, dialogDomElement: formularDialogDomElement }, schluesselDomElement);
  }

  function fuelleKlasse(klasse) {
    element("klasse-schluessel").value = klasse.schluessel;
    element("klasse-bezeichnung").value = klasse.bezeichnung;
    if (farbnamen.has(klasse.farbe)) {
      formularDomElement.elements.farbe.value = klasse.farbe;
    } else {
      hexDomElement.value = klasse.farbe;
      element("klasse-eigen").checked = true;
    }

    zeigeFormularvorschau();
  }

  function bestaetigeEntfernen(ausloeserDomElement, klasse) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    element("klasse-entfernen-titel").textContent = `Klasse „${klasse.bezeichnung}“ entfernen?`;
    element("klasse-entfernen-schluessel").textContent = klasse.schluessel;
    oeffneAktion({ art: "entfernen", klasse, ausloeserDomElement, dialogDomElement: entfernenDialogDomElement },
      entfernenDialogDomElement.querySelector("[data-klasse-abbrechen]"));
  }

  function oeffneAktion(aktion, fokusDomElement) {
    verbergeMeldungen();
    aktion.fehlerDomElement = aktion.dialogDomElement.querySelector("[data-klasse-fehler]");
    aktion.fehlerDomElement.hidden = true;
    offeneAktion = aktion;
    setzeSendend(aktion, false);
    aktion.dialogDomElement.showModal();
    fokusDomElement.focus();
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

    offeneAktion = null;
    aktion.dialogDomElement.close();
    if (fokusZurueck) {
      aktion.ausloeserDomElement.focus();
    }
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    const aktion = offeneAktion;
    if (!aktion || aktion.sendet) {
      return;
    }

    leereFeldfehler();
    aktion.fehlerDomElement.hidden = true;
    const anfrage = baueAnfrage(aktion);
    setzeSendend(aktion, true);
    const antwort = await seite.frage(anfrage.pfad, anfrage.optionen);
    if (offeneAktion !== aktion || !istRoute()) {
      return;
    }

    setzeSendend(aktion, false);
    wendeAntwortAn(aktion, antwort);
  }

  function baueAnfrage(aktion) {
    const optionen = { method: vorgaenge[aktion.art].methode };
    const einzelpfad = aktion.klasse && `${pfad}/${encodeURIComponent(aktion.klasse.schluessel)}`;
    if (aktion.art === "entfernen") {
      return { pfad: einzelpfad, optionen };
    }

    const felder = formularDomElement.elements;
    const inhalt = { bezeichnung: felder.bezeichnung.value, farbe: liesFarbwahl() };
    if (aktion.art === "anlegen") {
      inhalt.schluessel = felder.schluessel.value;
    }

    optionen.headers = { "Content-Type": "application/json", Accept: "application/json" };
    optionen.body = JSON.stringify(inhalt);
    return { pfad: einzelpfad || pfad, optionen };
  }

  function setzeSendend(aktion, sendet) {
    aktion.sendet = sendet;
    const aktionsformularDomElement = aktion.dialogDomElement.querySelector("form");
    aktionsformularDomElement.setAttribute("aria-busy", String(sendet));
    aktionsformularDomElement.querySelectorAll("button,input[type=radio],input[type=color]").forEach(bedienelementDomElement => {
      bedienelementDomElement.disabled = sendet;
    });
    if (aktion.art !== "entfernen") {
      element("klasse-schluessel").readOnly = sendet || aktion.art === "aendern";
      element("klasse-bezeichnung").readOnly = sendet;
      hexDomElement.readOnly = sendet;
    }

    const vorgang = vorgaenge[aktion.art];
    const knopfDomElement = aktionsformularDomElement.querySelector("[type=submit]");
    const ansageDomElement = aktion.dialogDomElement.querySelector("[data-klasse-sendestatus]");
    if (sendet) {
      knopfDomElement.textContent = vorgang.sendet;
      ansageDomElement.textContent = vorgang.ansage;
      return;
    }

    knopfDomElement.textContent = vorgang.knopf;
    ansageDomElement.textContent = "";
  }

  function wendeAntwortAn(aktion, antwort) {
    const vorgang = vorgaenge[aktion.art];
    if (antwort.status === vorgang.status) {
      zeigePflegeerfolg(aktion, antwort.inhalt);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 403 && antwort.inhalt.fehler === "recht.fehlt") {
      zeigeRechtsverlust();
      return;
    }

    if (antwort.status === 404 && antwort.inhalt.fehler === "klasse.unbekannt") {
      schliesseAktion(false);
      zeigeMeldung("klassen-meldung", "Die Klasse gibt es nicht mehr.").focus();
      ladeListe();
      return;
    }

    zeigeAbweisung(aktion, antwort.inhalt.fehler);
  }

  function zeigePflegeerfolg(aktion, klasse) {
    let gespeichert = klasse;
    if (aktion.art === "entfernen") {
      gespeichert = aktion.klasse;
    }

    const vorgang = vorgaenge[aktion.art];
    schliesseAktion(false);
    zeigeMeldung("klassen-erfolg", `Klasse „${gespeichert.bezeichnung}“ ${vorgang.getan}.`);
    ladeListe(gespeichert.schluessel);
  }

  function zeigeRechtsverlust() {
    schliesseAktion(false);
    setzePflegerecht(false);
    element("signale-superadmin").hidden = true;
    zeigeMeldung("klassen-meldung", "Du darfst die Klassen-Vorgabe nicht mehr pflegen. Nur der Superadmin ändert sie. Die Liste bleibt zum Lesen.").focus();
  }

  function zeigeAbweisung(aktion, code) {
    const [feld, text] = meldungen.get(code) ||
      ["", `Die Klasse konnte nicht ${vorgaenge[aktion.art].getan} werden. Bitte erneut versuchen.`];
    if (feld && aktion.art !== "entfernen") {
      zeigeFeldfehler(feld, text);
      return;
    }

    aktion.fehlerDomElement.textContent = text;
    aktion.fehlerDomElement.hidden = false;
    aktion.fehlerDomElement.focus();
  }

  function zeigeFeldfehler(feld, text) {
    zeigeMeldung(`klasse-${feld}-fehler`, text);
    const eingabeDomElement = element(`klasse-${feld}`);
    eingabeDomElement.setAttribute("aria-invalid", "true");
    eingabeDomElement.focus();
  }

  function leereFeldfehler() {
    for (const feld of ["schluessel", "bezeichnung", "farbe"]) {
      element(`klasse-${feld}-fehler`).hidden = true;
      element(`klasse-${feld}`).removeAttribute("aria-invalid");
    }
  }

  function zeigeMeldung(id, text) {
    const meldungDomElement = element(id);
    meldungDomElement.hidden = false;
    meldungDomElement.textContent = text;
    return meldungDomElement;
  }

  function verbergeMeldungen() {
    element("klassen-erfolg").hidden = true;
    element("klassen-meldung").hidden = true;
  }

  function neuesElement(tag, klasse, text = "") {
    const domElement = document.createElement(tag);
    domElement.className = klasse;
    domElement.textContent = text;
    return domElement;
  }

  kanbanE.klassen = { istRoute, setzePflegerecht, zeige, verwirf };
  init();
}());
