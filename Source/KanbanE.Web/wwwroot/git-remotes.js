(function () {
  "use strict";

  // Abschnitt „Git-Remotes“ der Einstellungen der Instanz (R00058, I0204, ADR-0050). Der Browser prüft keine Adresse: jede Abweisung kommt vom
  // Server und steht am betroffenen Feld. Name, Basis und Kürzel erscheinen nur als Text (textContent), nie als Link.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const pfad = "/api/git-remotes";
  const route = "#/instanz/git-remotes";
  const vorgaenge = {
    anlegen: { methode: "POST", status: 201, getan: "angelegt", knopf: "Anlegen", sendet: "Wird angelegt …" },
    aendern: { methode: "PUT", status: 200, getan: "geändert", knopf: "Speichern", sendet: "Wird gespeichert …" },
    entfernen: { methode: "DELETE", status: 204, getan: "entfernt", knopf: "Entfernen", sendet: "Wird entfernt …" }
  };
  const zugangsdaten = "Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.";
  const meldungen = new Map([
    ["remote.kuerzel-ungueltig", ["kuerzel", "Das Kürzel ist ungültig. Erlaubt sind 1 bis 8 Zeichen: Kleinbuchstaben a–z und Ziffern 0–9."]],
    ["remote.name-ungueltig", ["name", "Der Name braucht 1 bis 60 Zeichen ohne Steuer- und Zeilenumbruchzeichen."]],
    ["remote.basis-ungueltig", ["basis", "Die Basis hat keine zulässige Form. Verwende eine der unten gezeigten Formen."]],
    ["remote.basis-zugangsdaten", ["basis", zugangsdaten]],
    ["remote.kuerzel-vergeben", ["kuerzel", "Dieses Kürzel ist bereits vergeben."]],
    ["remote.name-vergeben", ["name", "Dieser Name ist bereits vergeben."]],
    ["remote.zu-viele", ["", "Es sind schon 20 Git-Remotes eingetragen. Mehr gehen nicht; entferne zuerst einen."]],
    ["anfrage.ungueltig", ["", "Die Anfrage war unvollständig. Bitte erneut versuchen."]],
    ["anfrage.kein-json", ["", "Die Anfrage war unvollständig. Bitte erneut versuchen."]]
  ]);
  const element = id => document.getElementById(id);
  const eingabeDialog = element("git-remote-eingabedialog");
  const entfernenDialog = element("git-remote-entfernendialog");
  const felder = ["kuerzel", "name", "basis"];
  let darfPflegen = false;
  let ladeKennung = 0;
  let offeneAktion = null;

  function init() {
    element("git-remote-neu").addEventListener("click", ereignis => oeffneEingabe(ereignis.currentTarget));
    element("git-remotes-erneut").addEventListener("click", () => ladeListe());
    for (const dialog of [eingabeDialog, entfernenDialog]) {
      dialog.querySelector("form").addEventListener("submit", sende);
      dialog.querySelector("[data-git-remote-abbrechen]").addEventListener("click", brichAb);
      dialog.querySelector("[data-git-remote-neuladen]").addEventListener("click", ladeNeu);
      dialog.addEventListener("cancel", brichAb);
    }

    for (const feld of ["kuerzel", "basis"]) {
      element(`git-remote-${feld}`).addEventListener("input", aktualisiereFolgenhinweis);
    }
  }

  function istRoute() {
    return window.location.hash === route;
  }

  function zeige() {
    kanbanE.signale.zeigeRahmen("git-remotes");
    element("signale-superadmin").hidden = !darfPflegen;
    verbergeMeldungen();
    element("git-remotes-titel").focus();
    ladeListe();
  }

  function verwirf() {
    ladeKennung += 1;
    schliesseAktion(false);
  }

  async function ladeListe(fokusKuerzel) {
    zeigeListenbereich("git-remotes-laedt");
    const kennung = ++ladeKennung;
    const antwort = await seite.frage(pfad, { cache: "no-cache" });
    if (kennung !== ladeKennung || !istRoute()) {
      return;
    }

    const remotes = antwort.inhalt.remotes;
    if (antwort.status !== 200 || !Array.isArray(remotes)) {
      zeigeListenbereich("git-remotes-ladefehler");
      element("git-remotes-erneut").focus();
      return;
    }

    zeigeRemotes(remotes, fokusKuerzel);
  }

  function zeigeRemotes(remotes, fokusKuerzel) {
    const zeilen = remotes.map(baueZeile);
    const istLeer = zeilen.length === 0;
    const liste = element("git-remote-zeilen");
    liste.replaceChildren(...zeilen);
    liste.hidden = istLeer;
    element("git-remotes-leer").hidden = !istLeer;
    element("git-remote-anzahl").textContent = `${zeilen.length} von höchstens 20 eingetragen.`;
    zeigeListenbereich("git-remotes-liste");
    if (fokusKuerzel !== undefined) {
      fokussiereZeile(zeilen, fokusKuerzel);
    }
  }

  function zeigeListenbereich(sichtbar) {
    for (const id of ["git-remotes-laedt", "git-remotes-ladefehler", "git-remotes-liste"]) {
      element(id).hidden = id !== sichtbar;
    }

    element("git-remotes-laedt").setAttribute("aria-busy", String(sichtbar === "git-remotes-laedt"));
    aktualisierePflegeknoepfe();
  }

  function setzePflegerecht(erlaubt) {
    darfPflegen = erlaubt;
    aktualisierePflegeknoepfe();
  }

  function aktualisierePflegeknoepfe() {
    element("git-remote-neu").hidden = !darfPflegen || element("git-remotes-liste").hidden;
    element("git-remotes-erster-eintrag").hidden = !darfPflegen;
    element("git-remote-zeilen").querySelectorAll(".signal-zeile-aktionen").forEach(aktionen => {
      aktionen.hidden = !darfPflegen;
    });
  }

  // Der Fokus steht nach Anlegen und Ändern auf der Zeile; fehlt sie (Remote inzwischen entfernt), auf „+ Git-Remote“ oder dem Titel.
  function fokussiereZeile(zeilen, kuerzel) {
    const zeile = zeilen.find(kandidat => kandidat.dataset.kuerzel === kuerzel);
    if (zeile) {
      zeile.focus();
    } else if (darfPflegen) {
      element("git-remote-neu").focus();
    } else {
      element("git-remotes-titel").focus();
    }
  }

  function baueZeile(remote) {
    const zeile = neuesElement("li", "signal-zeile git-remote-zeile");
    zeile.tabIndex = -1;
    zeile.dataset.kuerzel = remote.kuerzel;
    zeile.dataset.anwendungen = String(remote.anwendungen);
    const beschreibung = neuesElement("div", "git-remote-beschreibung");
    const basis = neuesElement("span", "mono git-remote-basis", remote.basis);
    const anzahl = neuesElement("span", "git-remote-anzahl", anwendungenText(remote.anwendungen));
    beschreibung.append(neuesElement("strong", "", remote.name), basis, anzahl);
    zeile.append(neuesElement("span", "mono", remote.kuerzel), beschreibung, zeilenaktionen(remote));
    return zeile;
  }

  function anwendungenText(anzahl) {
    if (anzahl === 1) {
      return "1 Anwendung";
    }

    return `${anzahl} Anwendungen`;
  }

  function zeilenaktionen(remote) {
    const aktionen = neuesElement("div", "signal-zeile-aktionen");
    const aendern = aktionsknopf("Ändern", ausloeser => oeffneEingabe(ausloeser, remote));
    const entfernen = aktionsknopf("Entfernen", ausloeser => oeffneEntfernen(ausloeser, remote));
    aendern.setAttribute("aria-label", `Git-Remote „${remote.name}“ ändern`);
    entfernen.setAttribute("aria-label", `Git-Remote „${remote.name}“ entfernen`);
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

  function oeffneEingabe(ausloeser, remote) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    eingabeDialog.querySelector("form").reset();
    leereFeldfehler();
    const kuerzel = element("git-remote-kuerzel");
    if (remote) {
      element("git-remote-eingabetitel").textContent = "Git-Remote ändern";
      kuerzel.value = remote.kuerzel;
      element("git-remote-name").value = remote.name;
      element("git-remote-basis").value = remote.basis;
      oeffneAktion({ art: "aendern", remote, ausloeser, dialog: eingabeDialog }, element("git-remote-name"));
    } else {
      element("git-remote-eingabetitel").textContent = "Git-Remote anlegen";
      oeffneAktion({ art: "anlegen", ausloeser, dialog: eingabeDialog }, kuerzel);
    }

    aktualisiereFolgenhinweis();
  }

  function oeffneEntfernen(ausloeser, remote) {
    if (!darfPflegen || offeneAktion) {
      return;
    }

    element("git-remote-entfernentitel").textContent = `Git-Remote „${remote.kuerzel}“ entfernen?`;
    oeffneAktion({ art: "entfernen", remote, ausloeser, dialog: entfernenDialog },
      entfernenDialog.querySelector("[data-git-remote-abbrechen]"));
  }

  function oeffneAktion(aktion, fokus) {
    verbergeMeldungen();
    aktion.dialog.querySelector("[data-git-remote-fehler]").hidden = true;
    aktion.dialog.querySelector("[data-git-remote-neuladen]").hidden = true;
    offeneAktion = aktion;
    setzeSendend(aktion, false);
    aktion.dialog.showModal();
    fokus.focus();
  }

  // Der Folgenhinweis (PO 2026-12-03) ist eine Hinweiszeile ohne Bestätigungsschritt: sie steht, solange Basis oder Kürzel eines verwendeten
  // Remotes vom gespeicherten Wert abweichen; N kommt aus der Zahl der Liste.
  function aktualisiereFolgenhinweis() {
    const hinweis = element("git-remote-folgen");
    const aktion = offeneAktion;
    hinweis.textContent = "";
    if (!aktion || aktion.art !== "aendern" || aktion.remote.anwendungen < 1) {
      return;
    }

    const basisGeaendert = element("git-remote-basis").value !== aktion.remote.basis;
    const kuerzelGeaendert = element("git-remote-kuerzel").value !== aktion.remote.kuerzel;
    if (basisGeaendert || kuerzelGeaendert) {
      hinweis.textContent = folgensatz(aktion.remote.anwendungen, basisGeaendert, kuerzelGeaendert);
    }
  }

  function folgensatz(anzahl, basisGeaendert, kuerzelGeaendert) {
    const einzahl = anzahl === 1;
    let wirkung = "Agenten sehen sofort das neue Kürzel.";
    if (basisGeaendert && kuerzelGeaendert) {
      wirkung = einzahl ? "Agenten erhalten sofort die neue Klon-Adresse und sehen das neue Kürzel."
        : "Agenten erhalten sofort die neuen Klon-Adressen und sehen das neue Kürzel.";
    } else if (basisGeaendert) {
      wirkung = einzahl ? "Agenten erhalten sofort die neue Klon-Adresse." : "Agenten erhalten sofort die neuen Klon-Adressen.";
    }

    return `Diese Änderung wirkt auf ${anwendungenText(anzahl)}: ${wirkung}`;
  }

  function brichAb(ereignis) {
    ereignis.preventDefault();
    if (offeneAktion && !offeneAktion.sendet) {
      schliesseAktion(true);
    }
  }

  function ladeNeu() {
    const aktion = offeneAktion;
    if (!aktion || aktion.sendet) {
      return;
    }

    schliesseAktion(false);
    element("git-remotes-titel").focus();
    ladeListe();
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
    aktion.dialog.querySelector("[data-git-remote-fehler]").hidden = true;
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
    const einzelpfad = aktion.remote && `${pfad}/${encodeURIComponent(aktion.remote.kuerzel)}`;
    if (aktion.art === "entfernen") {
      return { pfad: einzelpfad, optionen };
    }

    const inhalt = { kuerzel: element("git-remote-kuerzel").value, name: element("git-remote-name").value, basis: element("git-remote-basis").value };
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
    const ansage = formular.querySelector("[data-git-remote-sendestatus]");
    knopf.textContent = vorgang.knopf;
    ansage.textContent = "";
    if (sendet) {
      knopf.textContent = vorgang.sendet;
      ansage.textContent = `Git-Remote wird ${vorgang.getan} …`;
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
      const hinweis = element("git-remotes-rechtsverlust");
      hinweis.hidden = false;
      hinweis.focus();
      return;
    }

    if (antwort.status === 409 && antwort.inhalt.fehler === "remote.verwendet" && Number.isInteger(antwort.inhalt.anwendungen)) {
      schliesseAktion(false);
      zeigeInGebrauch(aktion.remote, antwort.inhalt.anwendungen);
      return;
    }

    if (antwort.status === 404 && antwort.inhalt.fehler === "remote.unbekannt") {
      zeigeInzwischenEntfernt(aktion);
      return;
    }

    zeigeAbweisung(aktion, antwort.inhalt.fehler);
  }

  function zeigePflegeerfolg(aktion, antwort) {
    let gespeichert = antwort;
    if (aktion.art === "entfernen") {
      gespeichert = aktion.remote;
    }

    schliesseAktion(false);
    zeigeMeldung("git-remotes-erfolg", `Git-Remote „${gespeichert.name}“ ${vorgaenge[aktion.art].getan}.`);
    ladeListe(gespeichert.kuerzel);
  }

  // 404: der Remote ist in einem anderen Fenster entfernt worden. Die Eingaben bleiben; „Neu laden“ ist der Ausweg.
  function zeigeInzwischenEntfernt(aktion) {
    const fehler = aktion.dialog.querySelector("[data-git-remote-fehler]");
    fehler.textContent = `Der Remote „${aktion.remote.kuerzel}“ wurde inzwischen entfernt.`;
    fehler.hidden = false;
    const neuLaden = aktion.dialog.querySelector("[data-git-remote-neuladen]");
    neuLaden.hidden = false;
    neuLaden.focus();
  }

  // 409 remote.verwendet: der Eintrag bleibt, in seiner Zeile steht die Meldung mit der Zahl aus der Antwort; der Fokus kehrt auf sein „Entfernen“ zurück.
  function zeigeInGebrauch(remote, anwendungen) {
    const zeile = Array.from(element("git-remote-zeilen").children).find(kandidat => kandidat.dataset.kuerzel === remote.kuerzel);
    if (!zeile) {
      return;
    }

    const alte = zeile.querySelector(".git-remote-in-gebrauch");
    if (alte) {
      alte.remove();
    }

    let satz = `Der Remote „${remote.kuerzel}“ wird von ${anwendungen} Anwendungen verwendet. Entferne zuerst die Zuordnungen.`;
    if (anwendungen === 1) {
      satz = `Der Remote „${remote.kuerzel}“ wird von 1 Anwendung verwendet. Entferne zuerst die Zuordnung.`;
    }

    const meldung = neuesElement("div", "meldung git-remote-in-gebrauch");
    meldung.id = `git-remote-in-gebrauch-${remote.kuerzel}`;
    meldung.setAttribute("role", "alert");
    meldung.append(neuesElement("span", "", satz));
    zeile.append(meldung);
    const entfernen = zeile.querySelector(".signal-zeile-aktionen button:last-child");
    entfernen.setAttribute("aria-describedby", meldung.id);
    entfernen.focus();
  }

  function zeigeAbweisung(aktion, code) {
    const [feld, text] = meldungen.get(code) ||
      ["", `Der Git-Remote konnte nicht ${vorgaenge[aktion.art].getan} werden. Bitte erneut versuchen.`];
    if (feld && aktion.art !== "entfernen") {
      zeigeMeldung(`git-remote-${feld}-fehler`, text);
      const eingabe = element(`git-remote-${feld}`);
      eingabe.setAttribute("aria-invalid", "true");
      eingabe.focus();
      return;
    }

    const fehler = aktion.dialog.querySelector("[data-git-remote-fehler]");
    fehler.textContent = text;
    fehler.hidden = false;
    fehler.focus();
  }

  function leereFeldfehler() {
    for (const feld of felder) {
      element(`git-remote-${feld}-fehler`).hidden = true;
      element(`git-remote-${feld}`).removeAttribute("aria-invalid");
    }
  }

  function zeigeMeldung(id, text) {
    const meldung = element(id);
    meldung.textContent = text;
    meldung.hidden = false;
    return meldung;
  }

  function verbergeMeldungen() {
    for (const id of ["git-remotes-erfolg", "git-remotes-meldung", "git-remotes-rechtsverlust"]) {
      element(id).hidden = true;
    }
  }

  kanbanE.gitRemotes = { istRoute, zeige, setzePflegerecht, verwirf };
  init();
  window.kanbanE.sitzungsende.registriere("gitRemotes", verwirf);
}());
