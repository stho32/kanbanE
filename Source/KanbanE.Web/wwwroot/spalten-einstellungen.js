(function () {
  "use strict";

  // Einrichten · Spalten, Einstellungen je Spalte (I0076, R00149 F0121, Artboard D0008 #spalten-einstellungen): WIP-Grenze, Notiz, Farbe, Eigentümer und Datums-Trenner
  // unter den Aktionen einer Zeile. Die Regeln (Bereich, Länge, Palette) stehen hier einmal; der Server entscheidet endgültig, die Seite zeigt vorab nur Bereichs- und Längenfehler.
  // Namen und Notizen stehen nur als Text im DOM. Dieses Modul kennt kein Netz: es baut die Felder und meldet die Absicht über `beiAenderung(feld, wert)`.
  const WIP_MIN = 1;
  const WIP_MAX = 9999;
  const NOTIZ_MAX = 200;
  const FARBEN = [
    ["yellow", "Gelb"], ["amber", "Bernstein"], ["orange", "Orange"], ["red", "Rot"], ["rose", "Rosé"], ["pink", "Pink"], ["magenta", "Magenta"], ["violet", "Violett"],
    ["indigo", "Indigo"], ["blue", "Blau"], ["sky", "Himmelblau"], ["cyan", "Türkis"], ["teal", "Petrol"], ["green", "Grün"], ["lime", "Limette"], ["grey", "Grau"]
  ];
  const FELDNAMEN = { wipGrenze: "WIP-Grenze", notiz: "Notiz", farbe: "Farbe", eigentuemer: "Eigentümer", datumstrenner: "Datums-Trenner" };
  const TEXTE = {
    wip: "Gib eine ganze Zahl von 1 bis 9999 ein oder lass das Feld leer.",
    notizLeer: "Gib mehr als Leerzeichen ein oder leere das Feld.",
    notizUngueltig: "Verwende nur eine Zeile ohne Steuerzeichen.",
    notizZuLang: "Kürze die Notiz auf höchstens 200 Zeichen.",
    farbe: "Wähle eine Farbe aus der Liste.",
    eigentuemer: "Wähle „Mensch“ oder „–“.",
    datumstrenner: "Schalte den Datums-Trenner ein oder aus.",
    hinweisWip: "So viele Karten sollen höchstens in der Spalte liegen. Leer = keine Grenze.",
    hinweisEigentuemer: "Mensch: Agenten nehmen keine Karten aus dieser Spalte. – = kein Eigentümer.",
    hinweisTrenner: "An: zwischen den Karten stehen Heute, Gestern oder das Datum."
  };
  const SERVERFEHLER = {
    "spalte.wip-ungueltig": ["wipGrenze", TEXTE.wip],
    "spalte.notiz-leer": ["notiz", TEXTE.notizLeer],
    "spalte.notiz-ungueltig": ["notiz", TEXTE.notizUngueltig],
    "spalte.notiz-zu-lang": ["notiz", TEXTE.notizZuLang],
    "spalte.farbe-ungueltig": ["farbe", TEXTE.farbe],
    "spalte.eigentuemer-ungueltig": ["eigentuemer", TEXTE.eigentuemer],
    "spalte.datumstrenner-ungueltig": ["datumstrenner", TEXTE.datumstrenner]
  };
  // Der Entwurf einer unvollständigen Zahl („3e“, „-“): der Browser nennt sie einen leeren Feldwert mit `validity.badInput`; als Entwurf steht diese Marke, damit ein neu gezeichnetes,
  // leer wirkendes Feld nicht für ein bewusstes Leeren gehalten wird. Keine Ziffernfolge, also nie eine gültige Grenze.
  const UNGUELTIG = "unvollständig";
  const zahlformat = new Intl.NumberFormat("de-DE");

  function farbname(schluessel) {
    const treffer = FARBEN.find(eintrag => eintrag[0] === schluessel);
    return treffer ? treffer[1] : "keine";
  }

  // Leer heißt zurücksetzen (null); sonst eine ganze Zahl von 1 bis 9999 ohne Vorzeichen, Dezimalstelle und Exponent.
  function pruefeWip(text) {
    const roh = text.trim();
    if (roh === "") return { wert: null };
    if (!/^[0-9]{1,9}$/.test(roh)) return { fehler: TEXTE.wip };

    const zahl = Number(roh);
    if (zahl < WIP_MIN || zahl > WIP_MAX) return { fehler: TEXTE.wip };

    return { wert: zahl };
  }

  // Leer heißt zurücksetzen; nur Leerzeichen ist ein Fehler; Zeichen werden als Unicode-Codepunkte gezählt (kein UTF-16-maxlength).
  function pruefeNotiz(text) {
    if (text === "") return { wert: null };

    const speicherform = window.kanbanE.fremdtext.pruefeEinzeiler(text);
    if (speicherform === null) return { fehler: text.trim() === "" ? TEXTE.notizLeer : TEXTE.notizUngueltig };
    if (Array.from(speicherform).length > NOTIZ_MAX) return { fehler: TEXTE.notizZuLang };

    return { wert: speicherform };
  }

  function zaehlerText(text) {
    return zahlformat.format(Array.from(text.normalize("NFC")).length) + " / " + NOTIZ_MAX;
  }

  function serverfehler(code) {
    return SERVERFEHLER[code] ?? null;
  }

  // Fremde Änderung (ein Weckruf bringt neue Werte einer Spalte, die diese Sitzung nicht selbst geschickt hat): eine Zeile für die Statusregion. Genau ein Feld an genau einer Spalte
  // heißt „Die Farbe von „In Arbeit“ ist jetzt Grün.“, mehr heißt der allgemeine Satz; keine Änderung heißt null. Die Notiz steht nie im Wortlaut (Fremdtext, lang).
  // Namen der Spalte werden nur als Text eingesetzt; die Zeile ist für textContent bestimmt.
  const FELDARTIKEL = { wipGrenze: "Die", notiz: "Die", farbe: "Die", eigentuemer: "Der", datumstrenner: "Der" };
  const FELDREIHENFOLGE = ["wipGrenze", "notiz", "farbe", "eigentuemer", "datumstrenner"];

  function neuerWertText(feld, wert) {
    if (feld === "datumstrenner") return "ist jetzt " + (wert ? "an" : "aus") + ".";
    if (feld === "notiz") return "wurde geändert.";
    if (wert === null || wert === "") return feld === "wipGrenze" ? "wurde aufgehoben." : "wurde entfernt.";
    if (feld === "wipGrenze") return "ist jetzt " + String(wert) + ".";
    if (feld === "farbe") return "ist jetzt " + farbname(wert) + ".";
    return "ist jetzt " + (wert === "human" ? "Mensch" : String(wert)) + ".";
  }

  function beschreibeFremdeAenderung(alt, neu) {
    const aenderungen = [];
    for (const spalte of neu) {
      const vorher = alt.find(eintrag => eintrag.id === spalte.id);
      if (!vorher) continue;

      for (const feld of FELDREIHENFOLGE) {
        if ((vorher.einstellungen[feld] ?? null) !== (spalte.einstellungen[feld] ?? null)) aenderungen.push({ name: spalte.name, feld, wert: spalte.einstellungen[feld] ?? null });
      }
    }

    if (aenderungen.length === 0) return null;
    if (aenderungen.length > 1) return "Einstellungen wurden in einer anderen Sitzung geändert.";

    const { name, feld, wert } = aenderungen[0];
    return FELDARTIKEL[feld] + " " + FELDNAMEN[feld] + " von „" + name + "“ " + neuerWertText(feld, wert);
  }

  function neueEingabe(art, id, wert) {
    const eingabe = document.createElement("input");
    eingabe.id = id;
    eingabe.className = "inp";
    eingabe.type = art;
    eingabe.value = wert;
    return eingabe;
  }

  function neuesFeld(spalte, feld, beschriftung) {
    const huelle = document.createElement("div");
    huelle.className = "feld";
    const etikett = document.createElement("label");
    const id = "spalten-einstellungen-" + spalte.id + "-" + feld;
    etikett.htmlFor = id;
    etikett.textContent = beschriftung;
    huelle.append(etikett);
    return { huelle, id };
  }

  function neuerHinweis(id, text, klasse = "hin") {
    const hinweis = document.createElement("span");
    hinweis.id = id;
    hinweis.className = klasse;
    hinweis.textContent = text;
    return hinweis;
  }

  // Die Meldung am Feld ist erst dann ein „alert“, wenn sie Text trägt: die Seite wird nach jedem Fehler neu gezeichnet, die frische Meldung wird angesagt,
  // und die leeren Platzhalter stehen nicht als fünf Alarme in der Zeile.
  function neuerFehler(id, text) {
    const fehler = neuerHinweis(id, text ?? "", "fehler");
    if (fehler.textContent !== "") fehler.setAttribute("role", "alert");
    return fehler;
  }

  // Der Stand eines Textfelds als Text, wie er im unberührten Feld steht.
  function standText(stand, feld) {
    if (feld === "wipGrenze") return stand.wipGrenze === null || stand.wipGrenze === undefined ? "" : String(stand.wipGrenze);
    return stand.notiz ?? "";
  }

  // Der Wert, den ein Textfeld meldet: eine unvollständige Zahl ist weder leer noch eine Zahl, sondern „unvollständig“ (auch nach dem Neuzeichnen, solange niemand etwas ändert).
  function feldwert(eingabe) {
    return eingabe.validity.badInput || eingabe.dataset.ungueltig === "1" ? UNGUELTIG : eingabe.value;
  }

  // Alle Felder unter `wurzel` sind abgelöst: der Browser meldet „change“ auch dann, wenn ein bearbeitetes, fokussiertes Feld nur aus dem DOM genommen wird (Neuzeichnen, Escape).
  // Das ist keine Handlung des Menschen und speichert nichts. Wer die Liste ersetzt, löst vorher.
  function loese(wurzel) {
    for (const element of wurzel.querySelectorAll("[data-aktion]")) element.dataset.abgeloest = "1";
  }

  // Text- und Zahlfelder: „input“ führt den Entwurf, Eingabetaste oder Verlassen („change“) sendet, Escape verwirft den Feldentwurf.
  function baueTextfeld(spalte, optionen, feld, art, beschriftung, hinweis) {
    const { huelle, id } = neuesFeld(spalte, feld, beschriftung);
    const wert = optionen.entwurf[feld] ?? optionen.anzeige[feld];
    const unvollstaendig = feld === "wipGrenze" && wert === UNGUELTIG;
    const eingabe = neueEingabe(art, id, unvollstaendig ? "" : wert);
    if (unvollstaendig) eingabe.dataset.ungueltig = "1";
    eingabe.dataset.aktion = feld;
    eingabe.autocomplete = "off";
    eingabe.spellcheck = false;
    if (feld === "wipGrenze") {
      eingabe.min = String(WIP_MIN);
      eingabe.max = String(WIP_MAX);
      eingabe.step = "1";
      eingabe.inputMode = "numeric";
    }

    const hilfeId = id + "-hilfe";
    const fehlerId = id + "-fehler";
    const beschreibt = [hilfeId];
    huelle.append(eingabe, neuerHinweis(hilfeId, hinweis));
    const fehler = neuerFehler(fehlerId, optionen.fehler[feld]);
    beschreibt.push(fehlerId);
    eingabe.setAttribute("aria-describedby", beschreibt.join(" "));
    if (fehler.textContent !== "") eingabe.setAttribute("aria-invalid", "true");
    huelle.append(fehler);
    eingabe.readOnly = optionen.gesperrt;
    eingabe.addEventListener("input", () => {
      delete eingabe.dataset.ungueltig;
      optionen.beiEntwurf(feld, feldwert(eingabe));
      fehler.textContent = "";
      fehler.removeAttribute("role");
      eingabe.removeAttribute("aria-invalid");
      if (feld === "notiz") huelle.querySelector(".se-zaehler").textContent = zaehlerText(eingabe.value);
    });
    // Eine unvollständige Zahl wird am Feld gemeldet, ohne die Zeile neu zu zeichnen (die Eingabe bleibt sichtbar) und ohne etwas zu senden.
    const schliesseAb = () => {
      if (eingabe.dataset.abgeloest === "1") return;

      const gemeldet = feldwert(eingabe);
      if (gemeldet !== UNGUELTIG) {
        optionen.beiAenderung(feld, gemeldet);
        return;
      }

      fehler.textContent = TEXTE.wip;
      fehler.setAttribute("role", "alert");
      eingabe.setAttribute("aria-invalid", "true");
      optionen.beiUngueltig(feld, TEXTE.wip);
    };
    // Ein nach dem Neuzeichnen wiederhergestelltes Feld trägt den Entwurf schon als Anfangswert: der Browser meldet beim Verlassen dann kein „change“ (der Wert ist seit dem Fokus gleich).
    // Wer das Feld verlässt, ohne dass „change“ kam, schließt deshalb selbst ab — aber nur mit einem Entwurf, der vom Stand abweicht (ein unberührtes Feld sendet und zeichnet nichts).
    let abgeschlossen = false;
    eingabe.addEventListener("focus", () => { abgeschlossen = false; });
    eingabe.addEventListener("change", () => {
      abgeschlossen = true;
      schliesseAb();
    });
    eingabe.addEventListener("blur", () => {
      if (abgeschlossen) return;

      // Ein Entwurf, den schon einmal jemand abgeschlossen hat (Eingabetaste, „change“, Meldung vom Server oder vorab), wird nicht von selbst wieder gesendet; erst eine neue Eingabe macht ihn wieder sendbar.
      const hatNeuenEntwurf = !optionen.istVersucht(feld) && (eingabe.dataset.ungueltig === "1" || eingabe.value !== standText(optionen.stand, feld));
      if (hatNeuenEntwurf) schliesseAb();
    });
    eingabe.addEventListener("keydown", ereignis => {
      // Eingabetaste sendet den Entwurf des Felds auch dann, wenn die Zeile inzwischen neu gezeichnet wurde (ein neues Feld kennt kein „change“ für den schon geschriebenen Text).
      if (ereignis.key === "Enter") {
        ereignis.preventDefault();
        abgeschlossen = true;
        schliesseAb();
        return;
      }

      if (ereignis.key !== "Escape") return;

      ereignis.preventDefault();
      optionen.beiVerwerfen(feld);
    });
    if (feld === "notiz") {
      const zaehler = neuerHinweis(id + "-zahl", zaehlerText(eingabe.value), "se-zaehler hin");
      huelle.append(zaehler);
    }

    return huelle;
  }

  // Die Farbe: aufklappbare Radiogruppe mit den 16 Namen und einem Farbfeld; Auswahl sendet sofort, Escape schließt und führt zur Auswahl zurück.
  function baueFarbwahl(spalte, optionen) {
    const wahl = document.createElement("details");
    wahl.className = "se-wahl";
    const kopf = document.createElement("summary");
    kopf.dataset.aktion = "farbe";
    const aktuell = optionen.anzeige.farbe;
    const feld = document.createElement("span");
    feld.className = "feld";
    const titel = document.createElement("b");
    titel.textContent = FELDNAMEN.farbe;
    const wert = document.createElement("span");
    wert.className = "inp se-wert";
    if (aktuell !== "") wert.dataset.farbe = aktuell;
    const muster = document.createElement("span");
    muster.className = "se-muster";
    muster.setAttribute("aria-hidden", "true");
    wert.append(muster, document.createTextNode(farbname(aktuell)));
    feld.append(titel, wert);
    kopf.append(feld);
    const gruppe = document.createElement("div");
    gruppe.className = "se-palette";
    gruppe.setAttribute("role", "radiogroup");
    gruppe.setAttribute("aria-label", "Farbe für " + spalte.name);
    for (const [schluessel, name] of [["", "keine"], ...FARBEN]) {
      gruppe.append(baueFarboption(spalte, optionen, schluessel, name, schluessel === aktuell));
    }

    const fehler = neuerFehler("spalten-einstellungen-" + spalte.id + "-farbe-fehler", optionen.fehler.farbe);
    // Die Meldung steht im aufklappbaren Teil: mit einer Meldung bleibt die Wahl offen, sonst wäre sie nach dem Neuzeichnen unsichtbar.
    if (fehler.textContent !== "") wahl.open = true;
    wahl.append(kopf, gruppe, fehler);
    wahl.addEventListener("keydown", ereignis => {
      if (ereignis.key !== "Escape" || !wahl.open) return;

      ereignis.preventDefault();
      wahl.open = false;
      kopf.focus();
    });
    return wahl;
  }

  function baueFarboption(spalte, optionen, schluessel, name, gewaehlt) {
    const etikett = document.createElement("label");
    if (schluessel !== "") etikett.dataset.farbe = schluessel;
    const radio = document.createElement("input");
    radio.type = "radio";
    radio.name = "spalten-einstellungen-" + spalte.id + "-farbe";
    radio.value = schluessel;
    radio.checked = gewaehlt;
    radio.dataset.aktion = "farbe";
    radio.addEventListener("change", () => optionen.beiAenderung("farbe", radio.value));
    const muster = document.createElement("span");
    muster.className = "se-muster";
    muster.setAttribute("aria-hidden", "true");
    etikett.append(radio, muster, document.createTextNode(name));
    return etikett;
  }

  function baueEigentuemer(spalte, optionen) {
    const { huelle, id } = neuesFeld(spalte, "eigentuemer", FELDNAMEN.eigentuemer);
    const auswahl = document.createElement("select");
    auswahl.id = id;
    auswahl.className = "inp";
    auswahl.dataset.aktion = "eigentuemer";
    for (const [schluessel, text] of [["", "–"], ["human", "Mensch"]]) {
      const option = document.createElement("option");
      option.value = schluessel;
      option.textContent = text;
      auswahl.append(option);
    }

    auswahl.value = optionen.anzeige.eigentuemer;
    auswahl.setAttribute("aria-describedby", id + "-hilfe " + id + "-fehler");
    const fehler = neuerFehler(id + "-fehler", optionen.fehler.eigentuemer);
    auswahl.addEventListener("change", () => optionen.beiAenderung("eigentuemer", auswahl.value));
    huelle.append(auswahl, neuerHinweis(id + "-hilfe", TEXTE.hinweisEigentuemer), fehler);
    return huelle;
  }

  function baueTrenner(spalte, optionen) {
    const { huelle, id } = neuesFeld(spalte, "datumstrenner", FELDNAMEN.datumstrenner);
    huelle.classList.add("se-trenner");
    const schalter = document.createElement("label");
    schalter.className = "se-schalter";
    const kasten = document.createElement("input");
    kasten.type = "checkbox";
    kasten.id = id;
    kasten.setAttribute("role", "switch");
    kasten.checked = optionen.anzeige.datumstrenner;
    kasten.dataset.aktion = "datumstrenner";
    kasten.setAttribute("aria-describedby", id + "-hilfe " + id + "-fehler");
    kasten.addEventListener("change", () => optionen.beiAenderung("datumstrenner", kasten.checked));
    const aus = document.createElement("span");
    aus.className = "se-aus";
    aus.setAttribute("aria-hidden", "true");
    aus.textContent = "Aus";
    const an = document.createElement("span");
    an.className = "se-an";
    an.setAttribute("aria-hidden", "true");
    an.textContent = "An";
    schalter.append(kasten, aus, an);
    const fehler = neuerFehler(id + "-fehler", optionen.fehler.datumstrenner);
    huelle.append(schalter, neuerHinweis(id + "-hilfe", TEXTE.hinweisTrenner), fehler);
    return huelle;
  }

  // Die Anzeige je Feld als Text: Entwurf vor Stand (der Stand ist der letzte bestätigte Wert des Servers).
  function anzeigeAus(stand, entwurf) {
    return {
      wipGrenze: entwurf.wipGrenze ?? (stand.wipGrenze === null ? "" : String(stand.wipGrenze)),
      notiz: entwurf.notiz ?? (stand.notiz ?? ""),
      farbe: stand.farbe ?? "",
      eigentuemer: stand.eigentuemer ?? "",
      datumstrenner: stand.datumstrenner === true
    };
  }

  // optionen: stand (Einstellungen vom Server), entwurf (Text je Feld, nur Geändertes), istVersucht (Feld → ob der Entwurf schon abgeschlossen wurde), fehler (Text je Feld), gesperrt, beiEntwurf, beiAenderung, beiUngueltig (Feld, Meldung), beiVerwerfen.
  function baue(spalte, optionen) {
    const gruppe = document.createElement("div");
    gruppe.className = "se-felder";
    gruppe.setAttribute("role", "group");
    gruppe.setAttribute("aria-label", "Einstellungen für " + spalte.name);
    const eigene = { ...optionen, anzeige: anzeigeAus(optionen.stand, optionen.entwurf) };
    gruppe.append(
      baueTextfeld(spalte, eigene, "wipGrenze", "number", FELDNAMEN.wipGrenze, TEXTE.hinweisWip),
      baueTextfeld(spalte, eigene, "notiz", "text", FELDNAMEN.notiz, "Eine Zeile, kein Zeilenumbruch."),
      baueFarbwahl(spalte, eigene),
      baueEigentuemer(spalte, eigene),
      baueTrenner(spalte, eigene));
    return gruppe;
  }

  window.kanbanE.spaltenEinstellungen = {
    WIP_MIN, WIP_MAX, NOTIZ_MAX, FARBEN, FELDNAMEN, TEXTE, pruefeWip, pruefeNotiz, serverfehler, farbname, beschreibeFremdeAenderung, baue, loese
  };
}());
