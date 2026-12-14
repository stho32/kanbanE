(function () {
  "use strict";

  // Abschnitt „Transkripte erfassen“ der Einstellungen der Instanz (R00098 K6, ADR-0059, A00105, Artboard D0004 #transkripte). Genau eine Änderung je Wahl:
  // der Wert und die Metadaten kommen erst aus der bestätigenden Antwort, ein Fehler lässt den gelesenen Stand stehen und bietet dieselbe Änderung noch einmal an.
  // Die Meldungen sind die freigegebenen Wortlaute (PO 2026-12-08); der Browser zeigt nie Text aus einer Serverantwort, auch kein Kürzel als Markup (textContent).
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const route = "#/instanz/transkripte";
  const pfad = "/api/transkripte/vorgabe";
  const fristInMillisekunden = 15000;
  const werte = ["an", "aus"];
  const meldungen = new Map([
    [403, "Du hast keine Berechtigung, die Vorgabe zu ändern."],
    [400, "Die Änderung wurde abgewiesen. Die Vorgabe wurde nicht geändert."]
  ]);
  const unbestaetigt = "Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem wirksam sein.";
  const element = id => document.getElementById(id);
  const knoepfe = werte.map(wert => element(`transkripte-${wert}`));
  let darfPflegen = false;
  let leseKennung = 0;
  let stand = null;
  let sendet = false;
  let wiederholung = null;

  function init() {
    for (const knopf of knoepfe) {
      knopf.addEventListener("click", () => waehle(knopf.dataset.wert));
    }

    element("transkripte-wiederholen").addEventListener("click", wiederhole);
  }

  function istRoute() {
    return window.location.hash === route;
  }

  function setzePflegerecht(erlaubt) {
    darfPflegen = erlaubt;
  }

  function zeige() {
    kanbanE.signale.zeigeRahmen("transkripte");
    element("transkripte-titel").focus();
    ladeStand();
  }

  function verwirf() {
    leseKennung += 1;
    sendet = false;
    stand = null;
    wiederholung = null;
    element("transkripte-wahl").hidden = true;
    element("transkripte-metadaten").hidden = true;
    verbergeRueckmeldung();
  }

  async function ladeStand() {
    const kennung = ++leseKennung;
    stand = null;
    wiederholung = null;
    verbergeRueckmeldung();
    element("transkripte-wahl").hidden = true;
    element("transkripte-metadaten").hidden = true;
    element("transkripte-laedt").hidden = false;
    const antwort = await seite.frage(pfad, { cache: "no-store" }, fristInMillisekunden);
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    element("transkripte-laedt").hidden = true;
    if (antwort.status !== 200 || typeof antwort.inhalt.erfassen !== "boolean") {
      zeigeLadefehler();
      return;
    }

    zeigeStand(antwort.inhalt);
  }

  function zeigeLadefehler() {
    zeigeMeldung("Die Vorgabe konnte nicht geladen werden.");
    zeigeWiederholen("Erneut laden", ladeStand);
    element("transkripte-wiederholen").focus();
  }

  function zeigeStand(neu) {
    stand = neu;
    element("transkripte-stand-beschriftung").textContent = "Aktuelle Vorgabe:";
    zeigeWahl();
    element("transkripte-wahl").hidden = false;
    zeigeMetadaten(neu);
  }

  function zeigeWahl() {
    const aktuell = textVon(stand.erfassen);
    element("transkripte-stand").textContent = aktuell;
    for (const knopf of knoepfe) {
      knopf.setAttribute("aria-pressed", String(knopf.dataset.wert === aktuell));
      knopf.setAttribute("aria-disabled", String(sendet));
    }

    element("transkripte-wahl").setAttribute("aria-busy", String(sendet));
  }

  // Ohne gespeichertes Kürzel und Datum keine Historienzeile: eine frische Instanz zeigt nur den Wert.
  function zeigeMetadaten(neu) {
    const hatSetzer = typeof neu.gesetztVon === "string" && typeof neu.gesetztAm === "string";
    element("transkripte-metadaten").hidden = !hatSetzer;
    if (!hatSetzer) {
      return;
    }

    const zeitpunkt = new Date(neu.gesetztAm);
    element("transkripte-setzer").textContent = neu.gesetztVon;
    const zeit = element("transkripte-zeit");
    zeit.dateTime = neu.gesetztAm;
    zeit.textContent = `${datumText(zeitpunkt)} um ${uhrzeitText(zeitpunkt)} Uhr`;
  }

  function datumText(zeitpunkt) {
    return zeitpunkt.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
  }

  function uhrzeitText(zeitpunkt) {
    return zeitpunkt.toLocaleTimeString("de-DE", { hour: "2-digit", minute: "2-digit" });
  }

  function textVon(erfassen) {
    return erfassen ? "an" : "aus";
  }

  // Die Wahl des schon gewählten Werts sendet nichts; während des Sendens sperrt die Sendewache jede weitere Wahl.
  function waehle(wert) {
    const istUnveraendert = stand !== null && textVon(stand.erfassen) === wert;
    if (!darfPflegen || sendet || stand === null || istUnveraendert) {
      return;
    }

    sende(wert);
  }

  function wiederhole() {
    if (sendet || wiederholung === null) {
      return;
    }

    const aktion = wiederholung;
    aktion();
  }

  async function sende(wert) {
    const kennung = ++leseKennung;
    sendet = true;
    wiederholung = null;
    verbergeRueckmeldung();
    zeigeWahl();
    const status = element("transkripte-sendestatus");
    status.textContent = `Vorgabe wird auf „${wert}“ gesetzt …`;
    status.hidden = false;
    const antwort = await seite.frage(pfad, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ erfassen: wert === "an" })
    }, fristInMillisekunden);
    const istUeberholt = kennung !== leseKennung || !istRoute();
    if (istUeberholt) {
      return;
    }

    sendet = false;
    status.hidden = true;
    status.textContent = "";
    if (antwort.status === 200 && typeof antwort.inhalt.erfassen === "boolean") {
      zeigeStand(antwort.inhalt);
      return;
    }

    wendeFehlerAn(antwort, wert);
  }

  // Nach einem Fehler bleibt der gelesene Stand samt Metadaten stehen; „erneut versuchen“ sendet denselben Zielwert, nicht den umgekehrten.
  function wendeFehlerAn(antwort, wert) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    element("transkripte-stand-beschriftung").textContent = "Letzter gelesener Wert:";
    zeigeWahl();
    zeigeMeldung(meldungen.get(antwort.status) ?? unbestaetigt);
    zeigeWiederholen(`„${wert === "an" ? "An" : "Aus"}“ erneut versuchen`, () => sende(wert));
    element("transkripte-wiederholen").focus();
  }

  function zeigeWiederholen(text, aktion) {
    wiederholung = aktion;
    const knopf = element("transkripte-wiederholen");
    knopf.textContent = text;
    knopf.hidden = false;
  }

  function zeigeMeldung(text) {
    const meldung = element("transkripte-meldung");
    meldung.textContent = text;
    meldung.hidden = false;
  }

  function verbergeRueckmeldung() {
    element("transkripte-meldung").hidden = true;
    element("transkripte-meldung").textContent = "";
    element("transkripte-wiederholen").hidden = true;
    element("transkripte-sendestatus").hidden = true;
    element("transkripte-sendestatus").textContent = "";
    element("transkripte-laedt").hidden = true;
  }

  kanbanE.transkripte = { istRoute, zeige, setzePflegerecht, verwirf };
  init();
  window.kanbanE.sitzungsende.registriere("transkripte", verwirf);
}());
