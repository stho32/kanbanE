(function () {
  "use strict";

  // Einrichten · Spalten (I0075, R00117 F0081, Artboard D0008 #spalten): die Liste der Spalten mit Position, Kartenzahl und Abschlussspalte; Anlegen,
  // Umbenennen, Ordnen (Pfeile, Alt+↑/↓) und Entfernen (Rückfrage). Namen stehen nur als Text im DOM. Die Seite kennt keine eigene Obergrenze:
  // sie zeigt die Abweisung des Servers. Jede Antwort und jeder Weckruf „spalte.*“ liest den Stand nach, die jüngste Lesung gewinnt.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const boardTitel = kanbanE.boardTitel;
  const routenmuster = /^#\/board\/([^/]+)\/spalten$/;
  const element = id => document.getElementById("spalten-" + id);
  const ueberschriftDomElement = element("ueberschrift");
  const listeDomElement = element("liste");
  const formularDomElement = element("formular");
  const nameDomElement = element("name");
  const stelleDomElement = element("stelle");
  const dialogDomElement = element("entfernen-dialog");
  const ordnungDomElement = element("ordnung");
  const zahlformat = new Intl.NumberFormat("de-DE");

  const TEXTE = {
    laedt: "Spalten werden geladen …",
    anlegen: "Spalte wird angelegt …",
    benennen: "Spaltenname wird gespeichert …",
    einstellen: "Die Einstellungen werden gespeichert …",
    ordnen: "Spalte wird geordnet …",
    entfernen: "Spalte wird entfernt …",
    live: "Spalten geändert. Liste wird aktualisiert …",
    keinRecht: "Du darfst die Spalten dieses Boards nicht einrichten.",
    boardWeg: "Das Board ist nicht verfügbar.",
    spalteWeg: "Spalte nicht gefunden. Die Liste wurde aktualisiert.",
    allgemein: "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut.",
    unbestaetigt: "Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem erfolgt sein; die Liste wird neu gelesen.",
    nameLeer: "Gib einen Namen ein.",
    nameZuLang: "Der Name darf höchstens 100 Zeichen haben.",
    nameUngueltig: "Gib den Namen ohne Zeilenumbrüche und Steuerzeichen ein.",
    stelle: "Wähle die Stelle erneut.",
    vergeben: "Dieser Name ist bereits vergeben. Wähle einen anderen Namen.",
    zuViele: "Das Board hat bereits 50 aktive Spalten. Entferne eine leere Spalte, bevor du eine weitere anlegst.",
    letzte: "Mindestens eine Spalte muss bleiben.",
    inVerwendung: "Eine Board-Einstellung verwendet diese Spalte."
  };
  const NAMENSFEHLER = {
    "spalte.name-leer": TEXTE.nameLeer,
    "spalte.name-zu-lang": TEXTE.nameZuLang,
    "spalte.name-ungueltig": TEXTE.nameUngueltig,
    "anfrage.ungueltig": TEXTE.nameLeer
  };
  let ansicht = null;

  function istRoute() {
    return routenmuster.test(window.location.hash);
  }

  function liesSlug(roh) {
    try {
      return decodeURIComponent(roh);
    } catch (fehler) {
      return "";
    }
  }

  function gilt(kontext) {
    return ansicht === kontext && istRoute() && kontext.hash === window.location.hash;
  }

  function zeige() {
    const treffer = routenmuster.exec(window.location.hash);
    if (!treffer) return;

    verwirf();
    ansicht = { slug: liesSlug(treffer[1]), hash: window.location.hash, spalten: null, sendet: null, lesung: 0, formular: null, ordnung: null,
      zeilenmeldung: null, schliesseStrom: null, mussNachlesen: false, entwuerfe: {}, versuche: {}, einstellfehler: {}, fremdhinweis: null };
    seite.zeigeNur(["spalten"]);
    seite.setzeZustand("angemeldet");
    seite.setzeTitel("Spalten");
    kanbanE.boardAnlegen.nenneKeinBoard();
    document.getElementById("spalten").hidden = false;
    ueberschriftDomElement.textContent = "Spalten";
    ueberschriftDomElement.focus();
    lade(ansicht);
  }

  function verwirf() {
    // Der Verweis „Zum Board“ trägt den Slug; beim Sitzungsende verliert er ihn (jede Anzeige setzt ihn neu).
    element("zum-board").removeAttribute("href");
    ansicht?.schliesseStrom?.();
    ansicht = null;
    document.getElementById("spalten").hidden = true;
    element("navigation").hidden = true;
    element("inhalt").hidden = true;
    element("sperre").hidden = true;
    element("zum-board").hidden = true;
    kanbanE.spaltenEinstellungen.loese(listeDomElement);
    listeDomElement.replaceChildren();
    schliesseFormular();
    schliesseOrdnung();
    if (dialogDomElement.open) dialogDomElement.close();
    setzeStatus("");
    element("fehler").textContent = "";
    element("ansage").textContent = "";
  }

  async function lade(kontext) {
    setzeStatus(TEXTE.laedt);
    const antwort = await boardTitel.lies(kontext.slug);
    if (!gilt(kontext)) return;

    setzeStatus("");
    if (!pruefeBoardstand(kontext, antwort)) return;

    kontext.titel = antwort.inhalt.titel;
    boardTitel.zeigeEinrichtenNavigation(element("navigation"), kontext.slug, "spalten");
    kanbanE.boardAnlegen.nenneBoard(kontext.slug, antwort.inhalt.titel, "administrator");
    seite.setzeTitel("Spalten – " + antwort.inhalt.titel);
    uebernimmSpalten(kontext, antwort.inhalt.spalten, null);
    element("inhalt").hidden = false;
    setzeRueckwegZumBoard(kontext, true);
    abonniere(kontext);
  }

  function pruefeBoardstand(kontext, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return false;
    }

    if (antwort.status === 404) {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return false;
    }

    const istStand = boardTitel.istBoardstand(antwort, kontext.slug) && Array.isArray(antwort.inhalt.spalten);
    if (!istStand) {
      zeigeSperre(kontext, "Spalten", "Die Spalten konnten nicht geladen werden.", false, true);
      return false;
    }

    if (antwort.inhalt.recht !== "administrator") {
      zeigeSperre(kontext, "Kein Recht", TEXTE.keinRecht, true);
      return false;
    }

    return true;
  }

  function zeigeSperre(kontext, titel, text, mitRueckwegZumBoard, mitNeuladen = false) {
    kontext.schliesseStrom?.();
    kontext.schliesseStrom = null;
    element("inhalt").hidden = true;
    element("navigation").hidden = true;
    // Die Meldung ersetzt die Einrichtung: weder Zeilen noch Entwürfe bleiben im verborgenen DOM zurück.
    kanbanE.spaltenEinstellungen.loese(listeDomElement);
    listeDomElement.replaceChildren();
    schliesseFormular();
    schliesseOrdnung();
    if (dialogDomElement.open) dialogDomElement.close();
    ueberschriftDomElement.textContent = titel;
    element("sperrtext").textContent = text;
    setzeRueckwegZumBoard(kontext, mitRueckwegZumBoard);
    element("zur-startseite").hidden = mitRueckwegZumBoard || mitNeuladen;
    element("neuladen").hidden = !mitNeuladen;
    element("sperre").hidden = false;
    if (mitRueckwegZumBoard) {
      kanbanE.boardAnlegen.nenneBoard(kontext.slug, kontext.titel || kontext.slug, "");
    } else {
      kanbanE.boardAnlegen.nenneKeinBoard();
    }

    ueberschriftDomElement.focus();
  }

  function setzeRueckwegZumBoard(kontext, sichtbar) {
    element("sperre").after(element("zum-board"));
    element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);
    element("zum-board").hidden = !sichtbar;
  }

  function abonniere(kontext) {
    const leseNach = () => liesNach(kontext, { live: true });
    kontext.schliesseStrom = kanbanE.strom.oeffne(kontext.slug, leseNach, () => {}, {
      beiSpalten: leseNach, beiTitel: leseNach, beiRechten: leseNach, beiZugriffsende: leseNach
    });
  }

  // Die jüngste Lesung gewinnt; eine ältere Antwort, die später eintrifft, wird verworfen.
  async function liesNach(kontext, optionen = {}) {
    if (!gilt(kontext)) return;

    kontext.lesung += 1;
    const kennung = kontext.lesung;
    // Die Meldung zum Nachladen steht in der Statusregion, die eigene Ansage („<Name> an Stelle n von m“) in der Ansageregion: keine überschreibt die andere.
    if (optionen.live && kontext.spalten !== null && !kontext.sendet) setzeStatus(TEXTE.live);
    const antwort = await boardTitel.lies(kontext.slug);
    if (!gilt(kontext) || kennung !== kontext.lesung) return;

    if (element("status").textContent === TEXTE.live) setzeStatus("");
    if (antwort.status === 401 || antwort.status === 404 || (antwort.status === 200 && antwort.inhalt.recht !== "administrator")) {
      pruefeBoardstand(kontext, antwort);
      return;
    }

    if (!boardTitel.istBoardstand(antwort, kontext.slug) || !Array.isArray(antwort.inhalt.spalten)) return;

    // Eine fremde Änderung der Einstellungen (Weckruf, nicht die eigene Antwort) wird mit offenem Entwurf einmal genannt; eigene Änderungen zeigen keinen Hinweis (die Antwort hat den Stand
    // schon übernommen, oder die Anfrage läuft noch).
    const fremd = optionen.live && !kontext.sendet ? kanbanE.spaltenEinstellungen.beschreibeFremdeAenderung(kontext.spalten ?? [], leseSpalten(antwort.inhalt.spalten)) : null;
    uebernimmSpalten(kontext, antwort.inhalt.spalten, optionen.fokus);
    // Mehrere Weckrufe führen zu mehreren Lesungen; der Hinweis bleibt, bis der Entwurf weg ist oder die nächste eigene Handlung beginnt.
    if (fremd !== null) kontext.fremdhinweis = fremd + " Dein Entwurf bleibt erhalten.";
    if (kontext.fremdhinweis && hatEinstellungsentwurf(kontext)) setzeStatus(kontext.fremdhinweis);
    else kontext.fremdhinweis = null;
    optionen.danach?.();
  }

  function hatEinstellungsentwurf(kontext) {
    return Object.values(kontext.entwuerfe).some(entwurf => Object.keys(entwurf).length > 0);
  }

  function leseSpalten(spalten) {
    return spalten.map(spalte => ({ id: spalte.id, name: spalte.name, anzahl: spalte.anzahl, abschluss: spalte.abschluss === true,
      einstellungen: liesEinstellungen(spalte.einstellungen) }));
  }

  function uebernimmSpalten(kontext, spalten, fokus) {
    kontext.spalten = leseSpalten(spalten);
    // Ein Entwurf oder Fehler gehört zur Spalte über ihre Id; fehlt die Spalte nach dem Nachlesen, entfallen beide.
    for (const verzeichnis of [kontext.entwuerfe, kontext.versuche, kontext.einstellfehler]) {
      for (const schluessel of Object.keys(verzeichnis)) {
        if (!kontext.spalten.some(spalte => String(spalte.id) === schluessel)) delete verzeichnis[schluessel];
      }
    }

    const fokusVorher = fokus ?? merkeFokus();
    zeichneListe(kontext);
    stelleFokusWieder(fokusVorher);
    if (kontext.formular?.art === "anlegen") baueStellenauswahl(kontext);
  }

  // Der Stand der fünf Einstellungen, wie der Server ihn nennt; eine fehlende oder kaputte Angabe gilt als Vorgabe.
  function liesEinstellungen(roh) {
    const wert = roh && typeof roh === "object" ? roh : {};
    return {
      wipGrenze: Number.isInteger(wert.wipGrenze) ? wert.wipGrenze : null,
      notiz: typeof wert.notiz === "string" ? wert.notiz : null,
      farbe: typeof wert.farbe === "string" ? wert.farbe : null,
      eigentuemer: typeof wert.eigentuemer === "string" ? wert.eigentuemer : null,
      datumstrenner: wert.datumstrenner === true
    };
  }

  function merkeFokus() {
    const aktiv = document.activeElement;
    const zeile = aktiv?.closest?.("#spalten-liste [data-spalte]");
    if (!zeile) return null;

    return { spalte: zeile.dataset.spalte, aktion: aktiv.dataset?.aktion ?? "", auswahl: leseAuswahl(aktiv) };
  }

  // Die Textauswahl (oder Schreibposition) eines Textfelds; Zahlfelder und alle anderen Elemente kennen keine.
  function leseAuswahl(element) {
    if (!(element instanceof HTMLInputElement) || element.type !== "text") return null;

    return { anfang: element.selectionStart, ende: element.selectionEnd, richtung: element.selectionDirection };
  }

  function stelleFokusWieder(fokus) {
    if (!fokus) return;

    const zeile = listeDomElement.querySelector('[data-spalte="' + String(fokus.spalte).replace(/[^0-9]/g, "") + '"]');
    const ziel = zeile?.querySelector('[data-aktion="' + fokus.aktion + '"]') ?? zeile;
    if (ziel) {
      zeigeFokusziel(ziel);
      if (fokus.auswahl && ziel instanceof HTMLInputElement && ziel.type === "text") ziel.setSelectionRange(fokus.auswahl.anfang, fokus.auswahl.ende, fokus.auswahl.richtung ?? "none");
      return;
    }

    if (document.activeElement === document.body) ueberschriftDomElement.focus();
  }

  // Der Fokus folgt dem Ziel und macht es nur so weit sichtbar wie nötig (kein Zentrieren).
  function zeigeFokusziel(ziel) {
    ziel.focus({ preventScroll: true });
    ziel.scrollIntoView({ block: "nearest", inline: "nearest" });
  }

  function zeichneListe(kontext) {
    const zeilen = kontext.spalten.map((spalte, index) => baueZeile(kontext, spalte, index));
    // Die alten Felder lösen beim Entfernen kein „change“ mehr aus: ein Entwurf wird nie von selbst gespeichert.
    kanbanE.spaltenEinstellungen.loese(listeDomElement);
    listeDomElement.replaceChildren(...zeilen);
  }

  function baueZeile(kontext, spalte, index) {
    const zeile = document.createElement("li");
    zeile.className = "spalten-zeile";
    zeile.dataset.spalte = String(spalte.id);
    zeile.tabIndex = -1;
    const position = document.createElement("span");
    position.className = "spalten-position";
    position.textContent = String(index + 1).padStart(2, "0");
    position.setAttribute("aria-label", "Stelle " + (index + 1));
    const daten = document.createElement("div");
    daten.className = "spalten-daten";
    const name = document.createElement("b");
    name.textContent = spalte.name;
    const karten = document.createElement("span");
    karten.className = "hin";
    karten.textContent = zahlformat.format(spalte.anzahl) + (spalte.anzahl === 1 ? " Karte" : " Karten");
    daten.append(name, karten);
    if (spalte.abschluss) {
      const abschluss = document.createElement("span");
      abschluss.className = "spalten-abschluss";
      abschluss.textContent = "Abschlussspalte";
      daten.append(abschluss);
    }

    const aktionen = document.createElement("div");
    aktionen.className = "spalten-aktionen";
    const istErste = index === 0;
    const istLetzte = index === kontext.spalten.length - 1;
    aktionen.append(
      baueOrdnen(spalte, "hoch", "↑", " nach oben", istErste, -1),
      baueOrdnen(spalte, "runter", "↓", " nach unten", istLetzte, 1),
      baueKnopf(spalte, "umbenennen", "Umbenennen", " umbenennen", ereignis => oeffneUmbenennen(kontext, spalte, ereignis.currentTarget)),
      baueKnopf(spalte, "entfernen", "Entfernen", " entfernen", ereignis => oeffneEntfernen(kontext, spalte, ereignis.currentTarget)));
    zeile.append(position, daten, aktionen, baueEinstellungen(kontext, spalte));
    if (kontext.zeilenmeldung?.spalte === spalte.id) zeile.append(baueZeilenmeldung(kontext.zeilenmeldung.text));
    return zeile;
  }

  function baueEinstellungen(kontext, spalte) {
    return kanbanE.spaltenEinstellungen.baue(spalte, {
      stand: spalte.einstellungen,
      entwurf: kontext.entwuerfe[spalte.id] ?? {},
      fehler: kontext.einstellfehler[spalte.id] ?? {},
      gesperrt: kontext.sendet !== null && kontext.sendet !== undefined,
      // Der Entwurf eines Felds gilt als versucht, sobald ihn jemand abgeschlossen hat (Eingabetaste, Verlassen, Meldung); eine neue Eingabe macht ihn wieder zum neuen Entwurf.
      istVersucht: feld => kontext.versuche[spalte.id]?.[feld] === true,
      beiEntwurf: (feld, text) => {
        kontext.entwuerfe[spalte.id] = { ...(kontext.entwuerfe[spalte.id] ?? {}), [feld]: text };
        delete (kontext.einstellfehler[spalte.id] ?? {})[feld];
        delete (kontext.versuche[spalte.id] ?? {})[feld];
      },
      beiAenderung: (feld, wert) => pruefeUndSendeEinstellung(kontext, spalte, feld, wert),
      // Die Seite hat eine unvollständige Zahl schon am Feld gemeldet; die Meldung bleibt über ein Neuzeichnen, bis der Mensch das Feld ändert.
      beiUngueltig: (feld, text) => {
        kontext.einstellfehler[spalte.id] = { ...(kontext.einstellfehler[spalte.id] ?? {}), [feld]: text };
        merkeVersuch(kontext, spalte.id, feld);
      },
      beiVerwerfen: feld => {
        delete (kontext.entwuerfe[spalte.id] ?? {})[feld];
        delete (kontext.versuche[spalte.id] ?? {})[feld];
        delete (kontext.einstellfehler[spalte.id] ?? {})[feld];
        zeichneListeMitFokus(kontext, { spalte: String(spalte.id), aktion: feld });
      }
    });
  }

  function zeichneListeMitFokus(kontext, fokus) {
    zeichneListe(kontext);
    stelleFokusWieder(fokus);
  }

  // ---- Einstellungen: nur Geändertes senden; leer, „keine“ und „–“ setzen mit null zurück; Bereichs- und Längenfehler stehen vor dem Senden am Feld, die Eingabe bleibt.

  function merkeVersuch(kontext, spalteId, feld) {
    kontext.versuche[spalteId] = { ...(kontext.versuche[spalteId] ?? {}), [feld]: true };
  }

  function pruefeUndSendeEinstellung(kontext, spalte, feld, wert) {
    if (!gilt(kontext) || kontext.spalten === null) return;

    merkeVersuch(kontext, spalte.id, feld);
    const fokus = { spalte: String(spalte.id), aktion: feld };
    const einstellungen = kanbanE.spaltenEinstellungen;
    const stand = spalte.einstellungen;
    let neu;
    if (feld === "wipGrenze" || feld === "notiz") {
      const pruefung = feld === "wipGrenze" ? einstellungen.pruefeWip(wert) : einstellungen.pruefeNotiz(wert);
      if (pruefung.fehler) {
        kontext.einstellfehler[spalte.id] = { ...(kontext.einstellfehler[spalte.id] ?? {}), [feld]: pruefung.fehler };
        zeichneListeMitFokus(kontext, fokus);
        return;
      }

      neu = pruefung.wert;
    } else if (feld === "datumstrenner") {
      neu = wert === true;
    } else {
      neu = wert === "" ? null : wert;
    }

    delete (kontext.einstellfehler[spalte.id] ?? {})[feld];
    const unveraendert = (stand[feld] ?? null) === neu;
    if (unveraendert) {
      delete (kontext.entwuerfe[spalte.id] ?? {})[feld];
      zeichneListeMitFokus(kontext, fokus);
      return;
    }

    if (kontext.sendet) {
      zeichneListeMitFokus(kontext, fokus);
      return;
    }

    sendeEinstellung(kontext, spalte.id, feld, neu);
  }

  async function sendeEinstellung(kontext, spalteId, feld, neu) {
    const fokus = { spalte: String(spalteId), aktion: feld };
    const antwort = await sende(kontext, "einstellen", spalteId, "PATCH", "/einstellungen", { [feld]: neu });
    if (!antwort) return;

    if (antwort.status === 200) {
      const eintrag = kontext.spalten.find(spalte => spalte.id === spalteId);
      if (eintrag) eintrag.einstellungen = liesEinstellungen(antwort.inhalt?.einstellungen);
      delete (kontext.entwuerfe[spalteId] ?? {})[feld];
      delete (kontext.einstellfehler[spalteId] ?? {})[feld];
      zeichneListeMitFokus(kontext, fokus);
      return;
    }

    const zuordnung = antwort.status === 400 ? kanbanE.spaltenEinstellungen.serverfehler(antwort.inhalt?.fehler) : null;
    if (zuordnung) {
      kontext.einstellfehler[spalteId] = { ...(kontext.einstellfehler[spalteId] ?? {}), [zuordnung[0]]: zuordnung[1] };
      zeichneListeMitFokus(kontext, { spalte: String(spalteId), aktion: zuordnung[0] });
      return;
    }

    zeichneListeMitFokus(kontext, fokus);
    await behandleFehlerAmZeilenort(kontext, antwort, spalteId);
  }

  function baueKnopf(spalte, aktion, text, beschriftung, beiKlick) {
    const knopf = document.createElement("button");
    knopf.type = "button";
    knopf.className = "btn";
    knopf.dataset.aktion = aktion;
    knopf.textContent = text;
    knopf.setAttribute("aria-label", spalte.name + beschriftung);
    knopf.addEventListener("click", ereignis => {
      if (knopf.getAttribute("aria-disabled") === "true" || ansicht?.sendet) return;
      beiKlick(ereignis);
    });
    return knopf;
  }

  function baueOrdnen(spalte, aktion, symbol, beschriftung, istRand, delta) {
    const knopf = baueKnopf(spalte, aktion, symbol, beschriftung, ereignis => ordne(ansicht, spalte.id, delta, ereignis.currentTarget));
    knopf.classList.add("spalten-ordnen");
    knopf.setAttribute("aria-keyshortcuts", "Alt+ArrowUp Alt+ArrowDown");
    knopf.setAttribute("aria-describedby", "spalten-tasten");
    if (istRand) knopf.setAttribute("aria-disabled", "true");
    knopf.addEventListener("keydown", ereignis => {
      const istAltPfeil = ereignis.altKey && (ereignis.key === "ArrowUp" || ereignis.key === "ArrowDown");
      if (!istAltPfeil) return;

      ereignis.preventDefault();
      // Eine gehaltene Taste ordnet nur einmal: ihre Wiederholungen werden verschluckt.
      if (ereignis.repeat || ansicht?.sendet) return;
      const schritt = ereignis.key === "ArrowUp" ? -1 : 1;
      ordne(ansicht, spalte.id, schritt, knopf);
    });
    return knopf;
  }

  function baueZeilenmeldung(text) {
    const meldung = document.createElement("p");
    meldung.className = "meldung";
    meldung.setAttribute("role", "alert");
    meldung.tabIndex = -1;
    meldung.textContent = text;
    return meldung;
  }

  function setzeStatus(text) {
    element("status").textContent = text;
  }

  // ---- Ordnen: Pfeile, Alt+↑/↓; ein Wechsel der Abschlussspalte wird vor dem Senden genannt, nie gesperrt.

  function ordne(kontext, spalteId, schritt, ausloeser) {
    if (!kontext || !gilt(kontext) || kontext.sendet || kontext.spalten === null) return;

    const index = kontext.spalten.findIndex(spalte => spalte.id === spalteId);
    const ziel = index + schritt;
    if (index < 0 || ziel < 0 || ziel >= kontext.spalten.length) return;

    schliesseOrdnung();
    const neu = kontext.spalten.filter(spalte => spalte.id !== spalteId);
    neu.splice(ziel, 0, kontext.spalten[index]);
    const alterAbschluss = kontext.spalten[kontext.spalten.length - 1];
    const neuerAbschluss = neu[neu.length - 1];
    if (alterAbschluss.id === neuerAbschluss.id) {
      sendeOrdnen(kontext, spalteId, ziel, ausloeser);
      return;
    }

    zeigeOrdnungshinweis(kontext, kontext.spalten[index], ziel, schritt, alterAbschluss, neuerAbschluss, ausloeser);
  }

  function zeigeOrdnungshinweis(kontext, spalte, ziel, schritt, alterAbschluss, neuerAbschluss, ausloeser) {
    kontext.ordnung = { spalte: spalte.id, ziel, ausloeser };
    element("ordnungstitel").textContent = "„" + spalte.name + "“ an Stelle " + (ziel + 1) + " ordnen";
    const hinweis = element("ordnungshinweis");
    const fett = document.createElement("b");
    fett.textContent = "Abschlussspalte wechselt.";
    hinweis.replaceChildren(fett, " Danach ist „" + neuerAbschluss.name + "“ die Abschlussspalte statt „" + alterAbschluss.name + "“.");
    element("ordnung-senden").textContent = schritt < 0 ? "Nach oben ordnen" : "Nach unten ordnen";
    ordnungDomElement.hidden = false;
    hinweis.focus();
  }

  function schliesseOrdnung(zumAusloeser = false) {
    const ausloeser = ansicht?.ordnung?.ausloeser;
    if (ansicht) ansicht.ordnung = null;
    ordnungDomElement.hidden = true;
    if (zumAusloeser && ausloeser?.isConnected) ausloeser.focus();
  }

  async function sendeOrdnen(kontext, spalteId, ziel, ausloeser) {
    const spalte = kontext.spalten.find(eintrag => eintrag.id === spalteId);
    const aktion = ausloeser?.dataset?.aktion ?? (ziel > kontext.spalten.findIndex(eintrag => eintrag.id === spalteId) ? "runter" : "hoch");
    const antwort = await sende(kontext, "ordnen", spalteId, "PUT", "/stelle", { index: ziel });
    if (!antwort) return;

    if (antwort.status === 200) {
      const stelle = Number.isInteger(antwort.inhalt?.index) ? antwort.inhalt.index : ziel;
      await liesNach(kontext, { fokus: { spalte: String(spalteId), aktion } });
      if (gilt(kontext)) {
        element("ansage").textContent = spalte.name + " an Stelle " + (stelle + 1) + " von " + kontext.spalten.length;
        stelleFokusWieder({ spalte: String(spalteId), aktion });
      }
      return;
    }

    await behandleFehlerAmZeilenort(kontext, antwort, spalteId);
  }

  // ---- Anlegen und Umbenennen: ein Formular, Eingaben bleiben bis Erfolg oder Abbruch.

  element("hinzufuegen").addEventListener("click", ereignis => {
    if (!ansicht || ansicht.sendet || ansicht.spalten === null) return;
    oeffneFormular(ansicht, { art: "anlegen", ausloeser: ereignis.currentTarget });
  });

  function oeffneUmbenennen(kontext, spalte, ausloeser) {
    oeffneFormular(kontext, { art: "umbenennen", spalte: spalte.id, name: spalte.name, ausloeser });
  }

  function oeffneFormular(kontext, formular) {
    schliesseOrdnung();
    leereFormularfehler();
    kontext.formular = formular;
    const istAnlegen = formular.art === "anlegen";
    element("formulartitel").textContent = istAnlegen ? "Spalte hinzufügen" : "„" + formular.name + "“ umbenennen";
    element("senden").textContent = istAnlegen ? "Anlegen" : "Speichern";
    element("stellenfeld").hidden = !istAnlegen;
    nameDomElement.value = istAnlegen ? "" : formular.name;
    if (istAnlegen) {
      stelleDomElement.replaceChildren();
      baueStellenauswahl(kontext);
    }

    aktualisiereAbschlusshinweis(kontext);
    formularDomElement.hidden = false;
    nameDomElement.focus();
  }

  function baueStellenauswahl(kontext) {
    const gewaehlt = stelleDomElement.value;
    const optionen = kontext.spalten.map((spalte, index) => {
      const option = document.createElement("option");
      option.value = String(index);
      option.textContent = (index + 1) + " · Vor „" + spalte.name + "“";
      return option;
    });
    const ende = document.createElement("option");
    ende.value = "";
    ende.textContent = (kontext.spalten.length + 1) + " · Am Ende";
    stelleDomElement.replaceChildren(...optionen, ende);
    stelleDomElement.value = gewaehlt !== "" && Number(gewaehlt) < kontext.spalten.length ? gewaehlt : "";
    aktualisiereAbschlusshinweis(kontext);
  }

  function aktualisiereAbschlusshinweis(kontext) {
    const hinweis = element("abschluss-hinweis");
    const wechselt = kontext.formular?.art === "anlegen" && stelleDomElement.value === "" && kontext.spalten.length > 0;
    hinweis.hidden = !wechselt;
    if (!wechselt) {
      hinweis.textContent = "";
      return;
    }

    const name = nameDomElement.value.trim() === "" ? "die neue Spalte" : "„" + nameDomElement.value.trim() + "“";
    const fett = document.createElement("b");
    fett.textContent = "Abschlussspalte wechselt.";
    hinweis.replaceChildren(fett, " Danach ist " + name + " die Abschlussspalte statt „" + kontext.spalten[kontext.spalten.length - 1].name + "“.");
  }

  function schliesseFormular(zumAusloeser = false) {
    const ausloeser = ansicht?.formular?.ausloeser;
    if (ansicht) ansicht.formular = null;
    formularDomElement.hidden = true;
    nameDomElement.value = "";
    leereFormularfehler();
    if (zumAusloeser && ausloeser?.isConnected) ausloeser.focus();
  }

  function leereFormularfehler() {
    element("name-fehler").textContent = "";
    element("stelle-fehler").textContent = "";
    element("formularfehler").textContent = "";
    nameDomElement.removeAttribute("aria-invalid");
    stelleDomElement.removeAttribute("aria-invalid");
  }

  element("abbrechen").addEventListener("click", () => schliesseFormular(true));
  nameDomElement.addEventListener("input", () => {
    leereFormularfehler();
    if (ansicht) aktualisiereAbschlusshinweis(ansicht);
  });
  stelleDomElement.addEventListener("change", () => {
    leereFormularfehler();
    if (ansicht) aktualisiereAbschlusshinweis(ansicht);
  });
  formularDomElement.addEventListener("keydown", ereignis => {
    if (ereignis.key === "Escape" && !ansicht?.sendet) {
      ereignis.preventDefault();
      schliesseFormular(true);
    }
  });
  formularDomElement.addEventListener("submit", ereignis => {
    ereignis.preventDefault();
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.sendet || !kontext.formular) return;

    sendeFormular(kontext, kontext.formular);
  });

  async function sendeFormular(kontext, formular) {
    leereFormularfehler();
    const istAnlegen = formular.art === "anlegen";
    const rumpf = { name: nameDomElement.value };
    if (istAnlegen && stelleDomElement.value !== "") rumpf.index = Number(stelleDomElement.value);
    const antwort = istAnlegen
      ? await sende(kontext, "anlegen", null, "POST", "", rumpf)
      : await sende(kontext, "benennen", formular.spalte, "PUT", "/name", rumpf);
    if (!antwort) return;

    if (antwort.status === 201 || antwort.status === 200) {
      const ausloeser = formular.ausloeser;
      const id = antwort.inhalt?.id;
      schliesseFormular();
      await liesNach(kontext);
      if (!gilt(kontext)) return;

      const zeile = listeDomElement.querySelector('[data-spalte="' + String(id).replace(/[^0-9]/g, "") + '"]');
      if (istAnlegen && zeile) {
        zeile.focus();
      } else if (!istAnlegen && zeile) {
        (zeile.querySelector('[data-aktion="umbenennen"]') ?? ausloeser).focus();
      }
      return;
    }

    await zeigeFormularfehler(kontext, antwort, istAnlegen, formular);
  }

  async function zeigeFormularfehler(kontext, antwort, istAnlegen, formular) {
    const code = antwort.inhalt?.fehler;
    if (antwort.status === 400 && NAMENSFEHLER[code]) {
      zeigeFeldfehler(element("name-fehler"), nameDomElement, NAMENSFEHLER[code]);
      return;
    }

    if (antwort.status === 400 && code === "spalte.index-ungueltig") {
      zeigeFeldfehler(element("stelle-fehler"), stelleDomElement, TEXTE.stelle);
      return;
    }

    if (antwort.status === 409 && code === "spalte.name-vergeben") {
      zeigeFeldfehler(element("name-fehler"), nameDomElement, TEXTE.vergeben);
      return;
    }

    if (antwort.status === 409 && code === "spalte.zu-viele") {
      zeigeFormularmeldung(TEXTE.zuViele);
      return;
    }

    if (antwort.status === 404 && code === "spalte.nicht-gefunden" && !istAnlegen) {
      schliesseFormular();
      await behandleFehlerAmZeilenort(kontext, antwort, formular.spalte);
      return;
    }

    if (await behandleAllgemeinenFehler(kontext, antwort)) return;

    zeigeFormularmeldung(antwort.status === 0 ? TEXTE.unbestaetigt : TEXTE.allgemein);
    if (antwort.status === 0) liesNach(kontext);
  }

  function zeigeFeldfehler(meldungDomElement, feldDomElement, text) {
    meldungDomElement.textContent = text;
    feldDomElement.setAttribute("aria-invalid", "true");
    feldDomElement.focus();
  }

  function zeigeFormularmeldung(text) {
    const meldung = element("formularfehler");
    meldung.textContent = text;
    meldung.focus();
  }

  // ---- Entfernen: die einzige modale Rückfrage; Abbrechen ist der Startfokus und sendet nichts.

  function oeffneEntfernen(kontext, spalte, ausloeser) {
    if (kontext.sendet || dialogDomElement.open) return;

    schliesseOrdnung();
    kontext.entfernen = { spalte: spalte.id, ausloeser };
    element("entfernen-titel").textContent = "„" + spalte.name + "“ entfernen?";
    const karten = zahlformat.format(spalte.anzahl) + (spalte.anzahl === 1 ? " Karte" : " Karten");
    element("entfernen-folge").textContent = spalte.anzahl > 0
      ? "Die Spalte hat " + karten + ". Nur leere Spalten lassen sich entfernen."
      : "Die Spalte hat " + karten + ". Sie verschwindet vom Board. Frühere Spaltenwechsel bleiben erhalten.";
    const abschluss = element("entfernen-abschluss");
    const andere = kontext.spalten.filter(eintrag => eintrag.id !== spalte.id);
    const wechselt = spalte.abschluss && andere.length > 0;
    abschluss.hidden = !wechselt;
    abschluss.textContent = wechselt ? "Abschlussspalte wechselt. Danach ist „" + andere[andere.length - 1].name + "“ die Abschlussspalte statt „" + spalte.name + "“." : "";
    element("entfernen-status").textContent = "";
    kanbanE.maskenbausteine.oeffneDialog(dialogDomElement, element("entfernen-abbrechen"));
  }

  element("entfernen-abbrechen").addEventListener("click", () => schliesseEntfernen(true));
  dialogDomElement.addEventListener("cancel", ereignis => {
    ereignis.preventDefault();
    if (!ansicht?.sendet) schliesseEntfernen(true);
  });
  dialogDomElement.addEventListener("keydown", ereignis => {
    if (ereignis.key === "Escape") {
      ereignis.preventDefault();
      if (!ansicht?.sendet) schliesseEntfernen(true);
    }
  });
  kanbanE.maskenbausteine.halteFokusImDialog(dialogDomElement);
  element("entfernen-senden").addEventListener("click", () => {
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.sendet || !kontext.entfernen) return;

    sendeEntfernen(kontext, kontext.entfernen);
  });

  function schliesseEntfernen(zumAusloeser) {
    const ausloeser = ansicht?.entfernen?.ausloeser;
    if (ansicht) ansicht.entfernen = null;
    kanbanE.maskenbausteine.schliesseDialog(dialogDomElement, zumAusloeser && ausloeser?.isConnected ? ausloeser : null);
  }

  async function sendeEntfernen(kontext, entfernen) {
    const index = kontext.spalten.findIndex(spalte => spalte.id === entfernen.spalte);
    const antwort = await sende(kontext, "entfernen", entfernen.spalte, "DELETE", "", undefined);
    if (!antwort) return;

    if (antwort.status === 204) {
      schliesseEntfernen(false);
      await liesNach(kontext);
      if (!gilt(kontext)) return;

      const nachbar = kontext.spalten[Math.min(index, kontext.spalten.length - 1)];
      const ziel = nachbar ? listeDomElement.querySelector('[data-spalte="' + nachbar.id + '"]') : null;
      (ziel ?? ueberschriftDomElement).focus();
      return;
    }

    schliesseEntfernen(false);
    await behandleFehlerAmZeilenort(kontext, antwort, entfernen.spalte);
  }

  // 404 der Spalte und 409 beim Entfernen: die Liste wird nachgelesen, der Grund steht an der Zeile (bzw. an der Liste, wenn die Zeile fehlt).
  async function behandleFehlerAmZeilenort(kontext, antwort, spalteId) {
    const code = antwort.inhalt?.fehler;
    if (antwort.status === 404 && code === "spalte.nicht-gefunden") {
      kontext.zeilenmeldung = null;
      await liesNach(kontext);
      if (!gilt(kontext)) return;

      const meldung = element("fehler");
      meldung.textContent = TEXTE.spalteWeg;
      meldung.focus();
      return;
    }

    const text = entfernenText(antwort.status, code, antwort.inhalt?.karten);
    if (text !== null) {
      kontext.zeilenmeldung = { spalte: spalteId, text };
      await liesNach(kontext);
      if (!gilt(kontext)) return;

      listeDomElement.querySelector('[data-spalte="' + spalteId + '"] [role="alert"]')?.focus();
      return;
    }

    if (await behandleAllgemeinenFehler(kontext, antwort)) return;

    element("fehler").textContent = antwort.status === 0 ? TEXTE.unbestaetigt : TEXTE.allgemein;
    element("fehler").focus();
    if (antwort.status === 0) liesNach(kontext);
  }

  function entfernenText(status, code, karten) {
    if (status !== 409) return null;
    if (code === "spalte.nicht-leer" && Number.isInteger(karten)) {
      return "Die Spalte enthält " + zahlformat.format(karten) + (karten === 1 ? " Karte" : " Karten") + " (auch archivierte) und kann nicht entfernt werden.";
    }

    if (code === "spalte.letzte") return TEXTE.letzte;
    if (code === "spalte.in-verwendung") return TEXTE.inVerwendung;
    return null;
  }

  // 401, 403 und 404 des Boards gelten für jede Handlung gleich.
  async function behandleAllgemeinenFehler(kontext, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return true;
    }

    if (antwort.status === 403 && antwort.inhalt?.fehler === "recht.fehlt") {
      zeigeSperre(kontext, "Kein Recht", TEXTE.keinRecht, true);
      return true;
    }

    if (antwort.status === 404 && antwort.inhalt?.fehler === "board.nicht-gefunden") {
      zeigeSperre(kontext, "Board nicht gefunden", TEXTE.boardWeg, false);
      return true;
    }

    return false;
  }

  // ---- Senden: Eingabe und Fokus bleiben sichtbar, schreibende Bedienelemente sind aria-disabled, kein zweites Auslösen.

  async function sende(kontext, art, spalteId, methode, pfad, rumpf) {
    if (kontext.sendet) return null;

    kontext.zeilenmeldung = null;
    kontext.fremdhinweis = null;
    element("fehler").textContent = "";
    kontext.sendet = art;
    setzeSendesperre(true);
    setzeStatus(TEXTE[art]);
    const url = "/api/boards/" + encodeURIComponent(kontext.slug) + "/spalten" + (spalteId === null ? "" : "/" + spalteId) + pfad;
    const optionen = { method: methode };
    if (rumpf !== undefined) {
      optionen.headers = { "Content-Type": "application/json" };
      optionen.body = JSON.stringify(rumpf);
    }

    const antwort = await seite.frage(url, optionen);
    if (!gilt(kontext)) return null;

    kontext.sendet = null;
    setzeSendesperre(false);
    setzeStatus("");
    return antwort;
  }

  function setzeSendesperre(sperren) {
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, sperren);
    for (const knopf of document.querySelectorAll("#spalten-liste button, #spalten-hinzufuegen, #spalten-ordnung button, #spalten-entfernen-senden")) {
      if (sperren) {
        knopf.dataset.vorherGesperrt = knopf.getAttribute("aria-disabled") ?? "";
        knopf.setAttribute("aria-disabled", "true");
      } else if (knopf.dataset.vorherGesperrt !== undefined) {
        if (knopf.dataset.vorherGesperrt === "") knopf.removeAttribute("aria-disabled");
        else knopf.setAttribute("aria-disabled", knopf.dataset.vorherGesperrt);
        delete knopf.dataset.vorherGesperrt;
      }
    }

    nameDomElement.readOnly = sperren;
    for (const feld of document.querySelectorAll("#spalten-liste .se-felder :is(input[type=text], input[type=number])")) feld.readOnly = sperren;
  }

  element("ordnung-abbrechen").addEventListener("click", () => schliesseOrdnung(true));
  ordnungDomElement.addEventListener("keydown", ereignis => {
    if (ereignis.key === "Escape") {
      ereignis.preventDefault();
      schliesseOrdnung(true);
    }
  });
  element("ordnung-senden").addEventListener("click", () => {
    const kontext = ansicht;
    const ordnung = kontext?.ordnung;
    if (!kontext || !gilt(kontext) || kontext.sendet || !ordnung) return;

    const ausloeser = ordnung.ausloeser;
    schliesseOrdnung();
    sendeOrdnen(kontext, ordnung.spalte, ordnung.ziel, ausloeser);
  });
  element("neuladen").addEventListener("click", () => {
    if (ansicht) zeige();
  });

  kanbanE.boardSpalten = { istRoute, zeige, verwirf };
  window.kanbanE.sitzungsende.registriere("boardSpalten", verwirf);
}());
