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
    ["anwendung.kuerzel-vergeben", ["kuerzel", "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben."]],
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
  let darfKuerzelAendern = false;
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
    kanbanE.anwendungRemotes.verwirf();
    kanbanE.kuerzelAendern.verwirf();
  }

  async function ladeListe(fokusKuerzel, fokusAktion) {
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

    zeigeAnwendungen(anwendungen, fokusKuerzel, fokusAktion);
  }

  function zeigeAnwendungen(anwendungen, fokusKuerzel, fokusAktion) {
    const zeilen = anwendungen.map(baueZeile);
    const istLeer = zeilen.length === 0;
    const liste = element("anwendung-zeilen");
    liste.replaceChildren(...zeilen);
    liste.hidden = istLeer;
    element("anwendungen-leer").hidden = !istLeer;
    element("anwendung-anzahl").textContent = `${zeilen.length} von höchstens 50 eingetragen.`;
    zeigeListenbereich("anwendungen-liste");
    if (fokusKuerzel !== undefined) {
      fokussiereZeile(zeilen, fokusKuerzel, fokusAktion);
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

  function setzeKuerzelrecht(erlaubt) {
    darfKuerzelAendern = erlaubt;
    aktualisierePflegeknoepfe();
  }

  function aktualisierePflegeknoepfe() {
    element("anwendung-neu").hidden = !darfPflegen || element("anwendungen-liste").hidden;
    element("anwendungen-erster-eintrag").hidden = !darfPflegen;
    element("anwendung-zeilen").querySelectorAll(".signal-zeile-aktionen").forEach(aktionen => {
      aktionen.hidden = !darfPflegen;
    });
    element("anwendung-zeilen").querySelectorAll("[data-anwendung-kuerzelaktion]").forEach(knopf => {
      knopf.hidden = !darfKuerzelAendern;
    });
  }

  function fokussiereZeile(zeilen, kuerzel, fokusAktion) {
    const zeile = zeilen.find(kandidat => kandidat.dataset.kuerzel === kuerzel);
    if (zeile) {
      const aktionDomElement = zeile.querySelector("[data-anwendung-kuerzelaktion]:not([hidden])");
      if (fokusAktion && darfKuerzelAendern && aktionDomElement !== null) {
        aktionDomElement.focus();
        return;
      }

      zeile.focus();
    } else if (fokusAktion) {
      element("anwendungen-titel").focus();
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
      text.textContent = "Keine Notiz.";
    } else {
      text.textContent = anwendung.repository;
    }

    beschreibung.append(neuesElement("strong", "", anwendung.name), text, klonadresse(anwendung));
    zeile.append(neuesElement("span", "mono", anwendung.kuerzel), beschreibung, zeilenaktionen(anwendung));
    return zeile;
  }

  // Die Klon-Adresse (R00058, I0205) steht als Text, nie als Link; „Kopieren“ legt genau sie in die Zwischenablage und gibt es nur, wenn es eine gibt.
  function klonadresse(anwendung) {
    const block = neuesElement("div", "anwendung-klonadresse");
    block.append(neuesElement("span", "hin", "Klon-Adresse"));
    if (typeof anwendung.klonAdresse !== "string") {
      block.append(neuesElement("span", "anwendung-klonadresse-text", "Keine Klon-Adresse."));
      return block;
    }

    const text = neuesElement("span", "mono anwendung-klonadresse-text", anwendung.klonAdresse);
    text.dataset.klonadresse = "";
    const kopieren = aktionsknopf("Kopieren", () => kopiereKlonadresse(anwendung.klonAdresse, rueckmeldung));
    kopieren.setAttribute("aria-label", `Klon-Adresse von „${anwendung.name}“ kopieren`);
    const rueckmeldung = neuesElement("span", "hin", "");
    rueckmeldung.setAttribute("role", "status");
    block.append(text, kopieren, rueckmeldung);
    return block;
  }

  async function kopiereKlonadresse(adresse, rueckmeldung) {
    rueckmeldung.textContent = "";
    try {
      await navigator.clipboard.writeText(adresse);
      rueckmeldung.textContent = "Kopiert.";
    } catch {
      rueckmeldung.textContent = "Kopieren hat nicht geklappt. Markiere und kopiere die Adresse manuell.";
    }
  }

  function zeilenaktionen(anwendung) {
    const aktionen = neuesElement("div", "signal-zeile-aktionen");
    const kuerzel = aktionsknopf("Kürzel ändern", ausloeser => oeffneKuerzelwechsel(ausloeser, anwendung));
    kuerzel.dataset.anwendungKuerzelaktion = "";
    kuerzel.setAttribute("aria-label", `Kürzel ändern · ${anwendung.name}`);
    const aendern = aktionsknopf("Ändern", ausloeser => oeffneEingabe(ausloeser, anwendung));
    const entfernen = aktionsknopf("Entfernen", ausloeser => oeffneEntfernen(ausloeser, anwendung));
    aendern.setAttribute("aria-label", `Anwendung „${anwendung.name}“ ändern`);
    entfernen.setAttribute("aria-label", `Anwendung „${anwendung.name}“ entfernen`);
    const remotes = aktionsknopf("Remotes", ausloeser => oeffneRemotes(ausloeser, anwendung));
    remotes.setAttribute("aria-label", `Remotes · ${anwendung.name} (${anwendung.kuerzel})`);
    aktionen.append(kuerzel, aendern, remotes, entfernen);
    return aktionen;
  }

  function oeffneRemotes(ausloeser, anwendung) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    kanbanE.anwendungRemotes.oeffne({ anwendung, ausloeser, nachErfolg: kuerzel => {
      zeigeMeldung("anwendungen-erfolg", `Zuordnungen von „${anwendung.name}“ gespeichert.`);
      ladeListe(kuerzel);
    }, nachNeuLaden: () => ladeListe(anwendung.kuerzel) });
  }

  function oeffneKuerzelwechsel(ausloeserDomElement, anwendung) {
    if (!darfKuerzelAendern || offeneAktion) {
      return;
    }

    kanbanE.kuerzelAendern.oeffne({
      pfad,
      kuerzel: anwendung.kuerzel,
      name: anwendung.name,
      ausloeserDomElement,
      saetze: anwendungskuerzelfolgen,
      codes: { form: "anwendung.kuerzel-ungueltig", vergeben: "anwendung.kuerzel-vergeben" },
      neuLadenBei: ["anwendung.unbekannt", "kuerzel.unbestaetigt", "anwendung.ausgetauscht"],
      zielmeldungen: new Map([
        ["anwendung.unbekannt", "Diese Anwendung ist unter dem bisherigen Kürzel nicht mehr verfügbar."],
        ["anwendung.ausgetauscht", "Unter diesem Kürzel gibt es jetzt eine andere Anwendung. Lade die Liste neu, bevor du ein Kürzel änderst."]
      ]),
      nachErfolg: (kuerzel, name) => {
        zeigeKuerzelwechselErfolg(kuerzel, name);
        ladeNachKuerzelwechsel(kuerzel);
      },
      nachNeuLaden: () => ladeNachKuerzelwechsel(anwendung.kuerzel),
      nachAbgelaufenerSitzung: () => kanbanE.anmeldung.zeigeSitzungAbgelaufen()
    });
  }

  function zeigeKuerzelwechselErfolg(kuerzel, name) {
    const meldung = element("anwendungen-erfolg");
    const nameDomElement = neuesElement("bdi", "", name);
    meldung.replaceChildren("„", nameDomElement, `“ heißt jetzt ${kuerzel}.`);
    meldung.hidden = false;
  }

  function ladeNachKuerzelwechsel(kuerzel) {
    element("anwendungen-titel").focus();
    ladeListe(kuerzel, true);
  }

  function anwendungskuerzelfolgen(folgen, alt) {
    const { code } = kanbanE.kuerzelAendern;
    const laeuftInsLeere = ["Läuft ins Leere: Agenten und Skripte, die „", code(`${alt}:…`),
      "“ als Herkunft setzen, Adressen und Lesezeichen mit „", code(alt), "“, Schnelleingaben und Filter mit „", code(`origin:${alt}:`), "“."];
    return [laeuftInsLeere, herkunftssatz(folgen.aufgabenMitHerkunft), erwaehnungssatz(folgen, alt)];
  }

  function herkunftssatz(anzahl) {
    if (anzahl === 0) {
      return ["Keine Herkunft an Aufgaben."];
    }

    const aufgaben = kanbanE.kuerzelAendern.mehrzahl(anzahl, "Aufgabe", "Aufgaben");
    return [`Folgt ohne Zutun: Herkunft an ${anzahl} ${aufgaben}, Name und Repository-Text.`];
  }

  function erwaehnungssatz(folgen, alt) {
    const { code, mehrzahl } = kanbanE.kuerzelAendern;
    const { aufgabenMitErwaehnung, infobereicheMitErwaehnung } = folgen;
    if (aufgabenMitErwaehnung === 0 && infobereicheMitErwaehnung === 0) {
      return ["Keine Erwähnungen von ", code(`${alt}:`), " gefunden."];
    }

    const aufgaben = mehrzahl(aufgabenMitErwaehnung, "Aufgabe", "Aufgaben");
    const infobereiche = mehrzahl(infobereicheMitErwaehnung, "Info-Bereich", "Info-Bereichen");
    return ["Bleibt als Text stehen: „", code(`${alt}:`), `“ in ${aufgabenMitErwaehnung} ${aufgaben} und ${infobereicheMitErwaehnung} ${infobereiche}.`];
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
    kuerzel.readOnly = Boolean(anwendung);
    const name = element("anwendung-name");
    const hilfe = element("anwendung-kuerzel-hilfe");
    if (anwendung) {
      element("anwendung-eingabetitel").textContent = "Anwendung ändern";
      hilfe.textContent = "Das Kürzel änderst du mit „Kürzel ändern“ in der Liste.";
      kuerzel.value = anwendung.kuerzel;
      name.value = anwendung.name;
      element("anwendung-repository").value = anwendung.repository || "";
      oeffneAktion({ art: "aendern", anwendung, ausloeser, dialog: eingabeDialog }, name);
      return;
    }

    element("anwendung-eingabetitel").textContent = "Anwendung anlegen";
    hilfe.textContent = "1 bis 8 Zeichen: Kleinbuchstaben a–z und Ziffern 0–9. Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.";
    oeffneAktion({ art: "anlegen", ausloeser, dialog: eingabeDialog }, kuerzel);
  }

  function oeffneEntfernen(ausloeser, anwendung) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    element("anwendung-entfernentitel").textContent = `Anwendung „${anwendung.name}“ entfernen?`;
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

    if (aktion.sendet) {
      setzeSendend(aktion, false);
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
    kanbanE.maskenbausteine.sperreBeimSenden(formular, sendet);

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

    if (antwort.status === 409 && antwort.inhalt.fehler === "anwendung.gebunden") {
      schliesseAktion(false);
      zeigeGebunden(aktion.anwendung, antwort.inhalt.boards, antwort.inhalt.archiviert);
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
    let satz = `${aufgaben} Aufgaben verwenden ${anwendung.name} in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.`;
    if (aufgaben === 1) {
      satz = `1 Aufgabe verwendet ${anwendung.name} in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.`;
    }

    zeigeMeldungInZeile(anwendung, "Anwendung in Gebrauch", satz);
  }

  // 409 anwendung.gebunden (PO #78, D0004 #anwendungen-gebunden): aktive und archivierte Boards halten die Anwendung; die Meldung nennt beide Zahlen aus der Antwort, lässt eine Gruppe
  // ohne Board weg und rät beim archivierten Board zum Zurückholen oder Löschen. Fehlt ein Zahlfeld oder ist es keine Zahl, bleibt die allgemeine Meldung.
  function zeigeGebunden(anwendung, boards, archiviert) {
    const istZahl = wert => Number.isInteger(wert) && wert >= 0;
    if (!istZahl(boards) || !istZahl(archiviert) || boards + archiviert === 0) {
      zeigeMeldungInZeile(anwendung, "Anwendung in Gebrauch", `${anwendung.name} ist noch an Boards gebunden. Löse zuerst diese Bindungen.`);
      return;
    }

    const gruppen = [];
    if (boards > 0) {
      gruppen.push(boards === 1 ? "1 aktives Board" : `${boards} aktive Boards`);
    }

    if (archiviert > 0) {
      gruppen.push(archiviert === 1 ? "1 archiviertes Board" : `${archiviert} archivierte Boards`);
    }

    let satz = `${anwendung.name} ist an ${gruppen.join(" und ")} gebunden. Löse zuerst ${boards + archiviert === 1 ? "diese Bindung" : "diese Bindungen"}.`;
    if (archiviert > 0) {
      satz += archiviert === 1 ? " Dafür musst du das archivierte Board zuerst zurückholen oder löschen." : " Dafür musst du die archivierten Boards zuerst zurückholen oder löschen.";
    }

    zeigeMeldungInZeile(anwendung, "Anwendung in Gebrauch", satz);
  }

  // Die Meldung steht in der Zeile der Anwendung, der Fokus kehrt auf ihr „Entfernen“ zurück; alles ist Text.
  function zeigeMeldungInZeile(anwendung, titel, satz) {
    const zeile = Array.from(element("anwendung-zeilen").children).find(kandidat => kandidat.dataset.kuerzel === anwendung.kuerzel);
    if (!zeile) {
      return;
    }

    const alte = zeile.querySelector(".anwendung-in-gebrauch");
    if (alte) {
      alte.remove();
    }

    const meldung = neuesElement("div", "meldung anwendung-in-gebrauch");
    meldung.id = `anwendung-in-gebrauch-${anwendung.kuerzel}`;
    meldung.setAttribute("role", "alert");
    meldung.append(neuesElement("b", "", titel), " ", neuesElement("span", "", satz));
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

  kanbanE.anwendungen = { istRoute, zeige, setzePflegerecht, setzeKuerzelrecht, verwirf };
  init();
  window.kanbanE.sitzungsende.registriere("anwendungen", verwirf);
}());
