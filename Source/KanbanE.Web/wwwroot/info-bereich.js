(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const element = id => document.getElementById("info-" + id);
  const knopf = element("knopf");
  const bereich = element("bereich");
  const rahmen = element("rahmen");
  const griff = element("griff");
  const feld = element("feld");
  const editor = element("editor");
  const ausgabe = element("inhalt");
  const lageknopf = element("lage-knopf");
  const lagemenue = element("lage-menue");
  const speichern = element("speichern");
  const meineFassung = element("meine-fassung");
  const neuenText = element("neuen-text");
  const bearbeiten = element("bearbeiten");
  const zeitformat = new Intl.DateTimeFormat("de-DE", {
    day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit"
  });
  const zahlformat = new Intl.NumberFormat("de-DE");
  const kompakt = window.matchMedia("(max-width: 599px)");
  const GROESSENSCHRITT = 20;
  let sicht = null;

  function oeffne(slug, darfBearbeiten, beiZugriffsende, boardMeldungen) {
    schliesse();
    const kontext = {
      slug, darfBearbeiten, lage: kanbanE.infolage.lade(slug), stand: null,
      entwurf: null, liest: false, nochmals: false, lesefehler: false
    };
    sicht = kontext;
    knopf.hidden = false;
    zeichneLage();
    zeichneLesestand(kontext);
    const lies = () => liesStandAsync(kontext);
    let warSchonOffen = false;
    function beiOeffnung() {
      lies();
      if (warSchonOffen) boardMeldungen.beiTitel();
      warSchonOffen = true;
    }

    kontext.schliesseStrom = kanbanE.strom.oeffne(slug, beiOeffnung, lies, {
      beiZugriffsende,
      beiTitel: boardMeldungen.beiTitel,
      beiSpalten: boardMeldungen.beiSpalten,
      beiKlassen: boardMeldungen.beiKlassen,
      beiAnwendungen: boardMeldungen.beiAnwendungen,
      beiRechten: boardMeldungen.beiTitel,
      beiPlatzentfernung: () => liesAufgabenfensterNach(kontext),
      beiAufgabenmenge: () => {
        if (sicht !== kontext) return;
        boardMeldungen.beiAufgabenmenge();
        liesAufgabenfensterNach(kontext);
      },
      beiAufgabe: roh => verteileAufgabenaenderung(kontext, roh, boardMeldungen.beiAufgabe),
      beiZug: zug => verteileZug(kontext, zug, boardMeldungen.beiZug),
      beiAnlage: anlage => verteileAnlage(kontext, anlage, boardMeldungen.beiAnlage),
      beiFortschritt: kennung => verteileFortschritt(kontext, kennung, boardMeldungen.beiAufgabe),
      beiKommentar: kennung => kanbanE.aufgabenfenster.beiKommentar(kennung)
    });
  }

  function liesAufgabenfensterNach(kontext) {
    if (sicht !== kontext) return;
    kanbanE.aufgabenfenster.beiPlatzentfernung(kontext.slug);
  }

  function verteileAufgabenaenderung(kontext, roh, beiAufgabenaenderung) {
    if (sicht !== kontext) return;
    const kennung = kanbanE.aufgabenfenster.pruefeKennung(roh);
    if (kennung === "") return;
    kanbanE.aufgabenfenster.beiAenderung(kennung);
    beiAufgabenaenderung(kennung);
  }

  function verteileFortschritt(kontext, kennung, beiAufgabenaenderung) {
    if (sicht !== kontext) return;
    beiAufgabenaenderung(kennung);
    kanbanE.aufgabenfenster.beiFortschritt(kennung);
  }

  // Ein Zug nennt die Aufgabe: das Fenster liest nur nach, wenn es genau sie zeigt, und nur beim Spaltenwechsel — ein Umsortieren ändert
  // nichts, was das Fenster zeigt (R00086 K7). Die Board-Sicht liest die genannten Spalten nach.
  function verteileZug(kontext, zug, beiZug) {
    if (sicht !== kontext) return;
    if (zug.art === "aufgabe.bewegt") kanbanE.aufgabenfenster.beiAenderung(zug.aufgabe);
    beiZug(zug);
  }

  function verteileAnlage(kontext, anlage, beiAnlage) {
    if (sicht !== kontext) return;
    beiAnlage(anlage);
  }

  function schliesse() {
    if (sicht) sicht.schliesseStrom();
    sicht = null;
    kanbanE.maskenbausteine.sperreBeimSenden(editor, false);
    schliesseLagemenue(false);
    knopf.hidden = true;
    bereich.hidden = true;
    knopf.setAttribute("aria-expanded", "false");
    delete rahmen.dataset.lage;
    kanbanE.tasten.schliesseFenster("info-editor");
  }

  // Das Sitzungsende (I0255, ADR-0095 Entscheidung 2): der Bereich verliert Ausgabe, Feld, Editor, Stand und Zeitangaben, nicht nur seine Sichtbarkeit.
  function verwirf() {
    schliesse();
    ausgabe.replaceChildren();
    feld.value = "";
    editor.hidden = true;
    element("kopien").replaceChildren();
    for (const id of ["fuss", "live-hinweis", "zaehler", "schreibmeldung-titel", "schreibmeldung-text"]) element(id).textContent = "";
    for (const id of ["fuss", "live-hinweis", "schreibmeldung", "lesefehler", "punkt"]) element(id).hidden = true;
    bearbeiten.hidden = true;
    neuenText.hidden = true;
    meineFassung.hidden = true;
    knopf.removeAttribute("aria-label");
  }

  async function liesStandAsync(kontext) {
    if (!kontext || sicht !== kontext) return;
    if (kontext.liest) {
      kontext.nochmals = true;
      return;
    }

    kontext.liest = true;
    try {
      do {
        kontext.nochmals = false;
        const antwort = await frageStand(kontext);
        if (sicht !== kontext) return;
        if (zeigeAnmeldungBeiFehlenderSitzung(antwort)) return;
        uebernimmLesung(kontext, antwort);
      } while (kontext.nochmals);
    } finally {
      kontext.liest = false;
    }
  }

  function frageStand(kontext) {
    return kanbanE.seite.frage(pfad(kontext), undefined, 15000);
  }

  function pfad(kontext) {
    return "/api/boards/" + encodeURIComponent(kontext.slug) + "/info";
  }

  function uebernimmLesung(kontext, antwort) {
    kontext.lesefehler = !istStand(antwort);
    if (!kontext.lesefehler && (!kontext.stand || antwort.inhalt.version >= kontext.stand.version)) {
      kontext.stand = antwort.inhalt;
    }
    zeichneLesestand(kontext);
  }

  function istStand(antwort) {
    return antwort.status === 200 && typeof antwort.inhalt.text === "string" && Number.isInteger(antwort.inhalt.version);
  }

  function zeichneLesestand(kontext) {
    const stand = kontext.stand;
    const hatText = Boolean(stand && stand.text.trim());
    element("punkt").hidden = !hatText;
    if (hatText) knopf.setAttribute("aria-label", "Info, Text vorhanden");
    else knopf.removeAttribute("aria-label");
    element("lesefehler").hidden = !kontext.lesefehler;
    bearbeiten.hidden = !kontext.darfBearbeiten || !stand || Boolean(kontext.entwurf);
    editor.hidden = !kontext.entwurf;
    ausgabe.hidden = Boolean(kontext.entwurf);
    if (kontext.entwurf) {
      element("fuss").hidden = true;
      zeichneLivehinweis(kontext);
      return;
    }
    zeichneInfo(kontext, hatText);
  }

  function zeichneInfo(kontext, hatText) {
    const zeichneText = () => zeichneInfotext(kontext, hatText);
    kanbanE.markdownSenke.zeichneMitFokus(ausgabe, zeichneText, () => ausgabe);
    zeichneFuss(kontext.stand, hatText);
  }

  function zeichneInfotext(kontext, hatText) {
    if (hatText) {
      kanbanE.markdownSenke.zeige(ausgabe, kontext.stand.text);
      return;
    }

    ausgabe.textContent = leerzustand(kontext);
  }

  function zeichneFuss(stand, hatText) {
    const fuss = element("fuss");
    fuss.hidden = !hatText || !stand.geaendertAm || !stand.geaendertVon;
    if (!fuss.hidden) fuss.textContent = "zuletzt: " + bearbeitung(stand);
  }

  function leerzustand(kontext) {
    if (!kontext.stand) {
      if (kontext.lesefehler) return "";
      return "Info wird geladen …";
    }
    if (kontext.darfBearbeiten) return "Noch kein Text. „Bearbeiten“ füllt den Bereich — oder ein Skript setzt ihn über die API.";
    return "Noch kein Text.";
  }

  function bearbeitung(stand) {
    return stand.geaendertVon.kuerzel + " · " + zeitformat.format(new Date(stand.geaendertAm));
  }

  function zeichneLivehinweis(kontext) {
    const hinweis = element("live-hinweis");
    const stand = kontext.stand;
    const istNeuer = stand && stand.version > kontext.entwurf.version;
    hinweis.hidden = !istNeuer;
    if (!istNeuer) return;
    hinweis.textContent = "Inzwischen geändert. Dein Entwurf bleibt stehen.";
    if (stand.geaendertVon && stand.geaendertAm) {
      hinweis.textContent = "Inzwischen geändert von " + bearbeitung(stand) + ". Dein Entwurf bleibt stehen.";
    }
  }

  function schalteSichtbarkeit() {
    if (!sicht) return;
    sicht.lage.sichtbar = !sicht.lage.sichtbar;
    zeichneUndMerkeLage();
    if (!sicht.lage.sichtbar) {
      schliesseLagemenue(false);
      kanbanE.tasten.schliesseFenster("info-editor");
      if (knopf.checkVisibility()) knopf.focus();
      else document.getElementById("mobilmenue").focus();
    } else if (sicht.entwurf) {
      kanbanE.tasten.oeffneFenster("info-editor");
      feld.focus();
    } else {
      griff.focus();
    }
  }

  function zeichneUndMerkeLage() {
    zeichneLage();
    kanbanE.infolage.speichere(sicht.slug, sicht.lage);
  }

  function zeichneLage() {
    const seite = wirksameSeite();
    const sichtbar = sicht.lage.sichtbar;
    bereich.hidden = !sichtbar;
    knopf.setAttribute("aria-expanded", String(sichtbar));
    if (sichtbar) rahmen.dataset.lage = seite;
    else delete rahmen.dataset.lage;
    lageknopf.hidden = kompakt.matches;
    const istLaengs = stehtSeitlich(seite);
    const max = maximaleGroesse(seite);
    const groesse = Math.min(max, Math.max(160, sicht.lage.groesse));
    rahmen.style.setProperty("--info-groesse", groesse + "px");
    griff.setAttribute("aria-orientation", istLaengs ? "vertical" : "horizontal");
    griff.setAttribute("aria-label", (istLaengs ? "Breite" : "Höhe") + " des Info-Bereichs ändern");
    griff.setAttribute("aria-valuemin", "160");
    griff.setAttribute("aria-valuemax", String(max));
    griff.setAttribute("aria-valuenow", String(groesse));
    for (const eintrag of lagemenue.querySelectorAll("button")) {
      eintrag.setAttribute("aria-checked", String(eintrag.value === seite));
    }
  }

  function wirksameSeite() {
    if (kompakt.matches) return "unten";
    return sicht.lage.seite;
  }

  function stehtSeitlich(seite) {
    return seite === "links" || seite === "rechts";
  }

  function maximaleGroesse(seite) {
    if (stehtSeitlich(seite)) return Math.max(160, Math.floor(window.innerWidth * 0.6));
    return Math.max(160, Math.floor(window.innerHeight * 0.6));
  }

  function stelleGroesseEin(groesse) {
    sicht.lage.groesse = Math.round(Math.min(maximaleGroesse(wirksameSeite()), Math.max(160, groesse)));
    zeichneUndMerkeLage();
  }

  function beginneZiehen(ereignis) {
    if (!sicht || ereignis.button !== 0) return;
    const seite = wirksameSeite();
    const kontext = sicht;
    const anfang = Number(griff.getAttribute("aria-valuenow"));
    const laengs = stehtSeitlich(seite);
    const position = e => laengs ? e.clientX : e.clientY;
    const start = position(ereignis);
    const vorzeichen = seite === "rechts" || seite === "unten" ? -1 : 1;
    const abbruch = new AbortController();
    griff.setPointerCapture(ereignis.pointerId);
    griff.addEventListener("pointermove", e => {
      if (sicht === kontext && e.pointerId === ereignis.pointerId) {
        stelleGroesseEin(anfang + vorzeichen * (position(e) - start));
      }
    }, { signal: abbruch.signal });
    griff.addEventListener("lostpointercapture", () => abbruch.abort(), { once: true });
  }

  function schalteLagemenue() {
    if (!lagemenue.hidden) {
      schliesseLagemenue(true);
      return;
    }
    lagemenue.hidden = false;
    lageknopf.setAttribute("aria-expanded", "true");
    kanbanE.tasten.oeffneFenster("info-lage-menue");
    lagemenue.querySelector('[aria-checked="true"]').focus();
  }

  function schliesseLagemenue(mitFokus) {
    if (lagemenue.hidden) return;
    lagemenue.hidden = true;
    lageknopf.setAttribute("aria-expanded", "false");
    kanbanE.tasten.schliesseFenster("info-lage-menue");
    if (sicht && sicht.entwurf && sicht.lage.sichtbar) kanbanE.tasten.oeffneFenster("info-editor");
    if (mitFokus) lageknopf.focus();
  }

  function beginneEntwurf() {
    if (!sicht || !sicht.stand) return;
    sicht.entwurf = { version: sicht.stand.version, speichert: false, konflikt: false, kopien: 0 };
    feld.value = sicht.stand.text;
    element("kopien").replaceChildren();
    versteckeSchreibmeldung();
    zeichneLesestand(sicht);
    zeichneEditor(sicht.entwurf);
    kanbanE.tasten.oeffneFenster("info-editor");
    feld.focus();
  }

  function beendeEntwurf(mitFokus = true) {
    if (!sicht || !sicht.entwurf || sicht.entwurf.speichert) return;
    sicht.entwurf = null;
    feld.value = "";
    element("kopien").replaceChildren();
    kanbanE.tasten.schliesseFenster("info-editor");
    zeichneLesestand(sicht);
    if (mitFokus && sicht.lage.sichtbar) bearbeiten.focus();
  }

  async function speichereEntwurf(erneut) {
    const kontext = sicht;
    if (!kontext || !kontext.entwurf || kontext.entwurf.speichert) return;
    const entwurf = kontext.entwurf;
    const text = feld.value;
    entwurf.speichert = true;
    zeichneEditor(entwurf);
    try {
      if (erneut && !await holeAktuelleFassung(kontext, false)) return;
      const antwort = await kanbanE.seite.frage(pfad(kontext), {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ text, version: entwurf.version })
      }, 15000);
      if (sicht !== kontext) return;
      entwurf.speichert = false;
      kanbanE.maskenbausteine.sperreBeimSenden(editor, false);
      zeigeSchreibausgang(kontext, antwort);
    } finally {
      entwurf.speichert = false;
      if (sicht === kontext && kontext.entwurf === entwurf) zeichneEditor(entwurf);
    }
  }

  async function holeAktuelleFassung(kontext, alsKopie) {
    const antwort = await frageStand(kontext);
    if (sicht !== kontext || zeigeAnmeldungBeiFehlenderSitzung(antwort)) return false;
    if (!istStand(antwort)) {
      zeigeSchreibmeldung("Der neue Text konnte nicht geladen werden. Dein Entwurf bleibt stehen.", "", false);
      return false;
    }
    uebernimmLesung(kontext, antwort);
    kontext.entwurf.version = kontext.stand.version;
    if (alsKopie) {
      legeKopieAn(kontext.entwurf, feld.value);
      feld.value = kontext.stand.text;
      kontext.entwurf.konflikt = false;
      versteckeSchreibmeldung();
      zeichneLivehinweis(kontext);
    }
    return true;
  }

  // Jede Kopie bleibt bis zum ausdrücklichen Verwerfen (oder bis der Entwurf endet) stehen: ein zweiter Konflikt ersetzt die erste nicht.
  function legeKopieAn(entwurf, text) {
    const kopie = element("kopie-vorlage").content.firstElementChild.cloneNode(true);
    entwurf.kopien += 1;
    const titel = kopie.querySelector(".info-kopie-titel");
    titel.id = "info-kopie-titel-" + entwurf.kopien;
    titel.textContent = entwurf.kopien === 1 ? "Dein Entwurf (Kopie)" : "Dein Entwurf (Kopie " + entwurf.kopien + ")";
    kopie.setAttribute("aria-labelledby", titel.id);
    kopie.querySelector(".info-kopie-text").textContent = text;
    kopie.querySelector(".info-kopie-verwerfen").addEventListener("click", function () {
      kopie.remove();
      feld.focus();
    });
    element("kopien").append(kopie);
  }

  async function ladeNeuenText() {
    const kontext = sicht;
    if (!kontext || !kontext.entwurf || kontext.entwurf.speichert) return;
    const entwurf = kontext.entwurf;
    entwurf.speichert = true;
    zeichneEditor(entwurf);
    try {
      const gelesen = await holeAktuelleFassung(kontext, true);
      if (gelesen && darfEditorDenFokusUebernehmen()) feld.focus();
    } finally {
      entwurf.speichert = false;
      if (sicht === kontext && kontext.entwurf === entwurf) zeichneEditor(entwurf);
    }
  }

  function zeigeSchreibausgang(kontext, antwort) {
    if (zeigeAnmeldungBeiFehlenderSitzung(antwort)) return;
    if (istStand(antwort)) {
      uebernimmLesung(kontext, antwort);
      beendeEntwurf(darfEditorDenFokusUebernehmen());
      return;
    }
    kontext.entwurf.konflikt = antwort.status === 409;
    if (antwort.status === 409) {
      zeigeSchreibmeldung("Der Text wurde inzwischen geändert.",
        "Dein Entwurf steht noch da. „Meine Fassung speichern“ ersetzt den neuen Text; „Neuen Text laden“ behält deinen Entwurf als Kopie.", false);
      return;
    }
    if (antwort.status === 503) {
      zeigeSchreibmeldung("Bitte gleich noch einmal.", "Der Text wurde nicht gespeichert; dein Entwurf bleibt stehen.", true);
      return;
    }
    zeigeSchreibmeldung(schreibfehler(antwort), "", antwort.status === 0);
  }

  function schreibfehler(antwort) {
    if (antwort.status === 403) return "Du darfst auf diesem Board keinen Info-Text setzen.";
    if (antwort.status === 400 && antwort.inhalt.fehler === "info.text-zu-lang") return "Der Text ist zu lang (höchstens 10 000 Zeichen).";
    if (antwort.status === 0) return "Das Speichern konnte nicht bestätigt werden. Der Text kann trotzdem gespeichert worden sein.";
    return "Der Text konnte nicht gespeichert werden.";
  }

  function zeigeSchreibmeldung(titel, text, istGedaempft) {
    const meldung = element("schreibmeldung");
    meldung.hidden = false;
    meldung.classList.toggle("info-gedaempft", istGedaempft);
    element("schreibmeldung-titel").textContent = titel;
    element("schreibmeldung-text").textContent = text;
    if (darfEditorDenFokusUebernehmen()) meldung.focus();
  }

  function darfEditorDenFokusUebernehmen() {
    const fokusDomElement = document.activeElement;
    return sicht && sicht.lage.sichtbar && (editor.contains(fokusDomElement) || fokusDomElement === document.body);
  }

  function versteckeSchreibmeldung() {
    element("schreibmeldung").hidden = true;
  }

  function zeichneEditor(entwurf) {
    kanbanE.maskenbausteine.sperreBeimSenden(editor, entwurf.speichert, true, true);
    speichern.hidden = entwurf.konflikt;
    neuenText.hidden = !entwurf.konflikt;
    meineFassung.hidden = !entwurf.konflikt;
    speichern.textContent = "Speichern";
    meineFassung.textContent = "Meine Fassung speichern";
    if (entwurf.speichert) {
      const hauptknopf = entwurf.konflikt ? meineFassung : speichern;
      hauptknopf.textContent = "Speichert …";
    }
    zaehleEntwurf();
  }

  function zaehleEntwurf() {
    const anzahl = Array.from(feld.value).length;
    element("zaehler").textContent = zahlformat.format(anzahl) + " / 10 000 Zeichen";
  }

  function zeigeAnmeldungBeiFehlenderSitzung(antwort) {
    if (antwort.status !== 401) return false;
    kanbanE.anmeldung.zeigeAnmeldeseite();
    return true;
  }

  function setzeGriffMitTaste(taste) {
    const seite = wirksameSeite();
    const aktuell = Number(griff.getAttribute("aria-valuenow"));
    if (taste === "Home") return stelleGroesseEin(160);
    if (taste === "End") return stelleGroesseEin(maximaleGroesse(seite));
    const positiv = ({ links: "ArrowRight", rechts: "ArrowLeft", oben: "ArrowDown", unten: "ArrowUp" })[seite];
    stelleGroesseEin(aktuell + (taste === positiv ? GROESSENSCHRITT : -GROESSENSCHRITT));
  }

  function aendereGroesseUm(schritt) {
    if (!sicht) return;
    stelleGroesseEin(Number(griff.getAttribute("aria-valuenow")) + schritt);
  }

  function bindeTasten() {
    const tasten = kanbanE.tasten;
    tasten.registriere({ ort: "info-editor", kombination: "Escape", text: "Info-Bearbeitung abbrechen",
      imEingabefeld: true, giltFuer: ziel => bereich.contains(ziel), aktion: () => beendeEntwurf() });
    tasten.registriere({ ort: "info-lage-menue", kombination: "Escape", text: "Lagemenü schließen",
      aktion: () => schliesseLagemenue(true) });
    for (const richtung of ["ArrowUp", "ArrowDown", "Home", "End"]) {
      tasten.registriere({ ort: "info-lage-menue", kombination: richtung, text: "Lage wählen",
        aktion: () => fokussiereLage(richtung) });
    }
    for (const ort of ["board", "info-editor"]) {
      for (const taste of ["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown", "Home", "End"]) {
        tasten.registriere({ ort, kombination: taste, text: "Größe des Info-Bereichs ändern",
          giltFuer: ziel => ziel === griff && giltFuerGriff(taste), aktion: () => setzeGriffMitTaste(taste) });
      }
    }
  }

  function fokussiereLage(taste) {
    const eintraege = Array.from(lagemenue.querySelectorAll("button"));
    const index = eintraege.indexOf(document.activeElement);
    if (taste === "Home") return eintraege[0].focus();
    if (taste === "End") return eintraege.at(-1).focus();
    const schritt = taste === "ArrowUp" ? -1 : 1;
    eintraege[(index + eintraege.length + schritt) % eintraege.length].focus();
  }

  function giltFuerGriff(taste) {
    if (taste === "Home" || taste === "End") return true;
    const istWaagrecht = taste === "ArrowLeft" || taste === "ArrowRight";
    return stehtSeitlich(wirksameSeite()) === istWaagrecht;
  }

  knopf.addEventListener("click", schalteSichtbarkeit);
  element("schliessen").addEventListener("click", schalteSichtbarkeit);
  element("erneut").addEventListener("click", () => liesStandAsync(sicht));
  griff.addEventListener("pointerdown", beginneZiehen);
  lageknopf.addEventListener("click", schalteLagemenue);
  lagemenue.addEventListener("click", function (ereignis) {
    const eintrag = ereignis.target.closest("button");
    if (!eintrag || !sicht) return;
    sicht.lage.seite = eintrag.value;
    zeichneUndMerkeLage();
    schliesseLagemenue(true);
  });
  document.addEventListener("focusin", ereignis => {
    if (!lagemenue.contains(ereignis.target) && ereignis.target !== lageknopf) schliesseLagemenue(false);
  });
  document.addEventListener("click", ereignis => {
    if (!lagemenue.contains(ereignis.target) && !lageknopf.contains(ereignis.target)) schliesseLagemenue(false);
  });
  window.addEventListener("resize", () => { if (sicht) zeichneLage(); });
  bearbeiten.addEventListener("click", beginneEntwurf);
  feld.addEventListener("input", zaehleEntwurf);
  element("abbrechen").addEventListener("click", () => beendeEntwurf());
  element("kleiner").addEventListener("click", () => aendereGroesseUm(-GROESSENSCHRITT));
  element("groesser").addEventListener("click", () => aendereGroesseUm(GROESSENSCHRITT));
  neuenText.addEventListener("click", ladeNeuenText);
  speichern.addEventListener("click", () => speichereEntwurf(false));
  meineFassung.addEventListener("click", () => speichereEntwurf(true));
  bindeTasten();
  kanbanE.infoBereich = { oeffne, schliesse, verwirf };
  kanbanE.sitzungsende.registriere("infoBereich", verwirf);
}());
