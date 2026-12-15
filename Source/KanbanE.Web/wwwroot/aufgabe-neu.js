(function () {
  "use strict";

  // Fenster „Neue Aufgabe“ über dem Board: Titel tippen, Strg+Enter legt an, Umschalt+Strg+Enter lässt es für die nächste offen.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const tasten = kanbanE.tasten;
  const ORT = "aufgabe-neu";
  const FRIST_IN_MILLISEKUNDEN = 15000;
  const fensterDomElement = document.getElementById("aufgabe-neu");
  const formularDomElement = document.getElementById("aufgabe-neu-formular");
  const titelDomElement = document.getElementById("aufgabe-titel");
  const zustaendigeDomElement = document.getElementById("aufgabe-zustaendige");
  const anlegenDomElement = document.getElementById("aufgabe-anlegen");
  const naechsteDomElement = document.getElementById("aufgabe-naechste");
  const abbrechenDomElement = document.getElementById("aufgabe-abbrechen");
  const statusDomElement = document.getElementById("aufgabe-status");
  const meldungDomElement = document.getElementById("aufgabe-meldung");
  const vorschauDomElement = document.getElementById("aufgabe-vorschau");
  const klasseDomElement = document.getElementById("aufgabe-klasse");
  const labelsDomElement = document.getElementById("aufgabe-labels");
  const faelligDomElement = document.getElementById("aufgabe-faellig");
  const herkunftDomElement = document.getElementById("aufgabe-herkunft");
  const labelsWahl = kanbanE.aufgabeNeuChips.binde({
    eingabeDomElement: labelsDomElement,
    listeDomElement: document.getElementById("aufgabe-labels-liste"),
    entfernenText: wert => "Label " + wert + " entfernen",
    meldeGrenze: () => zeigeFeldfehler(labelsDomElement, "aufgabe-labels-fehler", "Höchstens 20 Labels sind möglich. Entferne mindestens ein Label."),
    loescheMeldung: () => loescheFeldfehler(labelsDomElement, "aufgabe-labels-fehler", "aufgabe-labels-liste aufgabe-labels-hilfe")
  });
  const herkunftWahl = kanbanE.aufgabeNeuChips.binde({
    eingabeDomElement: herkunftDomElement,
    listeDomElement: document.getElementById("aufgabe-herkunft-liste"),
    entfernenText: wert => "Herkunft " + wert + " entfernen",
    meldeGrenze: () => zeigeFeldfehler(herkunftDomElement, "aufgabe-herkunft-fehler", "Höchstens 20 Herkünfte sind möglich. Entferne mindestens eine Herkunft."),
    loescheMeldung: () => loescheFeldfehler(herkunftDomElement, "aufgabe-herkunft-fehler", "aufgabe-herkunft-liste aufgabe-herkunft-hilfe")
  });
  const zustaendigeStandardHilfe = document.getElementById("aufgabe-zustaendige-hilfe").textContent;
  // Die Vorschau: Tipp-Pause, eine Anfrage zugleich, nur die Antwort zum aktuellen Text. Sie liest nie ein Schlüsselwort, sie zeigt, was der Server deutet.
  const vorschau = kanbanE.aufgabeNeuVorschau.erzeugeSteuerung({
    frage: frageDieVorschau,
    zeige: zeigeDieVorschau
  });
  const personenAuswahl = kanbanE.personenAuswahl.binde({
    feldDomElement: zustaendigeDomElement,
    listeDomElement: document.getElementById("aufgabe-zustaendige-treffer"),
    statusDomElement: document.getElementById("aufgabe-zustaendige-suchstatus"),
    escHinweisDomElement: document.getElementById("aufgabe-zustaendige-esc"),
    beiAbmeldung: function () {
      schliesse();
      kanbanE.anmeldung.zeigeAnmeldeseite();
    },
    beiWahl: markiereZustaendigeBeruehrt
  });
  let anlegeort = null;
  let ausloeser = null;
  let zuletztAngelegtIn = null;
  let laeuft = false;
  let letzterWunschIstOffenLassen = false;
  let kuerzelDerAnlegenden = null;
  let laufendeWerFrage = null;
  let sitzungsgeneration = 0;

  function darfAufgabeAnlegen(board) {
    return board !== null && board.recht !== "eingeladen";
  }

  function oeffne(spalteId) {
    const board = kanbanE.boardsicht.aktuellesBoard();
    const darfAnlegen = darfAufgabeAnlegen(board);
    if (!darfAnlegen || fensterDomElement.open) {
      return;
    }

    anlegeort = bestimmeAnlegeort(board, spalteId);
    ausloeser = { element: document.activeElement, spalteId: spalteId };
    zuletztAngelegtIn = null;
    document.getElementById("aufgabe-neu-ort").textContent = board.titel + " · " + anlegeort.spaltenname;
    titelDomElement.value = "";
    zustaendigeDomElement.value = "";
    personenAuswahl.setzeZurueck();
    leereFelder(board);
    leereAusgang();
    belegeZustaendigeVor();
    fensterDomElement.showModal();
    tasten.oeffneFenster(ORT);
    titelDomElement.focus();
  }

  function bestimmeAnlegeort(board, spalteId) {
    const gewaehlte = board.spalten.find(function (spalte) {
      return spalte.id === spalteId;
    });
    if (gewaehlte === undefined) {
      return { slug: board.slug, titel: board.titel, spalteId: null, spaltenname: board.spalten[0].name, ersteSpalteId: board.spalten[0].id };
    }

    return { slug: board.slug, titel: board.titel, spalteId: gewaehlte.id, spaltenname: gewaehlte.name, ersteSpalteId: gewaehlte.id };
  }

  // Das Kürzel der Anlegenden (F19, nicht der Anmeldename): bekannt, sobald /api/wer es einmal nannte; sonst null.
  // Eine gescheiterte Frage bleibt nicht hängen, die nächste Anlage stellt sie neu.
  function frageNachDemKuerzel() {
    if (kuerzelDerAnlegenden !== null) {
      return Promise.resolve(kuerzelDerAnlegenden);
    }

    if (laufendeWerFrage === null) {
      const generation = sitzungsgeneration;
      laufendeWerFrage = seite.frage("/api/wer", undefined, FRIST_IN_MILLISEKUNDEN).then(function (antwort) {
        const hatKuerzel = antwort.status === 200 && typeof antwort.inhalt.kuerzel === "string" && antwort.inhalt.kuerzel !== "";
        if (generation !== sitzungsgeneration) {
          return null;
        }

        laufendeWerFrage = null;
        if (!hatKuerzel) {
          return null;
        }

        kuerzelDerAnlegenden = antwort.inhalt.kuerzel;
        return kuerzelDerAnlegenden;
      });
    }

    return laufendeWerFrage;
  }

  function belegeZustaendigeVor() {
    frageNachDemKuerzel().then(function (kuerzel) {
      const istUnberuehrt = zustaendigeDomElement.value === "" && zustaendigeDomElement.dataset.beruehrt !== "ja";
      if (kuerzel !== null && istUnberuehrt) {
        zustaendigeDomElement.value = kuerzel;
      }
    });
    delete zustaendigeDomElement.dataset.beruehrt;
  }

  function vergiss() {
    sitzungsgeneration += 1;
    kuerzelDerAnlegenden = null;
    laufendeWerFrage = null;
    schliesse();
  }

  // Ohne eigene Eingabe gilt die Vorbelegung: fehlt sie, geht nie still „niemand“ hinaus (null). Wer das Feld selbst anfasst, entscheidet selbst.
  async function bestimmeZustaendige() {
    const hatEigeneEingabe = zustaendigeDomElement.value !== "" || zustaendigeDomElement.dataset.beruehrt === "ja";
    if (!hatEigeneEingabe) {
      const kuerzel = await frageNachDemKuerzel();
      if (kuerzel === null) {
        return null;
      }

      zustaendigeDomElement.value = kuerzel;
    }

    return zerlegeKuerzel(zustaendigeDomElement.value);
  }

  async function sende(offenLassen) {
    if (laeuft || !fensterDomElement.open) {
      return;
    }

    if (!sindDieFelderSendbar()) {
      return;
    }

    laeuft = true;
    letzterWunschIstOffenLassen = offenLassen;
    zeigeSenden(true);
    const zustaendige = await bestimmeZustaendige();
    if (zustaendige === null) {
      laeuft = false;
      zeigeSenden(false);
      zeigeFeldfehler(zustaendigeDomElement, "aufgabe-zustaendige-fehler", "Dein Kürzel konnte nicht geladen werden. Wähle „Anlegen“, um es erneut zu versuchen, oder trage die Kürzel der Zuständigen selbst ein.");
      return;
    }

    const titel = titelDomElement.value;
    const anfrage = { titel: titel, board: anlegeort.slug, zustaendige: zustaendige, schnelleingabe: true };
    if (anlegeort.spalteId !== null) {
      anfrage.spalte = anlegeort.spalteId;
    }

    ergaenzeFelder(anfrage);

    const antwort = await seite.frage("/api/aufgaben", {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify(anfrage)
    }, FRIST_IN_MILLISEKUNDEN);
    laeuft = false;
    zeigeSenden(false);
    zeigeAusgang(antwort, offenLassen);
  }

  // Was im Fenster sichtbar steht, geht vollständig hinaus oder gar nicht: ein ungültiges Datum und ein Wert ohne Platz in der Liste halten das Senden an ihrem Feld auf (der Fokus liegt auf dem ersten).
  function sindDieFelderSendbar() {
    loescheFeldfehler(faelligDomElement, "aufgabe-faellig-fehler", "aufgabe-faellig-hilfe");
    const hatUngueltigesDatum = faelligDomElement.validity.badInput;
    if (hatUngueltigesDatum) {
      zeigeFeldfehler(faelligDomElement, "aufgabe-faellig-fehler", "Gib ein gültiges Datum ein.");
    }

    return !hatUngueltigesDatum && herkunftWahl.passtDerOffeneWert() && labelsWahl.passtDerOffeneWert();
  }

  // Die Klassen des Boards als Auswahl; die Felder und die Vorschau beginnen leer.
  function leereFelder(board) {
    vorschau.stoppe();
    klasseDomElement.replaceChildren(neueOption("", "Keine Klasse"));
    (board.klassen || []).forEach(function (klasse) {
      klasseDomElement.append(neueOption(klasse.schluessel, klasse.bezeichnung + " (" + klasse.schluessel + ")"));
    });
    klasseDomElement.value = "";
    faelligDomElement.value = "";
    labelsWahl.leere();
    herkunftWahl.leere();
    zeigeHilfen(null);
  }

  function neueOption(wert, text) {
    const option = document.createElement("option");
    option.value = wert;
    option.textContent = text;
    return option;
  }

  // Die gewählten Felder gehören zur Anfrage; erkannte Wörter ersetzen auf dem Server Klasse, Fälligkeit und Zuständige, Labels und Herkünfte ergänzen sich.
  function ergaenzeFelder(anfrage) {
    if (klasseDomElement.value !== "") {
      anfrage.klasse = klasseDomElement.value;
    }

    const labels = labelsWahl.alle();
    if (labels.length > 0) {
      anfrage.labels = labels;
    }

    if (faelligDomElement.value !== "") {
      anfrage.faellig = faelligDomElement.value;
    }

    const herkuenfte = herkunftWahl.alle();
    if (herkuenfte.length > 0) {
      anfrage.herkunft = herkuenfte;
    }
  }

  // Die Vorschau fragt mit demselben Text wie die Anlage; die Antwort 401 beendet die Sitzung wie überall.
  async function frageDieVorschau(text) {
    const board = anlegeort;
    if (board === null) {
      return { status: 0, inhalt: null };
    }

    const antwort = await seite.frage("/api/aufgaben/schnelleingabe", {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ text: text, board: board.slug })
    }, kanbanE.aufgabeNeuVorschau.FRIST_IN_MILLISEKUNDEN);
    if (antwort.status === 401 && fensterDomElement.open) {
      schliesse();
      kanbanE.anmeldung.zeigeAnmeldeseite();
    }

    return antwort;
  }

  function zeigeDieVorschau(zustand) {
    kanbanE.aufgabeNeuVorschau.zeichne(vorschauDomElement, zustand, document);
    zeigeHilfen(zustand !== null && zustand.art === "bild" ? zustand.bild : null);
  }

  // Erkannte Zuständige, Klasse und Fälligkeit ersetzen beim Anlegen die Feldwahl; das Feld bleibt unverändert, ein Satz am Feld erklärt den Vorrang.
  function zeigeHilfen(bild) {
    const zustaendigeHilfe = document.getElementById("aufgabe-zustaendige-hilfe");
    const klasseHilfe = document.getElementById("aufgabe-klasse-hilfe");
    const faelligHilfe = document.getElementById("aufgabe-faellig-hilfe");
    zustaendigeHilfe.textContent = zustaendigeStandardHilfe;
    klasseHilfe.hidden = true;
    faelligHilfe.hidden = true;
    const hatBild = bild !== null && Array.isArray(bild.fehler) && bild.fehler.length === 0;
    if (!hatBild) {
      return;
    }

    if (bild.zustaendige.length > 0) {
      const neue = bild.zustaendige.map(person => "@" + person.kuerzel).join(", ");
      const alte = zustaendigeDomElement.value.trim();
      zustaendigeHilfe.textContent = alte === "" ? "Beim Anlegen gilt " + neue + "." : "Beim Anlegen gilt " + neue + " statt " + alte + ".";
    }

    if (bild.klasse) {
      klasseHilfe.textContent = "Aus dem Titel: " + bild.klasse.bezeichnung + " (" + bild.klasse.schluessel + ").";
      klasseHilfe.hidden = false;
    }

    if (typeof bild.faellig === "string") {
      faelligHilfe.textContent = "Aus dem Titel: " + bild.faellig.slice(8) + "." + bild.faellig.slice(5, 7) + "." + bild.faellig.slice(0, 4) + ".";
      faelligHilfe.hidden = false;
    }
  }

  // Die 400-Codes der neuen Felder: am betroffenen Feld, wenn dort etwas gewählt ist, sonst am Titel (der Wert kam aus dem Titel).
  function zeigeFeldfehlerDerSchnelleingabe(code) {
    const hatLabels = labelsWahl.alle().length > 0;
    const hatHerkunft = herkunftWahl.alle().length > 0;
    const faelle = {
      "klasse.unbekannt": [klasseDomElement, "aufgabe-klasse-fehler", "Diese Klasse ist nicht mehr wählbar. Wähle eine andere Klasse."],
      "faellig.ungueltig": [faelligDomElement, "aufgabe-faellig-fehler", "Gib ein gültiges Datum ein."],
      "labels.ungueltig": hatLabels
        ? [labelsDomElement, "aufgabe-labels-fehler", "Höchstens 20 Labels mit je 1 bis 50 Zeichen sind möglich. Entferne oder kürze ein Label."]
        : [titelDomElement, "aufgabe-titel-fehler", "Höchstens 20 Labels sind möglich. Entferne mindestens ein Label."],
      "herkunft.ungueltig": hatHerkunft
        ? [herkunftDomElement, "aufgabe-herkunft-fehler", "Die Herkunft braucht eine Anwendung und einen Verweis von 1 bis 100 Zeichen ohne Leerzeichen, zum Beispiel kd:I0007."]
        : [titelDomElement, "aufgabe-titel-fehler", "Der Verweis einer Herkunft braucht 1 bis 100 Zeichen ohne Leerzeichen."],
      "herkunft.anwendung-unbekannt": hatHerkunft
        ? [herkunftDomElement, "aufgabe-herkunft-fehler", "Die Anwendung ist nicht bekannt. Prüfe das Kürzel vor dem Doppelpunkt."]
        : [titelDomElement, "aufgabe-titel-fehler", "Die Anwendung der Herkunft ist nicht bekannt."],
      "herkunft.zu-viele": [titelDomElement, "aufgabe-titel-fehler", "Höchstens 20 Herkünfte sind möglich. Entferne mindestens eine Herkunft."],
      "schnelleingabe.zu-lang": [titelDomElement, "aufgabe-titel-fehler", "Die Eingabe ist zu lang. Höchstens 2000 Zeichen."]
    };
    const fall = faelle[code];
    if (fall === undefined) {
      return false;
    }

    zeigeFeldfehler(fall[0], fall[1], fall[2]);
    return true;
  }

  function zerlegeKuerzel(text) {
    return text.split(",").map(function (kuerzel) {
      return kuerzel.trim();
    }).filter(function (kuerzel) {
      return kuerzel !== "";
    });
  }

  function zeigeAusgang(antwort, offenLassen) {
    if (antwort.status === 201) {
      zeigeAngelegt(antwort.inhalt, offenLassen);
      return;
    }

    if (antwort.status === 401) {
      schliesse();
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const fehler = antwort.inhalt.fehler;
    if (antwort.status === 400 && fehler === "titel.ungueltig") {
      zeigeFeldfehler(titelDomElement, "aufgabe-titel-fehler", "Der Titel braucht 1 bis 200 Zeichen.");
      return;
    }

    if (antwort.status === 400 && zeigeFeldfehlerDerSchnelleingabe(fehler)) {
      return;
    }

    if (antwort.status === 400 && fehler === "zustaendige.unbekannt") {
      zeigeFeldfehler(zustaendigeDomElement, "aufgabe-zustaendige-fehler", "Mindestens ein Kürzel ist unbekannt.");
      return;
    }

    if (antwort.status === 400 && fehler === "zustaendige.stillgelegt") {
      zeigeFeldfehler(zustaendigeDomElement, "aufgabe-zustaendige-fehler", stillgelegteMeldung(antwort.inhalt.kuerzel));
      return;
    }

    if (antwort.status === 400 && fehler === "zustaendige.ungueltig") {
      zeigeFeldfehler(zustaendigeDomElement, "aufgabe-zustaendige-fehler", "Höchstens 20 Kürzel.");
      return;
    }

    if (antwort.status === 0) {
      zeigeMeldung("Die Aufgabe konnte nicht bestätigt werden.", "Sie kann trotzdem angelegt worden sein.", meldungDomElement);
      return;
    }

    zeigeMeldung("Die Aufgabe konnte nicht angelegt werden.", "", document.getElementById("aufgabe-erneut"));
  }

  function zeigeAngelegt(aufgabe, offenLassen) {
    zuletztAngelegtIn = spalteDerAntwort(aufgabe);
    const gelesen = kanbanE.boardsicht.aktualisiereSpalte(zuletztAngelegtIn, true);
    if (!offenLassen) {
      schliesse();
      return;
    }

    titelDomElement.value = "";
    leereFelder(kanbanE.boardsicht.aktuellesBoard());
    leereAusgang();
    const status = nummerFuerDieKarte(aufgabe) + " „" + aufgabe.titel + "“ angelegt. Das Fenster ist offen für die nächste.";
    statusDomElement.textContent = status;
    statusDomElement.hidden = false;
    titelDomElement.focus();
    // Das Board hinter dem Fenster ist für den Menschen nicht erreichbar: scheitert das Nachlesen, sagt es das Fenster selbst.
    gelesen.then(function (istGelesen) {
      const steht = fensterDomElement.open && statusDomElement.textContent === status;
      if (!istGelesen && steht) {
        statusDomElement.textContent = status + " Die Spalte konnte nicht neu geladen werden. Nach dem Schließen kannst du die Spalte neu laden.";
      }
    });
  }

  function spalteDerAntwort(aufgabe) {
    if (aufgabe.spalte !== null && typeof aufgabe.spalte === "object") {
      return aufgabe.spalte.id;
    }

    return anlegeort.ersteSpalteId;
  }

  function nummerFuerDieKarte(aufgabe) {
    return kanbanE.boardsicht.nummerAlsText(aufgabe.nummer, anlegeort.slug);
  }

  // Die Kürzel kommen aus der Antwort und stehen nur als Text, in Festbreite; Einzahl und Mehrzahl nach R00054 (PO #134).
  function stillgelegteMeldung(kuerzel) {
    let liste = [];
    if (Array.isArray(kuerzel)) {
      liste = kuerzel.filter(function (eintrag) {
        return typeof eintrag === "string" && eintrag !== "";
      });
    }

    if (liste.length === 0) {
      return "Mindestens eine Person ist stillgelegt und kann nicht zuständig werden. Entferne ihr Kürzel oder wähle eine andere Person.";
    }

    const knoten = [];
    liste.forEach(function (eintrag, stelle) {
      if (stelle > 0) {
        knoten.push(", ");
      }

      const kuerzelDomElement = document.createElement("bdi");
      kuerzelDomElement.className = "mono";
      kuerzelDomElement.textContent = eintrag;
      knoten.push(kuerzelDomElement);
    });
    if (liste.length === 1) {
      knoten.push(" ist stillgelegt und kann nicht zuständig werden. Entferne das Kürzel oder wähle eine andere Person.");
    } else {
      knoten.push(" sind stillgelegt und können nicht zuständig werden. Entferne die Kürzel oder wähle andere Personen.");
    }

    return knoten;
  }

  // Der Text ist eine Zeichenkette oder eine Liste aus Text und Elementen (nie HTML).
  function zeigeFeldfehler(feldDomElement, fehlerId, text) {
    const fehlerDomElement = document.getElementById(fehlerId);
    fehlerDomElement.replaceChildren(...[].concat(text));
    fehlerDomElement.hidden = false;
    feldDomElement.setAttribute("aria-invalid", "true");
    feldDomElement.setAttribute("aria-describedby", fehlerId);
    feldDomElement.focus();
  }

  // Nimmt die Meldung eines Feldes zurück, sobald sein Wert sich ändert.
  function loescheFeldfehler(feldDomElement, fehlerId, beschreibtVon) {
    document.getElementById(fehlerId).hidden = true;
    feldDomElement.removeAttribute("aria-invalid");
    feldDomElement.setAttribute("aria-describedby", beschreibtVon);
  }

  function zeigeMeldung(titel, text, fokusDomElement) {
    document.getElementById("aufgabe-meldung-titel").textContent = titel;
    document.getElementById("aufgabe-meldung-text").textContent = text;
    meldungDomElement.hidden = false;
    fokusDomElement.focus();
  }

  // Beim erneuten Senden bleibt die Meldung stehen, solange sie den Fokus trägt („Erneut versuchen“); sonst fiele der Fokus auf BODY.
  function leereAusgang() {
    statusDomElement.textContent = "";
    statusDomElement.hidden = true;
    const meldungBleibtFuerDenFokus = laeuft && meldungDomElement.contains(document.activeElement);
    if (!meldungBleibtFuerDenFokus) {
      meldungDomElement.hidden = true;
    }
    [["aufgabe-titel-fehler", titelDomElement, "aufgabe-titel-hilfe aufgabe-vorschau"], ["aufgabe-zustaendige-fehler", zustaendigeDomElement, "aufgabe-zustaendige-hilfe"],
      ["aufgabe-klasse-fehler", klasseDomElement, "aufgabe-klasse-hilfe"], ["aufgabe-labels-fehler", labelsDomElement, "aufgabe-labels-liste aufgabe-labels-hilfe"],
      ["aufgabe-faellig-fehler", faelligDomElement, "aufgabe-faellig-hilfe"], ["aufgabe-herkunft-fehler", herkunftDomElement, "aufgabe-herkunft-liste aufgabe-herkunft-hilfe"]].forEach(function (paar) {
      document.getElementById(paar[0]).hidden = true;
      paar[1].removeAttribute("aria-invalid");
      paar[1].setAttribute("aria-describedby", paar[2]);
    });
  }

  function zeigeSenden(sendet) {
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, sendet);
    if (sendet) {
      personenAuswahl.setzeZurueck();
      leereAusgang();
      anlegenDomElement.textContent = "Wird angelegt …";
      statusDomElement.textContent = "Aufgabe wird angelegt …";
      statusDomElement.hidden = false;
      return;
    }

    anlegenDomElement.textContent = "Anlegen";
    statusDomElement.textContent = "";
    statusDomElement.hidden = true;
    // Die Antwort zeigt gleich ihren eigenen Ausgang mit eigenem Fokusziel; die gehaltene Meldung des Vorversuchs weicht ihm.
    meldungDomElement.hidden = true;
  }

  // Nach dem Neuzeichnen kennt der Browser nur noch den alten, abgehängten Auslöser.
  function gibDenFokusZurueck() {
    const aktiv = document.activeElement;
    const istFokusFrei = aktiv === null || aktiv === document.body || fensterDomElement.contains(aktiv);
    const stehtAmAusloeser = aktiv === ausloeser?.element;
    if ((istFokusFrei || stehtAmAusloeser) && kanbanE.boardsicht.fokussiereZugeklappteSpalte(zuletztAngelegtIn)) return;

    const verwaist = ausloeser !== null && ausloeser.spalteId !== null && !ausloeser.element.isConnected;
    if (verwaist && istFokusFrei) {
      kanbanE.boardsicht.fokussiereAnlegeausloeser(ausloeser.spalteId, ausloeser.element);
    }
  }

  function schliesse() {
    vorschau.stoppe();
    personenAuswahl.setzeZurueck();
    if (fensterDomElement.open) {
      tasten.schliesseFenster(ORT);
      fensterDomElement.close();
    }
  }

  function bindeFenster() {
    fensterDomElement.addEventListener("cancel", function (ereignis) {
      if (laeuft || personenAuswahl.istOffen()) {
        ereignis.preventDefault();
      } else {
        tasten.schliesseFenster(ORT);
      }
      personenAuswahl.setzeZurueck();
    });
    // Das close-Ereignis kommt als eigene Aufgabe nach close(): wurde das Fenster inzwischen wieder geöffnet, gehört das Register dem neuen Öffnen.
    fensterDomElement.addEventListener("close", function () {
      if (fensterDomElement.open) {
        return;
      }

      personenAuswahl.setzeZurueck();
      tasten.schliesseFenster(ORT);
      gibDenFokusZurueck();
    });
    formularDomElement.addEventListener("submit", function (ereignis) {
      ereignis.preventDefault();
      sende(false);
    });
    naechsteDomElement.addEventListener("click", function () {
      sende(true);
    });
    abbrechenDomElement.addEventListener("click", schliesse);
    document.getElementById("aufgabe-erneut").addEventListener("click", function () {
      sende(letzterWunschIstOffenLassen);
    });
    zustaendigeDomElement.addEventListener("input", markiereZustaendigeBeruehrt);
    faelligDomElement.addEventListener("input", function () {
      loescheFeldfehler(faelligDomElement, "aufgabe-faellig-fehler", "aufgabe-faellig-hilfe");
    });
    titelDomElement.addEventListener("input", titelGeaendert);
    titelDomElement.addEventListener("keydown", titelTaste);
  }

  // Der Titel ist eine logische Zeile: Zeilenumbrüche aus dem Einfügen werden Leerzeichen; die Vorschau folgt nach der Tipp-Pause.
  function titelGeaendert() {
    const ohneUmbruch = titelDomElement.value.replace(/\r?\n/g, " ");
    if (ohneUmbruch !== titelDomElement.value) {
      titelDomElement.value = ohneUmbruch;
    }

    vorschau.aenderung(titelDomElement.value);
  }

  // Enter allein sendet wie im einzeiligen Feld vorher (ohne Zeilenumbruch); Strg+Enter geht den Weg der Tastenregistrierung.
  function titelTaste(ereignis) {
    const istReinesEnter = ereignis.key === "Enter" && !ereignis.ctrlKey && !ereignis.metaKey && !ereignis.shiftKey && !ereignis.altKey;
    if (istReinesEnter) {
      ereignis.preventDefault();
      formularDomElement.requestSubmit();
    }
  }

  function markiereZustaendigeBeruehrt() {
    zustaendigeDomElement.dataset.beruehrt = "ja";
  }

  function registriereTasten() {
    tasten.registriere({ ort: "board", kombination: "n", text: "Neue Aufgabe",
      angeboten: () => darfAufgabeAnlegen(kanbanE.boardsicht.aktuellesBoard()), aktion: function () { oeffne(null); } });
    tasten.registriere({ ort: ORT, kombination: "Strg+Enter", text: "Anlegen", aktion: function () { sende(false); } });
    tasten.registriere({ ort: ORT, kombination: "Umschalt+Strg+Enter", text: "Anlegen und nächste", aktion: function () { sende(true); } });
  }

  bindeFenster();
  registriereTasten();
  kanbanE.aufgabeNeu = { oeffne: oeffne, vergiss: vergiss };
}());
