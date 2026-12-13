(function () {
  "use strict";

  // Einrichten · Berichte · Fever-Chart (I0081, R00131 F0098, Artboard D0008 #fever): die sieben Einstellungen des Boards. Der Abschnitt wohnt auf der Seite der Berichte und lebt von deren Ansicht:
  // sie ruft zeige, liesNach, ladeNeu, setzeRechnenAb und verwirf. Die Seite zeigt nur, was der Server bestätigt hat (nie optimistisch); gesendet wird nur, was der Mensch geändert hat, und
  // „Zurücksetzen“ sendet genau dieses Feld als null. Entwürfe anderer Felder überstehen jede Antwort und jedes Nachladen. Texte stehen nur als textContent im DOM.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const element = id => document.getElementById("bf-" + id);
  const formularDomElement = element("formular");
  const SKALARE = ["puffer", "perzentil", "wochentage", "aufloesung", "zieltermin"];
  const ZONEN = ["gelb", "rot"];
  const FELDER = ["puffer", "perzentil", "wochentage", "gelb", "rot", "aufloesung", "zieltermin"];
  const GRENZE_PUFFER = { von: 1, bis: 3650 };
  const GRENZE_ZONE = { von: 0, bis: 1000 };
  const ZAHLENFORM = /^[0-9]{1,4}$/;
  // Die Vorgaben stehen hier einmal; ein Browsertest gleicht sie gegen die Werte des Servers ab (Bubble B1345).
  const VORGABE = { perzentil: 95, wochentage: 5, gelb: { von: 10, bis: 70 }, rot: { von: 30, bis: 100 }, aufloesung: "tag" };
  const AUFLOESUNG_TEXT = { tag: "Tag", woche: "Woche (alle 7 Tage)", monat: "Monat (alle 30 Tage)" };
  const TEXTE = {
    laedt: "Einstellungen werden geladen …",
    sendet: "Einstellung wird gespeichert …",
    zuruecksetzen: "Einstellung wird zurückgesetzt …",
    puffer: "Gib eine ganze Zahl von 1 bis 3650 ein oder lass das Feld leer.",
    perzentil: "Wähle 50, 70, 85 oder 95.",
    wochentage: "Wähle 5 Arbeitstage oder 7 Kalendertage.",
    zonenForm: "Gib für beide Grenzen ganze Zahlen von 0 bis 1000 ein.",
    zonenOrdnung: "Gelb darf weder bei „von“ noch bei „bis“ über Rot liegen.",
    aufloesung: "Wähle Tag, Woche oder Monat.",
    zieltermin: "Gib ein Datum vom 01.01.2000 bis zum 31.12.2100 ein.",
    unbestaetigt: "Keine Bestätigung erhalten. Die Einstellung kann trotzdem gespeichert worden sein.",
    ladefehler: "Die Einstellungen konnten nicht geladen werden.",
    allgemein: "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut."
  };
  const FEHLER_JE_CODE = {
    "fever.puffer-ungueltig": "puffer", "fever.perzentil-ungueltig": "perzentil", "fever.wochentage-ungueltig": "wochentage",
    "fever.zonen-ungueltig": "zonen", "fever.aufloesung-ungueltig": "aufloesung", "fever.zieltermin-ungueltig": "zieltermin"
  };
  let ansicht = null;

  function gilt(kontext) {
    return ansicht === kontext && kontext.host.gilt();
  }

  // host: { slug, gilt(), setzeStatus(text), zeigeKeinRecht(), zeigeBoardWeg(), zeigeUnbestaetigt(text), zeigeFehler(text) } — der Rahmen der Berichteseite; rechnenAb: der bekannte Beginn (JJJJ-MM-TT) oder null.
  function zeige(host, rechnenAb) {
    verwirf();
    ansicht = { host, stand: null, lesung: 0, gelesen: true, offeneLesungen: new Set(), sendet: false, unbestaetigt: false, rechnenAb, angezeigt: null, verwirftEntwuerfe: false };
    element("laedt").hidden = false;
    formularDomElement.hidden = false;
    lese(ansicht);
  }

  function verwirf() {
    if (ansicht?.sendet) setzeSendesperre(false);
    ansicht = null;
    formularDomElement.hidden = true;
    element("felder").hidden = true;
    element("laedt").hidden = true;
    element("ladefehler").hidden = true;
    leereFehler();
    for (const eingabe of eingaben()) eingabe.value = "";
    element("zieltermin-hinweis").textContent = "";
  }

  function eingaben() {
    return [element("puffer"), element("perzentil"), element("wochentage"), element("gelb-von"), element("gelb-bis"), element("rot-von"), element("rot-bis"), element("aufloesung"), element("zieltermin")];
  }

  function liesStand(slug) {
    return seite.frage("/api/boards/" + encodeURIComponent(slug) + "/fever", { cache: "no-store" });
  }

  function istZone(zone) {
    return Number.isInteger(zone?.von) && Number.isInteger(zone?.bis);
  }

  function istFeverstand(inhalt) {
    return (inhalt?.puffer === null || Number.isInteger(inhalt?.puffer)) && Number.isInteger(inhalt?.perzentil) && Number.isInteger(inhalt?.wochentage) && istZone(inhalt?.gelb) && istZone(inhalt?.rot)
      && typeof inhalt?.aufloesung === "string" && (inhalt?.zieltermin === null || typeof inhalt?.zieltermin === "string") && Array.isArray(inhalt?.vorgabe);
  }

  const KEINE_ENTWUERFE = {};

  // Gemeinsam für Laden, Nachladen und Senden: 401, 403 und 404 führen in die Zustände der Berichteseite; ein nicht lesbarer Stand ist ein Ladefehler. Wahr heißt: lesbarer Stand.
  function pruefeAntwort(kontext, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return false;
    }

    if (antwort.status === 403) {
      kontext.host.zeigeKeinRecht();
      return false;
    }

    if (antwort.status === 404) {
      kontext.host.zeigeBoardWeg();
      return false;
    }

    if (antwort.status === 200 && istFeverstand(antwort.inhalt)) return true;

    if (kontext.stand === null) {
      element("felder").hidden = true;
      element("ladefehler").hidden = false;
      element("ladefehler-text").textContent = TEXTE.ladefehler;
    }

    return false;
  }

  // Die jüngste Lesung gewinnt; eine ältere Antwort, die später eintrifft, wird verworfen. Falsch heißt nur: die jüngste Lesung scheiterte. Auch die erste Lesung zählt: ein Weckruf, der
  // währenddessen eintrifft, löst eine Nachlesung aus, damit der gezeigte Stand nicht älter ist als das Ereignis.
  async function liesNach() {
    const kontext = ansicht;
    if (!kontext) return true;

    return lese(kontext);
  }

  async function lese(kontext) {
    const lauf = liesEinmal(kontext);
    kontext.offeneLesungen.add(lauf);
    await lauf;
    kontext.offeneLesungen.delete(lauf);
    while (kontext.offeneLesungen.size > 0) await Promise.all([...kontext.offeneLesungen]);
    return kontext.gelesen;
  }

  async function liesEinmal(kontext) {
    kontext.lesung += 1;
    const kennung = kontext.lesung;
    const antwort = await liesStand(kontext.host.slug);
    if (!gilt(kontext) || kennung !== kontext.lesung) return;

    // Gilt die jüngste Lesung, entscheidet sie über „gelesen“; eine ältere, überholte Antwort ändert daran nichts.
    element("laedt").hidden = true;
    kontext.gelesen = pruefeAntwort(kontext, antwort);
    if (!kontext.gelesen) return;

    element("ladefehler").hidden = true;
    element("felder").hidden = false;
    uebernimm(kontext, antwort.inhalt, kontext.verwirftEntwuerfe || kontext.stand === null ? KEINE_ENTWUERFE : findeEntwuerfe(kontext));
  }

  // „Neuen Stand laden“ nach einer unbestätigten Antwort: erst der gelesene Stand ersetzt die Eingaben und gibt das Senden wieder frei.
  async function ladeNeu() {
    const kontext = ansicht;
    if (!kontext) return true;

    kontext.verwirftEntwuerfe = true;
    const gelesen = await liesNach();
    kontext.verwirftEntwuerfe = false;
    if (gelesen) kontext.unbestaetigt = false;
    return gelesen;
  }

  // Wahr, solange eine Änderung ohne Bestätigung offen ist: die Warnung der Seite bleibt, bis ladeNeu den Stand gelesen hat.
  function istUnbestaetigt() {
    return ansicht?.unbestaetigt === true;
  }

  function setzeRechnenAb(iso) {
    if (!ansicht) return;

    ansicht.rechnenAb = iso;
    zeigeZieltermin(ansicht);
  }

  // ---- Anzeige: jedes Feld kennt den zuletzt gezeigten Text (angezeigt); weicht das Feld davon ab, trägt es einen Entwurf.

  function zeigeform(stand) {
    return {
      puffer: stand.puffer === null ? "" : String(stand.puffer), perzentil: String(stand.perzentil), wochentage: String(stand.wochentage), aufloesung: stand.aufloesung,
      gelbVon: String(stand.gelb.von), gelbBis: String(stand.gelb.bis), rotVon: String(stand.rot.von), rotBis: String(stand.rot.bis),
      zieltermin: stand.zieltermin === null ? "" : kanbanE.boardBerichte.anzeigeform(stand.zieltermin)
    };
  }

  const EINGABE_JE_ANZEIGE = { puffer: "puffer", perzentil: "perzentil", wochentage: "wochentage", aufloesung: "aufloesung", zieltermin: "zieltermin", gelbVon: "gelb-von", gelbBis: "gelb-bis", rotVon: "rot-von", rotBis: "rot-bis" };
  const ANZEIGE_JE_FELD = { puffer: ["puffer"], perzentil: ["perzentil"], wochentage: ["wochentage"], gelb: ["gelbVon", "gelbBis"], rot: ["rotVon", "rotBis"], aufloesung: ["aufloesung"], zieltermin: ["zieltermin"] };

  function hatEntwurf(kontext, feld) {
    return ANZEIGE_JE_FELD[feld].some(name => element(EINGABE_JE_ANZEIGE[name]).value !== kontext.angezeigt[name]);
  }

  function findeEntwuerfe(kontext) {
    return Object.fromEntries(FELDER.map(feld => [feld, kontext.angezeigt !== null && hatEntwurf(kontext, feld)]));
  }

  // Übernimmt den bestätigten Stand: jedes Feld folgt ihm, außer dem, das einen zu behaltenden Entwurf trägt.
  function uebernimm(kontext, stand, behalte) {
    const neu = zeigeform(stand);
    kontext.stand = stand;
    kontext.angezeigt = neu;
    for (const feld of FELDER) {
      if (behalte[feld]) continue;

      for (const name of ANZEIGE_JE_FELD[feld]) element(EINGABE_JE_ANZEIGE[name]).value = neu[name];
    }

    zeigeVorgaben(kontext);
    zeigeEinheit();
    zeigeZieltermin(kontext);
    zeichneKnoepfe(kontext);
  }

  function zeigeVorgaben(kontext) {
    const aktiv = feld => kontext.stand.vorgabe.includes(feld);
    const praefix = feld => (aktiv(feld) ? "Vorgabe aktiv: " : "Vorgabe: ");
    element("puffer-vorgabe").textContent = (kontext.stand.puffer === null ? "Vorgabe aktiv: " : "Vorgabe: ") + "kein Puffer";
    element("perzentil-vorgabe").textContent = praefix("perzentil") + VORGABE.perzentil;
    element("wochentage-vorgabe").textContent = praefix("wochentage") + "5 Arbeitstage";
    element("gelb-vorgabe").textContent = praefix("gelb") + VORGABE.gelb.von + " → " + VORGABE.gelb.bis + " %";
    element("rot-vorgabe").textContent = praefix("rot") + VORGABE.rot.von + " → " + VORGABE.rot.bis + " %";
    element("aufloesung-vorgabe").textContent = praefix("aufloesung") + AUFLOESUNG_TEXT[VORGABE.aufloesung];
    element("zieltermin-vorgabe").textContent = (kontext.stand.zieltermin === null ? "Vorgabe aktiv: " : "Vorgabe: ") + "nicht gesetzt";
  }

  // Die Einheit des Puffers folgt sofort der gewählten Woche, ohne den Puffer zu ändern.
  function zeigeEinheit() {
    element("puffer-einheit").textContent = element("wochentage").value === "7" ? "Kalendertage" : "Arbeitstage";
  }

  // „Speichern“ ist ohne Änderung, „Zurücksetzen“ ohne gesetzten Wert aria-disabled (nicht disabled: der Fokus bleibt auf dem Knopf).
  function zeichneKnoepfe(kontext) {
    const gesetzt = feld => (feld === "puffer" || feld === "zieltermin" ? kontext.stand[feld] !== null : !kontext.stand.vorgabe.includes(feld));
    for (const feld of FELDER) setzeKnopfZustand(element(feld + "-zurueck"), !gesetzt(feld));
    setzeKnopfZustand(element("senden"), !FELDER.some(feld => hatEntwurf(kontext, feld)));
  }

  function setzeKnopfZustand(knopf, ohneWirkung) {
    if (ohneWirkung) knopf.setAttribute("aria-disabled", "true");
    else knopf.removeAttribute("aria-disabled");
  }

  function istGesperrt(knopf) {
    return knopf.getAttribute("aria-disabled") === "true";
  }

  // Nur bei bekanntem „Rechnen ab“ und früherem Zieltermin; ein vergangener Tag allein ist kein Grund für einen Hinweis.
  function zeigeZieltermin(kontext) {
    const pruefung = kanbanE.boardBerichte.pruefeDatum(element("zieltermin").value);
    const hinweis = element("zieltermin-hinweis");
    const liegtDavor = kontext.rechnenAb !== null && pruefung.iso !== undefined && pruefung.iso < kontext.rechnenAb;
    hinweis.textContent = liegtDavor ? "Der Zieltermin liegt vor dem Beginn der Berichte am " + kanbanE.boardBerichte.anzeigeform(kontext.rechnenAb) + "." : "";
  }

  for (const eingabe of eingaben()) {
    eingabe.addEventListener("input", () => zeigeNachEingabe());
    eingabe.addEventListener("change", () => zeigeNachEingabe());
  }

  function zeigeNachEingabe() {
    if (!ansicht?.stand) return;

    zeigeEinheit();
    zeigeZieltermin(ansicht);
    zeichneKnoepfe(ansicht);
  }

  // ---- Prüfen vor dem Senden: ganze Zahlen und echte Kalendertage samt Grenzen; Gelb gegen Rot an beiden Enden einschließlich der Vorgaben. Ergebnis je Feld: { wert } oder { fehler }.

  function pruefeZahl(text, grenze) {
    if (!ZAHLENFORM.test(text)) return { fehler: true };

    const zahl = Number(text);
    return zahl >= grenze.von && zahl <= grenze.bis ? { wert: zahl } : { fehler: true };
  }

  function pruefeZone(feld) {
    const von = pruefeZahl(element(feld + "-von").value, GRENZE_ZONE);
    const bis = pruefeZahl(element(feld + "-bis").value, GRENZE_ZONE);
    return von.fehler || bis.fehler ? { fehler: TEXTE.zonenForm } : { wert: { von: von.wert, bis: bis.wert } };
  }

  function pruefePuffer() {
    const text = element("puffer").value.trim();
    if (text === "") return { wert: null };

    return pruefeZahl(text, GRENZE_PUFFER).fehler ? { fehler: TEXTE.puffer } : { wert: Number(text) };
  }

  function pruefeZieltermin() {
    const text = element("zieltermin").value.trim();
    if (text === "") return { wert: null };

    const pruefung = kanbanE.boardBerichte.pruefeDatum(text);
    return pruefung.iso === undefined ? { fehler: pruefung.fehler } : { wert: pruefung.iso };
  }

  // Baut den Körper aus den geänderten Feldern. Ergebnis: { rumpf } oder { fehler, feld } (der erste Fehler in der Reihenfolge des Servers).
  function baueAenderung(kontext) {
    const rumpf = {};
    const geaendert = Object.fromEntries(FELDER.map(feld => [feld, hatEntwurf(kontext, feld)]));
    const einfach = [["puffer", pruefePuffer(), "puffer"], ["perzentil", { wert: Number(element("perzentil").value) }, "perzentil"], ["wochentage", { wert: Number(element("wochentage").value) }, "wochentage"]];
    for (const [feld, pruefung, fehlerfeld] of einfach) {
      if (!geaendert[feld]) continue;
      if (pruefung.fehler) return { fehler: pruefung.fehler, feld: fehlerfeld };

      rumpf[feld] = pruefung.wert;
    }

    const zonen = pruefeZonen(kontext, geaendert);
    if (zonen.fehler) return zonen;

    Object.assign(rumpf, zonen.rumpf);
    if (geaendert.aufloesung) rumpf.aufloesung = element("aufloesung").value;
    if (geaendert.zieltermin) {
      const termin = pruefeZieltermin();
      if (termin.fehler) return { fehler: termin.fehler, feld: "zieltermin" };

      rumpf.zieltermin = termin.wert;
    }

    return { rumpf };
  }

  // Gelb gegen Rot am Stand nach der Änderung: eine Zone ohne Entwurf zählt mit ihrem bestätigten Wert (Vorgaben eingeschlossen).
  function pruefeZonen(kontext, geaendert) {
    const rumpf = {};
    const wirksam = { gelb: kontext.stand.gelb, rot: kontext.stand.rot };
    for (const feld of ZONEN) {
      if (!geaendert[feld]) continue;

      const pruefung = pruefeZone(feld);
      if (pruefung.fehler) return { fehler: pruefung.fehler, feld: "zonen" };

      rumpf[feld] = pruefung.wert;
      wirksam[feld] = pruefung.wert;
    }

    const ordnungVerletzt = wirksam.gelb.von > wirksam.rot.von || wirksam.gelb.bis > wirksam.rot.bis;
    if ((geaendert.gelb || geaendert.rot) && ordnungVerletzt) return { fehler: TEXTE.zonenOrdnung, feld: "zonen" };

    return { rumpf };
  }

  // ---- Senden: der ganze Abschnitt ist während des Sendens gesperrt, Eingaben und Fokus bleiben; „Zurücksetzen“ sendet direkt nur dieses Feld.

  formularDomElement.addEventListener("submit", ereignis => {
    ereignis.preventDefault();
    const kontext = ansicht;
    if (!kannSenden(kontext) || istGesperrt(element("senden"))) return;

    leereFehler();
    const aenderung = baueAenderung(kontext);
    if (aenderung.fehler) {
      zeigeFehler(aenderung.feld, aenderung.fehler);
      return;
    }

    sende(kontext, aenderung.rumpf, "sendet", null);
  });
  element("senden").addEventListener("click", ereignis => {
    if (istGesperrt(element("senden"))) ereignis.preventDefault();
  });

  for (const feld of FELDER) {
    element(feld + "-zurueck").addEventListener("click", () => {
      const kontext = ansicht;
      if (!kannSenden(kontext) || istGesperrt(element(feld + "-zurueck"))) return;

      leereFehler();
      sende(kontext, { [feld]: null }, "zuruecksetzen", feld);
    });
  }

  element("neu-laden").addEventListener("click", () => {
    const kontext = ansicht;
    if (!kontext || !gilt(kontext)) return;

    element("ladefehler").hidden = true;
    element("laedt").hidden = false;
    lese(kontext);
  });

  function kannSenden(kontext) {
    return kontext !== null && gilt(kontext) && !kontext.sendet && !kontext.unbestaetigt && kontext.stand !== null;
  }

  async function sende(kontext, rumpf, art, zurueckgesetzt) {
    kontext.sendet = true;
    setzeSendesperre(true);
    kontext.host.setzeStatus(TEXTE[art]);
    const optionen = { method: "PATCH", headers: { "Content-Type": "application/json", Accept: "application/json" }, body: JSON.stringify(rumpf) };
    const antwort = await seite.frage("/api/boards/" + encodeURIComponent(kontext.host.slug) + "/fever", optionen);
    if (!gilt(kontext)) return;

    kontext.sendet = false;
    setzeSendesperre(false);
    kontext.host.setzeStatus("");
    if (antwort.status === 200 && istFeverstand(antwort.inhalt)) {
      uebernimmAntwort(kontext, antwort.inhalt, Object.keys(rumpf));
      if (zurueckgesetzt !== null) fokussiere(zurueckgesetzt);
      return;
    }

    behandleFehler(kontext, antwort);
  }

  // Die bestätigte Antwort nennt den ganzen Stand: die gesendeten Felder folgen ihm, die Entwürfe der anderen bleiben.
  function uebernimmAntwort(kontext, stand, gesendet) {
    const entwuerfe = findeEntwuerfe(kontext);
    uebernimm(kontext, stand, Object.fromEntries(FELDER.map(feld => [feld, !gesendet.includes(feld) && entwuerfe[feld]])));
    liesNach();
  }

  function behandleFehler(kontext, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 403 && antwort.inhalt?.fehler === "recht.fehlt") {
      kontext.host.zeigeKeinRecht();
      return;
    }

    if (antwort.status === 404 && antwort.inhalt?.fehler === "board.nicht-gefunden") {
      kontext.host.zeigeBoardWeg();
      return;
    }

    const feld = antwort.status === 400 ? FEHLER_JE_CODE[antwort.inhalt?.fehler] : undefined;
    if (feld !== undefined) {
      zeigeFehler(feld, feld === "zonen" ? TEXTE.zonenOrdnung : TEXTE[feld]);
      return;
    }

    if (antwort.status === 0) {
      kontext.unbestaetigt = true;
      kontext.host.zeigeUnbestaetigt(TEXTE.unbestaetigt);
      return;
    }

    kontext.host.zeigeFehler(TEXTE.allgemein);
  }

  function setzeSendesperre(sperren) {
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, sperren);
    if (!sperren && ansicht?.stand) zeichneKnoepfe(ansicht);
  }

  const EINGABE_JE_FEHLERFELD = { puffer: "puffer", perzentil: "perzentil", wochentage: "wochentage", zonen: "gelb-von", aufloesung: "aufloesung", zieltermin: "zieltermin" };

  function zeigeFehler(feld, text) {
    element(feld + "-fehler").textContent = text;
    const eingabe = element(EINGABE_JE_FEHLERFELD[feld]);
    eingabe.setAttribute("aria-invalid", "true");
    if (feld === "zonen") for (const name of ["gelb-von", "gelb-bis", "rot-von", "rot-bis"]) element(name).setAttribute("aria-invalid", "true");
    eingabe.focus();
  }

  function leereFehler() {
    for (const feld of Object.keys(EINGABE_JE_FEHLERFELD)) element(feld + "-fehler").textContent = "";
    for (const eingabe of eingaben()) eingabe.removeAttribute("aria-invalid");
  }

  function fokussiere(feld) {
    const ziel = element(feld === "gelb" || feld === "rot" ? feld + "-von" : feld);
    ziel.focus({ preventScroll: true });
  }

  kanbanE.boardFever = { zeige, verwirf, liesNach, ladeNeu, setzeRechnenAb, istUnbestaetigt };
}());
