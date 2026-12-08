// Das Thema vor dem ersten Zeichnen (R00099, ADR-0060 Entscheidung 2). Läuft als erstes Skript im <head>, ohne defer: der Browser zeichnet erst danach.
// Der Gerätespiegel `kanbanE.anzeige` ist Eingabe aus fremder Hand (Benutzer, Erweiterungen, ein früherer Stand): Länge vor JSON.parse, dann nur eines
// der drei Wörter. Gesetzt wird nur data-theme am Wurzelelement, entweder „light“ oder „dark“ aus der festen Zuordnung unten, nie ein Text des Spiegels.
(function () {
  "use strict";

  const kanbanE = window.kanbanE = window.kanbanE || {};
  const SCHLUESSEL = "kanbanE.anzeige";
  const HOECHSTLAENGE = 256;
  const WOERTER = ["system", "hell", "dunkel"];

  // Die Zuordnung ist ein switch, kein Objektliteral: ein Wert wie „constructor“ oder „__proto__“ findet keinen vererbten Eintrag.
  function attributFuer(wort) {
    switch (wort) {
      case "hell":
        return "light";
      case "dunkel":
        return "dark";
      default:
        return null;
    }
  }

  function istWort(wert) {
    return typeof wert === "string" && WOERTER.includes(wert);
  }

  // Liefert eines der drei Wörter oder null: nichts Lesbares, zu lang, keine Gestalt {thema}, ein Wert außerhalb der Menge.
  function liesSpiegel(roh) {
    if (typeof roh !== "string" || roh.length > HOECHSTLAENGE) {
      return null;
    }

    try {
      const satz = JSON.parse(roh);
      const hatGestalt = satz !== null && typeof satz === "object" && !Array.isArray(satz) && Object.prototype.hasOwnProperty.call(satz, "thema");
      if (hatGestalt && istWort(satz.thema)) {
        return satz.thema;
      }
    } catch (fehler) {
      // Kaputter Text: wie ein fehlender Spiegel, das System entscheidet.
    }

    return null;
  }

  function wendeAn(wort) {
    const attribut = attributFuer(wort);
    if (attribut === null) {
      document.documentElement.removeAttribute("data-theme");
      return;
    }

    document.documentElement.setAttribute("data-theme", attribut);
  }

  function liesGeraet() {
    try {
      return liesSpiegel(window.localStorage.getItem(SCHLUESSEL));
    } catch (fehler) {
      return null;
    }
  }

  kanbanE.thema = { SCHLUESSEL: SCHLUESSEL, WOERTER: WOERTER, attributFuer: attributFuer, istWort: istWort, liesSpiegel: liesSpiegel, wendeAn: wendeAn };

  const gewaehlt = liesGeraet();
  if (gewaehlt !== null) {
    wendeAn(gewaehlt);
  }
}());
