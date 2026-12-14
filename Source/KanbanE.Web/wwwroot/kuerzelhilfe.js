(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const dialogDomElement = document.getElementById("kuerzelhilfe");
  const gruppenDomElement = document.getElementById("kuerzelhilfe-gruppen");

  function oeffne() {
    if (dialogDomElement.open) return;
    const geltende = kanbanE.tasten.geltende();
    if (!geltende) return;
    document.getElementById("kuerzelhilfe-ort").textContent = geltende.titel;
    gruppenDomElement.replaceChildren();
    try {
      zeichneGruppe("Hier", geltende.eintraege.filter(e => e.quelle === "hier"));
      zeichneGruppe("Überall", geltende.eintraege.filter(e => e.quelle === "ueberall"));
    } catch {
      gruppenDomElement.textContent = "Die Kürzel konnten nicht angezeigt werden.";
    }
    dialogDomElement.showModal();
    kanbanE.tasten.oeffneFenster(dialogDomElement.id);
    dialogDomElement.scrollTop = 0;
  }

  function zeichneGruppe(titel, eintraege) {
    if (!eintraege.length) return;
    const titelDomElement = document.createElement("h3");
    titelDomElement.textContent = titel;
    const listeDomElement = document.createElement("ul");
    listeDomElement.setAttribute("role", "list");
    for (const eintrag of eintraege) listeDomElement.append(zeile(eintrag));
    gruppenDomElement.append(titelDomElement, listeDomElement);
  }

  function zeile(eintrag) {
    const zeileDomElement = document.createElement("li");
    const tastenDomElement = document.createElement("span");
    tastenDomElement.className = "tasten";
    tastenDomElement.setAttribute("aria-hidden", "true");
    for (const taste of eintrag.kombination.split(" ")) {
      if (tastenDomElement.childElementCount) tastenDomElement.append(" dann ");
      const tasteDomElement = document.createElement("kbd");
      tasteDomElement.setAttribute("aria-hidden", "true");
      tasteDomElement.textContent = tastenname(taste);
      tastenDomElement.append(tasteDomElement);
    }
    let text = eintrag.text;
    if (eintrag.imWidget) text += " (im Bedienelement)";
    zeileDomElement.textContent = text;
    zeileDomElement.setAttribute("aria-label", text + ", Kürzel " + tastenDomElement.textContent);
    zeileDomElement.append(tastenDomElement);
    return zeileDomElement;
  }

  function tastenname(taste) {
    const namen = { Escape: "Esc", ArrowDown: "↓", ArrowUp: "↑", ArrowLeft: "←", ArrowRight: "→",
      Space: "Leertaste", Home: "Pos1", End: "Ende" };
    return namen[taste] || taste;
  }

  function schliesse() {
    kanbanE.tasten.schliesseFenster(dialogDomElement.id);
    dialogDomElement.close();
    if (document.activeElement !== document.body && !dialogDomElement.contains(document.activeElement)) return;
    const zielDomElement = document.querySelector("dialog[open]") || document.getElementById("main");
    zielDomElement.focus();
  }

  dialogDomElement.addEventListener("cancel", function (ereignis) {
    ereignis.preventDefault();
    schliesse();
  });
  dialogDomElement.querySelector("button").addEventListener("click", schliesse);
  kanbanE.tasten.registriere({ ort: "*", kombination: "?", text: "Tastenkürzel zeigen", rang: Number.MAX_SAFE_INTEGER,
    auchImFenster: true, angeboten: () => !document.getElementById("hauptnavigation").hidden,
    aktion: function () {
      if (dialogDomElement.open) schliesse();
      else oeffne();
    } });
  kanbanE.kuerzelhilfe = { oeffne };
}());
