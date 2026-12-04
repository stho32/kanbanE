(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const route = "#/personen";
  const pfad = "/api/personen";
  const proSeite = 40;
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
  let fokusNachDemLaden = null;

  function init() {
    element("personen-erneut").addEventListener("click", () => ladeListe(true));
    element("personen-suchfeld").addEventListener("input", beiSuchEingabe);
    element("personen-neu").addEventListener("click", oeffneAnlegen);
    element("personen-zur-letzten").addEventListener("click", wechsleZurLetztenSeite);
    element("personen-abbrechen").addEventListener("click", brichAb);
    for (const knopfDomElement of document.querySelectorAll("#personen-artfilter button")) {
      knopfDomElement.addEventListener("click", beiArtfilter);
    }

    artDomElement.addEventListener("keydown", sendeMitEnter);
    dialogDomElement.addEventListener("cancel", brichAb);
    formularDomElement.addEventListener("submit", sende);
    bausteine.halteFokusImDialog(dialogDomElement);
    window.addEventListener("hashchange", folgeDerAdresse);
  }

  function istRoute() {
    const hash = window.location.hash;
    return hash === route || hash.startsWith(route + "?");
  }

  function zeige() {
    seite.zeigeNur([]);
    element("personen").hidden = false;
    seite.setzeTitel("Personen");
    seite.setzeZustand("angemeldet");
    element("personen-status").textContent = "";
    fokussiereTitel();
    ladeListe(true);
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
    gezeigteAdresse = "";
    window.clearTimeout(suchzeitgeber);
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    element("personen-zeilen").replaceChildren();
    element("personen-seiten").replaceChildren();
    element("personen-suchfeld").value = "";
    element("personen-status").textContent = "";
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
    const werte = liesAbfrageteil(window.location.hash.slice(route.length + 1));
    return {
      suchtext: gueltigerSuchtext(werte.get("q")),
      art: gueltigeArt(werte.get("art")),
      seitennummer: gueltigeSeite(werte.get("seite"))
    };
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

  function gueltigerSuchtext(suchtexte) {
    const istZulaessig = Array.isArray(suchtexte) && suchtexte.length === 1 && typeof suchtexte[0] === "string" &&
      suchtexte[0].length <= 64 && !/\p{Cc}/u.test(suchtexte[0]);
    if (!istZulaessig) {
      return "";
    }

    return suchtexte[0];
  }

  function gueltigeArt(arten) {
    const istZulaessig = Array.isArray(arten) && arten.length === 1 && (arten[0] === "human" || arten[0] === "agent");
    if (!istZulaessig) {
      return "";
    }

    return arten[0];
  }

  function gueltigeSeite(seiten) {
    const istZiffernfolge = Array.isArray(seiten) && seiten.length === 1 && typeof seiten[0] === "string" && /^[1-9][0-9]{0,3}$/.test(seiten[0]);
    if (!istZiffernfolge || Number(seiten[0]) > 1000) {
      return 1;
    }

    return Number(seiten[0]);
  }

  function bildeAdresse(stand) {
    const teile = [];
    if (stand.art !== "") {
      teile.push("art=" + stand.art);
    }

    if (stand.suchtext !== "") {
      teile.push("q=" + encodeURIComponent(stand.suchtext));
    }

    if (stand.seitennummer > 1) {
      teile.push("seite=" + stand.seitennummer);
    }

    if (teile.length === 0) {
      return route;
    }

    return route + "?" + teile.join("&");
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
      wechsleAdresse({ suchtext: suchtext.slice(0, 64), art: stand.art, seitennummer: 1 }, false, true);
    }, 250);
  }

  function beiArtfilter(ereignis) {
    const stand = liesAdresse();
    wechsleAdresse({ suchtext: stand.suchtext, art: ereignis.currentTarget.dataset.art, seitennummer: 1 }, true, false);
  }

  async function ladeListe(suchfeldSetzen) {
    const stand = liesAdresse();
    const adresse = bildeAdresse(stand);
    if (window.location.hash !== adresse) {
      history.replaceState(null, "", window.location.pathname + window.location.search + adresse);
    }

    gezeigteAdresse = adresse;
    if (suchfeldSetzen) {
      element("personen-suchfeld").value = stand.suchtext;
    }

    zeigeArtfilter(stand.art);
    zeigeListenbereich("personen-laedt");
    const kennung = ++leseKennung;
    const werte = new URLSearchParams({ seite: String(stand.seitennummer), proSeite: String(proSeite) });
    if (stand.art !== "") {
      werte.set("art", stand.art);
    }

    if (stand.suchtext.trim() !== "") {
      werte.set("q", stand.suchtext);
    }

    const antwort = await seite.frage(`${pfad}?${werte}`, { cache: "no-store" });
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    wendeListenantwortAn(antwort, stand);
  }

  function zeigeArtfilter(art) {
    for (const knopfDomElement of document.querySelectorAll("#personen-artfilter button")) {
      knopfDomElement.setAttribute("aria-pressed", String(knopfDomElement.dataset.art === art));
    }
  }

  function wendeListenantwortAn(antwort, stand) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    const istListe = antwort.status === 200 && Array.isArray(antwort.inhalt.eintraege) && Number.isInteger(antwort.inhalt.gesamt);
    if (!istListe) {
      zeigeListenbereich("personen-ladefehler");
      return;
    }

    zeigeEintraege(antwort.inhalt, stand);
  }

  function zeigeEintraege(liste, stand) {
    if (liste.eintraege.length === 0 && liste.gesamt > 0) {
      zeigeHinterDerLetztenSeite(liste, stand);
      return;
    }

    if (liste.gesamt === 0) {
      zeigeListenbereich("personen-leer");
      fokussiereNachDemLaden(stand, false);
      return;
    }

    element("personen-aktionen-kopf").hidden = !darfKuerzelAendern;
    element("personen-zeilen").replaceChildren(...liste.eintraege.map(baueZeile));
    const seitenstand = { seite: stand.seitennummer, proSeite: proSeite, gesamt: liste.gesamt, einheit: "Personen" };
    bausteine.baueSeitenwaehler(element("personen-seiten"), seitenstand,
      neueSeite => wechsleAdresse({ suchtext: stand.suchtext, art: stand.art, seitennummer: neueSeite }, true, false));
    zeigeListenbereich("personen-liste");
    fokussiereNachDemLaden(stand, true);
  }

  function zeigeHinterDerLetztenSeite(liste, stand) {
    letzteSeite = Math.max(1, Math.ceil(liste.gesamt / proSeite));
    let seitenwort = "Seiten";
    if (letzteSeite === 1) {
      seitenwort = "Seite";
    }

    element("personen-ausserhalb-text").textContent = `Seite ${stand.seitennummer} gibt es nicht. Es gibt ${letzteSeite} ${seitenwort}.`;
    zeigeListenbereich("personen-ausserhalb");
    fokussiereNachDemLaden(stand, false);
  }

  function wechsleZurLetztenSeite() {
    const stand = liesAdresse();
    wechsleAdresse({ suchtext: stand.suchtext, art: stand.art, seitennummer: letzteSeite }, false, false);
  }

  function zeigeListenbereich(sichtbar) {
    for (const id of ["personen-laedt", "personen-leer", "personen-ausserhalb", "personen-ladefehler", "personen-liste"]) {
      element(id).hidden = id !== sichtbar;
    }

    element("personen-laedt").setAttribute("aria-busy", String(sichtbar === "personen-laedt"));
  }

  // Name, Kürzel und Art kommen vom Server und werden nur als Text eingesetzt; Klassen entstehen aus festen Werten.
  function baueZeile(eintrag) {
    const chip = chipFuer(eintrag.art, eintrag.mitBenutzer);
    const zeileDomElement = neuesElement("div", "personen-zeile " + chip.klasse);
    zeileDomElement.setAttribute("role", "row");
    const personDomElement = neuesElement("span", "personen-person");
    personDomElement.setAttribute("role", "cell");
    const avatarDomElement = neuesElement("span", "personen-avatar", anfangsbuchstabe(eintrag.name));
    avatarDomElement.setAttribute("aria-hidden", "true");
    personDomElement.append(avatarDomElement, neuesElement("bdi", "personen-name", String(eintrag.name)));
    zeileDomElement.append(personDomElement, zelle("personen-kuerzel", "Kürzel", neuesElement("bdi", "mono", String(eintrag.kuerzel))),
      zelle("", "Art", neuesElement("span", "personen-chip " + chip.klasse, chip.text)));
    if (darfKuerzelAendern) {
      zeileDomElement.append(kuerzelaktion(eintrag));
    }

    return zeileDomElement;
  }

  function kuerzelaktion(eintrag) {
    const zelleDomElement = neuesElement("span", "personen-aktion");
    zelleDomElement.setAttribute("role", "cell");
    // Der Name steht nur als vorgelesener Text im Knopf, nie in einem Attribut (Fremdtext bleibt Text).
    const knopfDomElement = neuesElement("button", "btn", "Kürzel ändern");
    knopfDomElement.type = "button";
    knopfDomElement.dataset.kuerzel = String(eintrag.kuerzel);
    knopfDomElement.append(neuesElement("span", "personen-vorgelesen", ` · ${String(eintrag.name)}`));
    knopfDomElement.addEventListener("click", ereignis => oeffneKuerzelAendern(eintrag, ereignis.currentTarget));
    zelleDomElement.append(knopfDomElement);
    return zelleDomElement;
  }

  function oeffneKuerzelAendern(eintrag, knopfDomElement) {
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
    fokusNachDemLaden = kuerzel;
    fokussiereTitel();
    ladeListe(false);
  }

  // Nach einem Wechsel steht der Fokus auf der Zeilenaktion derselben Person. Fehlt sie, weil die Suche sie ausblendet oder die Liste leer
  // ist, steht er im Suchfeld; fehlt sie nur auf dieser Seite, auf dem Titel.
  function fokussiereNachDemLaden(stand, hatZeilen) {
    const gesuchtesKuerzel = fokusNachDemLaden;
    fokusNachDemLaden = null;
    if (gesuchtesKuerzel === null) {
      return;
    }

    const knopfDomElement = Array.from(element("personen-zeilen").querySelectorAll("button[data-kuerzel]"))
      .find(knopf => knopf.dataset.kuerzel === gesuchtesKuerzel);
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
    const zeichen = Array.from(String(name).trim());
    if (zeichen.length === 0) {
      return "?";
    }

    return zeichen[0].toLocaleUpperCase("de-DE");
  }

  function zelle(klasse, feldname, wertDomElement) {
    const zelleDomElement = neuesElement("span", klasse);
    zelleDomElement.setAttribute("role", "cell");
    const feldnameDomElement = neuesElement("span", "personen-feldname", feldname);
    feldnameDomElement.setAttribute("aria-hidden", "true");
    zelleDomElement.append(feldnameDomElement, wertDomElement);
    return zelleDomElement;
  }

  function oeffneAnlegen() {
    if (dialogDomElement.open) {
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

  kanbanE.personen = { istRoute, zeige, verwirf, fokussiereTitel, setzeKuerzelrecht, oeffnePersonenkuerzel };
  init();
}());
