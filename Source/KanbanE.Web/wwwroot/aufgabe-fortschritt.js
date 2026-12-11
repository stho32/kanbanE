(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const fenster = kanbanE.aufgabenfenster;
  const anzeige = kanbanE.fortschrittsanzeige;
  const grenze = 120;
  const prozentfehler = "Gib eine ganze Zahl von 0 bis 100 ein.";
  const laengenfehler = "Der Kurzstatus darf höchstens 120 Zeichen haben.";
  const einzeilerfehler = "Gib eine einzelne Zeile ohne Steuerzeichen ein.";
  const leerfehler = "Gib einen Prozentwert oder einen Kurzstatus ein.";
  const keinRecht = "Du darfst den Fortschritt dieser Aufgabe nicht ändern.";
  const unbestaetigt = "Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem wirksam sein.";
  const zeilentrenner = /[\r\n\u2028\u2029]/u;
  const zeitformat = new Intl.DateTimeFormat("de-DE", { hour: "2-digit", minute: "2-digit" });
  const datumformat = new Intl.DateTimeFormat("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
  let offen = null;

  function zeige(platzDomElement, aufgabe) {
    const titelDomElement = text("h3", "", "Fortschritt");
    titelDomElement.id = "aufgabe-fortschritt-titel";
    titelDomElement.tabIndex = -1;
    platzDomElement.classList.add("fortschritt-abschnitt");
    platzDomElement.setAttribute("aria-labelledby", titelDomElement.id);
    const kopfDomElement = text("div", "fortschritt-kopf");
    const lesenDomElement = text("div", "fortschritt-stand");
    const statusDomElement = text("p", "fortschritt-status");
    statusDomElement.setAttribute("role", "status");
    const zustand = { aufgabe: aufgabe.id, stand: aufgabe.fortschritt, darfBearbeiten: aufgabe.darfBearbeiten,
      titelDomElement, lesenDomElement, statusDomElement, bearbeitet: false, sendet: false, unbestaetigt: false };
    offen = zustand;
    zustand.oeffnen = knopf("Setzen", () => beginne(zustand));
    kopfDomElement.append(titelDomElement, zustand.oeffnen);
    zustand.fehler = baueAnfragefehler(zustand);
    zustand.editor = baueEditor(zustand);
    platzDomElement.append(kopfDomElement, zustand.fehler.bereich, lesenDomElement, zustand.editor.formular, statusDomElement);
    zeichneLesestand(zustand);
    zeichneBedienung(zustand);
  }

  function zeichneLesestand(zustand) {
    const { lesenDomElement, stand } = zustand;
    const teile = [];
    if (zustand.unbestaetigt) {
      teile.push(text("h4", "", "Letzter gelesener Stand"));
    }

    if (!stand) {
      teile.push(text("p", "fortschritt-neben", "Noch kein Fortschritt."));
    } else {
      teile.push(anzeige.baueStand(stand, "fortschritt-stand"), baueSetzende(stand));
    }

    lesenDomElement.replaceChildren(...teile);
  }

  function baueSetzende(stand) {
    const gesetztAm = new Date(stand.gesetztAm);
    const datum = datumformat.format(gesetztAm);
    const uhrzeit = zeitformat.format(gesetztAm);
    const alter = anzeige.alter(stand.gesetztAm, Date.now());
    const zeitDomElement = text("time", "", alter + " · " + datum + " um " + uhrzeit + " Uhr");
    zeitDomElement.dateTime = stand.gesetztAm;
    const handeltUeberFremdenKey = typeof stand.ueber === "object" && stand.ueber !== null;
    if (handeltUeberFremdenKey) {
      const zeitzeileDomElement = text("p", "fortschritt-neben", "");
      zeitzeileDomElement.append(zeitDomElement);
      const urheberDomElement = kanbanE.aufgabeurheber.baue("Gesetzt von", stand.von, stand.ueber);
      const fragment = document.createDocumentFragment();
      fragment.append(urheberDomElement, zeitzeileDomElement);
      return fragment;
    }

    const zeileDomElement = text("p", "fortschritt-neben", "Gesetzt von ");
    const personDomElement = text("bdi", "", stand.von.name + " (" + stand.von.kuerzel + ")");
    zeileDomElement.append(personDomElement, " · ", zeitDomElement);
    return zeileDomElement;
  }

  function baueAnfragefehler(zustand) {
    const bereich = text("div", "fortschritt-meldung");
    const meldung = text("p", "");
    meldung.setAttribute("role", "alert");
    meldung.tabIndex = -1;
    const erneut = knopf("Stand erneut laden", () => ladeErneut(zustand));
    erneut.hidden = true;
    bereich.append(meldung, erneut);
    return { bereich, meldung, erneut };
  }

  function baueEditor(zustand) {
    const formular = text("form", "fortschritt-form");
    formular.noValidate = true;
    formular.addEventListener("submit", ereignis => {
      ereignis.preventDefault();
      speichere(zustand);
    });
    const titel = text("h4", "");
    titel.id = "fortschritt-entwurf";
    formular.setAttribute("aria-labelledby", titel.id);
    const prozent = baueFeld("fortschritt-prozent", "Fortschritt (%)", "0 bis 100, ganzzahlig");
    prozent.eingabe.type = "number";
    prozent.eingabe.inputMode = "numeric";
    prozent.eingabe.min = "0";
    prozent.eingabe.max = "100";
    prozent.eingabe.step = "1";
    const kurzstatus = baueFeld("fortschritt-kurzstatus", "Kurzstatus", "");
    bindeKurzstatus(kurzstatus);
    const felderDomElement = text("div", "fortschritt-felder");
    felderDomElement.append(prozent.bereich, kurzstatus.bereich);
    const entfernen = knopf("Entfernen", () => sende(zustand, null));
    const abbrechen = knopf("Abbrechen", () => beendeBearbeitung(zustand));
    const speichern = text("button", "aufgabe-knopf beschr-haupt", "Speichern");
    speichern.type = "submit";
    const aktionenDomElement = text("div", "fortschritt-aktion");
    aktionenDomElement.append(entfernen, abbrechen, speichern);
    formular.append(titel, felderDomElement, aktionenDomElement);
    return { formular, titel, prozent, kurzstatus, entfernen, speichern };
  }

  function baueFeld(id, name, hilfetext) {
    const bereich = text("div", "fortschritt-feld");
    const labelDomElement = text("label", "", name);
    const eingabe = text("input", "");
    const hilfe = text("p", "fortschritt-neben", hilfetext);
    const fehler = text("p", "fortschritt-feldfehler");
    labelDomElement.htmlFor = id;
    eingabe.id = id;
    hilfe.id = id + "-hilfe";
    fehler.id = id + "-fehler";
    fehler.setAttribute("role", "alert");
    eingabe.setAttribute("aria-describedby", hilfe.id + " " + fehler.id);
    const feld = { bereich, eingabe, hilfe, fehler };
    eingabe.addEventListener("input", () => zeichneFeldfehler(feld, ""));
    bereich.append(labelDomElement, eingabe, hilfe, fehler);
    return feld;
  }

  function bindeKurzstatus(kurzstatus) {
    kurzstatus.eingabe.addEventListener("input", () => {
      kurzstatus.einfuegungAbgewiesen = false;
      zeichneZaehler(kurzstatus);
    });
    kurzstatus.eingabe.addEventListener("paste", ereignis => pruefeEinfuegung(kurzstatus, ereignis, ereignis.clipboardData));
    kurzstatus.eingabe.addEventListener("drop", ereignis => pruefeEinfuegung(kurzstatus, ereignis, ereignis.dataTransfer));
  }

  function pruefeEinfuegung(kurzstatus, ereignis, quelle) {
    const eingefuegt = quelle?.getData("text/plain") || "";
    if (kurzstatus.eingabe.readOnly || !zeilentrenner.test(eingefuegt)) return;

    // Ein Textfeld würde die Zeilenumbrüche vor der Einzeilerprüfung selbst entfernen.
    ereignis.preventDefault();
    kurzstatus.einfuegungAbgewiesen = true;
    zeichneFeldfehler(kurzstatus, einzeilerfehler);
  }

  function beginne(zustand) {
    const { editor, stand } = zustand;
    editor.prozent.eingabe.value = "";
    editor.kurzstatus.eingabe.value = "";
    editor.kurzstatus.einfuegungAbgewiesen = false;
    editor.titel.textContent = "Fortschritt setzen";
    if (stand) {
      if (stand.prozent !== null) editor.prozent.eingabe.value = stand.prozent;
      if (stand.kurzstatus !== null) editor.kurzstatus.eingabe.value = stand.kurzstatus;
      editor.titel.textContent = "Fortschritt bearbeiten";
    }

    zustand.beimOeffnenGesetzt = Boolean(stand);
    zustand.bearbeitet = true;
    zustand.statusDomElement.textContent = "";
    zeichneZaehler(editor.kurzstatus);
    zeichneBedienung(zustand);
    fokussiere(editor.prozent.eingabe);
  }

  function zeichneBedienung(zustand) {
    const { editor, stand } = zustand;
    const darfBearbeiten = zustand.darfBearbeiten;
    const istImEditor = zustand.bearbeitet && darfBearbeiten;
    zustand.oeffnen.hidden = !darfBearbeiten || istImEditor;
    let beschriftung = "Setzen";
    let name = "Fortschritt setzen";
    if (stand) {
      beschriftung = "Bearbeiten";
      name = "Fortschritt bearbeiten";
    }

    zustand.oeffnen.textContent = beschriftung;
    zustand.oeffnen.setAttribute("aria-label", name);
    editor.formular.hidden = !istImEditor;
    editor.entfernen.hidden = !zustand.beimOeffnenGesetzt;
  }

  function beendeBearbeitung(zustand) {
    const fokusWarImEditor = zustand.editor.formular.contains(document.activeElement);
    const fokusWarAmErneutLaden = zustand.fehler.erneut === document.activeElement;
    // Bei einer Pointeraktion kann Chromium den Fokus vom Eingabeteil auf den Dialog selbst zurücksetzen.
    const fokusIstVerloren = document.activeElement === document.body ||
      document.activeElement === zustand.editor.formular.closest("dialog");
    zustand.bearbeitet = false;
    zustand.unbestaetigt = false;
    zeichneFeldfehler(zustand.editor.prozent, "");
    zeichneFeldfehler(zustand.editor.kurzstatus, "");
    meldeAnfragefehler(zustand, "", false);
    zeichneLesestand(zustand);
    zeichneBedienung(zustand);
    if (fokusWarImEditor || fokusWarAmErneutLaden || fokusIstVerloren) {
      fokussiereLesestand(zustand);
    }
  }

  function pruefeEingabe(editor) {
    const prozentfeld = editor.prozent.eingabe;
    const zahl = prozentfeld.valueAsNumber;
    const istLeer = prozentfeld.value === "" && !prozentfeld.validity.badInput;
    const gueltigeZahl = Number.isInteger(zahl) && zahl >= 0 && zahl <= 100;
    if (!istLeer && !gueltigeZahl) {
      return { feld: editor.prozent, fehler: prozentfehler };
    }

    if (editor.kurzstatus.einfuegungAbgewiesen) {
      return { feld: editor.kurzstatus, fehler: einzeilerfehler };
    }

    const roh = editor.kurzstatus.eingabe.value;
    const nurLeerraum = /^\p{Zs}*$/u.test(roh);
    let kurzstatus = null;
    if (!nurLeerraum) {
      kurzstatus = kanbanE.fremdtext.pruefeEinzeiler(roh);
      if (kurzstatus === null) {
        return { feld: editor.kurzstatus, fehler: einzeilerfehler };
      }

      if (Array.from(kurzstatus).length > grenze) {
        return { feld: editor.kurzstatus, fehler: laengenfehler };
      }
    }

    if (istLeer && kurzstatus === null) {
      return { feld: editor.prozent, fehler: leerfehler };
    }

    return { meldung: { prozent: istLeer ? null : zahl, kurzstatus } };
  }

  function zeichneZaehler(kurzstatus) {
    const roh = kurzstatus.eingabe.value;
    const bereinigt = kanbanE.fremdtext.entferneFuellrand(roh.normalize("NFC"));
    kurzstatus.hilfe.textContent = Array.from(bereinigt).length + " / " + grenze + " Zeichen";
  }

  function zeichneFeldfehler(feld, meldung) {
    feld.fehler.textContent = meldung;
    if (meldung !== "") {
      feld.eingabe.setAttribute("aria-invalid", "true");
    } else {
      feld.eingabe.removeAttribute("aria-invalid");
    }
  }

  function speichere(zustand) {
    if (!kannSenden(zustand)) return;
    const { editor } = zustand;
    zeichneFeldfehler(editor.prozent, "");
    zeichneFeldfehler(editor.kurzstatus, "");
    const eingabe = pruefeEingabe(editor);
    if (eingabe.fehler) {
      zeichneFeldfehler(eingabe.feld, eingabe.fehler);
      fokussiere(eingabe.feld.eingabe);
      return;
    }

    sende(zustand, eingabe.meldung);
  }

  function kannSenden(zustand) {
    return offen === zustand && zustand.bearbeitet && zustand.darfBearbeiten && !zustand.sendet && !zustand.unbestaetigt;
  }

  async function sende(zustand, meldung) {
    if (!kannSenden(zustand)) return;
    const entfernen = meldung === null;
    const anfrage = baueAnfrage(entfernen, meldung);
    zustand.lesenWaehrendSenden = false;
    zustand.sendet = true;
    kanbanE.maskenbausteine.sperreBeimSenden(zustand.editor.formular, true, true);
    zustand.statusDomElement.textContent = entfernen ? "Fortschritt wird entfernt …" : "Fortschritt wird gespeichert …";
    const antwort = await kanbanE.seite.frage("/api/aufgaben/" + zustand.aufgabe + "/fortschritt", anfrage, 15000);
    kanbanE.maskenbausteine.sperreBeimSenden(zustand.editor.formular, false);
    if (offen !== zustand) return;
    zustand.sendet = false;
    zustand.statusDomElement.textContent = "";
    if (entfernen ? antwort.status === 204 : antwort.status === 200 && antwort.inhalt.fortschritt) {
      bestaetige(zustand, entfernen, antwort.inhalt.fortschritt);
    } else {
      await beiFehler(zustand, antwort);
    }
  }

  function baueAnfrage(entfernen, meldung) {
    if (entfernen) {
      return { method: "DELETE", headers: { Accept: "application/json" } };
    }

    return { method: "PUT", headers: { Accept: "application/json", "Content-Type": "application/json" }, body: JSON.stringify(meldung) };
  }

  function bestaetige(zustand, entfernen, stand) {
    const lesenWaehrendSenden = zustand.lesenWaehrendSenden;
    fenster.uebernimmFortschritt(zustand.aufgabe, entfernen ? null : stand);
    beendeBearbeitung(zustand);
    zustand.statusDomElement.textContent = entfernen ? "Fortschritt entfernt." : "Fortschritt gespeichert.";
    if (lesenWaehrendSenden) {
      fenster.beiFortschritt(zustand.aufgabe);
    }
  }

  async function beiFehler(zustand, antwort) {
    if (antwort.status === 404) {
      await fenster.liesNachNichtGefunden("Aufgabe nicht gefunden");
      return;
    }

    if (antwort.status === 403) {
      const fokusWarImEditor = zustand.editor.formular.contains(document.activeElement);
      zustand.darfBearbeiten = false;
      zeichneBedienung(zustand);
      meldeAnfragefehler(zustand, keinRecht, false);
      if (fokusWarImEditor || document.activeElement === document.body) fokussiere(zustand.fehler.meldung);
      await fenster.liesNachNichtGefunden("Aufgabe nicht gefunden");
      return;
    }

    const unklar = antwort.status === 0 || antwort.status === 408 || antwort.status >= 500 || antwort.status === 200;
    if (unklar) {
      await klaereUnbestaetigteSchreibung(zustand);
      return;
    }

    meldeEingabefehlerVomServer(zustand, antwort.inhalt.fehler);
    await fenster.beiFortschritt(zustand.aufgabe);
  }

  async function klaereUnbestaetigteSchreibung(zustand) {
    zustand.unbestaetigt = true;
    meldeAnfragefehler(zustand, unbestaetigt, false);
    zeichneLesestand(zustand);
    // Eine bereits laufende Lesung kann von vor dem unbestätigten Schreibversuch stammen.
    fenster.meldeEigenenStand();
    await fenster.beiFortschritt(zustand.aufgabe);
    if (offen !== zustand || !zustand.unbestaetigt) return;

    meldeAnfragefehler(zustand, unbestaetigt, true);
    if (zustand.editor.formular.contains(document.activeElement) || document.activeElement === document.body) {
      fokussiere(zustand.fehler.erneut);
    }
  }

  function meldeEingabefehlerVomServer(zustand, grund) {
    const { prozent, kurzstatus } = zustand.editor;
    const fehlerJeGrund = {
      "fortschritt.prozent-ungueltig": [prozent, prozentfehler],
      "fortschritt.kurzstatus-ungueltig": [kurzstatus, einzeilerfehler],
      "fortschritt.leer": [prozent, leerfehler],
      "anfrage.zu-gross": [kurzstatus, laengenfehler]
    };
    const fehler = Object.hasOwn(fehlerJeGrund, grund) ? fehlerJeGrund[grund] : null;
    if (fehler === null) {
      meldeAnfragefehler(zustand, einzeilerfehler, false);
      return;
    }

    zeichneFeldfehler(fehler[0], fehler[1]);
    fokussiere(fehler[0].eingabe);
  }

  function meldeAnfragefehler(zustand, meldung, darfNachlesen) {
    zustand.fehler.meldung.textContent = meldung;
    zustand.fehler.erneut.hidden = !darfNachlesen;
    zustand.fehler.bereich.classList.toggle("aufgabe-fehler", meldung !== "");
    zustand.editor.speichern.setAttribute("aria-disabled", String(zustand.unbestaetigt));
    zustand.editor.entfernen.setAttribute("aria-disabled", String(zustand.unbestaetigt));
  }

  async function ladeErneut(zustand) {
    if (zustand.liestErneut) return;
    zustand.liestErneut = true;
    await fenster.beiFortschritt(zustand.aufgabe);
    zustand.liestErneut = false;
  }

  function bestaetigeNachlesen(zustand) {
    const fokusWarAmErneutLaden = zustand.fehler.erneut === document.activeElement;
    zustand.unbestaetigt = false;
    meldeAnfragefehler(zustand, "", false);
    if (fokusWarAmErneutLaden && zustand.darfBearbeiten) fokussiere(zustand.editor.prozent.eingabe);
  }

  function beiFortschritt(aufgabe, istLesung = true) {
    const zustand = offen;
    if (zustand?.aufgabe !== aufgabe.id) return;
    zustand.lesenWaehrendSenden = zustand.sendet;
    zustand.stand = aufgabe.fortschritt;
    zustand.darfBearbeiten = aufgabe.darfBearbeiten;
    const fokusWarImEditor = zustand.editor.formular.contains(document.activeElement);
    if (istLesung && zustand.unbestaetigt) bestaetigeNachlesen(zustand);
    zeichneLesestand(zustand);
    zeichneBedienung(zustand);
    if (fokusWarImEditor && !zustand.darfBearbeiten) fokussiereLesestand(zustand);
  }

  function beiEsc() {
    if (!offen?.bearbeitet) return false;
    if (!offen.sendet) beendeBearbeitung(offen);
    return true;
  }

  function fokussiereLesestand(zustand) {
    const zielDomElement = zustand.oeffnen.hidden ? zustand.titelDomElement : zustand.oeffnen;
    fokussiere(zielDomElement);
  }

  function fokussiere(zielDomElement) {
    zielDomElement.focus({ preventScroll: true });
    zielDomElement.scrollIntoView({ block: "nearest", inline: "nearest" });
  }

  function text(tag, klasse, wortlaut = "") {
    const elementDomElement = document.createElement(tag);
    elementDomElement.className = klasse;
    elementDomElement.textContent = wortlaut;
    return elementDomElement;
  }

  function knopf(wortlaut, beimKlick) {
    const knopfDomElement = text("button", "aufgabe-knopf", wortlaut);
    knopfDomElement.type = "button";
    knopfDomElement.addEventListener("click", beimKlick);
    return knopfDomElement;
  }

  fenster.abschnitt({ name: "fortschritt", reihenfolge: 5, zeige, beiEsc, beiFortschritt, beiNeuemStand: aufgabe => beiFortschritt(aufgabe, false),
    vergiss: () => { offen = null; } });
}());
