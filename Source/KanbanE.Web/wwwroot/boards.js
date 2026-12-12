(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function zeile(board) {
    const gueltig = kanbanE.boardEintrag.istGueltigerSlug(board.slug);
    const rollen = { administrator: "Administrator", bearbeiten: "Bearbeiter", eingeladen: "Eingeladen" };
    return {
      titel: board.titel,
      ziel: gueltig ? "#/board/" + board.slug : null,
      adresse: gueltig ? "Adresse: " + board.slug : "",
      daten: {
        "Eigene Rolle": board.ueberSuperadmin ? "über Superadmin" : rollen[board.rolle],
        "Karten gesamt": board.karten,
        "Zuletzt benutzt": letzteNutzung(board.zuletztBenutztAm),
        Nummernkreis: board.kennung
      }
    };
  }

  function letzteNutzung(zeitpunkt) {
    if (!zeitpunkt) return "Nie benutzt";
    const datum = new Date(zeitpunkt);
    const tag = datum.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
    const uhrzeit = datum.toLocaleTimeString("de-DE", { hour: "2-digit", minute: "2-digit" });
    return `${tag}, ${uhrzeit}`;
  }

  function begrenze(text) {
    return Array.from(text.replace(/\p{Cc}/gu, "")).slice(0, 100).join("");
  }

  function abfrage(text, sortierung, seite) {
    const q = begrenze(text).trim();
    const reihenfolge = q ? { q } : { sortierung };
    return new URLSearchParams({ zustand: "aktiv", ...reihenfolge, seite, proSeite: 25 }).toString();
  }

  const element = id => document.getElementById("boards-" + id);
  let ansicht = null;

  function istRoute() {
    return location.hash.split("?")[0] === "#/boards";
  }

  function zeige() {
    kanbanE.seite.zeigeNur(["boards-seite"]);
    kanbanE.seite.setzeZustand("angemeldet");
    kanbanE.seite.setzeTitel("Boardübersicht");
    kanbanE.boardAnlegen.nenneKeinBoard();
    element("titel").focus();
    ansicht = {};
    lade(ansicht);
  }

  function verwirf() {
    ansicht = null;
    element("seite").hidden = true;
    element("archiv").textContent = "Archiviert";
  }

  async function lade(sicht) {
    const antwort = await kanbanE.seite.frage("/api/board-uebersicht?" + abfrage("", "zuletzt", 1));
    if (sicht !== ansicht || !istRoute()) return;
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }
    if (antwort.status === 200) element("archiv").textContent = `Archiviert (${antwort.inhalt.archivierte})`;
  }

  kanbanE.boards = { zeile, abfrage, istRoute, zeige, verwirf };
}());
