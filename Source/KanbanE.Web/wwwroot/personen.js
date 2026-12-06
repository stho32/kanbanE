(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const verwaltung = kanbanE.personenVerwaltung;
  const route = "#/benutzer";
  // Die alte Adresse der Seite „Personen“ führt weiter hierher (R00093): `art=agent` wird der Filter „Agenten“, `art=human` „Alle“, die Seitenzahl entfällt.
  const alteRoute = "#/personen";
  const alteVerwaltungsroute = "#/instanz/benutzer";
  const pfad = "/api/personen";
  const proSeite = 40;
  const filterwerte = ["mit-anmeldung", "ohne-anmeldung", "agenten", "stillgelegte"];
  const element = id => document.getElementById(id);
  const anlegedialog = kanbanE.benutzerMitArt.binde(ladeNachAnlegen);
  // Der Suchtext lebt nur hier und im Suchfeld, nie in der Adresse und nie im Verlaufszustand: er kann (für den Superadmin) nach dem Anmeldenamen suchen,
  // und jeder Eintrag, den Zurück und Vor erreichen, behielte ihn über Abmelden und Kontowechsel hinaus (Matrix D3, Muster zustand-in-der-adresse).
  // Neuladen verliert deshalb die Suche; Filter und Seite bleiben in der Adresse.
  let suchtextImSpeicher = "";
  let hatUngueltigenSuchtext = false;
  let leseKennung = 0;
  let gezeigteAdresse = "";
  let suchzeitgeber = 0;
  let letzteSeite = 1;
  let darfKuerzelAendern = false;
  let darfMenschenStilllegen = false;
  let darfAnmeldungAnlegen = false;
  let werFrage = Promise.resolve();
  let werKennung = 0;
  let fokusNachDemLaden = null;
  // Nach einem unbestätigten Zustandswechsel sendet kein Klick mehr, bis eine neu gelesene Liste den Zustand zeigt (R00054, Code-Review B1).
  let zustandGesperrt = false;

  function init() {
    element("personen-erneut").addEventListener("click", ladeErneut);
    element("personen-suchfeld").addEventListener("input", beiSuchEingabe);
    element("personen-neu").addEventListener("click", oeffneAnlegen);
    element("personen-zur-letzten").addEventListener("click", wechsleZurLetztenSeite);
    element("personen-zustand-neu").addEventListener("click", ladeNachUnbestaetigtemZustand);
    for (const knopfDomElement of document.querySelectorAll("#personen-filter button")) {
      knopfDomElement.addEventListener("click", beiFilter);
    }

    window.addEventListener("hashchange", folgeDerAdresse);
    // Ein Passwort im Klartext (Vorschlag) darf nicht aus dem Rückwärts-Cache zurückkehren: vor dem Einfrieren der Seite sind die Dialoge zu und leer.
    window.addEventListener("pagehide", verwaltung.verwirf);
  }

  // Der Knopf verschwindet mit dem Fehler: der Fokus wartet auf der Überschrift, bis die Liste da ist (scheitert sie, zieht er auf „Erneut laden“ zurück).
  function ladeErneut() {
    fokusNachDemLaden = null;
    fokussiereTitel();
    ladeListe(true);
  }

  function istRoute() {
    return istAdresseVon(route) || istAdresseVon(alteRoute) || istAdresseVon(alteVerwaltungsroute);
  }

  function istAdresseVon(adresse) {
    const hash = window.location.hash;
    return hash === adresse || hash.startsWith(adresse + "?");
  }

  function zeige() {
    seite.zeigeNur([]);
    element("personen").hidden = false;
    seite.setzeTitel("Benutzer");
    seite.setzeZustand("angemeldet");
    element("personen-status").textContent = "";
    leereZustandsmeldungen();
    fragePersonenrecht();
    fokussiereTitel();
    ladeListe(true);
  }

  // Das Recht zum Stilllegen eines abgebildeten Menschen nennt der Server (GET /api/wer), nie das Kürzel (Angriffsmatrix I0134 A8, O1).
  // Fehlt die Antwort, bleibt es beim Recht ohne Menschen; entscheiden tut der Server bei jedem Aufruf.
  function fragePersonenrecht() {
    const kennung = ++werKennung;
    darfMenschenStilllegen = false;
    darfAnmeldungAnlegen = false;
    werFrage = seite.frage("/api/wer", { cache: "no-store" }).then(antwort => {
      if (kennung === werKennung && antwort.status === 200) {
        darfMenschenStilllegen = antwort.inhalt.darfMenschenStilllegen === true;
        darfAnmeldungAnlegen = antwort.inhalt.darfSignalePflegen === true;
      }
    });
  }

  function fokussiereTitel() {
    element("personen-titel").focus();
  }

  // Nur der Superadmin mit Sitzung sieht den Einstieg; der Server entscheidet trotzdem je Aufruf (R00052 US-4).
  function setzeKuerzelrecht(darf) {
    darfKuerzelAendern = darf === true;
  }

  function verwirf() {
    suchtextImSpeicher = "";
    hatUngueltigenSuchtext = false;
    leseKennung += 1;
    fokusNachDemLaden = null;
    kanbanE.kuerzelAendern.verwirf();
    kanbanE.personenZustand.verwirf();
    verwaltung.verwirf();
    zustandGesperrt = false;
    sperreAndereAktionen(false);
    werKennung += 1;
    darfMenschenStilllegen = false;
    darfAnmeldungAnlegen = false;
    leereZustandsmeldungen();
    gezeigteAdresse = "";
    window.clearTimeout(suchzeitgeber);
    anlegedialog.verwirf();
    leereListe();
    element("personen-suchfeld").value = "";
    element("personen-status").textContent = "";
    sageAn("");
    element("personen").hidden = true;
  }

  // Zeilen und Spalten der Anmeldung verschwinden mit der Antwort, zu der sie gehörten: nach Abmelden, Ablauf oder Fehler bleibt nichts davon im Dokument (Matrix D3, D4).
  function leereListe() {
    element("personen-zeilen").replaceChildren();
    element("personen-seiten").replaceChildren();
    kanbanE.personenAnmeldung.setzeKopf(element("personen-spaltenkopf"), false);
    kanbanE.personenAnmeldung.setzeSuchhinweis(element("personen-suchfeld"), false);
    element("personen-liste").classList.remove("personen-mit-anmeldung");
  }

  function folgeDerAdresse() {
    if (!istRoute()) {
      verwirf();
      return;
    }

    const istNeueAdresseDerListe = window.location.hash !== gezeigteAdresse && gezeigteAdresse !== "";
    if (istNeueAdresseDerListe) {
      // Eine ausstehende Suche gehörte zum Stand davor und würde den wiederhergestellten Stand überschreiben.
      window.clearTimeout(suchzeitgeber);
      vergissUngueltigenSuchtext();
      ladeListe(true);
    }
  }

  // Ein abgewiesener Suchtext gehörte zu dem alten Link, der ihn trug; die nächste Adresse beginnt ohne ihn (ein neuer alter Link bringt seinen eigenen mit).
  function vergissUngueltigenSuchtext() {
    if (hatUngueltigenSuchtext) {
      suchtextImSpeicher = "";
      hatUngueltigenSuchtext = false;
    }
  }

  // Die Adresse kommt von außen: jeder Wert wird einzeln geprüft, ungültige fallen auf die Vorgabe zurück. Der Suchtext kommt nie aus ihr (siehe `uebernimmSuchtextAusDerAdresse`).
  function liesAdresse() {
    const stand = { suchtext: suchtextImSpeicher, hatUngueltigenSuchtext: hatUngueltigenSuchtext };
    if (istAdresseVon(alteVerwaltungsroute)) {
      return { ...stand, filter: "", seitennummer: 1 };
    }

    if (istAdresseVon(alteRoute)) {
      const alteWerte = liesAbfrageteil(window.location.hash.slice(alteRoute.length + 1));
      return { ...stand, filter: filterAusAlterArt(alteWerte.get("art")), seitennummer: 1 };
    }

    const werte = liesAbfrageteil(window.location.hash.slice(route.length + 1));
    return { ...stand, filter: gueltigerFilter(werte.get("filter")), seitennummer: gueltigeSeite(werte.get("seite")) };
  }

  // Ein Suchtext in der Adresse (alter Link, von Hand geschrieben) wandert in den Speicher; die Adresse wird gleich danach ohne ihn ersetzt.
  // Ein Altlink beginnt ohne q mit leerer Suche. Die gemeinsame Adresse ohne q lässt die laufende Suche stehen.
  // Nur alte Personen-Links behalten ungültigen Suchtext für die Serverabweisung (Matrix U2).
  function uebernimmSuchtextAusDerAdresse() {
    const adressroute = routeDerAdresse();
    const istAltlink = adressroute !== route;
    const abfrageteil = window.location.hash.slice(adressroute.length + 1);
    const werte = liesAbfrageteil(abfrageteil);
    if (!werte.has("q") && !istAltlink) {
      return;
    }

    const roherSuchtext = einzelnerText(werte.get("q"));
    const istUngueltig = roherSuchtext !== "" && gueltigerSuchtext([roherSuchtext]) === "";
    hatUngueltigenSuchtext = adressroute === alteRoute && istUngueltig;
    suchtextImSpeicher = roherSuchtext;
    if (istUngueltig && !hatUngueltigenSuchtext) {
      suchtextImSpeicher = "";
    }
  }

  function routeDerAdresse() {
    return [alteRoute, alteVerwaltungsroute, route].find(istAdresseVon) || route;
  }

  function liesAbfrageteil(abfrageteil) {
    const werte = new Map();
    for (const paar of abfrageteil.split("&")) {
      if (paar === "") {
        continue;
      }

      const trenner = paar.indexOf("=");
      let roherName = paar;
      let roherWert = "";
      if (trenner >= 0) {
        roherName = paar.slice(0, trenner);
        roherWert = paar.slice(trenner + 1);
      }

      const name = dekodiere(roherName);
      const bisher = werte.get(name) || [];
      bisher.push(dekodiere(roherWert));
      werte.set(name, bisher);
    }

    return werte;
  }

  function dekodiere(roherWert) {
    try {
      return decodeURIComponent(roherWert.replace(/\+/g, " "));
    } catch (fehler) {
      return null;
    }
  }

  function einzelnerText(texte) {
    const istEinText = Array.isArray(texte) && texte.length === 1 && typeof texte[0] === "string";
    if (!istEinText) {
      return "";
    }

    return texte[0];
  }

  function gueltigerSuchtext(suchtexte) {
    const istZulaessig = Array.isArray(suchtexte) && suchtexte.length === 1 && typeof suchtexte[0] === "string" &&
      suchtexte[0].length <= 64 && !/\p{Cc}/u.test(suchtexte[0]);
    if (!istZulaessig) {
      return "";
    }

    return suchtexte[0];
  }

  function gueltigerFilter(filter) {
    const istZulaessig = Array.isArray(filter) && filter.length === 1 && filterwerte.includes(filter[0]);
    if (!istZulaessig) {
      return "";
    }

    return filter[0];
  }

  function filterAusAlterArt(arten) {
    const istAgent = Array.isArray(arten) && arten.length === 1 && arten[0] === "agent";
    if (!istAgent) {
      return "";
    }

    return "agenten";
  }

  function gueltigeSeite(seiten) {
    const istZiffernfolge = Array.isArray(seiten) && seiten.length === 1 && typeof seiten[0] === "string" && /^[1-9][0-9]{0,3}$/.test(seiten[0]);
    if (!istZiffernfolge || Number(seiten[0]) > 1000) {
      return 1;
    }

    return Number(seiten[0]);
  }

  // Die Adresse wird aus erlaubten Teilen gebaut und serialisiert, nie aus einer alten Zeichenkette verkettet.
  function bildeAdresse(stand) {
    const werte = new URLSearchParams();
    if (stand.filter !== "") {
      werte.set("filter", stand.filter);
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

  function wechsleAdresse(stand, alsNeuerVerlaufseintrag, suchfeldBehalten) {
    const adresse = window.location.pathname + window.location.search + bildeAdresse(stand);
    if (alsNeuerVerlaufseintrag) {
      history.pushState(null, "", adresse);
    } else {
      history.replaceState(null, "", adresse);
    }

    ladeListe(!suchfeldBehalten);
  }

  function beiSuchEingabe(ereignis) {
    const suchtext = ereignis.currentTarget.value;
    window.clearTimeout(suchzeitgeber);
    suchzeitgeber = window.setTimeout(() => {
      const stand = liesAdresse();
      suchtextImSpeicher = suchtext.slice(0, 64);
      hatUngueltigenSuchtext = false;
      wechsleAdresse({ suchtext: suchtextImSpeicher, filter: stand.filter, seitennummer: 1 }, false, true);
    }, 250);
  }

  // Beim Filterwechsel gilt auch während der Eingabepause der aktuelle Suchtext. Nur der Filter kommt in die Adresse.
  function beiFilter(ereignis) {
    window.clearTimeout(suchzeitgeber);
    const suchtext = gueltigerSuchtext([element("personen-suchfeld").value]);
    suchtextImSpeicher = suchtext;
    hatUngueltigenSuchtext = false;
    wechsleAdresse({ suchtext: suchtext, filter: ereignis.currentTarget.dataset.filter, seitennummer: 1 }, true, false);
  }

  async function ladeListe(suchfeldSetzen) {
    uebernimmSuchtextAusDerAdresse();
    const stand = liesAdresse();
    const adresse = bildeAdresse(stand);
    if (window.location.hash !== adresse) {
      history.replaceState(null, "", window.location.pathname + window.location.search + adresse);
    }

    gezeigteAdresse = adresse;
    if (suchfeldSetzen) {
      element("personen-suchfeld").value = stand.suchtext;
    }

    zeigeFilter(stand.filter);
    zeigeListenbereich("personen-laedt");
    sageAn("Benutzer werden geladen …");
    const kennung = ++leseKennung;
    const warGesperrt = zustandGesperrt;
    const werte = new URLSearchParams({ seite: String(stand.seitennummer), proSeite: String(proSeite) });
    if (stand.filter !== "") {
      werte.set("filter", stand.filter);
    }

    if (stand.suchtext.trim() !== "" || stand.hatUngueltigenSuchtext) {
      werte.set("q", stand.suchtext);
    }

    const antwort = await seite.frage(`${pfad}?${werte}`, { cache: "no-store" });
    await werFrage;
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    wendeListenantwortAn(antwort, stand, warGesperrt);
  }

  function zeigeFilter(filter) {
    for (const knopfDomElement of document.querySelectorAll("#personen-filter button")) {
      knopfDomElement.setAttribute("aria-pressed", String(knopfDomElement.dataset.filter === filter));
    }
  }

  // warGesperrt: die Anfrage begann nach dem unbestätigten Wechsel — erst ihre gültige Antwort hebt die Sperre auf.
  function wendeListenantwortAn(antwort, stand, warGesperrt) {
    if (antwort.status === 401) {
      leereListe();
      sageAn("");
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    const istListe = antwort.status === 200 && Array.isArray(antwort.inhalt.eintraege) && Number.isInteger(antwort.inhalt.gesamt);
    if (!istListe) {
      // Der Fehler sagt sich selbst als Alarm an; die Region wird leer, damit der nächste Ladehinweis wieder als Änderung gilt.
      leereListe();
      sageAn("");
      zeigeListenbereich("personen-ladefehler");
      fokussiereErneutLaden();
      return;
    }

    if (warGesperrt) {
      zustandGesperrt = false;
    }

    zeigeEintraege(antwort.inhalt, stand);
  }

  // „Erneut laden“ ist das Fokusziel des Ladefehlers, solange der Fokus nicht in Filter oder Suche liegt (dort bleibt er, auch beim Tippen).
  function fokussiereErneutLaden() {
    const fokus = document.activeElement;
    const liegtInDenWerkzeugen = fokus !== null && fokus.closest(".personen-werkzeuge") !== null;
    if (!liegtInDenWerkzeugen) {
      element("personen-erneut").focus();
    }
  }

  function zeigeEintraege(liste, stand) {
    if (liste.eintraege.length === 0 && liste.gesamt > 0) {
      zeigeHinterDerLetztenSeite(liste, stand);
      return;
    }

    if (liste.gesamt === 0) {
      zeigeListenbereich("personen-leer");
      sageAn(element("personen-leer").textContent);
      fokussiereNachDemLaden(stand, false);
      return;
    }

    const hatVerwaltungsaktion = eintrag => verwaltung.aktionenFuer(eintrag).length > 0;
    element("personen-aktionen-kopf").hidden = !(darfKuerzelAendern || liste.eintraege.some(hatZustandsaktion) || liste.eintraege.some(hatVerwaltungsaktion));
    const mitAnmeldung = kanbanE.personenAnmeldung.tragtAnmeldung(liste.eintraege);
    kanbanE.personenAnmeldung.setzeKopf(element("personen-spaltenkopf"), mitAnmeldung);
    kanbanE.personenAnmeldung.setzeSuchhinweis(element("personen-suchfeld"), mitAnmeldung);
    element("personen-liste").classList.toggle("personen-mit-anmeldung", mitAnmeldung);
    element("personen-zeilen").replaceChildren(...liste.eintraege.map(eintrag => baueZeile(eintrag, mitAnmeldung)));
    const seitenstand = { seite: stand.seitennummer, proSeite: proSeite, gesamt: liste.gesamt, einheit: "Personen" };
    bausteine.baueSeitenwaehler(element("personen-seiten"), seitenstand,
      neueSeite => wechsleAdresse({ suchtext: stand.suchtext, filter: stand.filter, seitennummer: neueSeite }, true, false));
    zeigeListenbereich("personen-liste");
    sageAn(trefferzahlText(liste.gesamt));
    fokussiereNachDemLaden(stand, true);
  }

  function trefferzahlText(gesamt) {
    if (gesamt === 1) {
      return "1 Person gefunden.";
    }

    return `${gesamt} Personen gefunden.`;
  }

  // Die Ansageregion steht von Anfang an im Dokument (WCAG 4.1.3); die sichtbaren Hinweise erscheinen und verschwinden, ohne selbst anzusagen.
  function sageAn(text) {
    element("personen-ansage").textContent = text;
  }

  function zeigeHinterDerLetztenSeite(liste, stand) {
    letzteSeite = Math.max(1, Math.ceil(liste.gesamt / proSeite));
    let seitenwort = "Seiten";
    if (letzteSeite === 1) {
      seitenwort = "Seite";
    }

    element("personen-ausserhalb-text").textContent = `Seite ${stand.seitennummer} gibt es nicht. Es gibt ${letzteSeite} ${seitenwort}.`;
    zeigeListenbereich("personen-ausserhalb");
    sageAn(element("personen-ausserhalb-text").textContent);
    fokussiereNachDemLaden(stand, false);
  }

  function wechsleZurLetztenSeite() {
    const stand = liesAdresse();
    wechsleAdresse({ suchtext: stand.suchtext, filter: stand.filter, seitennummer: letzteSeite }, false, false);
  }

  function zeigeListenbereich(sichtbar) {
    for (const id of ["personen-laedt", "personen-leer", "personen-ausserhalb", "personen-ladefehler", "personen-liste"]) {
      element(id).hidden = id !== sichtbar;
    }
  }

  // Name, Kürzel und Art kommen vom Server und werden nur als Text eingesetzt; Klassen entstehen aus festen Werten.
  function baueZeile(eintrag, mitAnmeldung) {
    const chip = artchipFuer(eintrag.art);
    const zeileDomElement = neuesElement("div", "personen-zeile " + chip.klasse);
    zeileDomElement.setAttribute("role", "row");
    const personDomElement = neuesElement("span", "personen-person");
    personDomElement.setAttribute("role", "cell");
    const avatarDomElement = neuesElement("span", "personen-avatar", anfangsbuchstabe(eintrag.name));
    avatarDomElement.setAttribute("aria-hidden", "true");
    const nameDomElement = neuesElement("span", "personen-namenszeile", "");
    nameDomElement.append(neuesElement("bdi", "personen-name", String(eintrag.name)));
    if (eintrag.zustand === "stillgelegt") {
      nameDomElement.append(" ", neuesElement("span", "personen-chip personen-still", "stillgelegt"));
    }

    personDomElement.append(avatarDomElement, nameDomElement);
    zeileDomElement.append(personDomElement, zelle("personen-kuerzel", "Kürzel", neuesElement("bdi", "mono", String(eintrag.kuerzel))),
      zelle("personen-merkmale", "Art", neuesElement("span", "personen-chip " + chip.klasse, chip.text)),
      zelle("personen-anmeldung", "Anmeldung", ...anmeldung(eintrag)));
    if (mitAnmeldung) {
      zeileDomElement.append(...kanbanE.personenAnmeldung.baueZellen(eintrag, zelle, neuesElement));
    }

    const aktionen = zeilenaktionen(eintrag);
    if (aktionen.length > 0) {
      zeileDomElement.append(aktionszelle(aktionen));
    }

    return zeileDomElement;
  }

  // Anmeldung: „mit“ (Benutzer, Person aktiv), „gelöscht“ (Benutzer da, Person stillgelegt — ein Benutzer wird nur durch Löschen stillgelegt), „ohne“;
  // beim Agenten ein Gedankenstrich, für Hilfsmittel „Nicht anwendbar für Agenten“ — kein vierter Wert (Artboard D0015, PO #238).
  function anmeldung(eintrag) {
    if (eintrag.art !== "human") {
      const hilfstext = neuesElement("span", "personen-vorgelesen", "Nicht anwendbar für Agenten");
      if (eintrag.art !== "agent") {
        hilfstext.textContent = "Kein Wert";
      }

      const strich = neuesElement("span", "", "—");
      strich.setAttribute("aria-hidden", "true");
      return [strich, hilfstext];
    }

    if (eintrag.mitBenutzer !== true) {
      return ["ohne"];
    }

    if (eintrag.zustand === "stillgelegt") {
      return ["gelöscht"];
    }

    return ["mit"];
  }

  // Aktion nur mit Recht: ein Agent ohne Benutzer für jeden, ein abgebildeter Mensch nur für den Superadmin, eine Person mit Benutzer nie.
  function hatZustandsaktion(eintrag) {
    const kenntDenZustand = eintrag.zustand === "aktiv" || eintrag.zustand === "stillgelegt";
    const hatBenutzer = eintrag.mitBenutzer !== false;
    const istAgent = eintrag.art === "agent";
    const istAbgebildeterMensch = eintrag.art === "human" && darfMenschenStilllegen;
    return kenntDenZustand && !hatBenutzer && (istAgent || istAbgebildeterMensch);
  }

  function zeilenaktionen(eintrag) {
    const aktionen = [];
    if (darfKuerzelAendern) {
      aktionen.push(kuerzelaktion(eintrag));
    }

    aktionen.push(...verwaltung.baueKnoepfe(eintrag, neuesElement, oeffneVerwaltung));
    if (hatZustandsaktion(eintrag)) {
      aktionen.push(zustandsaktion(eintrag));
    }

    return aktionen;
  }

  function aktionszelle(aktionen) {
    const zelleDomElement = neuesElement("span", "personen-aktion");
    zelleDomElement.setAttribute("role", "cell");
    zelleDomElement.append(...aktionen);
    return zelleDomElement;
  }

  function kuerzelaktion(eintrag) {
    // Der Name steht nur als vorgelesener Text im Knopf, nie in einem Attribut (Fremdtext bleibt Text).
    const knopfDomElement = neuesElement("button", "btn", "Kürzel ändern");
    knopfDomElement.type = "button";
    knopfDomElement.dataset.kuerzel = String(eintrag.kuerzel);
    knopfDomElement.dataset.aktion = "kuerzel";
    knopfDomElement.append(neuesElement("span", "personen-vorgelesen", ` · ${String(eintrag.name)}`));
    knopfDomElement.addEventListener("click", ereignis => oeffneKuerzelAendern(eintrag, ereignis.currentTarget));
    return knopfDomElement;
  }

  function zustandsaktion(eintrag) {
    const istStillgelegt = eintrag.zustand === "stillgelegt";
    let beschriftung = "Stilllegen";
    if (istStillgelegt) {
      beschriftung = "Zurückholen";
    }

    const knopfDomElement = neuesElement("button", "btn", beschriftung);
    knopfDomElement.type = "button";
    knopfDomElement.dataset.kuerzel = String(eintrag.kuerzel);
    knopfDomElement.dataset.aktion = "zustand";
    knopfDomElement.append(neuesElement("span", "personen-vorgelesen", ` · ${String(eintrag.name)}`));
    if (!istStillgelegt) {
      knopfDomElement.setAttribute("aria-haspopup", "dialog");
    }

    if (zustandGesperrt) {
      knopfDomElement.setAttribute("aria-disabled", "true");
    }

    knopfDomElement.addEventListener("click", ereignis => wechsleZustand(eintrag, ereignis.currentTarget));
    return knopfDomElement;
  }

  function wechsleZustand(eintrag, knopfDomElement) {
    if (kanbanE.personenZustand.laeuft() || zustandGesperrt) {
      return;
    }

    leereZustandsmeldungen();
    element("personen-status").textContent = "";
    const auftrag = {
      kuerzel: String(eintrag.kuerzel),
      name: String(eintrag.name),
      ausloeserDomElement: knopfDomElement,
      zeigeStatus: text => {
        element("personen-status").textContent = text;
      },
      nachErfolg: text => {
        element("personen-status").textContent = text;
        ladeNachZustand(String(eintrag.kuerzel));
      },
      sperreSeite: sperreAndereAktionen,
      nachAbweisung: teile => zeigeZustandsmeldung(teile),
      nachUnbestaetigt: text => zeigeUnbestaetigtenZustand(text),
      nachNeuLaden: () => ladeListe(false),
      nachAbgelaufenerSitzung: () => kanbanE.anmeldung.zeigeSitzungAbgelaufen()
    };
    if (eintrag.zustand === "stillgelegt") {
      kanbanE.personenZustand.zurueckholen(auftrag);
      return;
    }

    kanbanE.personenZustand.stilllegen(auftrag);
  }

  // Solange ein Zustandsauftrag in der Luft ist, öffnet weder „Kürzel ändern“ noch „+ Person“ einen Dialog (Code-Review B2).
  function sperreAndereAktionen(istGesperrt) {
    const knoepfe = [element("personen-neu"), ...document.querySelectorAll(
      "#personen-zeilen button[data-aktion=kuerzel], #personen-zeilen button[data-aktion=passwort], #personen-zeilen button[data-aktion=verlauf], #personen-zeilen button[data-aktion=loeschen]")];
    for (const knopfDomElement of knoepfe) {
      if (istGesperrt) {
        knopfDomElement.setAttribute("aria-disabled", "true");
      } else {
        knopfDomElement.removeAttribute("aria-disabled");
      }
    }
  }

  function leereZustandsmeldungen() {
    element("personen-zustand-meldung").hidden = true;
    element("personen-zustand-unbestaetigt").hidden = true;
  }

  // teile: Text und Elemente der Meldung, nie Markup aus Fremdtext.
  function zeigeZustandsmeldung(teile) {
    const meldungDomElement = element("personen-zustand-meldung");
    element("personen-status").textContent = "";
    meldungDomElement.replaceChildren(...teile);
    meldungDomElement.hidden = false;
    meldungDomElement.focus();
  }

  // Kein Erfolg behauptet: zuerst die Liste neu laden, nicht erneut senden.
  function zeigeUnbestaetigtenZustand(text) {
    zustandGesperrt = true;
    for (const knopfDomElement of document.querySelectorAll("#personen-zeilen button[data-aktion=zustand]")) {
      knopfDomElement.setAttribute("aria-disabled", "true");
    }

    element("personen-status").textContent = "";
    element("personen-zustand-unbestaetigt-text").textContent = text;
    element("personen-zustand-unbestaetigt").hidden = false;
    element("personen-zustand-neu").focus();
  }

  function ladeNachUnbestaetigtemZustand() {
    leereZustandsmeldungen();
    fokusNachDemLaden = null;
    fokussiereTitel();
    ladeListe(false);
  }

  // Nach dem Wechsel liegt der Fokus auf der Zeilenaktion derselben Person; solange die Liste lädt, wartet er auf der Überschrift.
  function ladeNachZustand(kuerzel) {
    fokusNachDemLaden = { kuerzel: kuerzel, aktion: "zustand" };
    fokussiereTitel();
    ladeListe(false);
  }

  function oeffneKuerzelAendern(eintrag, knopfDomElement) {
    if (kanbanE.personenZustand.laeuft()) {
      return;
    }

    element("personen-status").textContent = "";
    oeffnePersonenkuerzel({
      kuerzel: String(eintrag.kuerzel),
      name: String(eintrag.name),
      ausloeserDomElement: knopfDomElement,
      nachErfolg: (kuerzel, name) => {
        element("personen-status").textContent = `„${name}“ heißt jetzt ${kuerzel}.`;
        ladeNachWechsel(kuerzel);
      },
      nachNeuLaden: () => {
        ladeNachWechsel(String(eintrag.kuerzel));
      },
      nachAbgelaufenerSitzung: () => kanbanE.anmeldung.zeigeSitzungAbgelaufen()
    });
  }

  function oeffnePersonenkuerzel(auftrag) {
    kanbanE.kuerzelAendern.oeffne({
      ...auftrag,
      pfad: "/api/personen",
      codes: { form: "kuerzel.ungueltig", vergeben: "person.kuerzel-vergeben" },
      neuLadenBei: ["person.ausgetauscht"],
      zielmeldungen: new Map([
        ["person.unbekannt", "Diese Person ist unter dem bisherigen Kürzel nicht mehr verfügbar."],
        ["person.ausgetauscht", "Unter diesem Kürzel gibt es jetzt eine andere Person. Lade die Liste neu, bevor du ein Kürzel änderst."]
      ]),
      saetze: personenkuerzelfolgen,
      nachErfolg: (kuerzel, name) => {
        kanbanE.anmeldung.liesKuerzelNeu();
        auftrag.nachErfolg(kuerzel, name);
      }
    });
  }

  function personenkuerzelfolgen(folgen, alt) {
    const { code } = kanbanE.kuerzelAendern;
    const saetze = [zustaendigkeitssatz(folgen), erwaehnungssatz(folgen, alt)];
    const laeuftInsLeere = ["Läuft ins Leere: Agenten und Skripte mit „", code(`X-KanbanE-Wer: ${alt}`), "“, Adressen und Lesezeichen mit „",
      code(alt), "“, Schnelleingaben und Filter mit „", code(`@${alt}`), "“."];
    if (folgen.art === "agent") {
      return [laeuftInsLeere, ...saetze];
    }

    saetze.push(laeuftInsLeere);
    if (folgen.art === "human" && folgen.mitBenutzer === true) {
      saetze.push(["Anmeldename und Passwort bleiben unverändert."]);
    }

    return saetze;
  }

  function zustaendigkeitssatz(folgen) {
    const anzahl = Number(folgen.zustaendigkeiten);
    if (anzahl === 0) {
      return ["Keine Zuständigkeiten."];
    }

    const { mehrzahl } = kanbanE.kuerzelAendern;
    return [`Folgt ohne Zutun: ${anzahl} ${mehrzahl(anzahl, "Zuständigkeit", "Zuständigkeiten")}, Rechte, API-Keys und Verlauf.`];
  }

  function erwaehnungssatz(folgen, alt) {
    const { code, mehrzahl } = kanbanE.kuerzelAendern;
    const aufgaben = Number(folgen.aufgabenMitErwaehnung);
    const infobereiche = Number(folgen.infobereicheMitErwaehnung);
    if (aufgaben === 0 && infobereiche === 0) {
      return ["Keine Erwähnungen von ", code(`@${alt}`), " gefunden."];
    }

    return ["Bleibt als Text stehen: Erwähnungen von ", code(`@${alt}`),
      ` in ${aufgaben} ${mehrzahl(aufgaben, "Aufgabe", "Aufgaben")} und ${infobereiche} ${mehrzahl(infobereiche, "Info-Bereich", "Info-Bereichen")}.`];
  }

  // Der Dialog ist zu, die Liste lädt: der Fokus wartet auf der Überschrift, nie auf BODY (WCAG 2.4.3).
  function ladeNachWechsel(kuerzel) {
    fokusNachDemLaden = { kuerzel: kuerzel, aktion: "kuerzel" };
    fokussiereTitel();
    ladeListe(false);
  }

  // Die drei Dialoge der Verwaltung (R00094): sie bekommen die Beschreibung des Knopfs als Fokusziel, nie das Element — die Liste lädt unter ihnen neu.
  // Nach einer Aktion liegt der Fokus wieder auf demselben Knopf; gibt es ihn nicht mehr (die Anmeldung ist gelöscht), auf einem Knopf derselben Zeile.
  function oeffneVerwaltung(aktion, eintrag) {
    if (kanbanE.personenZustand.laeuft()) {
      return;
    }

    const kuerzel = String(eintrag.kuerzel);
    const ziel = { kuerzel: kuerzel, aktion: aktion, ersatz: ["verlauf", "kuerzel"] };
    element("personen-status").textContent = "";
    verwaltung.oeffne(aktion, {
      eintrag: eintrag,
      fokusziel: { focus: () => fokussiereZeilenaktion(ziel) },
      nachErfolg: (text, verwaisteBoards) => {
        zeigeVerwaltungserfolg(text, verwaisteBoards);
        fokusNachDemLaden = ziel;
        fokussiereTitel();
        ladeListe(false);
      },
      nachNeuLaden: () => {
        fokusNachDemLaden = ziel;
        ladeListe(false);
      },
      nachAbgelaufenerSitzung: () => kanbanE.anmeldung.zeigeSitzungAbgelaufen()
    });
  }

  function zeigeVerwaltungserfolg(text, verwaisteBoards) {
    const statusDomElement = element("personen-status");
    statusDomElement.textContent = text;
    if (!Array.isArray(verwaisteBoards)) {
      return;
    }

    for (const board of verwaisteBoards) {
      const titelDomElement = neuesElement("bdi", "", board.titel);
      statusDomElement.append(" Board „", titelDomElement, "“ verwaltest du, bis ein Admin benannt ist.");
    }
  }

  // Der Fokus folgt dem Benutzer über sein Kürzel und die Aktion, nie über ein gehaltenes Element; ohne Knopf bleibt er auf der Überschrift, nie auf BODY.
  function fokussiereZeilenaktion(ziel) {
    const knopfDomElement = findeZeilenaktion(ziel);
    if (knopfDomElement === undefined) {
      fokussiereTitel();
      return;
    }

    knopfDomElement.focus();
  }

  function findeZeilenaktion(ziel) {
    const knoepfe = Array.from(element("personen-zeilen").querySelectorAll("button[data-kuerzel]"))
      .filter(knopf => knopf.dataset.kuerzel === ziel.kuerzel);
    for (const aktion of [ziel.aktion, ...(ziel.ersatz || [])]) {
      const treffer = knoepfe.find(knopf => knopf.dataset.aktion === aktion);
      if (treffer !== undefined) {
        return treffer;
      }
    }

    return undefined;
  }

  // Nach einem Wechsel steht der Fokus auf der Zeilenaktion derselben Person. Fehlt sie, weil die Suche sie ausblendet oder die Liste leer
  // ist, steht er im Suchfeld; fehlt sie nur auf dieser Seite, auf dem Titel.
  function fokussiereNachDemLaden(stand, hatZeilen) {
    const gesuchteAktion = fokusNachDemLaden;
    fokusNachDemLaden = null;
    if (gesuchteAktion === null) {
      return;
    }

    const knopfDomElement = findeZeilenaktion(gesuchteAktion);
    if (hatZeilen && knopfDomElement !== undefined) {
      knopfDomElement.focus();
      return;
    }

    if (!hatZeilen || stand.suchtext.trim() !== "") {
      element("personen-suchfeld").focus();
      return;
    }

    fokussiereTitel();
  }

  // Art der Zeile: Mensch oder Agent; die Anmeldung steht in ihrer eigenen Spalte.
  function artchipFuer(art) {
    if (art === "agent") {
      return { klasse: "personen-agent", text: "Agent" };
    }

    if (art === "human") {
      return { klasse: "personen-mensch", text: "Mensch" };
    }

    return { klasse: "personen-unbekannt", text: String(art) };
  }

  function chipFuer(art, mitBenutzer) {
    if (art === "agent") {
      return { klasse: "personen-agent", text: "Agent" };
    }

    if (art === "human" && mitBenutzer === true) {
      return { klasse: "personen-mensch", text: "Mensch" };
    }

    if (art === "human") {
      return { klasse: "personen-abgebildet", text: "abgebildet" };
    }

    return { klasse: "personen-unbekannt", text: String(art) };
  }

  function anfangsbuchstabe(name) {
    const graphem = kanbanE.fremdtext.ersterSichtbarer(String(name));
    if (graphem === "") {
      return "?";
    }

    return graphem.toLocaleUpperCase("de-DE");
  }

  function zelle(klasse, feldname, ...werteDomElement) {
    const zelleDomElement = neuesElement("span", klasse);
    zelleDomElement.setAttribute("role", "cell");
    const feldnameDomElement = neuesElement("span", "personen-feldname", feldname);
    feldnameDomElement.setAttribute("aria-hidden", "true");
    zelleDomElement.append(feldnameDomElement, ...werteDomElement);
    return zelleDomElement;
  }

  async function oeffneAnlegen() {
    const kennung = werKennung;
    await werFrage;
    if (kennung !== werKennung || !istRoute() || kanbanE.personenZustand.laeuft()) {
      return;
    }

    element("personen-status").textContent = "";
    anlegedialog.oeffne(darfAnmeldungAnlegen);
  }

  function ladeNachAnlegen(benutzer) {
    const nameDomElement = neuesElement("bdi", "", benutzer.name);
    element("personen-status").replaceChildren("Benutzer angelegt. „", nameDomElement, `“ (${benutzer.kuerzel})`);
    ladeListe(true);
  }

  function neuesElement(tag, klasse, text = "") {
    const domElement = document.createElement(tag);
    if (klasse !== "") {
      domElement.className = klasse;
    }

    domElement.textContent = text;
    return domElement;
  }

  kanbanE.personen = { istRoute, zeige, verwirf, fokussiereTitel, setzeKuerzelrecht, oeffnePersonenkuerzel, chipFuer };
  init();
}());
