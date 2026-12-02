(function () {
  "use strict";

  const LINKZUSATZ = " (öffnet in einem neuen Tab)";

  // Die eine Senke für Renderer-Ausgabe (A00083, ADR-0048 Festlegung 6): sie nimmt Rohtext, nie HTML, und ruft den Renderer
  // selbst. Wirft er, steht der Rohtext als Text da und die Senke meldet false; kein Rest der vorigen Ausgabe bleibt.
  function zeige(zielDomElement, text, ueberschriftstufe) {
    try {
      zielDomElement.innerHTML = window.markdownHtml(text, ueberschriftstufe);
    } catch (fehler) {
      zielDomElement.textContent = text;
      return false;
    }

    zielDomElement.querySelectorAll("a").forEach(ergaenzeLinkzusatz);
    return true;
  }

  function ergaenzeLinkzusatz(linkDomElement) {
    const zusatzDomElement = document.createElement("span");
    zusatzDomElement.className = "nur-ansage";
    zusatzDomElement.textContent = LINKZUSATZ;
    linkDomElement.append(zusatzDomElement);
  }

  window.kanbanE.markdownSenke = { zeige: zeige };
}());
