(function () {
  "use strict";

  const kanbanE = window.kanbanE = window.kanbanE || {};

  function liesAdresswerte(abfrageteil) {
    const werte = liesAbfrageteil(abfrageteil);
    const seite = liesAdressseite(werte.get("seite"));
    const suche = liesAdresssuchtext(werte.get("q"));
    return { werte, seite, ...suche };
  }

  function liesAbfrageteil(abfrageteil) {
    const werte = new Map();
    for (const paar of abfrageteil.split("&")) {
      if (paar === "") {
        continue;
      }

      const trenner = paar.indexOf("=");
      let roherName = paar;
      let roherWert = "";
      if (trenner >= 0) {
        roherName = paar.slice(0, trenner);
        roherWert = paar.slice(trenner + 1);
      }

      const dekodierterName = dekodiereAdresswert(roherName);
      const name = kanonischerAbfragename(dekodierterName);
      const bisher = werte.get(name) || [];
      bisher.push(dekodiereAdresswert(roherWert));
      werte.set(name, bisher);
    }

    return werte;
  }

  function dekodiereAdresswert(roherWert) {
    try {
      return decodeURIComponent(roherWert.replace(/\+/g, " "));
    } catch (fehler) {
      return null;
    }
  }

  function kanonischerAbfragename(name) {
    // Die API unterscheidet bei seite und q nicht nach Groß-/Kleinschreibung; Filter alter Links sind davon unabhängig.
    const klein = name?.toLowerCase();
    const istAbfrageparameter = klein === "seite" || klein === "q";
    if (istAbfrageparameter) {
      return klein;
    }

    return name;
  }

  function liesAdressseite(seiten) {
    const vorgabe = 1;
    const text = einzelnerAdresstext(seiten);
    const hatKanonischeZiffern = /^[1-9]/.test(text) && !/[^0-9]/.test(text);
    if (!hatKanonischeZiffern) {
      return vorgabe;
    }

    const seite = Number(text);
    const hoechsteSeite = 2147483647;
    if (seite > hoechsteSeite) {
      return vorgabe;
    }

    return seite;
  }

  function liesAdresssuchtext(suchtexte) {
    const roh = einzelnerAdresstext(suchtexte);
    const suchtext = kuerzeSuchtextrand(roh);
    const hoechsteLaenge = 64;
    const istUngueltig = suchtext.length > hoechsteLaenge || hatSteuerzeichen(suchtext);
    if (istUngueltig) {
      return { suchtext: "", abgewiesenerSuchtext: roh };
    }

    return { suchtext, abgewiesenerSuchtext: "" };
  }

  function hatSteuerzeichen(text) {
    return /\p{Cc}/u.test(text);
  }

  function einzelnerAdresstext(texte) {
    const istEinText = Array.isArray(texte) && texte.length === 1 && typeof texte[0] === "string";
    if (!istEinText) {
      return "";
    }

    return texte[0];
  }

  function kuerzeSuchtextrand(text) {
    // .NET Trim kürzt Unicode-White_Space (auch U+0085, aber kein BOM); JavaScript trim weicht davon ab.
    const leerraum = /^\p{White_Space}$/u;
    let anfang = 0;
    let ende = text.length;
    while (anfang < ende && leerraum.test(text[anfang])) {
      anfang++;
    }

    while (ende > anfang && leerraum.test(text[ende - 1])) {
      ende--;
    }

    return text.slice(anfang, ende);
  }

  function baueSeitenwaehler(navDomElement, stand, wechsleZu) {
    const letzteSeite = Math.max(1, Math.ceil(stand.gesamt / stand.proSeite));
    const ersterEintrag = Math.min(stand.gesamt, (stand.seite - 1) * stand.proSeite + 1);
    const letzterEintrag = Math.min(stand.gesamt, stand.seite * stand.proSeite);
    const angabeDomElement = document.createElement("p");
    angabeDomElement.className = "hin";
    angabeDomElement.textContent = `Seite ${stand.seite} von ${letzteSeite} · ${ersterEintrag}–${letzterEintrag} von ${stand.gesamt} ${stand.einheit}`;
    const knoepfeDomElement = document.createElement("div");
    knoepfeDomElement.className = "maske-seitenknoepfe";
    knoepfeDomElement.append(
      seitenknopf("Zurück", stand.seite <= 1, () => wechsleZu(stand.seite - 1)),
      seitenknopf("Weiter", stand.seite >= letzteSeite, () => wechsleZu(stand.seite + 1)));
    navDomElement.replaceChildren(angabeDomElement, knoepfeDomElement);
  }

  function seitenknopf(text, istGesperrt, beimKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "btn";
    knopfDomElement.textContent = text;
    knopfDomElement.disabled = istGesperrt;
    knopfDomElement.addEventListener("click", beimKlick);
    return knopfDomElement;
  }

  function oeffneDialog(dialogDomElement, fokusDomElement) {
    dialogDomElement.showModal();
    fokusDomElement.focus();
  }

  function schliesseDialog(dialogDomElement, ausloeserDomElement) {
    if (dialogDomElement.open) {
      dialogDomElement.close();
    }

    if (ausloeserDomElement) {
      ausloeserDomElement.focus();
    }
  }

  // Der Fokus kreist im offenen Dialog: Tab hinter dem letzten und Umschalt+Tab vor dem ersten Element führen nicht aus ihm heraus.
  function halteFokusImDialog(dialogDomElement) {
    dialogDomElement.addEventListener("keydown", function (ereignis) {
      if (ereignis.key !== "Tab") {
        return;
      }

      const bedienbare = Array.from(dialogDomElement.querySelectorAll("input,button,select,textarea,[tabindex='0']"))
        .filter(kandidatDomElement => !kandidatDomElement.disabled && !kandidatDomElement.closest("[hidden]") &&
          !kandidatDomElement.matches("input[type=radio]:not(:checked)"));
      const istRandRueckwaerts = ereignis.shiftKey && document.activeElement === bedienbare[0];
      const istRandVorwaerts = !ereignis.shiftKey && document.activeElement === bedienbare[bedienbare.length - 1];
      if (istRandRueckwaerts) {
        ereignis.preventDefault();
        bedienbare[bedienbare.length - 1].focus();
        return;
      }

      if (istRandVorwaerts) {
        ereignis.preventDefault();
        bedienbare[0].focus();
      }
    });
  }

  const sendesperren = new WeakMap();

  // Während des Sendens bleibt der Fokus am Auslöser: Tab und Umschalt+Tab bewegen ihn nicht weg, denn alles Übrige im Formular ist gesperrt.
  // `tabVerlaesstErlaubt` nimmt das nichtmodale Board-Popover aus, das der Mensch mit Tab verlassen darf (PO #226); dort bleiben seine Stationen
  // in der Tab-Reihenfolge. `ohneTabstationen` nimmt sie heraus, damit ein einziges Tab den Bereich verlässt (Info-Editor, PO #224).
  function sperreBeimSenden(formularDomElement, istGesperrt, tabVerlaesstErlaubt = false, ohneTabstationen = false) {
    formularDomElement.setAttribute("aria-busy", String(istGesperrt));
    const sperre = sendesperren.get(formularDomElement);
    if (!istGesperrt) {
      if (sperre) {
        sperre.wachen.abort();
        sperre.freigaben.forEach(gibFrei => gibFrei());
        sendesperren.delete(formularDomElement);
      }
      return;
    }

    if (!sperre) {
      sendesperren.set(formularDomElement, richteSendesperreEin(formularDomElement, tabVerlaesstErlaubt, ohneTabstationen));
    }
  }

  function richteSendesperreEin(formularDomElement, tabVerlaesstErlaubt, ohneTabstationen) {
    const wachen = new AbortController();
    const auswahl = "button:not([data-senden-frei]),input:is([type=radio],[type=checkbox],[type=color]),select";
    const textfelder = "textarea,input:not([type]),input:is([type=text],[type=password],[type=search],[type=email],[type=url],[type=tel],[type=number])";
    const freigaben = Array.from(formularDomElement.querySelectorAll(auswahl), kennzeichneAlsNichtVerfuegbar);
    formularDomElement.querySelectorAll(textfelder).forEach(feldDomElement => {
      if (!feldDomElement.readOnly) {
        feldDomElement.readOnly = true;
        freigaben.push(() => { feldDomElement.readOnly = false; });
      }
    });
    if (ohneTabstationen) {
      const stationen = "button,textarea,input,select,[tabindex='0']";
      formularDomElement.querySelectorAll(stationen).forEach(stationDomElement => freigaben.push(nimmAusDerTabReihenfolge(stationDomElement)));
    }
    for (const typ of ["pointerdown", "click", "keydown", "change", "submit"]) {
      formularDomElement.addEventListener(typ, ereignis => verhindereBedienungBeimSenden(ereignis, tabVerlaesstErlaubt), { capture: true, signal: wachen.signal });
    }
    return { wachen, freigaben };
  }

  function nimmAusDerTabReihenfolge(stationDomElement) {
    const vorher = stationDomElement.getAttribute("tabindex");
    stationDomElement.setAttribute("tabindex", "-1");
    return () => {
      if (vorher === null) {
        stationDomElement.removeAttribute("tabindex");
      } else {
        stationDomElement.setAttribute("tabindex", vorher);
      }
    };
  }

  function kennzeichneAlsNichtVerfuegbar(elementDomElement) {
    const vorher = elementDomElement.getAttribute("aria-disabled");
    elementDomElement.setAttribute("aria-disabled", "true");
    return () => {
      if (vorher === null) {
        elementDomElement.removeAttribute("aria-disabled");
      } else {
        elementDomElement.setAttribute("aria-disabled", vorher);
      }
    };
  }

  function verhindereBedienungBeimSenden(ereignis, tabVerlaesstErlaubt) {
    // Escape bleibt frei: jede Maske entscheidet selbst, ob es während des Sendens schließt (die Dialoge verhindern es, das Popover schließt).
    const istEscape = ereignis.type === "keydown" && ereignis.key === "Escape";
    const istErlaubtesTab = ereignis.type === "keydown" && ereignis.key === "Tab" && tabVerlaesstErlaubt;
    const istFreieAktion = ereignis.target.closest("button[type=button][data-senden-frei]");
    if (istEscape || istErlaubtesTab || istFreieAktion) {
      return;
    }
    ereignis.preventDefault();
    ereignis.stopImmediatePropagation();
  }

  function bildeFehlermeldung(meldungen, code, allgemeinerText) {
    const bekannt = meldungen.get(code);
    if (bekannt) {
      return { feld: bekannt[0], text: bekannt[1] };
    }

    return { feld: "", text: `${allgemeinerText} Fehlercode: ${code}.` };
  }

  const passwortvorrat = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!#$%&*+-=?@";
  const vorschlagslaenge = 20;

  // Gleichverteilt ohne Modulo-Verzerrung: Bytes ab dem größten Vielfachen der Vorratslänge werden verworfen.
  function erzeugePasswortvorschlag() {
    const grenze = Math.floor(256 / passwortvorrat.length) * passwortvorrat.length;
    const hoechsteZiehungen = 64;
    const zeichen = [];
    for (let ziehung = 0; ziehung < hoechsteZiehungen && zeichen.length < vorschlagslaenge; ziehung++) {
      const bytes = crypto.getRandomValues(new Uint8Array(vorschlagslaenge));
      for (const wert of bytes) {
        const liegtUnterDerGrenze = wert < grenze && zeichen.length < vorschlagslaenge;
        if (liegtUnterDerGrenze) {
          zeichen.push(passwortvorrat[wert % passwortvorrat.length]);
        }
      }
    }

    if (zeichen.length < vorschlagslaenge) {
      return "";
    }

    return zeichen.join("");
  }

  kanbanE.passwortvorschlag = { erzeuge: erzeugePasswortvorschlag };

  // Passwortfeld mit Vorschlag und Kopieren. Während gesperrt (etwa beim Senden) ändert nichts den Feldwert und nichts bestätigt „Kopiert.“.
  function baueVorschlagsfeld(teile) {
    const feldDomElement = teile.feldDomElement;
    const hilfeDomElement = teile.hilfeDomElement;
    const erzeugenDomElement = teile.erzeugenDomElement;
    const kopierenDomElement = teile.kopierenDomElement;
    const statusDomElement = teile.statusDomElement;
    // Eigene Wortlaute je Maske (Artboard): fehlen sie, gelten die gemeinsamen.
    const erzeugtHilfe = teile.erzeugtHilfe ?? "20 Zeichen erzeugt. Gib das Passwort dem Benutzer weiter; es wird danach nicht mehr angezeigt.";
    const kopierfehler = teile.kopierfehler ?? "Kopieren ging nicht. Markiere das Passwort und kopiere es von Hand.";
    const standardhilfe = hilfeDomElement.textContent;
    let istGesperrt = false;
    let kopierkennung = 0;

    function verdecke() {
      kopierkennung += 1;
      feldDomElement.type = "password";
      feldDomElement.classList.remove("mono");
      hilfeDomElement.textContent = standardhilfe;
      kopierenDomElement.hidden = true;
      statusDomElement.textContent = "";
    }

    function leere() {
      feldDomElement.value = "";
      verdecke();
    }

    function sperre(gesperrt) {
      kopierkennung += 1;
      istGesperrt = gesperrt;
    }

    function erzeugeVorschlag() {
      if (istGesperrt) {
        return;
      }

      const vorschlag = erzeugePasswortvorschlag();
      if (vorschlag === "") {
        statusDomElement.textContent = "Kein Vorschlag möglich. Bitte erneut versuchen.";
        return;
      }

      kopierkennung += 1;
      feldDomElement.value = vorschlag;
      feldDomElement.type = "text";
      feldDomElement.classList.add("mono");
      hilfeDomElement.textContent = erzeugtHilfe;
      kopierenDomElement.hidden = false;
      statusDomElement.textContent = "";
    }

    async function kopiereVorschlag() {
      if (istGesperrt) {
        return;
      }

      const kopierterWert = feldDomElement.value;
      const kennung = ++kopierkennung;
      try {
        await navigator.clipboard.writeText(kopierterWert);
      } catch (fehler) {
        if (kennung === kopierkennung && feldDomElement.value === kopierterWert) {
          statusDomElement.textContent = kopierfehler;
        }
        return;
      }

      const istUnveraendert = kennung === kopierkennung && feldDomElement.value === kopierterWert;
      if (istUnveraendert) {
        statusDomElement.textContent = "Kopiert.";
      }
    }

    erzeugenDomElement.addEventListener("click", erzeugeVorschlag);
    kopierenDomElement.addEventListener("click", kopiereVorschlag);
    return { verdecke, leere, sperre };
  }

  kanbanE.maskenbausteine = { liesAdresswerte, liesAdresssuchtext, kuerzeSuchtextrand, hatSteuerzeichen, baueSeitenwaehler,
    oeffneDialog, schliesseDialog, halteFokusImDialog, bildeFehlermeldung, baueVorschlagsfeld, sperreBeimSenden };
}());
