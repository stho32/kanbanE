(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  const SUCHE_FEHLT_KOMMAFELD = "Die Suche ist gerade nicht erreichbar. Du kannst bekannte Kürzel trotzdem eingeben.";
  const SUCHE_FEHLT_EINZELN = "Die Suche ist gerade nicht erreichbar. Versuche es erneut.";
  const HOECHSTLAENGE = 64;
  const SCHON_ZUSTAENDIG = "schon zuständig";

  // Zwei Modi (R00096): „kommafeld“ (Vorgabe, Dialog „Neue Aufgabe“) wählt ins Kommafeld und sucht am Cursor; „einzeln“ (Aufgabenfenster)
  // durchsucht das ganze Feld und übernimmt je Wahl genau eine Person: das Feld leert sich und beiWahl(person) bekommt den Treffer. Bloßer
  // Text setzt niemanden. istSchonZustaendig(kuerzel) kennzeichnet Treffer („schon zuständig“); die Wahl bleibt möglich.
  function binde({ feldDomElement, listeDomElement, statusDomElement, escHinweisDomElement, beiAbmeldung, beiWahl, modus = "kommafeld",
    istSchonZustaendig = function () { return false; } }) {
    const istEinzeln = modus === "einzeln";
    const suche = kanbanE.personenAuswahlsuche.binde(zeigeSuchantwort);
    let suchtImFeld = false;
    let suchstueck = null;
    let treffer = [];
    let aktiverTreffer = -1;
    let verbrauchteTaste = null;
    const listentasten = new Map([
      ["ArrowDown", function (ereignis) {
        ereignis.preventDefault();
        aktiviere(Math.min(aktiverTreffer + 1, treffer.length - 1));
      }],
      ["ArrowUp", function (ereignis) {
        ereignis.preventDefault();
        aktiviere(Math.max(aktiverTreffer - 1, -1));
      }],
      ["Enter", function (ereignis) {
        if (aktiverTreffer >= 0) {
          ereignis.preventDefault();
          verbrauchteTaste = ereignis.key;
          waehle(aktiverTreffer);
        }
      }],
      ["Escape", function (ereignis) {
        verbrauchteTaste = ereignis.key;
      }]
    ]);

    feldDomElement.addEventListener("input", function (ereignis) {
      suchtImFeld = !ereignis.isComposing;
      sucheAmCursor();
    });
    feldDomElement.addEventListener("compositionend", function () {
      suchtImFeld = true;
      sucheAmCursor();
    });
    feldDomElement.addEventListener("selectionchange", sucheAmCursor);
    feldDomElement.addEventListener("blur", setzeZurueck);
    feldDomElement.addEventListener("keydown", beiTaste);
    listeDomElement.addEventListener("mousedown", function (ereignis) {
      if (ereignis.target.closest("[role=option]") !== null) {
        ereignis.preventDefault();
      }
    });
    listeDomElement.addEventListener("click", function (ereignis) {
      const optionDomElement = ereignis.target.closest("[role=option]");
      if (optionDomElement !== null) {
        waehle(Number(optionDomElement.dataset.treffer));
      }
    });

    function setzeZurueck() {
      suchtImFeld = false;
      suchstueck = null;
      suche.verwirf();
      leereAuswahl();
    }

    function istOffen() {
      return !listeDomElement.hidden;
    }

    function sucheAmCursor() {
      const stueck = liesSuchstueck();
      if (istDasselbeStueck(suchstueck, stueck)) {
        return;
      }
      suche.verwirf();
      leereAuswahl();
      suchstueck = stueck;
      if (stueck !== null) {
        suche.plane(stueck.text);
      }
    }

    function liesSuchstueck() {
      const istSchreibbar = !feldDomElement.readOnly && document.activeElement === feldDomElement;
      if (istEinzeln) {
        if (!suchtImFeld || !istSchreibbar) {
          return null;
        }
        return ganzesFeld(feldDomElement.value);
      }
      const cursor = feldDomElement.selectionStart;
      if (!suchtImFeld || !istSchreibbar || cursor !== feldDomElement.selectionEnd) {
        return null;
      }
      return kanbanE.kuerzelstueck.amCursor(feldDomElement.value, cursor);
    }

    function zeigeSuchantwort(antwort) {
      if (suchstueck === null || !istDasselbeStueck(suchstueck, liesSuchstueck())) {
        return;
      }
      if (antwort.status === 401) {
        setzeZurueck();
        beiAbmeldung();
        return;
      }
      if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.treffer)) {
        statusDomElement.textContent = SUCHE_FEHLT_KOMMAFELD;
        if (istEinzeln) {
          statusDomElement.textContent = SUCHE_FEHLT_EINZELN;
        }
        return;
      }

      treffer = antwort.inhalt.treffer;
      listeDomElement.replaceChildren(...treffer.map(function (person, stelle) {
        return baueOption(listeDomElement.id, person, stelle, istEinzeln && istSchonZustaendig(person.kuerzel));
      }));
      setzeListeSichtbar(treffer.length > 0);
      statusDomElement.textContent = suchstatus(treffer.length, antwort.inhalt.mehr);
    }

    function beiTaste(ereignis) {
      if (ereignis.key === "Tab") {
        setzeZurueck();
        return;
      }

      vergissDieVerbrauchteTasteBeiNeuemDruckDerselbenTaste(ereignis);
      if (wiederholtDieVerbrauchteTaste(ereignis)) {
        ereignis.preventDefault();
        return;
      }

      bedieneDieListe(ereignis);
    }

    function bedieneDieListe(ereignis) {
      const bedientDieListe = istOffen() && !hatModifikator(ereignis) && !ereignis.isComposing;
      const listentaste = listentasten.get(ereignis.key);
      if (bedientDieListe && listentaste !== undefined) {
        listentaste(ereignis);
      }
    }

    // Eine Taste, die die Liste bedient hat (Enter wählt, Esc schließt), wirkt nur einmal: ihre Wiederholungen beim Halten
    // erreichen nach dem Schließen weder das Senden noch das Schließen des Dialogs. Die Merkung endet erst mit einem neuen
    // Druck derselben Taste (Wiederholungen beim Halten sind keiner) — eine andere Taste, auch Shift oder Strg, ändert sie nicht.
    function vergissDieVerbrauchteTasteBeiNeuemDruckDerselbenTaste(ereignis) {
      if (!ereignis.repeat && ereignis.key === verbrauchteTaste) {
        verbrauchteTaste = null;
      }
    }

    function wiederholtDieVerbrauchteTaste(ereignis) {
      return ereignis.repeat && ereignis.key === verbrauchteTaste;
    }

    function aktiviere(stelle) {
      if (aktiverTreffer >= 0) {
        listeDomElement.children.item(aktiverTreffer).setAttribute("aria-selected", "false");
      }
      aktiverTreffer = stelle;
      if (stelle < 0) {
        feldDomElement.removeAttribute("aria-activedescendant");
        return;
      }

      const optionDomElement = listeDomElement.children.item(stelle);
      optionDomElement.setAttribute("aria-selected", "true");
      feldDomElement.setAttribute("aria-activedescendant", optionDomElement.id);
      optionDomElement.scrollIntoView({ block: "nearest", inline: "nearest" });
    }

    function waehle(stelle) {
      if (suchstueck === null || !istDasselbeStueck(suchstueck, liesSuchstueck())) {
        sucheAmCursor();
        return;
      }

      if (istEinzeln) {
        const person = treffer[stelle];
        setzeZurueck();
        feldDomElement.value = "";
        beiWahl(person);
        feldDomElement.focus();
        return;
      }

      const wahl = kanbanE.kuerzelstueck.ersetze(feldDomElement.value, suchstueck, treffer[stelle].kuerzel);
      setzeZurueck();
      feldDomElement.value = wahl.text;
      feldDomElement.setSelectionRange(wahl.cursor, wahl.cursor);
      beiWahl();
      feldDomElement.focus();
    }

    function leereAuswahl() {
      treffer = [];
      aktiverTreffer = -1;
      listeDomElement.replaceChildren();
      statusDomElement.textContent = "";
      feldDomElement.removeAttribute("aria-activedescendant");
      setzeListeSichtbar(false);
    }

    function setzeListeSichtbar(sichtbar) {
      listeDomElement.hidden = !sichtbar;
      escHinweisDomElement.hidden = !sichtbar;
      feldDomElement.setAttribute("aria-expanded", String(sichtbar));
    }

    // Eine fremde Änderung kann eine Person zuständig gemacht haben, während die Liste offen ist: die Kennzeichnung folgt, die Liste bleibt.
    function kennzeichne() {
      treffer.forEach(function (person, stelle) {
        const optionDomElement = listeDomElement.children.item(stelle);
        if (optionDomElement !== null) {
          kennzeichneOption(optionDomElement, person, istEinzeln && istSchonZustaendig(person.kuerzel));
        }
      });
    }

    return { setzeZurueck: setzeZurueck, istOffen: istOffen, kennzeichne: kennzeichne };
  }

  function ganzesFeld(wert) {
    const text = wert.trim();
    if (text.length === 0 || text.length > HOECHSTLAENGE) {
      return null;
    }
    return { text: text, anfang: 0, ende: wert.length };
  }

  function hatModifikator(ereignis) {
    return ereignis.ctrlKey || ereignis.metaKey || ereignis.altKey || ereignis.shiftKey;
  }

  function istDasselbeStueck(links, rechts) {
    if (links === null || rechts === null) {
      return links === rechts;
    }
    return links.anfang === rechts.anfang && links.ende === rechts.ende && links.text === rechts.text;
  }

  function suchstatus(anzahl, mehr) {
    if (mehr) {
      return "Mehr als 20 Treffer. Die ersten 20 werden angezeigt. Grenze die Suche ein.";
    }
    if (anzahl === 0) {
      return "Keine Person gefunden. Versuche es mit einem anderen Kürzel oder Namen.";
    }
    return anzahl + " Treffer.";
  }

  function baueOption(listeId, person, stelle, istSchon) {
    const art = lesbareArt(person);
    const optionDomElement = document.createElement("li");
    optionDomElement.id = listeId + "-" + stelle;
    optionDomElement.dataset.treffer = String(stelle);
    optionDomElement.setAttribute("role", "option");
    optionDomElement.setAttribute("aria-selected", "false");
    optionDomElement.append(
      baueOptionsteil("bdi", "", person.name),
      baueOptionsteil("span", "", " · "),
      baueOptionsteil("bdi", "personen-auswahl-kuerzel", person.kuerzel),
      baueOptionsteil("span", "", " · "),
      baueOptionsteil("span", "personen-auswahl-art", art)
    );
    kennzeichneOption(optionDomElement, person, istSchon);
    return optionDomElement;
  }

  // „schon zuständig“ steht als Text hinter der Art und im zugänglichen Namen; fehlt die Kennzeichnung, ist die Option wie im Kommafeld.
  function kennzeichneOption(optionDomElement, person, istSchon) {
    const art = lesbareArt(person);
    const bisher = optionDomElement.querySelector(".personen-auswahl-schon");
    if (bisher !== null) {
      bisher.previousSibling.remove();
      bisher.remove();
    }

    const namensteile = [person.name, person.kuerzel, art];
    if (istSchon) {
      namensteile.push(SCHON_ZUSTAENDIG);
      optionDomElement.append(" ", baueOptionsteil("span", "personen-auswahl-schon", SCHON_ZUSTAENDIG));
    }

    optionDomElement.setAttribute("aria-label", namensteile.join(", "));
  }

  function baueOptionsteil(tag, klasse, text) {
    const teilDomElement = document.createElement(tag);
    teilDomElement.className = klasse;
    teilDomElement.textContent = text;
    return teilDomElement;
  }

  // Dieselbe Regel wie der Chip der Seite „Personen“. Nur ein ausdrücklich falsches mitBenutzer macht einen Menschen zum abgebildeten;
  // fehlt das Merkmal in der Antwort, bleibt es bei „Mensch“.
  function lesbareArt(person) {
    const mitBenutzer = person.mitBenutzer !== false;
    return kanbanE.personen.chipFuer(person.art, mitBenutzer).text;
  }

  kanbanE.personenAuswahl = { binde: binde };
}());
