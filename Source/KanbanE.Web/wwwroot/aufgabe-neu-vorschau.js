(function () {
  "use strict";

  // Vorschau der Schnelleingabe im Fenster „Neue Aufgabe“ (I0095, Artboard D0010 #schnelleingabe, A00160): der Titel wird nach einer Tipp-Pause an den Server geschickt,
  // der Server deutet ihn und antwortet mit dem Bild. Diese Datei kennt kein Schlüsselwort der Eingabe: sie zeigt nur, was der Server geantwortet hat, als Text (nie HTML),
  // und verwirft jede Antwort, die nicht zum aktuellen Text gehört.
  const kanbanE = window.kanbanE;
  const PAUSE_IN_MILLISEKUNDEN = 300;
  const FRIST_IN_MILLISEKUNDEN = 15000;
  const WOCHENTAGE = ["Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag"];
  const WORTLAUT = {
    angelegtAls: "Wird angelegt als: ",
    bleibtText: "Bleibt Text: ",
    zustaendig: "Zuständig: ",
    klasse: "Klasse: ",
    labelPlakette: "Label: ",
    herkunft: "Herkunft: ",
    faellig: "Fällig ",
    nichtVerfuegbar: "Vorschau nicht verfügbar",
    trotzdemAnlegen: "Du kannst die Aufgabe trotzdem anlegen.",
    stillgelegtEinzahl: " ist stillgelegt und kann nicht zuständig werden. Entferne das Kürzel oder wähle eine andere Person.",
    stillgelegtMehrzahl: " sind stillgelegt und können nicht zuständig werden. Entferne die Kürzel oder wähle andere Personen.",
    zuvieleLabels: "Höchstens 20 Labels sind möglich. Entferne mindestens ein Label.",
    zuvieleZustaendige: "Höchstens 20 Zuständige sind möglich. Entferne mindestens ein Kürzel.",
    zuvieleHerkuenfte: "Höchstens 20 Herkünfte sind möglich. Entferne mindestens eine Herkunft.",
    herkunftUngueltig: "Der Verweis einer Herkunft braucht 1 bis 100 Zeichen ohne Leerzeichen.",
    titelUngueltig: "Der Titel braucht 1 bis 200 Zeichen.",
    zuLang: "Die Eingabe ist zu lang. Höchstens 2000 Zeichen.",
    sonstiger: "So kann die Aufgabe nicht angelegt werden. Prüfe deine Eingabe."
  };

  // Ein Tag als „Mittwoch, 16.12.2026“; der Server nennt ihn als JJJJ-MM-TT, gerechnet wird in UTC, damit die Zeitzone des Browsers nichts verschiebt.
  function tagAlsText(tag) {
    const teile = /^(\d{4})-(\d{2})-(\d{2})$/.exec(tag);
    if (teile === null) {
      return tag;
    }

    const datum = new Date(Date.UTC(Number(teile[1]), Number(teile[2]) - 1, Number(teile[3])));
    return WOCHENTAGE[datum.getUTCDay()] + ", " + teile[3] + "." + teile[2] + "." + teile[1];
  }

  // Der Zustand der Vorschau aus der Antwort des Servers: ein Bild, ein Ausfall oder (bei 401) die Abmeldung.
  function zustandAus(antwort) {
    if (antwort.status === 401) {
      return { art: "abgemeldet" };
    }

    const istBild = antwort.status === 200 && antwort.inhalt !== null && typeof antwort.inhalt === "object" && typeof antwort.inhalt.titel === "string";
    if (!istBild) {
      return { art: "ausfall" };
    }

    return { art: "bild", bild: antwort.inhalt };
  }

  // Der Text einer Fehlerzeile des Bildes; Kürzel stehen getrennt, damit die Anzeige sie in Festbreite setzen kann.
  function fehlerAlsTeile(fehler) {
    if (fehler.code === "zustaendige.stillgelegt") {
      const kuerzel = Array.isArray(fehler.kuerzel) ? fehler.kuerzel.filter(eintrag => typeof eintrag === "string" && eintrag !== "") : [];
      const teile = [];
      kuerzel.forEach(function (eintrag, stelle) {
        if (stelle > 0) {
          teile.push({ text: ", " });
        }

        teile.push({ text: "@" + eintrag, fest: true });
      });
      teile.push({ text: kuerzel.length === 1 ? WORTLAUT.stillgelegtEinzahl : WORTLAUT.stillgelegtMehrzahl });
      return teile;
    }

    const text = {
      "labels.ungueltig": WORTLAUT.zuvieleLabels,
      "zustaendige.ungueltig": WORTLAUT.zuvieleZustaendige,
      "herkunft.zu-viele": WORTLAUT.zuvieleHerkuenfte,
      "herkunft.ungueltig": WORTLAUT.herkunftUngueltig,
      "titel.ungueltig": WORTLAUT.titelUngueltig
    }[fehler.code];
    return [{ text: text === undefined ? WORTLAUT.sonstiger : text }];
  }

  // Der Titel in Stücken: Wörter, die als Text blieben, sind markiert (in Reihenfolge gesucht, jedes Wort ab der Stelle des vorigen).
  function titelAlsStuecke(titel, textwoerter) {
    const stuecke = [];
    let stelle = 0;
    textwoerter.forEach(function (wort) {
      const fund = titel.indexOf(wort, stelle);
      if (fund < 0) {
        return;
      }

      if (fund > stelle) {
        stuecke.push({ text: titel.slice(stelle, fund) });
      }

      stuecke.push({ text: wort, markiert: true });
      stelle = fund + wort.length;
    });
    if (stelle < titel.length) {
      stuecke.push({ text: titel.slice(stelle) });
    }

    return stuecke;
  }

  // Die Steuerung: Tipp-Pause, genau eine Anfrage zugleich, nur die Antwort zum aktuellen Text wird gezeigt. `frage(text)` liefert ein Versprechen der Antwort;
  // `zeige(zustand)` bekommt null (nichts zu zeigen) oder den Zustand; Zeitgeber werden hineingegeben, damit Proben ohne Wanduhr laufen.
  function erzeugeSteuerung(optionen) {
    const setzeZeit = optionen.setzeZeit || ((aktion, dauer) => window.setTimeout(aktion, dauer));
    const loescheZeit = optionen.loescheZeit || (zeit => window.clearTimeout(zeit));
    let aktuellerText = "";
    let gefragterText = null;
    let gezeigterText = null;
    let zeit = null;
    let laeuft = false;
    let generation = 0;

    function aenderung(text) {
      aktuellerText = text;
      loescheZeitgeber();
      if (text.trim() === "") {
        generation += 1;
        gezeigterText = null;
        optionen.zeige(null);
        return;
      }

      if (text === gezeigterText) {
        return;
      }

      zeit = setzeZeit(feuere, PAUSE_IN_MILLISEKUNDEN);
    }

    function loescheZeitgeber() {
      if (zeit !== null) {
        loescheZeit(zeit);
        zeit = null;
      }
    }

    function feuere() {
      zeit = null;
      if (laeuft) {
        return;
      }

      frageNach();
    }

    async function frageNach() {
      const text = aktuellerText;
      const meine = generation;
      laeuft = true;
      gefragterText = text;
      let zustand;
      try {
        zustand = zustandAus(await optionen.frage(text));
      } catch {
        zustand = { art: "ausfall" };
      }

      laeuft = false;
      const istAktuell = meine === generation && text === aktuellerText;
      if (istAktuell) {
        gezeigterText = text;
        optionen.zeige(zustand);
        return;
      }

      const mussNachfragen = aktuellerText.trim() !== "" && aktuellerText !== gefragterText && zeit === null;
      if (mussNachfragen) {
        zeit = setzeZeit(feuere, PAUSE_IN_MILLISEKUNDEN);
      }
    }

    // Beim Schließen des Fensters: nichts mehr zeigen, späte Antworten verwerfen.
    function stoppe() {
      generation += 1;
      loescheZeitgeber();
      aktuellerText = "";
      gezeigterText = null;
      optionen.zeige(null);
    }

    return { aenderung: aenderung, stoppe: stoppe };
  }

  function knoten(dokument, tag, klasse, kinder) {
    const element = dokument.createElement(tag);
    if (klasse !== "") {
      element.className = klasse;
    }

    kinder.forEach(function (kind) {
      element.append(kind);
    });
    return element;
  }

  function festbreite(dokument, text) {
    const element = dokument.createElement("bdi");
    element.className = "mono";
    element.textContent = text;
    return element;
  }

  function stueckeAlsKnoten(dokument, stuecke) {
    return stuecke.map(function (stueck) {
      if (stueck.fest) {
        return festbreite(dokument, stueck.text);
      }

      if (stueck.markiert) {
        const markierung = dokument.createElement("mark");
        markierung.textContent = stueck.text;
        return markierung;
      }

      return dokument.createTextNode(stueck.text);
    });
  }

  function absatz(dokument, kinder) {
    return knoten(dokument, "p", "", kinder);
  }

  function plakette(dokument, klasse, kinder) {
    return knoten(dokument, "li", klasse, kinder);
  }

  function plaketten(dokument, bild) {
    const liste = [];
    (bild.zustaendige || []).forEach(function (person) {
      liste.push(plakette(dokument, "", [dokument.createTextNode(WORTLAUT.zustaendig + person.name + " "), festbreite(dokument, "@" + person.kuerzel)]));
    });
    if (bild.klasse) {
      const eintrag = plakette(dokument, "se-klasse", [dokument.createTextNode(WORTLAUT.klasse + bild.klasse.bezeichnung + " "), festbreite(dokument, bild.klasse.schluessel)]);
      if (kanbanE.klassen !== undefined) {
        kanbanE.klassen.setzeFarbe(eintrag, bild.klasse.farbe);
      }

      liste.push(eintrag);
    }

    (bild.labels || []).forEach(function (label) {
      liste.push(plakette(dokument, "", [dokument.createTextNode(WORTLAUT.labelPlakette + label)]));
    });
    (bild.herkunft || []).forEach(function (herkunft) {
      liste.push(plakette(dokument, "", [dokument.createTextNode(WORTLAUT.herkunft), festbreite(dokument, herkunft.anwendung + ":" + herkunft.verweis)]));
    });
    if (typeof bild.faellig === "string") {
      const zeit = dokument.createElement("time");
      zeit.setAttribute("datetime", bild.faellig);
      zeit.textContent = tagAlsText(bild.faellig);
      liste.push(plakette(dokument, "", [dokument.createTextNode(WORTLAUT.faellig), zeit]));
    }

    return liste;
  }

  // Zeichnet den Zustand in das Statusfeld: der Inhalt wird ersetzt, der Fokus nie berührt; nur Text und Elemente, nie HTML.
  function zeichne(statusDomElement, zustand, dokument) {
    statusDomElement.className = "se-vorschau";
    if (zustand === null || zustand.art === "abgemeldet") {
      statusDomElement.replaceChildren();
      return;
    }

    if (zustand.art === "ausfall") {
      statusDomElement.className = "se-vorschau se-ausfall";
      const fett = dokument.createElement("b");
      fett.textContent = WORTLAUT.nichtVerfuegbar;
      statusDomElement.replaceChildren(absatz(dokument, [fett]), absatz(dokument, [dokument.createTextNode(WORTLAUT.trotzdemAnlegen)]));
      return;
    }

    const bild = zustand.bild;
    const fehler = Array.isArray(bild.fehler) ? bild.fehler : [];
    if (fehler.length > 0) {
      statusDomElement.className = "se-vorschau se-fehler";
      statusDomElement.replaceChildren(...fehler.map(eintrag => absatz(dokument, stueckeAlsKnoten(dokument, fehlerAlsTeile(eintrag)))));
      return;
    }

    const textwoerter = Array.isArray(bild.text) ? bild.text : [];
    const stark = dokument.createElement("strong");
    stark.append(...stueckeAlsKnoten(dokument, titelAlsStuecke(bild.titel, textwoerter)));
    const zeilen = [absatz(dokument, [dokument.createTextNode(WORTLAUT.angelegtAls), stark])];
    const eintraege = plaketten(dokument, bild);
    if (eintraege.length > 0) {
      zeilen.push(knoten(dokument, "ul", "se-plaketten", eintraege));
    }

    if (textwoerter.length > 0) {
      const teile = [dokument.createTextNode(WORTLAUT.bleibtText)];
      textwoerter.forEach(function (wort, stelle) {
        teile.push(dokument.createTextNode(stelle > 0 ? ", " : ""), festbreite(dokument, wort));
      });
      zeilen.push(absatz(dokument, teile));
    }

    statusDomElement.replaceChildren(...zeilen);
  }

  kanbanE.aufgabeNeuVorschau = {
    PAUSE_IN_MILLISEKUNDEN: PAUSE_IN_MILLISEKUNDEN,
    FRIST_IN_MILLISEKUNDEN: FRIST_IN_MILLISEKUNDEN,
    erzeugeSteuerung: erzeugeSteuerung,
    zustandAus: zustandAus,
    tagAlsText: tagAlsText,
    titelAlsStuecke: titelAlsStuecke,
    fehlerAlsTeile: fehlerAlsTeile,
    zeichne: zeichne
  };
}());
