(function () {
  "use strict";

  const kanbanE = window.kanbanE = window.kanbanE || {};
  const seite = kanbanE.seite;
  const SITZUNGSPFAD = "/api/sitzung";
  const HOECHSTE_WARTEZEIT_IN_SEKUNDEN = 900;

  let laufendeKennung = 0;
  let anmeldungLaeuft = false;
  let abmeldenLaeuft = false;
  let letzteKontoroute = "board";
  let letzteAllgemeinAdresse = "";
  let kontoname = "";
  let kontokuerzel = null;
  let titelentwurfZurWiederanmeldung = null;

  function zeigeAnmeldeseite(titelentwurf = null) {
    titelentwurfZurWiederanmeldung = titelentwurf;
    kanbanE.vorlieben.beendeSitzung();
    kanbanE.passwortpflicht.verwirf();
    kanbanE.ablage.verwirf();
    kanbanE.boards.verwirf();
    kanbanE.boardsicht.verberge();
    kanbanE.passwortAendern.verwirf();
    kanbanE.personen.verwirf();
    kanbanE.keys.verwirf();
    kanbanE.boardRechte.verwirf();
    kanbanE.boardAllgemein.verwirf();
    kanbanE.boardSpalten.verwirf();
    kanbanE.boardKlassen.verwirf();
    kanbanE.boardBerichte.verwirf();
    kanbanE.boardTermine.verwirf();
    kanbanE.boardAnwendungen.verwirf();
    kanbanE.boardTranskripte.verwirf();
    kanbanE.signale.verwirf();
    kanbanE.klassen.verwirf();
    kanbanE.anwendungen.verwirf();
    kanbanE.gitRemotes.verwirf();
    kanbanE.transkripte.verwirf();
    kanbanE.nummernkreise.verwirf();
    kanbanE.ablageordner.verwirf();
    seite.zeigeNur(["anmelden"]);
    verbirgKonto();
    seite.setzeSichtbar("abgemeldet", false);
    verbirgAnmeldemeldung();
    seite.setzePasswortAnzeige("passwort-anmeldung", false);
    seite.setzeTitel("Anmelden");
    seite.setzeZustand("anmelden");
    fokussiereAnmeldenameAusserBeiTouch();
  }

  function zeigeSitzungAbgelaufen() {
    zeigeAnmeldeseite();
    zeigeAnmeldemeldung("Deine Sitzung ist abgelaufen.", "Bitte melde dich erneut an.");
  }

  async function zeigeAngemeldet(anmeldename, darfSignalePflegen, kuerzel = null, darfKuerzelAendern = false, titelentwurf = null) {
    if (kanbanE.ablage.istOffen()) {
      const instanz = await seite.frage("/api/instanz");
      if (instanz.status !== 200 || instanz.inhalt.einrichtung === "ablage") {
        kanbanE.ablage.zeige(anmeldename);
        return;
      }

      kanbanE.ablage.merkeOffen(false);
    }

    zeigeKonto(anmeldename, false, darfSignalePflegen, kuerzel, darfKuerzelAendern);
    await zeigeKontoroute(titelentwurf);
  }

  function aktuelleKontoroute() {
    if (kanbanE.boards.istRoute()) return "boards";

    if (kanbanE.passwortAendern.istRoute()) {
      return "passwort";
    }

    if (kanbanE.personen.istRoute()) {
      return "personen";
    }

    if (kanbanE.keys.istRoute()) {
      return "keys";
    }

    if (kanbanE.boardRechte.istRoute()) {
      return "rechte";
    }

    if (kanbanE.boardAllgemein.istRoute()) {
      return "allgemein";
    }

    if (kanbanE.boardSpalten.istRoute()) {
      return "spalten";
    }

    if (kanbanE.boardKlassen.istRoute()) {
      return "board-klassen";
    }

    if (kanbanE.boardBerichte.istRoute()) {
      return "board-berichte";
    }

    if (kanbanE.boardTermine.istRoute()) {
      return "board-termine";
    }

    if (kanbanE.boardAnwendungen.istRoute()) {
      return "board-anwendungen";
    }

    if (kanbanE.boardTranskripte.istRoute()) {
      return "board-transkripte";
    }

    if (kanbanE.signale.istRoute()) {
      return "signale";
    }

    if (kanbanE.anwendungen.istRoute()) {
      return "anwendungen";
    }

    if (kanbanE.gitRemotes.istRoute()) {
      return "git-remotes";
    }

    if (kanbanE.transkripte.istRoute()) {
      return "transkripte";
    }

    if (kanbanE.nummernkreise.istRoute()) {
      return "nummernkreise";
    }

    if (kanbanE.klassen.istRoute()) {
      return "klassen";
    }

    if (kanbanE.ablageordner.istRoute()) {
      return "ablageordner";
    }

    return "board";
  }

  async function zeigeKontoroute(titelentwurf) {
    const anzeige = zeigeSeiteDerKontoroute(titelentwurf);
    zeigeRueckwegFuerDieAngezeigteSeite();
    await anzeige;
  }

  // Konto- und Verwaltungsseiten tragen den Rückweg; „Einstellungen der Instanz“ steht nur auf den Konto-Seiten und nur, wenn auch das Kontomenü ihn anbietet.
  function zeigeRueckwegFuerDieAngezeigteSeite() {
    const istKontoseite = ["passwort", "personen", "keys"].includes(aktuelleKontoroute());
    const istInstanzseite = !document.getElementById("instanz-signale").hidden;
    const bietetDasKontomenueDieInstanzAn = !document.getElementById("signale-kontoeintrag").hidden;
    seite.setzeSichtbar("rueckweg", istKontoseite || istInstanzseite);
    seite.setzeSichtbar("rueckweg-instanz", istKontoseite && bietetDasKontomenueDieInstanzAn);
  }

  async function zeigeSeiteDerKontoroute(titelentwurf) {
    const ziel = aktuelleKontoroute();
    letzteKontoroute = ziel;
    beschrifteKonto();
    kanbanE.klassen.verwirf();
    kanbanE.anwendungen.verwirf();
    kanbanE.gitRemotes.verwirf();
    kanbanE.transkripte.verwirf();
    kanbanE.nummernkreise.verwirf();
    kanbanE.boardAllgemein.verwirf();
    kanbanE.boardSpalten.verwirf();
    kanbanE.boardKlassen.verwirf();
    kanbanE.boardBerichte.verwirf();
    kanbanE.boardTermine.verwirf();
    kanbanE.boardAnwendungen.verwirf();
    kanbanE.boardTranskripte.verwirf();
    kanbanE.boards.verwirf();
    if (ziel === "boards") {
      kanbanE.boardRechte.verwirf();
      kanbanE.ablageordner.verwirf();
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.passwortAendern.verwirf();
      kanbanE.keys.verwirf();
      kanbanE.boards.zeige();
      return;
    }
    if (ziel === "rechte" || ziel === "allgemein" || ziel === "spalten" || ziel === "board-klassen" || ziel === "board-berichte" || ziel === "board-termine" || ziel === "board-anwendungen" || ziel === "board-transkripte") {
      kanbanE.ablageordner.verwirf();
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.passwortAendern.verwirf();
      kanbanE.keys.verwirf();
      if (ziel === "allgemein") {
        letzteAllgemeinAdresse = window.location.hash;
        kanbanE.boardRechte.verwirf();
        kanbanE.boardAllgemein.zeige(titelentwurf);
      } else if (ziel === "spalten") {
        letzteAllgemeinAdresse = window.location.hash;
        kanbanE.boardRechte.verwirf();
        kanbanE.boardSpalten.zeige();
      } else if (ziel === "board-klassen") {
        letzteAllgemeinAdresse = window.location.hash;
        kanbanE.boardRechte.verwirf();
        kanbanE.boardKlassen.zeige();
      } else if (ziel === "board-berichte") {
        letzteAllgemeinAdresse = window.location.hash;
        kanbanE.boardRechte.verwirf();
        kanbanE.boardBerichte.zeige();
      } else if (ziel === "board-termine") {
        letzteAllgemeinAdresse = window.location.hash;
        kanbanE.boardRechte.verwirf();
        kanbanE.boardTermine.zeige();
      } else if (ziel === "board-anwendungen") {
        letzteAllgemeinAdresse = window.location.hash;
        kanbanE.boardRechte.verwirf();
        kanbanE.boardAnwendungen.zeige();
      } else if (ziel === "board-transkripte") {
        letzteAllgemeinAdresse = window.location.hash;
        kanbanE.boardRechte.verwirf();
        kanbanE.boardTranskripte.zeige();
      } else {
        kanbanE.boardRechte.zeige();
      }
      return;
    }

    kanbanE.boardRechte.verwirf();
    kanbanE.ablageordner.verwirf();
    if (ziel === "keys") {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.passwortAendern.verwirf();
      kanbanE.keys.zeige();
      return;
    }

    kanbanE.keys.verwirf();
    if (ziel === "passwort") {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.passwortAendern.zeige();
      return;
    }

    kanbanE.passwortAendern.verwirf();
    if (ziel === "personen") {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.personen.zeige();
      return;
    }

    if (ziel === "anwendungen") {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.anwendungen.zeige();
      return;
    }

    if (ziel === "git-remotes") {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.gitRemotes.zeige();
      return;
    }

    if (ziel === "nummernkreise" && kanbanE.signale.darfOeffnen()) {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.nummernkreise.zeige();
      return;
    }

    if (ziel === "transkripte" && kanbanE.signale.darfOeffnen()) {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.transkripte.zeige();
      return;
    }

    if (ziel === "ablageordner") {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.ablageordner.zeige();
      return;
    }

    if (ziel === "klassen" && kanbanE.signale.darfOeffnen()) {
      kanbanE.signale.verwirf();
      kanbanE.boardsicht.verberge();
      kanbanE.klassen.zeige();
      return;
    }

    if (ziel === "signale" && kanbanE.signale.darfOeffnen()) {
      kanbanE.boardsicht.verberge();
      kanbanE.signale.zeige();
      return;
    }

    if (ziel === "signale" || ziel === "klassen" || ziel === "transkripte" || ziel === "nummernkreise") {
      history.replaceState(null, "", window.location.pathname + window.location.search);
      letzteKontoroute = "board";
    }

    kanbanE.signale.verwirf();
    seite.zeigeNur(["board-bereich"]);
    seite.setzeTitel("");
    const bleibtAngemeldet = await kanbanE.boardsicht.zeige();
    if (bleibtAngemeldet) {
      seite.setzeZustand("angemeldet");
    }

    // Wer das Board-Popover oder das Kontomenü bedient (Fokus im Kopf), behält seinen Fokus; wessen Fokus mit der verlassenen Seite oder dem Rückweg verschwand, landet auf der Board-Fläche.
    const fokusIstVerloren = document.activeElement === document.body ||
      ["rueckweg", "passwort-aendern", "personen", "keys", "instanz-signale"].some(id => document.getElementById(id).contains(document.activeElement));
    if (fokusIstVerloren) {
      document.getElementById("board-bereich").focus();
    }
  }

  function beimAnmelden(ereignis) {
    ereignis.preventDefault();
    if (anmeldungLaeuft) {
      return;
    }

    melde(document.getElementById("anmeldename-anmeldung").value, document.getElementById("passwort-anmeldung").value);
  }

  async function melde(anmeldename, passwort) {
    laufendeKennung += 1;
    const kennung = laufendeKennung;
    zeigeAnmeldungLaeuft(true);

    const antwort = await seite.frage(SITZUNGSPFAD, {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ anmeldename: anmeldename, passwort: passwort })
    });

    const antwortIstVeraltet = kennung !== laufendeKennung;
    if (antwortIstVeraltet) {
      return;
    }

    await wendeAnmeldeantwortAn(antwort, kennung);
  }

  async function wendeAnmeldeantwortAn(antwort, kennung) {
    if (antwort.status === 200) {
      document.getElementById("anmeldename-anmeldung").value = "";
      document.getElementById("passwort-anmeldung").value = "";
      const wer = await seite.frage("/api/wer");
      if (kennung !== laufendeKennung) {
        return;
      }

      zeigeAnmeldungLaeuft(false);
      if (wer.status === 200) {
        kanbanE.vorlieben.anwenden(wer.inhalt.vorlieben);
      }

      const mussPasswortWechseln = wer.status === 200 && wer.inhalt.mussPasswortAendern === true;
      const titelentwurf = entnimmTitelentwurf(antwort.inhalt.anmeldename, wer);
      if (mussPasswortWechseln) {
        kanbanE.passwortpflicht.zeige(wer.inhalt.anmeldename);
        return;
      }

      const darfSignalePflegen = wer.status === 200 && wer.inhalt.darfSignalePflegen === true;
      const kuerzel = wer.status === 200 && typeof wer.inhalt.kuerzel === "string" ? wer.inhalt.kuerzel : null;
      const darfKuerzelAendern = wer.status === 200 && wer.inhalt.darfKuerzelAendern === true;
      zeigeAngemeldet(antwort.inhalt.anmeldename, darfSignalePflegen, kuerzel, darfKuerzelAendern, titelentwurf);
      if (aktuelleKontoroute() === "board") {
        document.getElementById("board-bereich").focus();
      }
      return;
    }

    zeigeAnmeldungLaeuft(false);
    const istFehlgeschlagen = antwort.status === 401 && antwort.inhalt.fehler === "anmeldung.fehlgeschlagen";
    if (istFehlgeschlagen) {
      zeigeFehlgeschlagen("", "anmelden-fehlgeschlagen");
      return;
    }

    const sekunden = lieseWartezeit(antwort);
    if (sekunden !== null) {
      zeigeFehlgeschlagen("Nächster Versuch in " + sekunden + " s.", "anmelden-wartezeit");
      return;
    }

    zeigeAnmeldemeldung("Die Anmeldung hat nicht geklappt.", "Bitte erneut versuchen.");
    seite.setzeZustand("anmelden-nicht-geklappt");
    fokussiereDasPasswortfeldMitDerMeldung();
  }

  function entnimmTitelentwurf(anmeldename, wer) {
    const entwurf = titelentwurfZurWiederanmeldung;
    titelentwurfZurWiederanmeldung = null;
    if (entwurf?.anmeldename !== anmeldename) return null;
    if (wer.status !== 200 || wer.inhalt.anmeldename !== anmeldename) return null;
    return entwurf;
  }

  function lieseWartezeit(antwort) {
    const istWartezeit = antwort.status === 429 && antwort.inhalt.fehler === "anmeldung.warten";
    if (!istWartezeit) {
      return null;
    }

    const sekunden = antwort.inhalt.wartezeitSekunden;
    const istZahlImBereich = Number.isInteger(sekunden) && sekunden >= 1 && sekunden <= HOECHSTE_WARTEZEIT_IN_SEKUNDEN;
    if (!istZahlImBereich) {
      return null;
    }

    return sekunden;
  }

  function zeigeFehlgeschlagen(text, zustand) {
    zeigeAnmeldemeldung("Anmeldung fehlgeschlagen.", text);
    document.getElementById("passwort-anmeldung").value = "";
    seite.setzeZustand(zustand);
    fokussiereDasPasswortfeldMitDerMeldung();
  }

  function fokussiereDasPasswortfeldMitDerMeldung() {
    const passwortfeld = document.getElementById("passwort-anmeldung");
    passwortfeld.setAttribute("aria-describedby", "anmeldemeldung");
    passwortfeld.focus();
  }

  function zeigeAnmeldungLaeuft(laeuft) {
    anmeldungLaeuft = laeuft;
    const formularDomElement = document.getElementById("anmeldung");
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, laeuft);
    const knopf = document.getElementById("anmelden-knopf");
    if (laeuft) {
      knopf.textContent = "Wird angemeldet …";
      seite.sage("Anmeldung läuft …");
      verbirgAnmeldemeldung();
      seite.setzeSichtbar("abgemeldet", false);
      seite.setzeZustand("anmelden-sendet");
      return;
    }

    knopf.textContent = "Anmelden";
    seite.sage("");
  }

  function verbirgAnmeldemeldung() {
    seite.setzeSichtbar("anmeldemeldung", false);
    document.getElementById("passwort-anmeldung").removeAttribute("aria-describedby");
  }

  function zeigeAnmeldemeldung(titel, text) {
    document.getElementById("anmeldemeldung-titel").textContent = titel;
    document.getElementById("anmeldemeldung-text").textContent = text;
    seite.setzeSichtbar("anmeldemeldung", true);
  }

  function zeigeKonto(anmeldename, nurEinrichtung = false, darfSignalePflegen = false, kuerzel = null, darfKuerzelAendern = false) {
    kontoname = anmeldename;
    kontokuerzel = typeof kuerzel === "string" ? kuerzel : null;
    beschrifteKonto();
    seite.setzeSichtbar("konto", true);
    seite.setzeSichtbar("passwort-aendern-link", !nurEinrichtung);
    seite.setzeSichtbar("personen-link", !nurEinrichtung);
    seite.setzeSichtbar("keys-link", !nurEinrichtung);
    seite.setzeSichtbar("anzeige-oeffnen", !nurEinrichtung);
    kanbanE.signale.setzePflegerecht(darfSignalePflegen && !nurEinrichtung);
    kanbanE.klassen.setzePflegerecht(darfSignalePflegen && !nurEinrichtung);
    kanbanE.anwendungen.setzePflegerecht(darfSignalePflegen && !nurEinrichtung);
    kanbanE.anwendungen.setzeKuerzelrecht(darfKuerzelAendern && !nurEinrichtung);
    kanbanE.gitRemotes.setzePflegerecht(darfSignalePflegen && !nurEinrichtung);
    kanbanE.transkripte.setzePflegerecht(darfSignalePflegen && !nurEinrichtung);
    kanbanE.nummernkreise.setzePflegerecht(darfSignalePflegen && !nurEinrichtung);
    kanbanE.personen.setzeKuerzelrecht(darfKuerzelAendern && !nurEinrichtung);
    kanbanE.ablageordner.setzeVerwaltungsrecht(darfSignalePflegen && !nurEinrichtung);
    if (nurEinrichtung) {
      kanbanE.navigation.sperre();
      kanbanE.boardAnlegen.verberge();
    } else {
      kanbanE.boardAnlegen.zeige();
      kanbanE.navigation.aktiviere();
    }
  }

  const hoechstzeichenImKontoknopf = 24;

  // Kürzt auf höchstens 24 Grapheme plus „…“; ein Graphem (auch ein Surrogatpaar oder Emoji-Folge) wird nie zerrissen.
  function kuerzeFuerKontoknopf(name) {
    const zeichen = typeof Intl !== "undefined" && Intl.Segmenter
      ? Array.from(new Intl.Segmenter(undefined, { granularity: "grapheme" }).segment(name), teil => teil.segment)
      : Array.from(name);
    return zeichen.length <= hoechstzeichenImKontoknopf ? name : zeichen.slice(0, hoechstzeichenImKontoknopf).join("") + "…";
  }

  // Die Rechte-Seite zeigt Personen nur über ihr Kürzel; der Anmeldename steht dort nirgends, auch nicht im zugänglichen Namen.
  function beschrifteKonto() {
    const zeigtKuerzel = aktuelleKontoroute() === "rechte" && kontokuerzel !== null;
    const name = zeigtKuerzel ? kontokuerzel : kontoname;
    document.getElementById("kontoname").textContent = kuerzeFuerKontoknopf(name);
    document.getElementById("kontoknopf").setAttribute("aria-label", "Konto von " + name);
    document.getElementById("kontomenue").setAttribute("aria-label", "Konto von " + name);
    document.getElementById("kontomenue-name").textContent = name;
  }

  // Nach jedem Kürzelwechsel liest der Kopf sein Kürzel neu: es kann das eigene sein, und die Rechte-Seite zeigt es statt des Anmeldenamens.
  async function liesKuerzelNeu() {
    const wer = await seite.frage("/api/wer");
    if (wer.status === 200 && typeof wer.inhalt.kuerzel === "string") {
      kontokuerzel = wer.inhalt.kuerzel;
      beschrifteKonto();
    }
  }

  // Unter der Passwortpflicht zeigt der Kopf nur Marke, Anmeldename und „Abmelden“ (ADR-0045).
  function verbirgKontoFuerPflicht() {
    kanbanE.ablage.verwirf();
    kanbanE.boards.verwirf();
    kanbanE.boardsicht.verberge();
    kanbanE.passwortAendern.verwirf();
    kanbanE.personen.verwirf();
    kanbanE.keys.verwirf();
    kanbanE.boardRechte.verwirf();
    kanbanE.boardAllgemein.verwirf();
    kanbanE.boardSpalten.verwirf();
    kanbanE.boardKlassen.verwirf();
    kanbanE.boardBerichte.verwirf();
    kanbanE.boardAnwendungen.verwirf();
    kanbanE.boardTranskripte.verwirf();
    kanbanE.signale.verwirf();
    kanbanE.klassen.verwirf();
    kanbanE.anwendungen.verwirf();
    kanbanE.gitRemotes.verwirf();
    kanbanE.transkripte.verwirf();
    kanbanE.nummernkreise.verwirf();
    kanbanE.ablageordner.verwirf();
    verbirgKonto();
  }

  function verbirgKonto() {
    kanbanE.navigation.sperre();
    kanbanE.boardAnlegen.verberge();
    kanbanE.signale.setzePflegerecht(false);
    kanbanE.klassen.setzePflegerecht(false);
    kanbanE.anwendungen.setzePflegerecht(false);
    kanbanE.anwendungen.setzeKuerzelrecht(false);
    kanbanE.gitRemotes.setzePflegerecht(false);
    kanbanE.transkripte.setzePflegerecht(false);
    kanbanE.nummernkreise.setzePflegerecht(false);
    kanbanE.ablageordner.setzeVerwaltungsrecht(false);
    schliesseKontomenue();
    seite.setzeSichtbar("rueckweg", false);
    seite.setzeSichtbar("konto", false);
    seite.setzeSichtbar("abmeldefehler", false);
    document.getElementById("kontoname").textContent = "";
  }

  function beimKontoknopf() {
    const istOffen = document.getElementById("kontoknopf").getAttribute("aria-expanded") === "true";
    if (istOffen) {
      schliesseKontomenue();
      document.getElementById("kontoknopf").focus();
      return;
    }

    oeffneKontomenue();
  }

  function oeffneKontomenue() {
    document.getElementById("kontoknopf").setAttribute("aria-expanded", "true");
    seite.setzeSichtbar("kontomenue", true);
    bedienbareKontoeintraege()[0]?.focus();
  }

  function schliesseKontomenue() {
    document.getElementById("kontoknopf").setAttribute("aria-expanded", "false");
    seite.setzeSichtbar("kontomenue", false);
  }

  function bindeVerwaltungslinksAnDieKopfbreite() {
    const kopfIstSchmal = window.matchMedia("(width < 600px)");
    const kontoDomElement = document.getElementById("kontoknopf");
    const menueDomElement = document.getElementById("kontomenue");
    const passwortDomElement = document.getElementById("passwort-aendern-link");
    const verwaltungslinks = ["board-einrichten-link", "rechte-link"].map(id => document.getElementById(id));

    function ordneVerwaltungslinksEin() {
      const fokusDomElement = document.activeElement;
      const fokusWirdVersetzt = verwaltungslinks.includes(fokusDomElement);
      for (const linkDomElement of verwaltungslinks) {
        if (kopfIstSchmal.matches) {
          passwortDomElement.before(linkDomElement);
          linkDomElement.setAttribute("role", "menuitem");
        } else {
          kontoDomElement.before(linkDomElement);
          linkDomElement.removeAttribute("role");
        }
        linkDomElement.classList.toggle("konto-eintrag", kopfIstSchmal.matches);
        linkDomElement.classList.toggle("rechte-eintrag", !kopfIstSchmal.matches);
      }
      if (fokusWirdVersetzt) {
        kontoDomElement.focus({ preventScroll: true });
        schliesseKontomenue();
      }
    }

    for (const linkDomElement of verwaltungslinks) {
      linkDomElement.addEventListener("click", () => {
        if (!menueDomElement.contains(linkDomElement)) return;
        kontoDomElement.focus({ preventScroll: true });
        schliesseKontomenue();
      });
    }
    kopfIstSchmal.addEventListener("change", ordneVerwaltungslinksEin);
    ordneVerwaltungslinksEin();
  }

  function beiTasteImKontomenue(ereignis) {
    const istEscape = ereignis.key === "Escape";
    if (istEscape) {
      schliesseKontomenue();
      document.getElementById("kontoknopf").focus();
      return;
    }

    if (ereignis.key === "Tab" && verlaesstDenMenueRand(ereignis)) {
      schliesseKontomenue();
      return;
    }

    const istPfeil = ereignis.key === "ArrowDown" || ereignis.key === "ArrowUp";
    if (istPfeil) {
      ereignis.preventDefault();
      const eintraege = bedienbareKontoeintraege();
      const position = eintraege.indexOf(document.activeElement);
      let richtung = 1;
      if (ereignis.key === "ArrowUp") {
        richtung = -1;
      }

      eintraege[(position + richtung + eintraege.length) % eintraege.length]?.focus();
    }
  }

  function bedienbareKontoeintraege() {
    return Array.from(document.querySelectorAll("#kontomenue [role=menuitem]"))
      .filter(eintrag => !eintrag.hidden && !eintrag.disabled);
  }

  // Tab hinter dem letzten oder Umschalt+Tab vor dem ersten bedienbaren Eintrag verlässt das Menü; hinter dem letzten Eintrag
  // gibt es kein Ziel im Dokument, daher meldet focusout hier kein relatedTarget.
  function verlaesstDenMenueRand(ereignis) {
    const eintraege = bedienbareKontoeintraege();
    const randeintrag = ereignis.shiftKey ? eintraege[0] : eintraege[eintraege.length - 1];
    return document.activeElement === randeintrag;
  }

  function beimFokusVerlassenDesKontomenues(ereignis) {
    const menue = document.getElementById("kontomenue");
    const neuesZiel = ereignis.relatedTarget;
    if (neuesZiel && !menue.contains(neuesZiel)) {
      schliesseKontomenue();
    }
  }

  // Ist das Menü offen, bleibt der Fokus beim Druck auf den Kontoknopf im Menü; der Klick schließt es dann.
  function beimDrueckenDesKontoknopfs(ereignis) {
    if (!document.getElementById("kontomenue").hidden) {
      ereignis.preventDefault();
    }
  }

  function beimKlickAusserhalbDesKontos(ereignis) {
    const liegtImKonto = document.getElementById("konto").contains(ereignis.target);
    if (!liegtImKonto) {
      schliesseKontomenue();
    }
  }

  async function meldeAb() {
    if (abmeldenLaeuft) {
      return;
    }

    zeigeAbmeldenLaeuft(true);
    if (!kanbanE.passwortpflicht.istAktiv()) {
      await kanbanE.boardsicht.warteAufDasMerken();
    }
    const antwort = await seite.frage(SITZUNGSPFAD, { method: "DELETE" });
    zeigeAbmeldenLaeuft(false);
    if (antwort.status === 204) {
      zeigeAbgemeldet();
      return;
    }

    zeigeAbmeldefehler();
  }

  function zeigeAbmeldenLaeuft(laeuft) {
    abmeldenLaeuft = laeuft;
    const eintrag = document.getElementById("abmelden");
    eintrag.disabled = laeuft;
    eintrag.setAttribute("aria-disabled", String(laeuft));
    const fehlermeldungDomElement = document.getElementById("abmeldefehler");
    const pflichtkopfDomElement = document.getElementById("pflichtkopf");
    kanbanE.maskenbausteine.sperreBeimSenden(fehlermeldungDomElement, laeuft);
    kanbanE.maskenbausteine.sperreBeimSenden(pflichtkopfDomElement, laeuft);
    if (laeuft) {
      schliesseKontomenue();
      seite.setzeZustand("abmelden-laeuft");
    }
  }

  function zeigeAbgemeldet() {
    document.getElementById("anmeldename-anmeldung").value = "";
    document.getElementById("passwort-anmeldung").value = "";
    zeigeAnmeldeseite();
    seite.setzeSichtbar("abgemeldet", true);
    seite.sage(document.getElementById("abgemeldet").textContent.trim());
    seite.setzeZustand("abgemeldet");
    fokussiereAbgemeldetBeiTouch();
  }

  // Auf Touch bleibt das Anmeldefeld ohne Fokus (Bildschirmtastatur); sonst läge der Fokus nach dem Abmelden auf BODY.
  function fokussiereAbgemeldetBeiTouch() {
    if (window.matchMedia("(pointer: coarse)").matches) {
      document.getElementById("abgemeldet").focus();
    }
  }

  function zeigeAbmeldefehler() {
    seite.setzeSichtbar("abmeldefehler", true);
    seite.setzeZustand("abmelden-fehlgeschlagen");
    document.getElementById("abmelden-erneut").focus();
  }

  function fokussiereAnmeldenameAusserBeiTouch() {
    const istTouch = window.matchMedia("(pointer: coarse)").matches;
    if (istTouch) {
      return;
    }

    document.getElementById("anmeldename-anmeldung").focus();
  }

  document.getElementById("anmeldung").addEventListener("submit", beimAnmelden);
  bindeVerwaltungslinksAnDieKopfbreite();
  document.getElementById("kontoknopf").addEventListener("click", beimKontoknopf);
  document.getElementById("kontomenue").addEventListener("keydown", beiTasteImKontomenue);
  document.getElementById("kontomenue").addEventListener("focusout", beimFokusVerlassenDesKontomenues);
  document.getElementById("kontoknopf").addEventListener("pointerdown", beimDrueckenDesKontoknopfs);
  document.getElementById("abmelden").addEventListener("click", meldeAb);
  document.getElementById("abmelden-erneut").addEventListener("click", meldeAb);
  document.getElementById("passwort-aendern-link").addEventListener("click", function (ereignis) {
    schliesseKontomenue();
    if (kanbanE.passwortAendern.istRoute()) {
      ereignis.preventDefault();
      kanbanE.passwortAendern.fokussiereTitel();
    }
  });
  document.getElementById("personen-link").addEventListener("click", function (ereignis) {
    schliesseKontomenue();
    if (kanbanE.personen.istRoute()) {
      ereignis.preventDefault();
      kanbanE.personen.fokussiereTitel();
    }
  });
  document.getElementById("keys-link").addEventListener("click", function (ereignis) {
    schliesseKontomenue();
    if (kanbanE.keys.istRoute()) {
      ereignis.preventDefault();
      kanbanE.keys.fokussiereTitel();
    }
  });
  document.getElementById("signale-kontoeintrag").addEventListener("click", function (ereignis) {
    schliesseKontomenue();
    if (kanbanE.signale.istRoute()) {
      ereignis.preventDefault();
      kanbanE.signale.fokussiereTitel();
    }
  });
  // Ein Board-Wechsel lässt Fokus und offenes Kontomenü in Ruhe.
  window.addEventListener("hashchange", function () {
    if (kanbanE.ablage.istOffen()) {
      return;
    }
    const istAngemeldet = !document.getElementById("konto").hidden;
    const ziel = aktuelleKontoroute();
    const wechseltDieKontoroute = ziel !== letzteKontoroute || ziel === "boards";
    const wechseltDasBoardInAllgemein = (kanbanE.boardAllgemein.istRoute() || kanbanE.boardSpalten.istRoute() || kanbanE.boardKlassen.istRoute() || kanbanE.boardBerichte.istRoute() || kanbanE.boardTermine.istRoute() || kanbanE.boardAnwendungen.istRoute() || kanbanE.boardTranskripte.istRoute()) && letzteAllgemeinAdresse !== window.location.hash;
    const verlaesstDieEinrichtung = document.body.dataset.zustand === "ablage-erledigt";
    if (istAngemeldet && (wechseltDieKontoroute || wechseltDasBoardInAllgemein || verlaesstDieEinrichtung)) {
      schliesseKontomenue();
      zeigeKontoroute();
    }
  });
  document.addEventListener("click", beimKlickAusserhalbDesKontos);
  kanbanE.anmeldung = { zeigeAnmeldeseite: zeigeAnmeldeseite, zeigeAngemeldet: zeigeAngemeldet, zeigeSitzungAbgelaufen: zeigeSitzungAbgelaufen, zeigeKonto: zeigeKonto, liesKuerzelNeu: liesKuerzelNeu,
    verbirgKontoFuerPflicht: verbirgKontoFuerPflicht, meldeAb: meldeAb, schliesseKontomenue: schliesseKontomenue, anmeldename: function () { return kontoname; } };
}());
