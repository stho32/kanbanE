(function () {
  "use strict";

  // Pflichtseite „Neues Passwort festlegen“ (R00039, ADR-0045): ein Seitenzustand vor jeder Route, keine eigene Adresse.
  // Bis zum Wechsel geht keine Anfrage an einen gesperrten Weg; Kopf nur Marke, Anmeldename und „Abmelden“.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const formular = document.getElementById("passwortpflicht-formular");
  const felder = Array.from(formular.querySelectorAll(".inp"));
  const beschreibungenOhneFehler = felder.map(feld => feld.getAttribute("aria-describedby"));
  const feldfehler = {
    "passwort.bisheriges-falsch": ["bisheriges", "Das bisherige Passwort stimmt nicht. Bitte prüfe es."],
    "passwort.zu-kurz": ["neues", "Das neue Passwort ist zu kurz. Verwende mindestens 12 Zeichen."],
    "passwort.zu-lang": ["neues", "Das neue Passwort ist zu lang. Verwende höchstens 128 Zeichen."],
    "passwort.unveraendert": ["neues", "Wähle ein anderes Passwort als das vergebene."],
    "passwort.ungleich": ["wiederholung", "Die Wiederholung stimmt nicht mit dem neuen Passwort überein."]
  };
  const ERFOLGSANSAGE = "Passwort geändert.";
  let aktiv = false;
  let zusatzWarSichtbar = false;
  let sendet = false;
  let ansichtskennung = 0;

  function istAktiv() {
    return aktiv;
  }

  function zeige(anmeldename) {
    if (aktiv) {
      return;
    }

    aktiv = true;
    verwirfEingaben();
    kanbanE.anmeldung.verbirgKontoFuerPflicht();
    verbirgInstanzadresse();
    seite.setzeSichtbar("board-wahl", false);
    seite.setzeSichtbar("signale-hauptnavigation", false);
    seite.setzeSichtbar("info-knopf", false);
    document.getElementById("pflichtname").textContent = anmeldename;
    seite.setzeSichtbar("pflichtkopf", true);
    seite.zeigeNur(["passwortpflicht"]);
    seite.setzeTitel("Neues Passwort festlegen");
    seite.setzeZustand("passwortpflicht-eingabe");
    fokussiereBisherigesAusserBeiTouch();
  }

  // Der Pflichtkopf trägt nur Marke, Anmeldename und „Abmelden“; die Instanzadresse kommt mit dem Ende der Pflicht zurück.
  function verbirgInstanzadresse() {
    zusatzWarSichtbar = !document.getElementById("kopfzusatz").hidden;
    seite.setzeSichtbar("kopfzusatz", false);
  }

  function zeigeInstanzadresseWieder() {
    seite.setzeSichtbar("kopfzusatz", zusatzWarSichtbar);
    zusatzWarSichtbar = false;
  }

  function verwirf() {
    if (aktiv) {
      zeigeInstanzadresseWieder();
    }

    aktiv = false;
    verwirfEingaben();
    seite.setzeSichtbar("pflichtkopf", false);
    seite.setzeSichtbar("passwortpflicht", false);
    document.getElementById("pflichtname").textContent = "";
  }

  function verwirfEingaben() {
    ansichtskennung += 1;
    formular.reset();
    felder.forEach(feld => seite.setzePasswortAnzeige(feld.id, false));
    loescheFehlermeldungen();
    zeigeSendet(false);
  }

  function fokussiereBisherigesAusserBeiTouch() {
    const istTouch = window.matchMedia("(pointer: coarse)").matches;
    if (istTouch) {
      return;
    }

    document.getElementById("pflicht-bisheriges").focus();
  }

  async function beimAbsenden(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    loescheFehlermeldungen();
    const [bisheriges, neues, wiederholung] = felder.map(feld => feld.value);
    const fehler = pruefeEingabe(neues, wiederholung);
    if (fehler) {
      zeigeFeldfehler(fehler);
      return;
    }

    await sendeWechsel(bisheriges, neues);
  }

  function pruefeEingabe(neues, wiederholung) {
    if (neues !== wiederholung) {
      return "passwort.ungleich";
    }

    const codepunkte = Array.from(neues).length;
    if (codepunkte < 12) {
      return "passwort.zu-kurz";
    }

    if (codepunkte > 128) {
      return "passwort.zu-lang";
    }

    return "";
  }

  async function sendeWechsel(bisheriges, neues) {
    const kennung = ansichtskennung;
    zeigeSendet(true);
    const antwort = await seite.frage("/api/wer/passwort", {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ bisheriges, neues })
    });
    if (kennung !== ansichtskennung || !aktiv) {
      return;
    }

    zeigeSendet(false);
    await zeigeAusgang(antwort);
  }

  async function zeigeAusgang(antwort) {
    if (antwort.status === 204) {
      await verlasseDiePflicht();
      return;
    }

    if (antwort.status === 401 && antwort.inhalt.fehler === "anmeldung.erforderlich") {
      verwirf();
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 400 && Object.hasOwn(feldfehler, antwort.inhalt.fehler)) {
      zeigeFeldfehler(antwort.inhalt.fehler);
      return;
    }

    const ausfall = document.getElementById("pflicht-ausfall");
    seite.setzeSichtbar("pflicht-ausfall", true);
    seite.setzeZustand("passwortpflicht-nicht-geklappt");
    ausfall.focus();
  }

  // Kein Erfolgsbildschirm: die zuletzt gewählte Adresse erscheint, die Ansage sagt den Wechsel.
  async function verlasseDiePflicht() {
    const wer = await seite.frage("/api/wer");
    if (wer.status !== 200) {
      verwirf();
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    loeseDenFokusAusDerPflicht();
    verwirf();
    seite.sage(ERFOLGSANSAGE);
    await kanbanE.anmeldung.zeigeAngemeldet(wer.inhalt.anmeldename, wer.inhalt.darfSignalePflegen === true, null, wer.inhalt.darfKuerzelAendern === true);
    if (kanbanE.passwortAendern.istRoute()) {
      kanbanE.passwortAendern.zeigeErfolg();
    }
  }

  // Firefox und Safari behalten ein ausgeblendetes Feld als aktives Element; erst der gelöste Fokus lässt die Übergabe
  // an die Hauptfläche des Ziels greifen (zeigeAngemeldet setzt sie, wenn der Fokus auf dem Körper liegt).
  function loeseDenFokusAusDerPflicht() {
    if (formular.contains(document.activeElement)) {
      document.activeElement.blur();
    }
  }

  function zeigeSendet(laeuft) {
    sendet = laeuft;
    formular.setAttribute("aria-busy", String(laeuft));
    felder.forEach(feld => { feld.readOnly = laeuft; });
    formular.querySelectorAll("button").forEach(knopf => { knopf.disabled = laeuft; });
    const knopf = document.getElementById("pflicht-knopf");
    const ansage = document.getElementById("pflicht-sendeansage");
    if (laeuft) {
      felder.forEach(feld => seite.setzePasswortAnzeige(feld.id, false));
      knopf.textContent = "Wird gesendet …";
      ansage.textContent = "Die Passwortänderung wird gesendet …";
      seite.setzeZustand("passwortpflicht-sendet");
      return;
    }

    knopf.textContent = "Passwort ändern";
    ansage.textContent = "";
  }

  function zeigeFeldfehler(fehler) {
    const [feldname, text] = feldfehler[fehler];
    const feld = document.getElementById("pflicht-" + feldname);
    const meldung = document.getElementById(feld.id + "-fehler");
    meldung.textContent = text;
    meldung.hidden = false;
    const beschreibung = [feld.getAttribute("aria-describedby"), meldung.id].filter(Boolean).join(" ");
    feld.setAttribute("aria-describedby", beschreibung);
    feld.setAttribute("aria-invalid", "true");
    seite.setzeZustand("passwortpflicht-" + fehler.replace(".", "-"));
    feld.focus();
  }

  function loescheFehlermeldungen() {
    seite.setzeSichtbar("pflicht-ausfall", false);
    felder.forEach(function (feld, index) {
      seite.setzeSichtbar(feld.id + "-fehler", false);
      feld.removeAttribute("aria-invalid");
      const beschreibung = beschreibungenOhneFehler[index];
      if (beschreibung) {
        feld.setAttribute("aria-describedby", beschreibung);
        return;
      }

      feld.removeAttribute("aria-describedby");
    });
  }

  formular.addEventListener("submit", beimAbsenden);
  document.getElementById("pflicht-abmelden").addEventListener("click", function () {
    kanbanE.anmeldung.meldeAb();
  });
  window.addEventListener("pagehide", verwirfEingaben);
  kanbanE.passwortpflicht = { zeige, verwirf, istAktiv };
}());
