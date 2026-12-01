(function () {
  "use strict";

  const kanbanE = window.kanbanE = window.kanbanE || {};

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
        .filter(kandidatDomElement => !kandidatDomElement.disabled && !kandidatDomElement.closest("[hidden]"));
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
  kanbanE.maskenbausteine = { baueSeitenwaehler, oeffneDialog, schliesseDialog, halteFokusImDialog, bildeFehlermeldung };
}());
