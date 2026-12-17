(function () {
  "use strict";

  // R00165 (I0074, F0153, A00178): das Schloss an der Karte, der Zugang „Reservierungen (n)“ im Kopf des Boards und das Fenster mit der Liste samt „Freigeben“.
  // Alles Fremde (Name, Kürzel, Titel, Kennung der Instanz) geht nur über textContent oder setAttribute ins DOM (X00013); Linkziele entstehen nur aus der Aufgaben-Guid;
  // Meldungen sind feste Wortlaute, nie der Körper einer Antwort. Die Sicht rechnet nichts aus: ob eine Reservierung lebt, entscheidet der Server beim Nachlesen.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const seitengroesse = 50;
  const kleinsterAbstandDesAblaufsInMillisekunden = 30000;
  const frageFrist = 15000;
  const guidform = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
  const schlosspfad = "M4 6V4a3 3 0 0 1 6 0v2M2 6h10v6H2z";
  const zugangDomElement = document.getElementById("reservierungen-zugang");
  const fensterDomElement = document.getElementById("reservierungen-fenster");
  const inhaltDomElement = document.getElementById("reservierungen-inhalt");
  const schliessenDomElement = document.getElementById("reservierungen-schliessen");
  const ansageDomElement = document.getElementById("reservierungen-ansage");
  const tage = new Intl.DateTimeFormat("de-DE", { timeZone: "Europe/Berlin", year: "numeric", month: "2-digit", day: "2-digit" });
  const uhrzeiten = new Intl.DateTimeFormat("de-DE", { timeZone: "Europe/Berlin", hour: "2-digit", minute: "2-digit", hourCycle: "h23" });

  let sicht = null;
  let meldungstext = "";
  let ablauf = null;

  // Zeit heute nur als „14:05“, sonst „14.12.2026 14:05“, in der Ortszeit Berlins.
  function formatiereZeit(text, jetzt = new Date()) {
    const zeitpunkt = new Date(text);
    if (Number.isNaN(zeitpunkt.getTime())) return "";
    const uhrzeit = uhrzeiten.format(zeitpunkt);
    if (tage.format(zeitpunkt) === tage.format(jetzt)) return uhrzeit;
    return tage.format(zeitpunkt) + " " + uhrzeit;
  }

  function beschreibe(reservierung) {
    return "Reserviert von " + reservierung.person.name + " (" + reservierung.person.kuerzel + ") · Instanz " + reservierung.instanz +
      " · seit " + formatiereZeit(reservierung.beginn) + " · läuft ab " + formatiereZeit(reservierung.laeuftAb);
  }

  function baueSchloss(reservierung) {
    const schlossDomElement = document.createElement("span");
    schlossDomElement.className = "rv-schloss";
    schlossDomElement.setAttribute("role", "img");
    const beschreibung = beschreibe(reservierung);
    schlossDomElement.setAttribute("title", beschreibung);
    schlossDomElement.setAttribute("aria-label", beschreibung);
    const namensraum = "http://www.w3.org/2000/svg";
    const symbolDomElement = document.createElementNS(namensraum, "svg");
    symbolDomElement.setAttribute("width", "16");
    symbolDomElement.setAttribute("height", "16");
    symbolDomElement.setAttribute("viewBox", "0 0 14 14");
    symbolDomElement.setAttribute("stroke", "currentColor");
    symbolDomElement.setAttribute("stroke-width", "2");
    symbolDomElement.setAttribute("fill", "none");
    symbolDomElement.setAttribute("aria-hidden", "true");
    const pfadDomElement = document.createElementNS(namensraum, "path");
    pfadDomElement.setAttribute("d", schlosspfad);
    symbolDomElement.append(pfadDomElement);
    schlossDomElement.append(symbolDomElement, document.createTextNode(reservierung.person.kuerzel));
    return schlossDomElement;
  }

  // Die Zeile der Karte: ohne Reservierung entfällt sie (reservierung ist null).
  function fuegeSchlossAn(karteDomElement, reservierung) {
    if (reservierung === null || typeof reservierung !== "object" || reservierung === undefined) return;
    karteDomElement.append(baueSchloss(reservierung));
  }

  function darfFreigeben() {
    const recht = sicht === null ? "" : sicht.liesRecht();
    return recht === "bearbeiten" || recht === "administrator";
  }

  function zeigeZugang() {
    if (sicht === null) {
      zugangDomElement.hidden = true;
      return;
    }

    zugangDomElement.hidden = false;
    zugangDomElement.textContent = sicht.anzahl === null ? "Reservierungen" : "Reservierungen (" + sicht.anzahl + ")";
  }

  function sagAn(text) {
    ansageDomElement.textContent = "";
    ansageDomElement.textContent = text;
  }

  function oeffneBoard(kontext) {
    schliesseBoard();
    sicht = { slug: kontext.slug, liesRecht: kontext.liesRecht, nummerAlsText: kontext.nummerAlsText, liesSpaltenNach: kontext.liesSpaltenNach, zeilen: [], anzahl: null, weiter: null,
      zustand: "laedt", lesung: 0, laeuft: false, nochmal: false, sendet: null, letzterAblauflauf: 0, weitereLaedt: false, weitereFehler: false };
    meldungstext = "";
    zeigeZugang();
    liesErste();
  }

  function schliesseBoard() {
    window.clearTimeout(ablauf);
    ablauf = null;
    if (fensterDomElement.open) fensterDomElement.close();
    sicht = null;
    meldungstext = "";
    ansageDomElement.textContent = "";
    zeigeZugang();
  }

  function sichtGilt(gelesen) {
    return sicht !== null && sicht === gelesen;
  }

  // Je Sicht höchstens eine Lesung gleichzeitig: kommt während einer Lesung ein weiterer Anlass, läuft danach eine einzige weitere; die jüngste Antwort gewinnt.
  async function liesErste() {
    const gelesen = sicht;
    if (gelesen === null) return;
    if (gelesen.laeuft) {
      gelesen.nochmal = true;
      return;
    }

    gelesen.laeuft = true;
    gelesen.nochmal = false;
    const antwort = await seite.frage(pfad(gelesen, null), undefined, frageFrist);
    gelesen.laeuft = false;
    if (!sichtGilt(gelesen)) return;
    uebernimmErste(gelesen, antwort);
    if (gelesen.nochmal && sichtGilt(gelesen)) liesErste();
  }

  function pfad(gelesen, nach) {
    let adresse = "/api/boards/" + encodeURIComponent(gelesen.slug) + "/reservierungen?limit=" + seitengroesse;
    if (nach !== null) adresse += "&nach=" + encodeURIComponent(nach);
    return adresse;
  }

  function istLesbar(inhalt) {
    return inhalt !== null && typeof inhalt === "object" && Number.isInteger(inhalt.anzahl) && Array.isArray(inhalt.reservierungen);
  }

  function uebernimmErste(gelesen, antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status !== 200 || !istLesbar(antwort.inhalt)) {
      gelesen.zustandVorFehler = gelesen.zustand;
      if (gelesen.zeilen.length === 0 || gelesen.zustand === "laedt") gelesen.zustand = "fehler";
      zeigeZugang();
      zeichne();
      return;
    }

    gelesen.zeilen = antwort.inhalt.reservierungen.filter(istZeile);
    gelesen.anzahl = antwort.inhalt.anzahl;
    gelesen.weiter = typeof antwort.inhalt.weiter === "string" ? antwort.inhalt.weiter : null;
    gelesen.zustand = "ok";
    zeigeZugang();
    zeichne();
    plane();
  }

  function istZeile(zeile) {
    return zeile !== null && typeof zeile === "object" && guidform.test(String(zeile.aufgabe)) && typeof zeile.titel === "string" &&
      zeile.reservierung !== null && typeof zeile.reservierung === "object" && typeof zeile.reservierung.instanz === "string" &&
      zeile.reservierung.person !== null && typeof zeile.reservierung.person === "object" && typeof zeile.reservierung.beginn === "string" &&
      typeof zeile.reservierung.laeuftAb === "string";
  }

  // Am frühesten Ablauf der gezeigten Schlösser wird einmal nachgelesen (frühestens 30 Sekunden nach dem letzten Nachlesen dieser Art); der Server entscheidet, ob es abgelaufen ist.
  function plane() {
    window.clearTimeout(ablauf);
    ablauf = null;
    if (sicht === null || sicht.zeilen.length === 0) return;
    const fruehester = Math.min(...sicht.zeilen.map(zeile => new Date(zeile.reservierung.laeuftAb).getTime()).filter(zeit => !Number.isNaN(zeit)));
    if (!Number.isFinite(fruehester)) return;
    const gelesen = sicht;
    const bisAblauf = Math.max(0, fruehester - Date.now()) + 500;
    const sperre = Math.max(0, gelesen.letzterAblauflauf + kleinsterAbstandDesAblaufsInMillisekunden - Date.now());
    ablauf = window.setTimeout(function () {
      if (!sichtGilt(gelesen)) return;
      gelesen.letzterAblauflauf = Date.now();
      gelesen.liesSpaltenNach();
      liesErste();
    }, Math.max(bisAblauf, sperre));
  }

  // Der Weckruf `aufgabe.geaendert` (und die Mengenform): die Liste wird nachgelesen, die Spalte liest die Boardsicht selbst.
  function beiWeckruf() {
    if (sicht !== null) liesErste();
  }

  function oeffneFenster() {
    if (sicht === null || fensterDomElement.open) return;
    kanbanE.maskenbausteine.oeffneDialog(fensterDomElement, schliessenDomElement);
    zeichne();
  }

  function schliesseFenster() {
    if (fensterDomElement.open) fensterDomElement.close();
    zugangDomElement.focus({ preventScroll: true });
  }

  function zeichne() {
    if (sicht === null || !fensterDomElement.open) return;
    const kinder = [];
    if (meldungstext !== "") kinder.push(baueText(meldungstext, "alert"));
    if (sicht.zustand === "laedt") {
      kinder.push(baueText("Reservierungen werden geladen …", "status"));
    } else if (sicht.zustand === "fehler") {
      kinder.push(baueText("Die Reservierungen konnten nicht geladen werden.", "alert"), baueKnopf("Erneut versuchen", beimErneutenVersuch));
    } else if (sicht.zeilen.length === 0) {
      kinder.push(baueText("Keine Reservierungen auf diesem Board.", "status"));
    } else {
      kinder.push(baueTabelle());
      if (sicht.weiter !== null) kinder.push(baueSeitenende());
    }

    const fokussiert = document.activeElement;
    const fokusstelle = fokussiert instanceof HTMLElement && inhaltDomElement.contains(fokussiert) ? fokussiert.dataset.aufgabe : undefined;
    inhaltDomElement.replaceChildren(...kinder);
    if (fokusstelle !== undefined) {
      inhaltDomElement.querySelector('button[data-aufgabe="' + fokusstelle + '"]')?.focus({ preventScroll: true });
    }
  }

  function baueText(text, rolle) {
    const absatzDomElement = document.createElement("p");
    absatzDomElement.className = "rv-text";
    absatzDomElement.setAttribute("role", rolle);
    absatzDomElement.textContent = text;
    return absatzDomElement;
  }

  function baueKnopf(text, beiKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "btn";
    knopfDomElement.textContent = text;
    knopfDomElement.addEventListener("click", beiKlick);
    return knopfDomElement;
  }

  function nummerText(zeile) {
    if (zeile.nummer === null || typeof zeile.nummer !== "object") return "";
    return sicht.nummerAlsText(zeile.nummer);
  }

  function baueTabelle() {
    const tabelleDomElement = document.createElement("table");
    tabelleDomElement.className = "rv-tabelle";
    const kopfDomElement = tabelleDomElement.createTHead().insertRow();
    ["Karte", "Person", "Instanz", "Seit", "Läuft ab"].forEach(function (name) {
      const zelleDomElement = document.createElement("th");
      zelleDomElement.scope = "col";
      zelleDomElement.textContent = name;
      kopfDomElement.append(zelleDomElement);
    });
    if (darfFreigeben()) {
      const freigabeDomElement = document.createElement("th");
      freigabeDomElement.scope = "col";
      const nameDomElement = document.createElement("span");
      nameDomElement.className = "nur-screen";
      nameDomElement.textContent = "Freigeben";
      freigabeDomElement.append(nameDomElement);
      kopfDomElement.append(freigabeDomElement);
    }

    const koerperDomElement = tabelleDomElement.createTBody();
    sicht.zeilen.forEach(zeile => koerperDomElement.append(baueZeile(zeile)));
    return tabelleDomElement;
  }

  function baueZelle(beschriftung, ...inhalte) {
    const zelleDomElement = document.createElement("td");
    zelleDomElement.dataset.beschriftung = beschriftung;
    zelleDomElement.append(...inhalte);
    return zelleDomElement;
  }

  function baueZeile(zeile) {
    const zeileDomElement = document.createElement("tr");
    const bild = zeile.reservierung;
    const nummer = nummerText(zeile);
    const linkDomElement = document.createElement("a");
    linkDomElement.className = "rv-link";
    linkDomElement.setAttribute("href", "#/board/" + encodeURIComponent(sicht.slug) + "/aufgabe/" + zeile.aufgabe);
    linkDomElement.textContent = nummer === "" ? zeile.titel : nummer + " " + zeile.titel;
    linkDomElement.addEventListener("click", () => fensterDomElement.close());
    const personDomElement = document.createElement("span");
    personDomElement.className = "rv-kurz";
    personDomElement.textContent = bild.person.name + " (" + bild.person.kuerzel + ")";
    personDomElement.setAttribute("title", personDomElement.textContent);
    const instanzDomElement = document.createElement("bdi");
    instanzDomElement.className = "rv-kurz";
    instanzDomElement.textContent = bild.instanz;
    instanzDomElement.setAttribute("title", bild.instanz);
    zeileDomElement.append(baueZelle("Karte", linkDomElement), baueZelle("Person", personDomElement), baueZelle("Instanz", instanzDomElement),
      baueZelle("Seit", baueZeitpunkt(bild.beginn)), baueZelle("Läuft ab", baueZeitpunkt(bild.laeuftAb)));
    if (darfFreigeben()) zeileDomElement.append(baueZelle("", baueFreigabe(zeile, nummer)));
    return zeileDomElement;
  }

  function baueZeitpunkt(text) {
    const zeitDomElement = document.createElement("time");
    zeitDomElement.setAttribute("datetime", text);
    zeitDomElement.textContent = formatiereZeit(text);
    return zeitDomElement;
  }

  function baueFreigabe(zeile, nummer) {
    const knopfDomElement = baueKnopf("Freigeben", () => gibFrei(zeile));
    knopfDomElement.dataset.aufgabe = zeile.aufgabe;
    knopfDomElement.setAttribute("aria-label", "Reservierung an " + (nummer === "" ? "der Karte" : nummer) + " freigeben");
    if (sicht.sendet !== null) {
      knopfDomElement.disabled = true;
      if (sicht.sendet === zeile.aufgabe) knopfDomElement.textContent = "Gibt frei …";
    }

    return knopfDomElement;
  }

  function baueSeitenende() {
    const seitenendeDomElement = document.createElement("div");
    seitenendeDomElement.className = "rv-seite";
    const zaehlungDomElement = document.createElement("span");
    zaehlungDomElement.textContent = sicht.zeilen.length + " von " + sicht.anzahl;
    seitenendeDomElement.append(zaehlungDomElement, baueKnopf("Weitere laden", ladeWeitere));
    if (sicht.weitereFehler) seitenendeDomElement.prepend(baueText("Die Reservierungen konnten nicht geladen werden.", "alert"));
    return seitenendeDomElement;
  }

  function beimErneutenVersuch() {
    if (sicht === null) return;
    sicht.zustand = "laedt";
    zeichne();
    liesErste();
  }

  async function ladeWeitere() {
    const gelesen = sicht;
    if (gelesen === null || gelesen.weitereLaedt || gelesen.weiter === null) return;
    gelesen.weitereLaedt = true;
    gelesen.weitereFehler = false;
    const antwort = await seite.frage(pfad(gelesen, gelesen.weiter), undefined, frageFrist);
    gelesen.weitereLaedt = false;
    if (!sichtGilt(gelesen)) return;
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status !== 200 || !istLesbar(antwort.inhalt)) {
      gelesen.weitereFehler = true;
      zeichne();
      return;
    }

    const bekannte = new Set(gelesen.zeilen.map(zeile => zeile.aufgabe));
    gelesen.zeilen = gelesen.zeilen.concat(antwort.inhalt.reservierungen.filter(istZeile).filter(zeile => !bekannte.has(zeile.aufgabe)));
    gelesen.anzahl = antwort.inhalt.anzahl;
    gelesen.weiter = typeof antwort.inhalt.weiter === "string" ? antwort.inhalt.weiter : null;
    zeigeZugang();
    zeichne();
    plane();
  }

  // Freigeben sendet immer den Beginn, den dieser Mensch gesehen hat, unverändert (Zeichenkette aus der Antwort); der Zustand folgt der Antwort, nie vorher.
  async function gibFrei(zeile) {
    const gelesen = sicht;
    if (gelesen === null || gelesen.sendet !== null) return;
    gelesen.sendet = zeile.aufgabe;
    meldungstext = "";
    zeichne();
    const adresse = "/api/aufgaben/" + zeile.aufgabe + "/reservierung?beginn=" + encodeURIComponent(zeile.reservierung.beginn);
    const antwort = await seite.frage(adresse, { method: "DELETE" }, frageFrist);
    if (!sichtGilt(gelesen)) return;
    gelesen.sendet = null;
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 204) {
      nimmZeileWeg(gelesen, zeile);
      return;
    }

    meldungstext = meldungFuer(antwort);
    zeichne();
    if (antwort.status === 409 || antwort.status === 404) liesErste();
  }

  function meldungFuer(antwort) {
    const fehler = antwort.inhalt?.fehler;
    if (antwort.status === 409 && fehler === "reservierung.geaendert") {
      return "Die Reservierung hat sich inzwischen geändert. Es wurde nichts freigegeben, die Liste ist aktualisiert.";
    }

    if (antwort.status === 409) return "Die Karte ist inzwischen an eine andere Instanz vergeben. Die Liste ist aktualisiert.";
    if (antwort.status === 403) return "Du darfst auf diesem Board keine Reservierungen freigeben.";
    if (antwort.status === 404) return "Diese Karte gibt es auf dem Board nicht mehr.";
    if (antwort.status === 0) return "Das Freigeben konnte nicht bestätigt werden. Die Reservierung kann trotzdem freigegeben sein.";
    return "Die Reservierung konnte nicht freigegeben werden.";
  }

  function nimmZeileWeg(gelesen, zeile) {
    const index = gelesen.zeilen.findIndex(andere => andere.aufgabe === zeile.aufgabe);
    const nummer = nummerText(zeile);
    gelesen.zeilen.splice(index, 1);
    gelesen.anzahl = Math.max(0, gelesen.anzahl - 1);
    zeigeZugang();
    zeichne();
    sagAn("Reservierung an " + (nummer === "" ? "der Karte" : nummer) + " „" + zeile.titel + "“ freigegeben.");
    const naechste = gelesen.zeilen[Math.min(index, gelesen.zeilen.length - 1)];
    const naechsterKnopf = naechste === undefined ? null : inhaltDomElement.querySelector('button[data-aufgabe="' + naechste.aufgabe + '"]');
    if (naechsterKnopf !== null) {
      naechsterKnopf.focus({ preventScroll: true });
    } else {
      if (fensterDomElement.open) fensterDomElement.close();
      zugangDomElement.focus({ preventScroll: true });
    }

    gelesen.liesSpaltenNach();
    liesErste();
  }

  zugangDomElement.addEventListener("click", oeffneFenster);
  schliessenDomElement.addEventListener("click", schliesseFenster);
  fensterDomElement.addEventListener("cancel", function (ereignis) {
    ereignis.preventDefault();
    schliesseFenster();
  });
  kanbanE.maskenbausteine.halteFokusImDialog(fensterDomElement);
  kanbanE.boardReservierungen = { fuegeSchlossAn, oeffneBoard, schliesseBoard, beiWeckruf, formatiereZeit };
}());
