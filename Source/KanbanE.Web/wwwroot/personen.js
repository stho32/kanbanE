(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const route = "#/benutzer";
  // Die alte Adresse der Seite „Personen“ führt weiter hierher (R00093): `art=agent` wird der Filter „Agenten“, `art=human` „Alle“, die Seitenzahl entfällt.
  const alteRoute = "#/personen";
  const pfad = "/api/personen";
  const proSeite = 40;
  const filterwerte = ["mit-anmeldung", "ohne-anmeldung", "agenten", "stillgelegte"];
  const fehlgeschlagen = "Das Anlegen ist fehlgeschlagen. Prüfe bei einem Verbindungsabbruch zuerst, ob die Person schon in der Liste steht.";
  const meldungen = new Map([
    ["kuerzel.ungueltig", ["kuerzel", "Das Kürzel braucht 1 bis 8 Kleinbuchstaben oder Ziffern (a–z, 0–9)."]],
    ["name.ungueltig", ["name", "Gib einen Namen mit 1 bis 200 Zeichen ohne Steuerzeichen ein."]],
    ["art.ungueltig", ["art", "Wähle „Mensch (ohne Anmeldung)“ oder „Agent“."]],
    ["anfrage.ungueltig", ["", "Die Angaben konnten nicht verarbeitet werden. Prüfe deine Eingaben und versuche es erneut."]],
    ["person.zu-viele", ["", "Es gibt bereits 1.000 oder mehr Personen. Über diese Maske kann keine weitere Person angelegt werden."]],
    ["anfrage.zu-gross", ["", "Die Angaben sind zu umfangreich. Kürze den Namen und versuche es erneut."]],
    ["anfrage.kein-json", ["", "Die Angaben konnten nicht gelesen werden. Versuche es erneut."]]
  ]);
  const felder = ["kuerzel", "name", "art"];
  const element = id => document.getElementById(id);
  const dialogDomElement = element("personen-anlegen-dialog");
  const formularDomElement = dialogDomElement.querySelector("form");
  const artDomElement = element("personen-art");
  let leseKennung = 0;
  let gezeigteAdresse = "";
  let sendet = false;
  let suchzeitgeber = 0;
  let letzteSeite = 1;
  let darfKuerzelAendern = false;
  let darfMenschenStilllegen = false;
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
    element("personen-abbrechen").addEventListener("click", brichAb);
    for (const knopfDomElement of document.querySelectorAll("#personen-filter button")) {
      knopfDomElement.addEventListener("click", beiFilter);
    }

    artDomElement.addEventListener("keydown", sendeMitEnter);
    dialogDomElement.addEventListener("cancel", brichAb);
    formularDomElement.addEventListener("submit", sende);
    bausteine.halteFokusImDialog(dialogDomElement);
    window.addEventListener("hashchange", folgeDerAdresse);
  }

  // Der Knopf verschwindet mit dem Fehler: der Fokus wartet auf der Überschrift, bis die Liste da ist (scheitert sie, zieht er auf „Erneut laden“ zurück).
  function ladeErneut() {
    fokusNachDemLaden = null;
    fokussiereTitel();
    ladeListe(true);
  }

  function istRoute() {
    return istAdresseVon(route) || istAdresseVon(alteRoute);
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
    werFrage = seite.frage("/api/wer", { cache: "no-store" }).then(antwort => {
      if (kennung === werKennung && antwort.status === 200) {
        darfMenschenStilllegen = antwort.inhalt.darfMenschenStilllegen === true;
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
    leseKennung += 1;
    fokusNachDemLaden = null;
    kanbanE.kuerzelAendern.verwirf();
    kanbanE.personenZustand.verwirf();
    zustandGesperrt = false;
    sperreAndereAktionen(false);
    werKennung += 1;
    darfMenschenStilllegen = false;
    leereZustandsmeldungen();
    gezeigteAdresse = "";
    window.clearTimeout(suchzeitgeber);
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    element("personen-zeilen").replaceChildren();
    element("personen-seiten").replaceChildren();
    element("personen-suchfeld").value = "";
    element("personen-status").textContent = "";
    sageAn("");
    element("personen").hidden = true;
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
      ladeListe(true);
    }
  }

  // Die Adresse kommt von außen: jeder Wert wird einzeln geprüft, ungültige fallen auf die Vorgabe zurück.
  function liesAdresse() {
    if (istAdresseVon(alteRoute)) {
      const alteWerte = liesAbfrageteil(window.location.hash.slice(alteRoute.length + 1));
      const roherSuchtext = einzelnerText(alteWerte.get("q"));
      const hatUngueltigenSuchtext = roherSuchtext !== "" && gueltigerSuchtext([roherSuchtext]) === "";
      // Ein alter Link mit ungültigem Suchtext fällt nicht auf „Alle“ zurück: der Server weist ihn ab, die Seite zeigt den Fehler der Suche (Matrix U2).
      return { suchtext: roherSuchtext, hatUngueltigenSuchtext: hatUngueltigenSuchtext, filter: filterAusAlterArt(alteWerte.get("art")), seitennummer: 1 };
    }

    const werte = liesAbfrageteil(window.location.hash.slice(route.length + 1));
    const fuehrtAltlinkSuche = fuehrtDerVerlaufseintragDenSuchtext(einzelnerText(werte.get("q")));
    return {
      suchtext: fuehrtAltlinkSuche ? einzelnerText(werte.get("q")) : gueltigerSuchtext(werte.get("q")),
      hatUngueltigenSuchtext: fuehrtAltlinkSuche,
      filter: gueltigerFilter(werte.get("filter")),
      seitennummer: gueltigeSeite(werte.get("seite"))
    };
  }

  // Die Umleitung eines alten Links vermerkt den abgewiesenen Suchtext im Verlaufseintrag: „Erneut laden“ und das Neuladen senden ihn wieder.
  // Dieselbe Adresse von Hand geschrieben trägt den Vermerk nicht und fällt auf „Alle“ zurück.
  function fuehrtDerVerlaufseintragDenSuchtext(suchtext) {
    const vermerk = history.state;
    return suchtext !== "" && vermerk !== null && typeof vermerk === "object" && vermerk.abgewiesenerSuchtext === suchtext;
  }

  function liesAbfrageteil(abfrageteil) {
    const werte = new Map();
    for (const paar of abfrageteil.split("&")) {
      if (paar === "") {
        continue;
      }

      const trenner = paar.indexOf("=");
      let name = paar;
      let roherWert = "";
      if (trenner >= 0) {
        name = paar.slice(0, trenner);
        roherWert = paar.slice(trenner + 1);
      }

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

  function vermerkFuer(stand) {
    if (!stand.hatUngueltigenSuchtext) {
      return null;
    }

    return { abgewiesenerSuchtext: stand.suchtext };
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
      wechsleAdresse({ suchtext: suchtext.slice(0, 64), filter: stand.filter, seitennummer: 1 }, false, true);
    }, 250);
  }

  // Das Suchfeld gilt, auch wenn die Eingabepause noch läuft: sie endet hier, der Suchtext geht mit dem Filter in die Adresse und bleibt im Feld.
  function beiFilter(ereignis) {
    window.clearTimeout(suchzeitgeber);
    const suchtext = gueltigerSuchtext([element("personen-suchfeld").value]);
    wechsleAdresse({ suchtext: suchtext, filter: ereignis.currentTarget.dataset.filter, seitennummer: 1 }, true, false);
  }

  async function ladeListe(suchfeldSetzen) {
    const stand = liesAdresse();
    const adresse = bildeAdresse(stand);
    if (window.location.hash !== adresse) {
      history.replaceState(vermerkFuer(stand), "", window.location.pathname + window.location.search + adresse);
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
      sageAn("");
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    const istListe = antwort.status === 200 && Array.isArray(antwort.inhalt.eintraege) && Number.isInteger(antwort.inhalt.gesamt);
    if (!istListe) {
      // Der Fehler sagt sich selbst als Alarm an; die Region wird leer, damit der nächste Ladehinweis wieder als Änderung gilt.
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

    element("personen-aktionen-kopf").hidden = !(darfKuerzelAendern || liste.eintraege.some(hatZustandsaktion));
    element("personen-zeilen").replaceChildren(...liste.eintraege.map(baueZeile));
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
  function baueZeile(eintrag) {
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
    const knoepfe = [element("personen-neu"), ...document.querySelectorAll("#personen-zeilen button[data-aktion=kuerzel]")];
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

  // Nach einem Wechsel steht der Fokus auf der Zeilenaktion derselben Person. Fehlt sie, weil die Suche sie ausblendet oder die Liste leer
  // ist, steht er im Suchfeld; fehlt sie nur auf dieser Seite, auf dem Titel.
  function fokussiereNachDemLaden(stand, hatZeilen) {
    const gesuchteAktion = fokusNachDemLaden;
    fokusNachDemLaden = null;
    if (gesuchteAktion === null) {
      return;
    }

    const knopfDomElement = Array.from(element("personen-zeilen").querySelectorAll("button[data-kuerzel]"))
      .find(knopf => knopf.dataset.kuerzel === gesuchteAktion.kuerzel && knopf.dataset.aktion === gesuchteAktion.aktion);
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

  function oeffneAnlegen() {
    if (dialogDomElement.open || kanbanE.personenZustand.laeuft()) {
      return;
    }

    leereDialog();
    element("personen-status").textContent = "";
    bausteine.oeffneDialog(dialogDomElement, element("personen-kuerzel"));
  }

  function leereDialog() {
    formularDomElement.reset();
    leereMeldungen();
    setzeSendend(false);
  }

  function brichAb(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, element("personen-neu"));
  }

  function sendeMitEnter(ereignis) {
    if (ereignis.key !== "Enter") {
      return;
    }

    ereignis.preventDefault();
    formularDomElement.requestSubmit();
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    leereMeldungen();
    const eingaben = { kuerzel: element("personen-kuerzel").value, name: element("personen-name").value, art: artDomElement.value };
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

    wendeAnlegeantwortAn(antwort, eingaben);
  }

  function wendeAnlegeantwortAn(antwort, eingaben) {
    if (antwort.status === 201) {
      leereDialog();
      bausteine.schliesseDialog(dialogDomElement, element("personen-neu"));
      element("personen-status").textContent = `Person „${String(antwort.inhalt.name)}“ (${String(antwort.inhalt.kuerzel)}) angelegt.`;
      ladeListe(true);
      return;
    }

    if (antwort.status === 401) {
      leereDialog();
      bausteine.schliesseDialog(dialogDomElement, null);
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    zeigeAbweisung(antwort, eingaben);
  }

  function zeigeAbweisung(antwort, eingaben) {
    const code = antwort.inhalt.fehler;
    const hatCode = typeof code === "string" && code !== "";
    if (!hatCode && (antwort.status === 0 || antwort.status >= 500)) {
      zeigeDialogmeldung(fehlgeschlagen);
      return;
    }

    if (code === "person.kuerzel-vergeben") {
      zeigeFeldfehler("kuerzel", `Das Kürzel „${eingaben.kuerzel}“ für „${eingaben.name}“ ist bereits vergeben. ` +
        "Auch frühere Kürzel sowie Kürzel von Benutzern und stillgelegten Personen bleiben vergeben.");
      return;
    }

    if (code === "art.ungueltig") {
      zeigeArtplatzhalter(true);
    }

    const meldung = meldungFuer(code, hatCode, antwort.status);
    if (meldung.feld === "") {
      zeigeDialogmeldung(meldung.text);
      return;
    }

    zeigeFeldfehler(meldung.feld, meldung.text);
  }

  function meldungFuer(code, hatCode, status) {
    if (hatCode && meldungen.has(code)) {
      return bausteine.bildeFehlermeldung(meldungen, code, "");
    }

    let angezeigterCode = `http-${status}`;
    if (hatCode) {
      angezeigterCode = code;
    }

    return { feld: "", text: `Das Anlegen ist fehlgeschlagen (Fehlercode: ${angezeigterCode}).` };
  }

  function zeigeArtplatzhalter(sichtbar) {
    const platzhalterDomElement = element("personen-art-platzhalter");
    platzhalterDomElement.hidden = !sichtbar;
    if (sichtbar) {
      artDomElement.value = "";
    }
  }

  function zeigeDialogmeldung(text) {
    const meldungDomElement = element("personen-dialogmeldung");
    meldungDomElement.textContent = text;
    meldungDomElement.hidden = false;
    meldungDomElement.focus();
  }

  function zeigeFeldfehler(feld, text) {
    const fehlerDomElement = element(`personen-${feld}-fehler`);
    fehlerDomElement.textContent = text;
    fehlerDomElement.hidden = false;
    const eingabeDomElement = element(`personen-${feld}`);
    eingabeDomElement.setAttribute("aria-invalid", "true");
    eingabeDomElement.focus();
  }

  function leereMeldungen() {
    element("personen-dialogmeldung").hidden = true;
    for (const feld of felder) {
      element(`personen-${feld}-fehler`).hidden = true;
      element(`personen-${feld}`).removeAttribute("aria-invalid");
    }

    zeigeArtplatzhalter(false);
  }

  function setzeSendend(laeuft) {
    sendet = laeuft;
    bausteine.sperreBeimSenden(formularDomElement, laeuft);
    if (laeuft) {
      element("personen-sendestatus").textContent = "Person wird angelegt …";
      return;
    }

    element("personen-sendestatus").textContent = "";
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
