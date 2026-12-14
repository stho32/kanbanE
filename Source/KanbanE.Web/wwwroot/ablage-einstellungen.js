(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const route = "#/instanz/ablage";
  const pfad = "/api/ablage";
  const fristInMillisekunden = 15000;
  const hoechstlaenge = 1000;
  const meldungen = new Map([
    ["ablage.pfad-ungueltig", ["feld", "Ungültiger Pfad: Nenne einen absoluten Ordnerpfad auf dem Server, zum Beispiel /srv/kanbane/ablage."]],
    ["ablage.nicht-vorhanden", ["feld", "Nicht vorhanden: Diesen Ordner gibt es auf dem Server nicht. Lege ihn vorher an."]],
    ["ablage.kein-ordner", ["feld", "Kein Ordner: Dieser Pfad zeigt auf eine Datei. Nenne einen Ordner."]],
    ["ablage.nicht-erlaubt", ["feld", "Nicht erlaubt: Diesen Ordner darfst du nicht als Ablage wählen. Nimm einen anderen."]],
    ["ablage.nicht-schreibbar", ["feld", "Nicht beschreibbar: kanbanE kann in diesem Ordner nicht anlegen, schreiben oder löschen. Prüfe die Rechte des Ordners und ob der Datenträger erreichbar ist."]],
    ["ablage.ineinander", ["feld", "Ordner liegen ineinander: Wähle einen Ordner, der weder in noch über einem aktuellen oder früheren Ablageordner liegt."]],
    ["ablage.unveraendert", ["feld", "Unverändert: Das ist bereits der aktuelle Ablageordner."]],
    ["ablage.zu-viele", ["formular", "Zu viele Ordner: Es sind bereits 50 Ordner vermerkt. Wähle einen früheren Ordner."]],
    ["ablage.inzwischen-geaendert", ["formular", "Inzwischen geändert — neu laden"]]
  ]);
  const fehlgeschlagen = "Ändern fehlgeschlagen. Der Ablageordner kann trotzdem geändert worden sein. Prüfe den aktuellen Ordner oben, bevor du es erneut versuchst.";
  const element = id => document.getElementById(id);
  let darfVerwalten = false;
  let leseKennung = 0;
  let angezeigteId = null;
  let sendet = false;
  let veraltet = false;

  function init() {
    element("ablageordner-erneut").addEventListener("click", () => ladeAnsicht());
    element("ablageordner-aendern-oeffnen").addEventListener("click", oeffneFormular);
    element("ablageordner-abbrechen").addEventListener("click", schliesseFormular);
    element("ablageordner-neu-laden").addEventListener("click", ladeNeuUndBehalteEntwurf);
    element("ablageordner-formular").addEventListener("submit", sende);
  }

  function istRoute() {
    return window.location.hash === route;
  }

  function setzeVerwaltungsrecht(erlaubt) {
    darfVerwalten = erlaubt;
  }

  function zeige() {
    if (!darfVerwalten) {
      zeigeOhneRecht();
      return;
    }

    kanbanE.signale.zeigeRahmen("ablageordner");
    element("ablageordner-erfolg").hidden = true;
    element("ablageordner-titel").focus();
    ladeAnsicht();
  }

  function zeigeOhneRecht() {
    leseKennung += 1;
    seite.zeigeNur(["ablageordner-ohne-recht"]);
    seite.setzeTitel("Ablageordner");
    seite.setzeZustand("angemeldet");
    element("ablageordner-ohne-recht-titel").focus();
  }

  function verwirf() {
    leseKennung += 1;
    sendet = false;
    veraltet = false;
    angezeigteId = null;
    element("ablageordner-neuer-pfad").value = "";
    schliesseFormularOhneFokus();
    seite.setzeSichtbar("ablageordner-ohne-recht", false);
  }

  async function ladeAnsicht() {
    zeigeBereich("ablageordner-laedt");
    const ansicht = await liesAnsicht();
    if (ansicht === null) {
      return;
    }
    if (ansicht.status !== 200) {
      zeigeBereich("ablageordner-ladefehler");
      element("ablageordner-erneut").focus();
      return;
    }

    zeigeAnsicht(ansicht.inhalt);
  }

  async function liesAnsicht() {
    const kennung = ++leseKennung;
    const antwort = await seite.frage(pfad, { cache: "no-store" }, fristInMillisekunden);
    if (kennung !== leseKennung || !istRoute()) {
      return null;
    }
    if (antwort.status === 403 && antwort.inhalt.fehler === "recht.fehlt") {
      zeigeOhneRecht();
      return null;
    }

    return antwort;
  }

  function zeigeAnsicht(ansicht) {
    angezeigteId = ansicht.id;
    veraltet = false;
    zeigeSendenStattNeuLaden(true);
    element("ablageordner-pfad").textContent = ansicht.pfad;
    const zustand = element("ablageordner-zustand");
    zustand.textContent = "Zustand: " + zustandstext(ansicht);
    zustand.classList.toggle("ablageordner-zustand-warnung", !ansicht.erreichbar || !ansicht.schreibbar);
    zeigePruefzeit(ansicht);
    element("ablageordner-festgelegt-am").textContent = zeitText(ansicht.festgelegtAm);
    element("ablageordner-festgelegt-von").textContent = ansicht.festgelegtVon.kuerzel;
    zeigeFruehere(ansicht.frueher);
    zeigeBereich("ablageordner-anzeige");
  }

  function zustandstext(ansicht) {
    let erreichbar = "erreichbar";
    if (!ansicht.erreichbar) {
      erreichbar = "nicht erreichbar";
    }
    let schreibbar = "beschreibbar";
    if (!ansicht.schreibbar) {
      schreibbar = "nicht beschreibbar";
    }

    return erreichbar + " / " + schreibbar;
  }

  function zeigePruefzeit(ansicht) {
    const hatPruefzeit = typeof ansicht.geprueftAm === "string";
    let beschriftung = "Geprüft am";
    if (!ansicht.erreichbar) {
      beschriftung = "Letzte Schreibprobe:";
    }
    let text = "Noch keine Schreibprobe";
    if (hatPruefzeit) {
      text = zeitText(ansicht.geprueftAm);
    }

    if (!hatPruefzeit) {
      beschriftung = "";
    }
    element("ablageordner-pruefzeit-text").textContent = beschriftung;
    element("ablageordner-pruefzeit").textContent = text;
  }

  function zeigeFruehere(fruehere) {
    const eintraege = fruehere.map(ordner => {
      const eintrag = document.createElement("li");
      const ordnerpfad = document.createElement("span");
      ordnerpfad.className = "ablageordner-pfad";
      ordnerpfad.textContent = ordner.pfad;
      eintrag.dataset.ablageId = String(ordner.id);
      eintrag.append(ordnerpfad, document.createTextNode(" · Abgelöst am " + zeitText(ordner.abgeloestAm)));
      return eintrag;
    });
    const liste = element("ablageordner-frueher");
    liste.replaceChildren(...eintraege);
    liste.hidden = eintraege.length === 0;
    element("ablageordner-frueher-keine").hidden = eintraege.length !== 0;
  }

  function zeitText(wert) {
    return new Date(wert).toLocaleString("de-DE", { dateStyle: "medium", timeStyle: "short" });
  }

  function zeigeBereich(sichtbar) {
    for (const id of ["ablageordner-laedt", "ablageordner-ladefehler", "ablageordner-anzeige"]) {
      element(id).hidden = id !== sichtbar;
    }
    element("ablageordner-laedt").setAttribute("aria-busy", String(sichtbar === "ablageordner-laedt"));
  }

  function oeffneFormular() {
    element("ablageordner-erfolg").hidden = true;
    leereMeldungen();
    element("ablageordner-formular").hidden = false;
    zeigeSendenStattNeuLaden(!veraltet);
    if (veraltet) {
      const meldung = element("ablageordner-formular-meldung");
      meldung.textContent = meldungen.get("ablage.inzwischen-geaendert")[1];
      meldung.hidden = false;
    }
    element("ablageordner-neuer-pfad").focus();
    element("ablageordner-aendern-oeffnen").hidden = true;
  }

  function schliesseFormular() {
    schliesseFormularOhneFokus();
    element("ablageordner-aendern-oeffnen").focus();
  }

  function schliesseFormularOhneFokus() {
    leereMeldungen();
    element("ablageordner-formular").hidden = true;
    element("ablageordner-aendern-oeffnen").hidden = false;
    zeigeSendend(false);
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    if (sendet || angezeigteId === null || veraltet) {
      return;
    }

    leereMeldungen();
    const eingabe = element("ablageordner-neuer-pfad").value;
    if (eingabe.length > hoechstlaenge) {
      zeigeFeldfehler("Pfad zu lang: Ein Ablagepfad darf höchstens " + hoechstlaenge + " Zeichen haben. Deine Eingabe hat " + eingabe.length + " Zeichen.");
      return;
    }

    zeigeSendend(true);
    const kennung = ++leseKennung;
    const koerper = JSON.stringify({ bisher: angezeigteId, pfad: eingabe });
    const antwort = await seite.frage(pfad, {
      method: "PUT",
      headers: { Accept: "application/json", "Content-Type": "application/json" },
      body: koerper
    }, fristInMillisekunden);
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    zeigeSendend(false);
    await wendeAntwortAn(antwort);
  }

  async function wendeAntwortAn(antwort) {
    if (antwort.status === 200) {
      zeigeAnsicht(antwort.inhalt);
      element("ablageordner-neuer-pfad").value = "";
      schliesseFormular();
      zeigeErfolg("Ablageordner geändert.");
      return;
    }
    if (antwort.status === 403 && antwort.inhalt.fehler === "recht.fehlt") {
      zeigeOhneRecht();
      return;
    }

    const bekannt = meldungen.get(antwort.inhalt.fehler);
    if (bekannt === undefined) {
      await ladeNachUndMeldeFehlgeschlagen();
      return;
    }

    const [ort, text] = bekannt;
    if (antwort.inhalt.fehler === "ablage.inzwischen-geaendert") {
      veraltet = true;
      zeigeSendenStattNeuLaden(false);
    }
    if (ort === "feld") {
      zeigeFeldfehler(text);
      return;
    }

    zeigeFormularmeldung(text);
  }

  async function ladeNachUndMeldeFehlgeschlagen() {
    const ansicht = await liesAnsicht();
    if (ansicht === null) {
      return;
    }
    if (ansicht.status === 200) {
      zeigeAnsicht(ansicht.inhalt);
    }

    zeigeFormularmeldung(fehlgeschlagen);
  }

  async function ladeNeuUndBehalteEntwurf() {
    const ansicht = await liesAnsicht();
    if (ansicht === null) {
      return;
    }
    if (ansicht.status !== 200) {
      zeigeFormularmeldung(fehlgeschlagen);
      return;
    }

    zeigeAnsicht(ansicht.inhalt);
    leereMeldungen();
    element("ablageordner-neuer-pfad").focus();
  }

  function zeigeSendenStattNeuLaden(senden) {
    element("ablageordner-senden").hidden = !senden;
    element("ablageordner-neu-laden").hidden = senden;
  }

  function zeigeSendend(laeuft) {
    sendet = laeuft;
    kanbanE.maskenbausteine.sperreBeimSenden(element("ablageordner-formular"), laeuft);
    const knopf = element("ablageordner-senden");
    let beschriftung = "Ordner ändern";
    if (laeuft) {
      beschriftung = "Wird geprüft …";
    }
    knopf.textContent = beschriftung;
    element("ablageordner-sendet").hidden = !laeuft;
  }

  function zeigeFeldfehler(text) {
    const feld = element("ablageordner-neuer-pfad");
    const fehler = element("ablageordner-neuer-pfad-fehler");
    fehler.textContent = text;
    fehler.hidden = false;
    feld.setAttribute("aria-invalid", "true");
    feld.setAttribute("aria-describedby", "ablageordner-neuer-pfad-hilfe ablageordner-neuer-pfad-fehler");
    feld.focus();
  }

  function zeigeFormularmeldung(text) {
    const meldung = element("ablageordner-formular-meldung");
    meldung.textContent = text;
    meldung.hidden = false;
    meldung.focus();
  }

  function leereMeldungen() {
    element("ablageordner-formular-meldung").hidden = true;
    element("ablageordner-neuer-pfad-fehler").hidden = true;
    const feld = element("ablageordner-neuer-pfad");
    feld.removeAttribute("aria-invalid");
    feld.setAttribute("aria-describedby", "ablageordner-neuer-pfad-hilfe");
  }

  function zeigeErfolg(text) {
    const erfolg = element("ablageordner-erfolg");
    erfolg.textContent = text;
    erfolg.hidden = false;
  }

  kanbanE.ablageordner = { istRoute, zeige, setzeVerwaltungsrecht, verwirf };
  init();
  window.kanbanE.sitzungsende.registriere("ablageordner", verwirf);
}());
