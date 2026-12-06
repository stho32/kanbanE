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
    benenneScrollhuellen(zielDomElement);
    return true;
  }

  // Die Zeilenform der einen Senke (R00051, Angriffsmatrix I0104 G2): Rohtext einer Teilaufgabe, nur die Marken innerhalb der Zeile
  // (Link, fett, kursiv, Code, durchgestrichen), nie ein Block. Sonst wie `zeige`.
  function zeigeZeile(zielDomElement, text) {
    try {
      zielDomElement.innerHTML = window.markdownInline(text);
    } catch (fehler) {
      zielDomElement.textContent = text;
      return false;
    }

    zielDomElement.querySelectorAll("a").forEach(ergaenzeLinkzusatz);
    return true;
  }

  // Der Text einer Zeile ohne Markdown-Zeichen für zugängliche Namen (Angriffsmatrix I0104 G5, E8): kein HTML, kein zweiter Weg in die
  // Seite — `markdownOhneMarken` liefert maskierten Text, hier wieder zu Zeichen gemacht, damit `setAttribute` „&“ und „<“ wörtlich trägt.
  function klartext(text) {
    return window.markdownOhneMarken(text).replace(/&(?:lt|gt|quot|amp);/g, function (maske) {
      return { "&lt;": "<", "&gt;": ">", "&quot;": '"', "&amp;": "&" }[maske];
    });
  }

  function benenneScrollhuellen(zielDomElement) {
    for (const [selektor, name] of [[".md-tab", "Tabelle"], ["pre", "Codeblock"]]) {
      for (const huelleDomElement of zielDomElement.querySelectorAll(selektor)) {
        huelleDomElement.tabIndex = 0;
        huelleDomElement.setAttribute("role", "region");
        huelleDomElement.setAttribute("aria-label", name);
      }
    }
  }

  function ergaenzeLinkzusatz(linkDomElement) {
    const zusatzDomElement = document.createElement("span");
    zusatzDomElement.className = "nur-ansage";
    zusatzDomElement.textContent = LINKZUSATZ;
    linkDomElement.append(zusatzDomElement);
  }

  function zeichneMitFokus(bereichDomElement, zeichne, findeErsatzziel) {
    const fokus = merkeFokus(bereichDomElement);
    zeichne();
    if (fokus === null) return;

    let zielDomElement = fokuszieleMitSchluessel(bereichDomElement, fokus.schluessel)[fokus.vorkommen];
    if (zielDomElement === undefined) zielDomElement = findeErsatzziel();
    if (zielDomElement === null) return;

    zielDomElement.focus({ preventScroll: true });
    zielDomElement.scrollIntoView({ block: "nearest", inline: "nearest" });
  }

  function merkeFokus(bereichDomElement) {
    const aktivDomElement = document.activeElement;
    if (aktivDomElement === bereichDomElement || !bereichDomElement.contains(aktivDomElement)) return null;

    const schluessel = inhaltsschluessel(aktivDomElement);
    const vorkommen = fokuszieleMitSchluessel(bereichDomElement, schluessel).indexOf(aktivDomElement);
    return { schluessel, vorkommen };
  }

  function fokuszieleMitSchluessel(bereichDomElement, schluessel) {
    const kandidaten = bereichDomElement.querySelectorAll("a[href], .md-tab[tabindex], pre[tabindex]");
    return Array.from(kandidaten).filter(kandidatDomElement => inhaltsschluessel(kandidatDomElement) === schluessel);
  }

  function inhaltsschluessel(zielDomElement) {
    return JSON.stringify([zielDomElement.tagName, zielDomElement.getAttribute("href"), zielDomElement.textContent]);
  }

  window.kanbanE.markdownSenke = { zeige, zeigeZeile, klartext, zeichneMitFokus };
}());
