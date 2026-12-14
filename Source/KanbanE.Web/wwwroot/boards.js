(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const maske = kanbanE.maskenbausteine;

  function zeilenaktionen({ rolle, ueberSuperadmin }, zustand) {
    if (rolle !== "administrator" && ueberSuperadmin !== true) return [];
    if (zustand === "archiviert") return ["Zurückholen", "Löschen …"];
    return ["Öffnen", "Einrichten", "Duplizieren …", "Archivieren …", "Löschen …"];
  }

  function zeile(board, zustand = "aktiv") {
    const imArchiv = zustand === "archiviert";
    if (imArchiv && !istArchiveintrag(board)) return null;
    const gueltig = kanbanE.boardEintrag.istGueltigerSlug(board.slug);
    const rollen = { administrator: "Administrator", bearbeiten: "Bearbeiter", eingeladen: "Eingeladen" };
    return {
      titel: board.titel,
      aktionen: gueltig ? zeilenaktionen(board, zustand) : [],
      vermerk: imArchiv ? archivierungszeit(board) : "",
      ziel: gueltig && !imArchiv ? "#/board/" + board.slug : null,
      adresse: gueltig ? "Adresse: " + board.slug : "",
      daten: {
        "Eigene Rolle": board.ueberSuperadmin ? "über Superadmin" : rollen[board.rolle],
        "Karten gesamt": board.karten,
        "Zuletzt benutzt": letzteNutzung(board.zuletztBenutztAm),
        Nummernkreis: board.kennung
      }
    };
  }

  function istArchiveintrag(board) {
    return board && kanbanE.boardEintrag.istGueltigerSlug(board.slug) &&
      typeof board.titel === "string" && Number.isInteger(board.karten) && board.karten >= 0 &&
      typeof board.archiviertVon?.kuerzel === "string" && typeof board.archiviertVon?.name === "string" &&
      typeof board.archiviertAm === "string" && Number.isFinite(Date.parse(board.archiviertAm));
  }

  function archivierungszeit(board) {
    const datum = new Date(board.archiviertAm);
    const tag = datum.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
    const uhrzeit = datum.toLocaleTimeString("de-DE", { hour: "2-digit", minute: "2-digit" });
    const person = board.archiviertVon;
    return `Archiviert von ${person.name} (${person.kuerzel}) am ${tag} um ${uhrzeit} Uhr`;
  }

  function letzteNutzung(zeitpunkt) {
    if (!zeitpunkt) return "Nie benutzt";
    const datum = new Date(zeitpunkt);
    const tag = datum.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
    const uhrzeit = datum.toLocaleTimeString("de-DE", { hour: "2-digit", minute: "2-digit" });
    return `${tag}, ${uhrzeit}`;
  }

  function begrenze(text) {
    return Array.from(text).filter(zeichen => !maske.hatSteuerzeichen(zeichen)).slice(0, 100).join("");
  }

  function abfrage(text, sortierung, seite, zustand = "aktiv") {
    const q = maske.kuerzeSuchtextrand(begrenze(text));
    const reihenfolge = q ? { q } : { sortierung };
    return new URLSearchParams({ zustand, ...reihenfolge, seite, proSeite: 25 }).toString();
  }

  const element = id => document.getElementById("boards-" + id);
  let ansicht = null;
  let archiviert = null;
  let verwirfAnlegen = null;

  function istRoute() {
    return ["#/boards", "#/archiv"].includes(location.hash.split("?")[0]);
  }

  function zeige() {
    verwirfAnlegen ??= bindeAnlegen();
    kanbanE.seite.zeigeNur(["boards-seite"]);
    kanbanE.seite.setzeZustand("angemeldet");
    kanbanE.seite.setzeTitel("Boardübersicht");
    kanbanE.boardAnlegen.nenneKeinBoard();
    for (const reiter of element("seite").querySelectorAll("nav a")) {
      if (reiter.hash === location.hash.split("?")[0]) reiter.setAttribute("aria-current", "page");
      else reiter.removeAttribute("aria-current");
    }
    element("titel").focus();
    element("suche").oninput = suche;
    element("sortierung").onchange = () => beginne();
    element("leeren").onclick = leereSuche;
    element("mehr").onclick = element("erneut").onclick = () => lade(ansicht);
    liesAdresse();
  }

  function verwirf() {
    verwirfAnlegen?.();
    melde("");
    element("aktionsfehler").hidden = true;
    element("aktionsfehler").textContent = "";
    window.clearTimeout(ansicht?.timer);
    ansicht = null;
    element("seite").hidden = true;
    element("archiv").textContent = "Archiviert";
    element("suche").value = "";
    leereListe();
  }

  function liesAdresse() {
    const { werte, seite } = maske.liesAdresswerte(location.hash.split("?").slice(1).join("?"));
    const wert = name => werte.get(name)?.length === 1 ? werte.get(name)[0] : "";
    // Boards erlauben 100 Codepunkte statt der 64 UTF-16-Einheiten anderer Masken.
    element("suche").value = begrenze(wert("q") || "");
    element("sortierung").value = wert("sortierung") === "titel" ? "titel" : "zuletzt";
    beginne(seite);
  }

  function merkeAdresse(sicht) {
    const werte = new URLSearchParams();
    if (sicht.text) werte.set("q", sicht.text);
    if (sicht.sortierung === "titel") werte.set("sortierung", "titel");
    if (sicht.geladen > 1) werte.set("seite", sicht.geladen);
    sicht.adresse = werte.size ? sicht.pfad + "?" + werte : sicht.pfad;
    history.replaceState(history.state, "", sicht.adresse);
  }

  function suche() {
    const feldDomElement = element("suche");
    feldDomElement.value = begrenze(feldDomElement.value);
    beginne(1, 150);
  }

  function leereSuche() {
    element("suche").value = "";
    element("suche").focus();
    beginne();
  }

  function leereListe() {
    kanbanE.menue.schliesse(false, element("liste"));
    element("liste").replaceChildren();
    element("status").textContent = "";
    element("fehler").textContent = "";
    for (const id of ["mehr", "erneut", "leer", "leeren"]) element(id).hidden = true;
  }

  function beginne(bis = 1, pause = 0, fokusziele = null) {
    window.clearTimeout(ansicht?.timer);
    leereListe();
    const text = maske.kuerzeSuchtextrand(element("suche").value);
    element("liste").setAttribute("aria-busy", "true");
    element("sortierfeld").hidden = text !== "";
    element("folge").hidden = text === "";
    const pfad = location.hash.split("?")[0];
    const zustand = pfad === "#/archiv" ? "archiviert" : "aktiv";
    const sicht = { pfad, zustand, fokusziele, text, sortierung: element("sortierung").value, geladen: 0, bis, adresse: location.hash };
    ansicht = sicht;
    if (bis === 1) merkeAdresse(sicht);
    if (pause) {
      sicht.timer = window.setTimeout(() => lade(sicht), pause);
    } else {
      lade(sicht);
    }
  }

  function aktuell(sicht) {
    return sicht && sicht === ansicht && sicht.adresse === location.hash && !element("seite").hidden;
  }

  async function lade(sicht) {
    if (!aktuell(sicht) || sicht.laedt) return;
    zeigeLaden(sicht, true);
    const query = abfrage(sicht.text, sicht.sortierung, sicht.geladen + 1, sicht.zustand);
    const antwort = await kanbanE.seite.frage("/api/board-uebersicht?" + query);
    if (!aktuell(sicht)) return;
    zeigeLaden(sicht, false);
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }
    if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.boards)) {
      zeigeFehler();
      return;
    }
    sicht.geladen++;
    zeichne(sicht, antwort.inhalt);
    if (antwort.inhalt.weiter && sicht.geladen < sicht.bis) {
      await lade(sicht);
    } else {
      merkeAdresse(sicht);
      stelleFokusHer(sicht.fokusziele);
      sicht.fokusziele = null;
    }
  }

  function zeigeLaden(sicht, laedt) {
    sicht.laedt = laedt;
    element("liste").setAttribute("aria-busy", String(laedt));
    element("fehler").textContent = "";
    element("mehr").setAttribute("aria-disabled", String(laedt));
    element("erneut").setAttribute("aria-disabled", String(laedt));
    const meldung = sicht.geladen ? "Weitere Boards werden geladen …" : "Boards werden geladen …";
    element("status").textContent = laedt ? meldung : "";
  }

  function zeigeFehler() {
    const hatFokus = document.activeElement === element("mehr");
    element("mehr").hidden = true;
    element("fehler").textContent = "Boards konnten nicht geladen werden.";
    element("erneut").hidden = false;
    if (hatFokus) element("erneut").focus();
  }

  function zeichne(sicht, inhalt) {
    const fokusFolgt = [element("mehr"), element("erneut")].includes(document.activeElement);
    element("archiv").textContent = `Archiviert (${inhalt.archivierte})`;
    const neu = inhalt.boards.map(board => baueZeile(board, sicht.zustand)).filter(Boolean);
    element("liste").append(...neu);
    element("erneut").hidden = true;
    element("mehr").hidden = !inhalt.weiter;
    const anzahl = element("liste").childElementCount;
    const imArchiv = sicht.zustand === "archiviert";
    element("leer").textContent = imArchiv ? "Kein archiviertes Board." : "Lege ein neues Board an, um loszulegen.";
    element("status").textContent = !anzahl && !sicht.text && imArchiv ? "" : beschreibeListe(anzahl, sicht.text);
    element("leer").hidden = anzahl !== 0 || !!sicht.text;
    element("leeren").hidden = anzahl !== 0 || !sicht.text;
    if (fokusFolgt) (neu[0]?.querySelector("a, button") || element("titel")).focus();
  }

  function beschreibeListe(anzahl, text) {
    if (!anzahl) return text ? `Keine Boards für „${text}“ gefunden.` : "Kein Board gefunden.";
    return anzahl === 1 ? "1 Board angezeigt" : `${anzahl} Boards angezeigt`;
  }

  function baueZeile(board, zustand) {
    const inhalt = zeile(board, zustand);
    if (!inhalt) return null;
    const { titel, ziel, adresse, daten, aktionen, vermerk } = inhalt;
    const zeileDomElement = document.createElement("li");
    const identitaetDomElement = document.createElement("div");
    const kopfDomElement = document.createElement("h2");
    const titelDomElement = mitText(ziel ? "a" : "bdi", titel);
    if (ziel) titelDomElement.href = ziel;
    if (ziel) titelDomElement.id = "boards-link-" + board.slug;
    kopfDomElement.append(titelDomElement);
    identitaetDomElement.append(kopfDomElement, mitText("p", adresse));
    if (vermerk) identitaetDomElement.append(mitText("p", vermerk));
    const datenDomElement = document.createElement("dl");
    for (const [name, wert] of Object.entries(daten)) {
      const feldDomElement = document.createElement("div");
      feldDomElement.append(mitText("dt", name), mitText("dd", wert));
      datenDomElement.append(feldDomElement);
    }
    zeileDomElement.append(identitaetDomElement, datenDomElement);
    if (aktionen.length) zeileDomElement.append(aktionsknopf(board, aktionen));
    return zeileDomElement;
  }

  function aktionsknopf(board, aktionen) {
    const anker = mitText("button", "Aktionen");
    anker.id = "boards-aktion-" + board.slug;
    anker.type = "button";
    anker.className = "btn";
    anker.setAttribute("aria-label", "Aktionen für " + board.titel);
    anker.setAttribute("aria-haspopup", "menu");
    anker.setAttribute("aria-expanded", "false");
    anker.onclick = () => {
      if (anker.getAttribute("aria-disabled") === "true") return;
      if (anker.getAttribute("aria-expanded") === "true") {
        kanbanE.menue.schliesse(true);
        return;
      }
      const eintraege = aktionen.map(text => ({ text, aktion: () => fuehreAus(text, board, anker) }));
      const ort = window.matchMedia("(width < 44rem)").matches ? anker.parentElement : document.body;
      kanbanE.menue.oeffne({ anker, eintraege, ort });
    };
    return anker;
  }

  function fuehreAus(text, board, anker) {
    const ziel = "#/board/" + board.slug;
    const beiFehler = (status, meldung) => zeigeAktionsfehler(anker, status, meldung);
    element("aktionsfehler").hidden = true;
    switch (text) {
      case "Zurückholen": holeZeileZurueck(board, anker); break;
      case "Öffnen": location.hash = ziel; break;
      case "Einrichten": location.hash = ziel + "/allgemein"; break;
      case "Duplizieren …":
        kanbanE.boardDuplizieren.oeffne(board.slug, board.titel, anker.id, folgt => aktualisiere(anker, folgt), beiFehler);
        break;
      case "Löschen …":
        kanbanE.boardLoeschen.oeffne(board.slug, board.titel, anker, (titel, folgt) => {
          melde(`Board „${titel}“ gelöscht.`);
          aktualisiere(anker, folgt);
        }, meldung => beiFehler(null, meldung), () => element("titel"), beiFehler);
        break;
      case "Archivieren …": kanbanE.archivDialog.oeffne(board.slug, board.titel, anker, nachArchivierung, beiFehler); break;
    }
  }

  // Nach dem Schreiben alle bisher geladenen Seiten neu lesen, auch bei aktiver Suche.
  function aktualisiere(anker, fokusFolgt = true) {
    const zeileDomElement = anker.closest("li");
    const nachbarn = [zeileDomElement?.nextElementSibling, zeileDomElement?.previousElementSibling];
    const ziele = [anker.id, zeileDomElement?.querySelector("a")?.id, ...nachbarn.map(zeile => zeile?.querySelector("a, button")?.id)];
    beginne(Math.max(1, ansicht.geladen), 0, fokusFolgt ? ziele : null);
  }

  function stelleFokusHer(ziele) {
    if (!ziele || document.activeElement !== document.body) return;
    const zielDomElement = ziele.map(id => document.getElementById(id)).find(Boolean);
    (zielDomElement || element("titel")).focus();
  }

  function melde(text, board = null) {
    element("oeffnen").hidden = true;
    element("oeffnen").removeAttribute("href");
    element("hinweis").hidden = !text;
    element("hinweistext").textContent = text;
    const knopfDomElement = element("rueckgaengig");
    knopfDomElement.hidden = !board;
    knopfDomElement.removeAttribute("aria-disabled");
    knopfDomElement.onclick = board ? () => holeZurueck(board) : null;
    archiviert = board;
  }

  function nachArchivierung(board, fokusFolgt) {
    melde(`Board „${board.titel}“ archiviert.`, board);
    aktualisiere(board.ausloeserDomElement, fokusFolgt);
  }

  async function holeZurueck(board) {
    const knopfDomElement = element("rueckgaengig");
    if (knopfDomElement.getAttribute("aria-disabled") === "true") return;
    knopfDomElement.setAttribute("aria-disabled", "true");
    element("hinweistext").textContent = "Wird zurückgeholt …";
    const antwort = await kanbanE.archiv.holeBoardZurueck(board.slug);
    if (archiviert !== board || !aktuell(ansicht)) return;
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }
    const fokusFolgt = document.activeElement === knopfDomElement;
    if (antwort.status === 200) {
      melde(`Board „${board.titel}“ ist wieder da.`);
      aktualisiere(board.ausloeserDomElement, fokusFolgt);
      return;
    }
    if ([403, 404].includes(antwort.status)) {
      zeigeAktionsfehler(board.ausloeserDomElement, antwort.status, "Du darfst dieses Board nicht zurückholen.");
      return;
    }
    melde("Das Zurückholen konnte nicht bestätigt werden. Bitte erneut versuchen.", board);
  }

  async function holeZeileZurueck(board, anker) {
    if (anker.getAttribute("aria-disabled") === "true") return;
    const sicht = ansicht;
    const zeileDomElement = anker.closest("li");
    zeileDomElement.querySelector(".rueckholfehler")?.remove();
    anker.setAttribute("aria-disabled", "true");
    anker.removeAttribute("aria-label");
    anker.textContent = "Wird zurückgeholt …";
    anker.focus();
    melde("");
    const antwort = await kanbanE.archiv.holeBoardZurueck(board.slug);
    if (!aktuell(sicht)) return;
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }
    const folgt = document.activeElement === anker;
    if (antwort.status === 403) {
      zeigeAktionsfehler(anker, 403, "Du darfst dieses Board nicht zurückholen.");
      return;
    }
    if (antwort.status === 200 || antwort.status === 404) {
      meldeRueckholung(board, antwort.status);
      aktualisiere(anker, folgt);
      return;
    }
    anker.removeAttribute("aria-disabled");
    anker.setAttribute("aria-label", "Aktionen für " + board.titel);
    anker.textContent = "Aktionen";
    zeigeRueckholfehler(board, anker, folgt);
  }

  function meldeRueckholung(board, status) {
    if (status === 404) {
      melde("Das Board ist nicht mehr im Archiv.");
      return;
    }
    melde(`Board „${board.titel}“ ist wieder da.`);
    const linkDomElement = element("oeffnen");
    linkDomElement.href = "#/board/" + encodeURIComponent(board.slug);
    linkDomElement.hidden = false;
  }

  function zeigeRueckholfehler(board, anker, folgt) {
    const gruppe = document.createElement("div");
    gruppe.className = "rueckholfehler";
    const meldung = mitText("p", kanbanE.archiv.rueckholfehler);
    meldung.setAttribute("role", "alert");
    const erneut = mitText("button", "Erneut versuchen");
    erneut.type = "button";
    erneut.className = "btn";
    erneut.onclick = () => holeZeileZurueck(board, anker);
    gruppe.append(meldung, erneut);
    anker.after(gruppe);
    if (folgt) erneut.focus();
  }

  function zeigeAktionsfehler(anker, status, text) {
    if ([403, 404].includes(status)) {
      melde("");
      aktualisiere(anker);
    }
    if (status === 404) text = "Das Board ist nicht mehr verfügbar. Die Liste wurde aktualisiert.";
    element("aktionsfehler").textContent = text;
    element("aktionsfehler").hidden = false;
  }

  function bindeAnlegen() {
    const dialogDomElement = element("dialog");
    const neuDomElement = element("neu");
    const formular = kanbanE.anlegeformular.binde("boards-neu-", {
      istOffen: () => dialogDomElement.open,
      beiErfolg: board => {
        dialogDomElement.close();
        location.hash = "#/board/" + board.slug;
      }
    });
    neuDomElement.onclick = () => maske.oeffneDialog(dialogDomElement, element("neu-titel"));
    function abbrechen() {
      if (formular.sendet()) return;
      maske.schliesseDialog(dialogDomElement, neuDomElement);
      formular.verwirf();
    }
    element("neu-abbrechen").onclick = abbrechen;
    dialogDomElement.oncancel = ereignis => {
      ereignis.preventDefault();
      abbrechen();
    };
    maske.halteFokusImDialog(dialogDomElement);
    return () => {
      if (dialogDomElement.open) dialogDomElement.close();
      formular.verwirf();
    };
  }

  function mitText(tag, text) {
    const textDomElement = document.createElement(tag);
    textDomElement.textContent = text;
    return textDomElement;
  }

  kanbanE.navigation.registriereZiel({ id: "boards", text: "Alle Boards", kuerzel: "g b", rang: 10,
    hash: "#/boards", sichtbar: () => true });

  kanbanE.boards = { zeile, abfrage, istRoute, zeige, verwirf };
  window.kanbanE.sitzungsende.registriere("boards", verwirf);
}());
