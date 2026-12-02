(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const pfad = "/api/anwendungen";
  const vorgaenge = {
    anlegen: { methode: "POST", status: 201, getan: "angelegt", knopf: "Anwendung anlegen", sendet: "Wird angelegt …" },
    aendern: { methode: "PUT", status: 200, getan: "geändert", knopf: "Speichern", sendet: "Wird gespeichert …" },
    entfernen: { methode: "DELETE", status: 204, getan: "entfernt", knopf: "Entfernen", sendet: "Wird entfernt …" }
  };
  const meldungen = new Map([
    ["anwendung.kuerzel-ungueltig", ["kuerzel", "Das Kürzel ist ungültig. Erlaubt sind 1 bis 8 Zeichen: Kleinbuchstaben a–z und Ziffern 0–9."]],
    ["anwendung.name-ungueltig", ["name", "Der Name braucht 1 bis 60 Zeichen ohne Steuer- und Zeilenumbruchzeichen."]],
    ["anwendung.repository-ungueltig", ["repository", "Der Repository-Text ist ungültig. Erlaubt sind 1 bis 500 Zeichen ohne Steuer- und Zeilenumbruchzeichen und ohne Leerraum am Anfang oder Ende."]],
    ["anwendung.kuerzel-vergeben", ["kuerzel", "Das Kürzel ist schon vergeben. Wähle ein anderes."]],
    ["anwendung.name-vergeben", ["name", "Der Name ist schon vergeben. Groß- und Kleinschreibung zählt nicht."]],
    ["anwendung.zu-viele", ["", "Es sind schon 50 Anwendungen eingetragen. Mehr gehen nicht; entferne zuerst eine."]],
    ["anfrage.ungueltig", ["", "Die Anfrage war unvollständig. Bitte erneut versuchen."]],
    ["anfrage.kein-json", ["", "Die Anfrage war unvollständig. Bitte erneut versuchen."]]
  ]);
  const element = id => document.getElementById(id);
  const eingabeDialog = element("anwendung-eingabedialog");
  const entfernenDialog = element("anwendung-entfernendialog");
  const felder = ["kuerzel", "name", "repository"];
  let darfPflegen = false;
  let ladeKennung = 0;
  let offeneAktion = null;

  function init() {
    element("anwendung-neu").addEventListener("click", ereignis => oeffneEingabe(ereignis.currentTarget));
    element("anwendungen-erneut").addEventListener("click", () => ladeListe());
    for (const dialog of [eingabeDialog, entfernenDialog]) {
      dialog.querySelector("form").addEventListener("submit", sende);
      dialog.querySelector("[data-anwendung-abbrechen]").addEventListener("click", brichAb);
      dialog.addEventListener("cancel", brichAb);
    }
  }

  function istRoute() {
    return window.location.hash === "#/instanz/anwendungen";
  }

  function zeige() {
    kanbanE.signale.zeigeRahmen("anwendungen");
    element("signale-superadmin").hidden = !darfPflegen;
    verbergeMeldungen();
    element("anwendungen-titel").focus();
    ladeListe();
  }

  function verwirf() {
    ladeKennung += 1;
    schliesseAktion(false);
  }

  async function ladeListe(fokusKuerzel) {
    zeigeListenbereich("anwendungen-laedt");
    const kennung = ++ladeKennung;
    const antwort = await seite.frage(pfad, { cache: "no-cache" });
    if (kennung !== ladeKennung || !istRoute()) {
      return;
    }

    const anwendungen = antwort.inhalt.anwendungen;
    if (antwort.status !== 200 || !Array.isArray(anwendungen)) {
      zeigeListenbereich("anwendungen-ladefehler");
      element("anwendungen-erneut").focus();
      return;
    }

    zeigeAnwendungen(anwendungen, fokusKuerzel);
  }

  function zeigeAnwendungen(anwendungen, fokusKuerzel) {
    const zeilen = anwendungen.map(baueZeile);
    const istLeer = zeilen.length === 0;
    const liste = element("anwendung-zeilen");
    liste.replaceChildren(...zeilen);
    liste.hidden = istLeer;
    element("anwendungen-leer").hidden = !istLeer;
    element("anwendung-anzahl").textContent = `${zeilen.length} von höchstens 50 eingetragen.`;
    zeigeListenbereich("anwendungen-liste");
    if (fokusKuerzel !== undefined) {
      fokussiereZeile(zeilen, fokusKuerzel);
    }
  }

  function zeigeListenbereich(sichtbar) {
    for (const id of ["anwendungen-laedt", "anwendungen-ladefehler", "anwendungen-liste"]) {
      element(id).hidden = id !== sichtbar;
    }

    element("anwendungen-laedt").setAttribute("aria-busy", String(sichtbar === "anwendungen-laedt"));
    aktualisierePflegeknoepfe();
  }

  function setzePflegerecht(erlaubt) {
    darfPflegen = erlaubt;
    aktualisierePflegeknoepfe();
  }

  function aktualisierePflegeknoepfe() {
    element("anwendung-neu").hidden = !darfPflegen || element("anwendungen-liste").hidden;
    element("anwendungen-erster-eintrag").hidden = !darfPflegen;
    element("anwendung-zeilen").querySelectorAll(".signal-zeile-aktionen").forEach(aktionen => {
      aktionen.hidden = !darfPflegen;
    });
  }

  function fokussiereZeile(zeilen, kuerzel) {
    const zeile = zeilen.find(kandidat => kandidat.dataset.kuerzel === kuerzel);
    if (zeile) {
      zeile.focus();
    } else if (darfPflegen) {
      element("anwendung-neu").focus();
    }
  }

  function baueZeile(anwendung) {
    const zeile = neuesElement("li", "signal-zeile anwendung-zeile");
    zeile.tabIndex = -1;
    zeile.dataset.kuerzel = anwendung.kuerzel;
    const beschreibung = neuesElement("div", "anwendung-beschreibung");
    const text = neuesElement("span", "mono anwendung-repository");
    text.dataset.repositorytext = "";
    if (anwendung.repository === null) {
      text.textContent = "kein Repository-Text";
    } else {
      text.textContent = anwendung.repository;
    }

    beschreibung.append(neuesElement("strong", "", anwendung.name), text);
    zeile.append(neuesElement("span", "mono", anwendung.kuerzel), beschreibung, zeilenaktionen(anwendung));
    return zeile;
  }

  function zeilenaktionen(anwendung) {
    const aktionen = neuesElement("div", "signal-zeile-aktionen");
    const aendern = aktionsknopf("Ändern", ausloeser => oeffneEingabe(ausloeser, anwendung));
    const entfernen = aktionsknopf("Entfernen", ausloeser => oeffneEntfernen(ausloeser, anwendung));
    aendern.setAttribute("aria-label", `Anwendung „${anwendung.name}“ ändern`);
    entfernen.setAttribute("aria-label", `Anwendung „${anwendung.name}“ entfernen`);
    aktionen.append(aendern, entfernen);
    return aktionen;
  }

  function neuesElement(tag, klasse, text = "") {
    const domElement = document.createElement(tag);
    domElement.className = klasse;
    domElement.textContent = text;
    return domElement;
  }

  function aktionsknopf(text, beimKlick) {
    const knopf = neuesElement("button", "btn", text);
    knopf.type = "button";
    knopf.addEventListener("click", ereignis => beimKlick(ereignis.currentTarget));
    return knopf;
  }

  function oeffneEingabe(ausloeser, anwendung) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    eingabeDialog.querySelector("form").reset();
    leereFeldfehler();
    const kuerzel = element("anwendung-kuerzel");
    const name = element("anwendung-name");
    const hilfe = element("anwendung-kuerzel-hilfe");
    if (anwendung) {
      element("anwendung-eingabetitel").textContent = "Anwendung ändern";
      hilfe.textContent = "Das Kürzel bleibt fest. Soll die Anwendung anders heißen, lege eine neue an.";
      kuerzel.value = anwendung.kuerzel;
      name.value = anwendung.name;
      element("anwendung-repository").value = anwendung.repository || "";
      oeffneAktion({ art: "aendern", anwendung, ausloeser, dialog: eingabeDialog }, name);
      return;
    }

    element("anwendung-eingabetitel").textContent = "Anwendung anlegen";
    hilfe.textContent = "1 bis 8 Zeichen: Kleinbuchstaben a–z und Ziffern 0–9. Das Kürzel bleibt nach dem Anlegen fest.";
    oeffneAktion({ art: "anlegen", ausloeser, dialog: eingabeDialog }, kuerzel);
  }

  function oeffneEntfernen(ausloeser, anwendung) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    element("anwendung-entfernentitel").textContent = `Anwendung „${anwendung.name}“ entfernen?`;
    element("anwendung-entfernen-kuerzel").textContent = anwendung.kuerzel;
    oeffneAktion({ art: "entfernen", anwendung, ausloeser, dialog: entfernenDialog },
      entfernenDialog.querySelector("[data-anwendung-abbrechen]"));
  }

  function oeffneAktion(aktion, fokus) {
    verbergeMeldungen();
    aktion.dialog.querySelector("[data-anwendung-fehler]").hidden = true;
    offeneAktion = aktion;
    setzeSendend(aktion, false);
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
    aktion.dialog.querySelector("[data-anwendung-fehler]").hidden = true;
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
    const einzelpfad = aktion.anwendung && `${pfad}/${encodeURIComponent(aktion.anwendung.kuerzel)}`;
    if (aktion.art === "entfernen") {
      return { pfad: einzelpfad, optionen };
    }

    const inhalt = { name: element("anwendung-name").value, repository: element("anwendung-repository").value || null };
    if (aktion.art === "anlegen") {
      inhalt.kuerzel = element("anwendung-kuerzel").value;
    }

    optionen.headers = { "Content-Type": "application/json", Accept: "application/json" };
    optionen.body = JSON.stringify(inhalt);
    return { pfad: einzelpfad || pfad, optionen };
  }

  function setzeSendend(aktion, sendet) {
    aktion.sendet = sendet;
    const formular = aktion.dialog.querySelector("form");
    formular.setAttribute("aria-busy", String(sendet));
    formular.querySelectorAll("button").forEach(knopf => { knopf.disabled = sendet; });
    if (aktion.art !== "entfernen") {
      element("anwendung-kuerzel").readOnly = sendet || aktion.art === "aendern";
      element("anwendung-name").readOnly = sendet;
      element("anwendung-repository").readOnly = sendet;
    }

    const vorgang = vorgaenge[aktion.art];
    const knopf = formular.querySelector("[type=submit]");
    const ansage = formular.querySelector("[data-anwendung-sendestatus]");
    knopf.textContent = vorgang.knopf;
    ansage.textContent = "";
    if (sendet) {
      knopf.textContent = vorgang.sendet;
      ansage.textContent = `Anwendung wird ${vorgang.getan} …`;
    }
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
      schliesseAktion(false);
      setzePflegerecht(false);
      element("signale-superadmin").hidden = true;
      const hinweis = element("anwendungen-rechtsverlust");
      hinweis.hidden = false;
      hinweis.focus();
      return;
    }

    if (antwort.status === 409 && antwort.inhalt.fehler === "anwendung.verwendet" && Number.isInteger(antwort.inhalt.aufgaben)) {
      schliesseAktion(false);
      zeigeInGebrauch(aktion.anwendung, antwort.inhalt.aufgaben);
      return;
    }

    if (antwort.status === 404 && antwort.inhalt.fehler === "anwendung.unbekannt") {
      schliesseAktion(false);
      zeigeMeldung("anwendungen-meldung", "Die Anwendung gibt es nicht mehr.").focus();
      ladeListe();
      return;
    }

    zeigeAbweisung(aktion, antwort.inhalt.fehler);
  }

  function zeigePflegeerfolg(aktion, antwort) {
    let gespeichert = antwort;
    if (aktion.art === "entfernen") {
      gespeichert = aktion.anwendung;
    }

    schliesseAktion(false);
    const getan = vorgaenge[aktion.art].getan;
    zeigeMeldung("anwendungen-erfolg", `Anwendung „${gespeichert.name}“ ${getan}.`);
    ladeListe(gespeichert.kuerzel);
  }

  // 409 anwendung.verwendet (PO #108, D0004 #anwendungen-in-gebrauch): der Eintrag bleibt, in seiner Zeile steht die Meldung mit der Zahl
  // aus der Antwort und dem Namen als Text; der Fokus kehrt auf sein „Entfernen“ zurück.
  function zeigeInGebrauch(anwendung, aufgaben) {
    const zeile = Array.from(element("anwendung-zeilen").children).find(kandidat => kandidat.dataset.kuerzel === anwendung.kuerzel);
    if (!zeile) {
      return;
    }

    const alte = zeile.querySelector(".anwendung-in-gebrauch");
    if (alte) {
      alte.remove();
    }

    let satz = `${aufgaben} Aufgaben verwenden ${anwendung.name} als Herkunft. Entferne zuerst diese Herkunftsverweise.`;
    if (aufgaben === 1) {
      satz = `1 Aufgabe verwendet ${anwendung.name} als Herkunft. Entferne zuerst diese Herkunftsverweise.`;
    }

    const meldung = neuesElement("div", "meldung anwendung-in-gebrauch");
    meldung.id = `anwendung-in-gebrauch-${anwendung.kuerzel}`;
    meldung.setAttribute("role", "alert");
    meldung.append(neuesElement("b", "", "Anwendung in Gebrauch"), " ", neuesElement("span", "", satz));
    zeile.append(meldung);
    const entfernen = zeile.querySelector(".signal-zeile-aktionen button:last-child");
    entfernen.setAttribute("aria-describedby", meldung.id);
    entfernen.focus();
  }

  function zeigeAbweisung(aktion, code) {
    const [feld, text] = meldungen.get(code) ||
      ["", `Die Anwendung konnte nicht ${vorgaenge[aktion.art].getan} werden. Bitte erneut versuchen.`];
    if (feld && aktion.art !== "entfernen") {
      zeigeMeldung(`anwendung-${feld}-fehler`, text);
      const eingabe = element(`anwendung-${feld}`);
      eingabe.setAttribute("aria-invalid", "true");
      eingabe.focus();
      return;
    }

    const fehler = aktion.dialog.querySelector("[data-anwendung-fehler]");
    fehler.textContent = text;
    fehler.hidden = false;
    fehler.focus();
  }

  function leereFeldfehler() {
    for (const feld of felder) {
      element(`anwendung-${feld}-fehler`).hidden = true;
      element(`anwendung-${feld}`).removeAttribute("aria-invalid");
    }
  }

  function zeigeMeldung(id, text) {
    const meldung = element(id);
    meldung.textContent = text;
    meldung.hidden = false;
    return meldung;
  }

  function verbergeMeldungen() {
    for (const id of ["anwendungen-erfolg", "anwendungen-meldung", "anwendungen-rechtsverlust"]) {
      element(id).hidden = true;
    }
  }

  kanbanE.anwendungen = { istRoute, zeige, setzePflegerecht, verwirf };
  init();
}());
