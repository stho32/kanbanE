(function () {
  "use strict";

  // Tastenregister: ein Hörer am Dokument, die Schutzregeln an einer Stelle. Kein Modul hängt selbst keydown an.
  const kanbanE = window.kanbanE = window.kanbanE || {};
  const eintraege = [];
  let folge = null;
  let zeichenAktiv = true;
  let aktuellerOrt = "";
  const fenster = [];
  const titelJeOrt = new Map();

  function oberstesFenster() {
    return fenster.at(-1) || "";
  }

  function istZeichenteil(teil) {
    const taste = teil.replace(/^(?:(?:Strg|Alt|Meta|Umschalt)\+)+/, "");
    if (!taste || (taste !== "+" && taste.includes("+"))) {
      throw new Error("Unbekannte Tastenkombination: " + teil);
    }
    return [...taste].length === 1 && !/(?:Strg|Alt|Meta)\+/.test(teil);
  }

  function registriere(eintrag) {
    if (!/^\S+( \S+)?$/.test(eintrag.kombination)) {
      throw new Error("Ungültige Tastenfolge: " + eintrag.kombination);
    }
    const gibtEsSchon = eintraege.some(function (vorhandener) {
      if (vorhandener.ort !== eintrag.ort && vorhandener.ort !== "*" && eintrag.ort !== "*") return false;
      if (vorhandener.ort === "*" && eintrag.fenster && !vorhandener.auchImFenster) return false;
      if (eintrag.ort === "*" && vorhandener.fenster && !eintrag.auchImFenster) return false;
      const a = vorhandener.kombination;
      const b = eintrag.kombination;
      return a === b || a.startsWith(b + " ") || b.startsWith(a + " ");
    });
    if (gibtEsSchon) {
      throw new Error("Die Kombination " + eintrag.kombination + " ist im Ort " + eintrag.ort + " schon vergeben.");
    }

    const teile = eintrag.kombination.split(" ").map(istZeichenteil);
    eintraege.push({ ...eintrag, zeichen: teile.includes(true) });
  }

  function setzeZeichenkuerzel(an) {
    if (zeichenAktiv !== an) verwirfFolge();
    zeichenAktiv = an;
  }

  function ausgeschaltet(eintrag) {
    return !zeichenAktiv && eintrag.zeichen;
  }

  function registrierte() {
    return eintraege.map(e => ({ ort: e.ort, kombination: e.kombination, zeichen: e.zeichen, ausgeschaltet: ausgeschaltet(e) }));
  }

  function setzeOrt(ort, titel) {
    titelJeOrt.set(ort, titel);
    verwirfFolge();
    aktuellerOrt = ort;
  }

  function oeffneFenster(ort, titel) {
    titelJeOrt.set(ort, titel);
    verwirfFolge();
    schliesseFenster(ort);
    fenster.push(ort);
  }

  function schliesseFenster(ort = oberstesFenster()) {
    const platz = fenster.indexOf(ort);
    if (platz >= 0) fenster.splice(platz, 1);
  }

  function amOrt(ort) {
    const istSeite = !oberstesFenster() && ort === aktuellerOrt;
    return eintraege.filter(e => e.ort === ort || (e.ort === "*" && (istSeite || e.auchImFenster)));
  }

  function angeboten(eintrag) {
    try {
      return !eintrag.angeboten || eintrag.angeboten();
    } catch {
      console.error("kuerzelhilfe.eintrag-fehlgeschlagen", eintrag.kombination);
      return false;
    }
  }

  function geltende() {
    const ort = geltenderOrt();
    if (ort === null) return null;
    const titel = titelJeOrt.get(ort) || "Diese Seite";
    const sichtbar = eintraegeAmOrt(ort).filter(e => e.text && (!e.giltFuer || e.giltFuer(document.activeElement)));
    const hier = sichtbar.filter(e => e.ort !== "*");
    const ueberall = sichtbar.filter(e => e.ort === "*").sort((a, b) => (a.rang || 0) - (b.rang || 0));
    return { ort, titel, eintraege: [...hier, ...ueberall].map(hilfezeile) };
  }

  function hilfezeile(eintrag) {
    let quelle = "hier";
    if (eintrag.ort === "*") quelle = "ueberall";
    return { kombination: eintrag.kombination, text: eintrag.text, imWidget: Boolean(eintrag.giltFuer || eintrag.imEingabefeld), quelle, zeichen: eintrag.zeichen, ausgeschaltet: ausgeschaltet(eintrag) };
  }

  function eintraegeAmOrt(ort) {
    if (ort === null) return [];
    return amOrt(ort).filter(angeboten);
  }

  function liste(ort) {
    const seiteAktiv = !oberstesFenster() && geltenderOrt() === ort;
    return eintraegeAmOrt(ort).filter(e => e.ort === ort || seiteAktiv).map(function (eintrag) {
      return { kombination: eintrag.kombination, text: eintrag.text };
    });
  }

  // Meta zählt wie Strg; Umschalt erscheint nur neben Strg, Alt oder einer benannten Taste.
  function kombinationAus(ereignis) {
    const mitStrg = ereignis.ctrlKey || ereignis.metaKey;
    const istBenannteTaste = ereignis.key.length > 1;
    const mitUmschalt = ereignis.shiftKey && (mitStrg || ereignis.altKey || istBenannteTaste);
    let kombination = "";
    if (mitUmschalt) {
      kombination += "Umschalt+";
    }

    if (mitStrg) {
      kombination += "Strg+";
    }

    if (ereignis.altKey) {
      kombination += "Alt+";
    }

    return kombination + ereignis.key;
  }

  function verwirfFolge() {
    if (!folge) return;
    clearTimeout(folge.zeitgeber);
    zeigeFolgemarke("");
    folge = null;
  }

  function beginneFolge(praefix) {
    const fristInMillisekunden = 1500;
    zeigeFolgemarke(praefix + " …");
    folge = { praefix, bis: Date.now() + fristInMillisekunden,
      zeitgeber: setTimeout(verwirfFolge, fristInMillisekunden) };
  }

  function zeigeFolgemarke(text) {
    const markeDomElement = document.getElementById("folgemarke");
    if (!markeDomElement) return;
    markeDomElement.hidden = !text;
    markeDomElement.textContent = text;
  }

  function verarbeiteTaste(ereignis) {
    if (["Shift", "Control", "Alt", "Meta"].includes(ereignis.key)) return null;
    const ausstehend = folge;
    verwirfFolge();
    if (ereignis.repeat || ereignis.isComposing || ereignis.defaultPrevented) return null;

    const taste = kombinationAus(ereignis);
    const ort = geltenderOrt();
    if (ort === null) return null;
    const setztFort = ausstehend && Date.now() < ausstehend.bis;
    let anfang = taste;
    if (setztFort) anfang = ausstehend.praefix;
    const passende = amOrt(ort).filter(e => !ausgeschaltet(e)).filter(e => e.kombination.split(" ")[0] === anfang).filter(angeboten);
    if (setztFort) {
      if (ereignis.key === "Escape" || istEingabefeld(ereignis.target)) return null;
      return findeEintrag(passende, ausstehend.praefix + " " + taste, ereignis);
    }
    if (!istEingabefeld(ereignis.target) && passende.some(e => e.kombination.startsWith(taste + " "))) {
      beginneFolge(taste);
      return null;
    }
    return findeEintrag(passende, taste, ereignis);
  }

  function findeEintrag(passende, kombination, ereignis) {
    const eintrag = passende.find(kandidat => kandidat.kombination === kombination);
    if (eintrag === undefined) {
      return null;
    }

    if (eintrag.giltFuer && !eintrag.giltFuer(ereignis.target)) {
      return null;
    }

    const tipptGeradeText = istEingabefeld(ereignis.target) && !ereignis.ctrlKey && !ereignis.metaKey && !ereignis.altKey;
    if (tipptGeradeText && !eintrag.imEingabefeld) {
      return null;
    }

    return eintrag;
  }

  // Ein offenes Fenster, das nicht über das Register läuft (Umschalter, Kontomenü), sperrt die Kürzel der Seite.
  function geltenderOrt() {
    const auswahl = '[role="dialog"]:not([hidden]):not(dialog), [role="menu"]:not([hidden]), dialog[open]';
    const offen = document.querySelector(auswahl);
    if (offen && Array.from(document.querySelectorAll(auswahl)).some(element => !fenster.includes(element.id))) return null;
    return oberstesFenster() || aktuellerOrt;
  }

  function istEingabefeld(ziel) {
    if (!(ziel instanceof Element)) {
      return false;
    }

    return ziel.matches("input, textarea, select") || ziel.isContentEditable;
  }

  function beiTaste(ereignis) {
    const eintrag = verarbeiteTaste(ereignis);
    if (eintrag === null) {
      return;
    }

    ereignis.preventDefault();
    try {
      eintrag.aktion(ereignis);
    } catch (fehler) {
      console.error("tasten.aktion-fehlgeschlagen", eintrag.kombination, eintrag.ort, fehler);
    }
  }

  document.addEventListener("keydown", beiTaste);
  kanbanE.tasten = {
    verwirfFolge,
    setzeZeichenkuerzel,
    registrierte,
    registriere: registriere,
    setzeOrt: setzeOrt,
    oeffneFenster: oeffneFenster,
    schliesseFenster: schliesseFenster,
    liste: liste,
    geltende,
    kombinationAus: kombinationAus
  };
}());
