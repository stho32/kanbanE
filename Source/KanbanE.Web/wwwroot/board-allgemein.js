(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const boardTitel = kanbanE.boardTitel;
  kanbanE.navigation.registriereZiel({ id: "einrichten", text: "Einrichten", kuerzel: "g e", rang: 30,
    hash: ({ slug }) => "#/board/" + encodeURIComponent(slug) + "/allgemein",
    sichtbar: ({ slug, recht }) => Boolean(slug) && recht === "administrator" });

  const routenmuster = /^#\/board\/([^/]+)\/allgemein$/;
  const element = id => document.getElementById("allgemein-" + id);
  const feldDomElement = element("titel");
  const formularDomElement = element("formular");
  const ueberschriftDomElement = element("ueberschrift");
  const statusDomElement = element("status");
  const nichtSichtbar = "Unter dieser Adresse gibt es kein Board, das du sehen kannst.";
  const keinRecht = "Du darfst den Titel dieses Boards nicht ändern.";
  let ansicht = null;

  element("archivieren").addEventListener("click", ereignis => {
    if (ansicht && gilt(ansicht) && !element("archivzeile").hidden) {
      kanbanE.archivDialog.oeffne(ansicht.slug, ansicht.titel, ereignis.currentTarget);
    }
  });

  element("loeschen").addEventListener("click", ereignis => {
    if (!ansicht || !gilt(ansicht) || element("loeschzeile").hidden) return;
    element("loeschfehler").textContent = "";
    kanbanE.boardLoeschen.oeffne(ansicht.slug, ansicht.titel, ereignis.currentTarget, kanbanE.archiv.zeigeGeloescht,
      text => { element("loeschfehler").textContent = text; }, () => ueberschriftDomElement);
  });

  function istRoute() {
    return routenmuster.test(window.location.hash);
  }

  function zeige(titelentwurf) {
    const treffer = routenmuster.exec(window.location.hash);
    if (!treffer) return;

    verwirf();
    ansicht = { slug: liesSlug(treffer[1]), titel: null, hatTitelBearbeitet: false,
      speichert: false, mussNachlesen: false, schliesseStrom: null };
    seite.zeigeNur(["allgemein"]);
    seite.setzeZustand("angemeldet");
    seite.setzeTitel("Allgemein");
    kanbanE.boardAnlegen.nenneKeinBoard();
    ueberschriftDomElement.focus();
    lade(ansicht, titelentwurf);
  }

  function liesSlug(roh) {
    try {
      return decodeURIComponent(roh);
    } catch (fehler) {
      return "";
    }
  }

  function verwirf() {
    // Der Verweis „Zum Board“ trägt den Slug; beim Sitzungsende verliert er ihn (jede Anzeige setzt ihn neu).
    element("zum-board").removeAttribute("href");
    ansicht?.schliesseStrom?.();
    ansicht = null;
    document.getElementById("allgemein").hidden = true;
    element("navigation").hidden = true;
    element("entwurf").hidden = true;
    element("kopie").value = "";
    formularDomElement.hidden = true;
    element("duplizierzeile").hidden = true;
    element("archivzeile").hidden = true;
    element("archivfehler").textContent = "";
    element("loeschzeile").hidden = true;
    element("loeschfehler").textContent = "";
    kanbanE.boardLoeschen.verwirf();
    kanbanE.archivDialog.verwirf();
    element("neuladen").hidden = true;
    element("boardauswahl").hidden = true;
    element("zum-board").hidden = true;
    feldDomElement.value = "";
    element("live").textContent = "";
    setzeStatus("");
    leereFehler();
    setzeSendesperre(false);
  }

  function gilt(kontext) {
    return ansicht === kontext && istRoute() && kontext.hash === window.location.hash;
  }

  async function lade(kontext, titelentwurf) {
    kontext.hash = window.location.hash;
    element("neuladen").hidden = true;
    element("fehler").textContent = "";
    ueberschriftDomElement.focus();
    setzeStatus("Boardtitel wird geladen …");
    const antwort = await boardTitel.lies(kontext.slug);
    if (!gilt(kontext)) return;

    setzeStatus("");
    if (!pruefeSichtbarenTitel(kontext, antwort)) return;

    uebernimmTitel(kontext, antwort.inhalt.titel);
    setzeTitelfeldNachLaden(kontext, titelentwurf);
    element("slug").textContent = kontext.slug;
    element("nummer").textContent = kontext.slug + "#12";
    boardTitel.zeigeEinrichtenNavigation(element("navigation"), kontext.slug, "allgemein");
    formularDomElement.hidden = false;
    element("duplizierzeile").hidden = false;
    element("archivzeile").hidden = false;
    element("loeschzeile").hidden = false;
    abonniereTitel(kontext);
  }

  function setzeTitelfeldNachLaden(kontext, titelentwurf) {
    kontext.hatTitelBearbeitet = titelentwurf?.hash === kontext.hash;
    if (kontext.hatTitelBearbeitet) {
      feldDomElement.value = titelentwurf.wert;
    } else {
      feldDomElement.value = kontext.titel;
    }
  }

  function pruefeSichtbarenTitel(kontext, antwort) {
    if (antwort.status === 401) {
      zeigeAnmeldungMitTitelentwurf(kontext);
      return false;
    }

    if (antwort.status === 404) {
      sperre(kontext, nichtSichtbar, false, holeEntwurf(kontext));
      return false;
    }

    if (!boardTitel.istBoardstand(antwort, kontext.slug)) {
      element("fehler").textContent = "Der Boardtitel konnte nicht geladen werden.";
      element("neuladen").hidden = false;
      element("neuladen").focus();
      return false;
    }

    if (antwort.inhalt.recht !== "administrator") {
      sperre(kontext, keinRecht, true, holeEntwurf(kontext));
      return false;
    }

    return true;
  }

  function holeEntwurf(kontext) {
    if (kontext.hatTitelBearbeitet) return feldDomElement.value;
    return undefined;
  }

  function zeigeAnmeldungMitTitelentwurf(kontext) {
    const wert = holeEntwurf(kontext);
    const anmeldename = kanbanE.anmeldung.anmeldename();
    if (wert === undefined || !anmeldename) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    kanbanE.anmeldung.zeigeAnmeldeseite({ hash: kontext.hash, anmeldename, wert });
  }

  function abonniereTitel(kontext) {
    const liesNach = boardTitel.nachlesen(kontext.slug,
      () => gilt(kontext) && !formularDomElement.hidden && !kontext.speichert,
      antwort => uebernimmFremdenStand(kontext, antwort));
    kontext.entwerteLesung = liesNach;
    kontext.liesNach = function () {
      if (kontext.speichert) {
        kontext.mussNachlesen = true;
        return;
      }
      liesNach();
    };
    kontext.schliesseStrom = kanbanE.strom.oeffne(kontext.slug, kontext.liesNach, () => {}, {
      beiTitel: kontext.liesNach, beiRechten: kontext.liesNach, beiZugriffsende: kontext.liesNach
    });
  }

  function uebernimmFremdenStand(kontext, antwort) {
    if (antwort.status === 404 || antwort.status === 401) {
      pruefeSichtbarenTitel(kontext, antwort);
      return;
    }

    if (!boardTitel.istBoardstand(antwort, kontext.slug)) return;
    if (!pruefeSichtbarenTitel(kontext, antwort)) return;

    const neuerTitel = antwort.inhalt.titel;
    if (kontext.titel === neuerTitel) return;

    uebernimmTitel(kontext, neuerTitel);
    if (kontext.hatTitelBearbeitet) {
      element("live").textContent = "Der Titel wurde inzwischen in „" + neuerTitel + "“ geändert.";
    } else {
      feldDomElement.value = neuerTitel;
      element("live").textContent = "";
    }
  }

  async function speichere(ereignis) {
    ereignis.preventDefault();
    const kontext = ansicht;
    if (!kontext || !gilt(kontext) || kontext.speichert || formularDomElement.hidden) return;

    leereFehler();
    kontext.speichert = true;
    kontext.mussNachlesen = false;
    kontext.entwerteLesung();
    setzeSendesperre(true);
    setzeStatus("Titel wird gespeichert …");
    const rumpf = JSON.stringify({ titel: feldDomElement.value });
    const url = "/api/boards/" + encodeURIComponent(kontext.slug) + "/titel";
    const antwort = await seite.frage(url, { method: "PUT", headers: { "Content-Type": "application/json" }, body: rumpf });
    if (!gilt(kontext)) return;

    setzeSendesperre(false);
    kontext.speichert = false;
    zeigeSpeicherausgang(kontext, antwort);
    if (kontext.mussNachlesen && !formularDomElement.hidden) kontext.liesNach();
  }

  function zeigeSpeicherausgang(kontext, antwort) {
    setzeStatus("");
    if (boardTitel.istBoardstand(antwort, kontext.slug)) {
      bestaetigeTitel(kontext, antwort.inhalt.titel);
      return;
    }

    if (antwort.status === 401) {
      zeigeAnmeldungMitTitelentwurf(kontext);
      return;
    }

    if (antwort.status === 404) {
      sperre(kontext, nichtSichtbar, false, feldDomElement.value);
      return;
    }

    if (antwort.status === 403 && antwort.inhalt.fehler === "recht.fehlt") {
      sperre(kontext, keinRecht, true, feldDomElement.value);
      return;
    }

    zeigeSpeicherfehler(antwort);
  }

  function bestaetigeTitel(kontext, titel) {
    const warUnveraendert = kontext.titel === titel;
    uebernimmTitel(kontext, titel);
    kontext.hatTitelBearbeitet = false;
    feldDomElement.value = titel;
    element("live").textContent = "";
    if (warUnveraendert) {
      setzeStatus("Der Titel ist unverändert.");
    } else {
      setzeStatus("Titel gespeichert.", true);
    }
    feldDomElement.focus();
    element("speichern-erneut").hidden = true;
  }

  function uebernimmTitel(kontext, titel) {
    kontext.titel = titel;
    kanbanE.boardAnlegen.nenneBoard(kontext.slug, titel, "administrator");
    seite.setzeTitel("Allgemein – " + titel);
  }

  function zeigeSpeicherfehler(antwort) {
    const feldfehler = kanbanE.boardAnlegen.titelFehler(antwort.inhalt.fehler);
    if (antwort.status === 400 && feldfehler.amFeld) {
      element("feldfehler").textContent = feldfehler.text;
      feldDomElement.setAttribute("aria-invalid", "true");
      feldDomElement.focus();
      return;
    }

    const wiederholbar = antwort.status === 0 || antwort.status >= 500 || antwort.status === 200;
    element("fehler").textContent = speicherfehlertext(antwort.status, antwort.inhalt.fehler);
    const erneutDomElement = element("speichern-erneut");
    erneutDomElement.hidden = !wiederholbar;
    if (wiederholbar) {
      erneutDomElement.focus();
    } else {
      feldDomElement.focus();
      erneutDomElement.hidden = true;
    }
  }

  function speicherfehlertext(status, grund) {
    switch (status) {
      case 0: return "Das Speichern konnte nicht bestätigt werden. Der Titel kann trotzdem geändert worden sein.";
      case 403:
        if (grund === "anmeldung.sitzung-erforderlich") return "Melde dich im Browser an, um den Titel zu ändern.";
        return "Die Aktion wurde abgewiesen. Öffne kanbanE direkt und versuche es dort erneut.";
      case 413: return "Die Speicherdaten sind zu groß. Der Titel wurde nicht geändert.";
      case 415: return "Diese Speicherdaten werden nicht unterstützt. Der Titel wurde nicht geändert.";
      default:
        if (status >= 500 || status === 200) return "Der Server konnte das Speichern nicht bestätigen.";
        return "Die Änderung wurde abgewiesen. Der Titel wurde nicht geändert.";
    }
  }

  function sperre(kontext, text, istSichtbar, entwurf) {
    kanbanE.navigation.setzeBoard({});
    kontext.schliesseStrom?.();
    formularDomElement.hidden = true;
    element("duplizierzeile").hidden = true;
    element("archivzeile").hidden = true;
    element("loeschzeile").hidden = true;
    feldDomElement.value = "";
    element("navigation").hidden = true;
    element("live").textContent = "";
    element("fehler").textContent = text;
    element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);
    element("zum-board").hidden = !istSichtbar;
    element("boardauswahl").hidden = istSichtbar;
    if (istSichtbar && kontext.titel !== null) {
      kanbanE.boardAnlegen.nenneBoard(kontext.slug, kontext.titel, "");
    } else {
      kanbanE.boardAnlegen.nenneKeinBoard();
      seite.setzeTitel("Allgemein");
    }

    if (entwurf !== undefined) {
      element("entwurf").hidden = false;
      element("kopie").value = entwurf;
      element("kopie").focus();
    } else {
      ueberschriftDomElement.focus();
    }
  }

  function setzeSendesperre(sperren) {
    feldDomElement.readOnly = sperren;
    element("speichern").setAttribute("aria-disabled", String(sperren));
    element("speichern-erneut").setAttribute("aria-disabled", String(sperren));
  }

  function setzeStatus(text, istErfolg = false) {
    statusDomElement.classList.toggle("meldung", istErfolg);
    statusDomElement.classList.toggle("ok", istErfolg);
    statusDomElement.textContent = text;
  }

  function leereFehler() {
    element("fehler").textContent = "";
    element("feldfehler").textContent = "";
    feldDomElement.removeAttribute("aria-invalid");
  }

  element("duplizieren").addEventListener("click", ereignis => {
    if (!ansicht || !gilt(ansicht) || element("duplizierzeile").hidden) return;
    kanbanE.boardDuplizieren.oeffne(ansicht.slug, ansicht.titel, ereignis.currentTarget.id);
  });
  formularDomElement.addEventListener("submit", speichere);
  feldDomElement.addEventListener("input", function () {
    if (ansicht) ansicht.hatTitelBearbeitet = true;
    leereFehler();
  });
  element("neuladen").addEventListener("click", () => lade(ansicht));
  element("boardauswahl").addEventListener("click", ereignis => kanbanE.boardAnlegen.oeffneAuswahl(ereignis));
  kanbanE.boardAllgemein = { istRoute, zeige, verwirf };
  window.kanbanE.sitzungsende.registriere("boardAllgemein", verwirf);
}());
