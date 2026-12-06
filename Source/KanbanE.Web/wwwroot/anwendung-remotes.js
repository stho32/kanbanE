(function () {
  "use strict";

  // Dialog „Remotes · <Name> (<Kürzel>)“ (R00058, I0205): die ganze Liste der Zuordnungen einer Anwendung, gesendet mit einem PUT. Der Browser prüft
  // keine Adresse und keinen Pfad; die Vorschau ist reine Verkettung von Basis und Pfad, jede Abweisung kommt vom Server und steht am betroffenen Feld.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const element = id => document.getElementById(id);
  const dialog = element("anwendung-remotes-dialog");
  const formular = dialog.querySelector("form");
  const zeilenliste = element("anwendung-remotes-zeilen");
  const meldungen = new Map([
    ["anwendung.pfad-ungueltig", "Trage einen relativen Git-Pfad ohne „..“ ein."],
    ["anwendung.remote-doppelt", "Wähle jeden Remote höchstens einmal."],
    ["anwendung.remote-unbekannt", "Dieser Remote ist nicht mehr verfügbar."],
    ["anwendung.klonquelle-ungueltig", "Wähle genau eine Zeile als Klonquelle."],
    ["anwendung.zuordnungen-zu-viele", "Mehr als 20 Zeilen sind nicht möglich."]
  ]);
  let aktion = null;
  let zaehler = 0;

  function init() {
    element("anwendung-remotes-hinzu").addEventListener("click", () => {
      if (!hinzufuegenGesperrt()) {
        fuegeZeileHinzu(null);
      }
    });
    formular.addEventListener("submit", sende);
    formular.addEventListener("input", aktualisiereVorschau);
    formular.addEventListener("change", aktualisiereVorschau);
    dialog.querySelector("[data-remotes-abbrechen]").addEventListener("click", brichAb);
    dialog.querySelector("[data-remotes-neuladen]").addEventListener("click", ladeRemotesNeu);
    dialog.addEventListener("cancel", brichAb);
  }

  async function oeffne(angaben) {
    if (aktion) {
      return;
    }

    aktion = { ...angaben, remotes: [], sendet: false, ladeKennung: ++zaehler };
    const kennung = aktion.ladeKennung;
    element("anwendung-remotes-titel").textContent = `Remotes · ${angaben.anwendung.name} (${angaben.anwendung.kuerzel})`;
    const notiz = element("anwendung-remotes-notiz");
    notiz.textContent = typeof angaben.anwendung.repository === "string" ? angaben.anwendung.repository : "Keine Notiz.";
    zeilenliste.replaceChildren();
    loescheFehler();
    setzeSendend(false);
    dialog.querySelector("[data-remotes-neuladen]").hidden = true;
    // Bis die Remotes da sind, gibt es nichts zu wählen: „Zeile hinzufügen“ wartet, der Fokus steht auf dem Titel.
    sperreHinzufuegen(true);
    dialog.showModal();
    element("anwendung-remotes-titel").focus();
    const antwort = await seite.frage("/api/git-remotes", { cache: "no-cache" });
    if (!aktion || aktion.ladeKennung !== kennung) {
      return;
    }

    if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.remotes)) {
      zeigeDialogfehler("Die Git-Remotes konnten nicht geladen werden. Schließe den Dialog und versuche es erneut.");
      return;
    }

    sperreHinzufuegen(false);
    element("anwendung-remotes-hinzu").focus();
    aktion.remotes = antwort.inhalt.remotes;
    for (const zuordnung of angaben.anwendung.remotes || []) {
      fuegeZeileHinzu(zuordnung, false);
    }

    aktualisiereVorschau();
  }

  // Bis die Remotes da sind, gibt es nichts zu wählen. aria-disabled statt disabled: der Knopf bleibt im Zugänglichkeitsbaum und in der Tab-Folge.
  function sperreHinzufuegen(gesperrt) {
    element("anwendung-remotes-hinzu").setAttribute("aria-disabled", String(gesperrt));
  }

  function hinzufuegenGesperrt() {
    return element("anwendung-remotes-hinzu").getAttribute("aria-disabled") === "true";
  }

  function fuegeZeileHinzu(zuordnung, fokussiere = true) {
    if (!aktion) {
      return;
    }

    const nummer = ++zaehler;
    const zeile = document.createElement("li");
    zeile.className = "anwendung-remotes-zeile";
    const auswahl = document.createElement("select");
    auswahl.className = "inp";
    auswahl.id = `anwendung-remote-${nummer}`;
    auswahl.dataset.feld = "remote";
    const pfad = document.createElement("input");
    pfad.className = "inp mono";
    pfad.type = "text";
    pfad.id = `anwendung-pfad-${nummer}`;
    pfad.dataset.feld = "pfad";
    pfad.autocomplete = "off";
    pfad.spellcheck = false;
    const klon = document.createElement("input");
    klon.type = "radio";
    klon.name = "anwendung-klonquelle";
    klon.id = `anwendung-klon-${nummer}`;
    klon.dataset.feld = "klon";
    const fehler = document.createElement("p");
    fehler.className = "signal-feldfehler";
    fehler.setAttribute("role", "alert");
    fehler.hidden = true;
    fehler.dataset.zeilenfehler = "";
    const entfernen = document.createElement("button");
    entfernen.type = "button";
    entfernen.className = "btn";
    entfernen.textContent = "Zeile entfernen";
    entfernen.addEventListener("click", () => entferneZeile(zeile));
    zeile.append(beschrifte("Remote", auswahl), beschrifte("Pfad", pfad), beschrifteRadio(klon), entfernen, fehler);
    zeilenliste.append(zeile);
    baueOptionen(auswahl, zuordnung ? zuordnung.remote : "");
    pfad.value = zuordnung ? zuordnung.pfad : "";
    klon.checked = Boolean(zuordnung && zuordnung.klonenVon);
    if (fokussiere) {
      auswahl.focus();
    }

    aktualisiereVorschau();
  }

  function beschrifte(text, eingabe) {
    const feld = document.createElement("div");
    feld.className = "feld";
    const label = document.createElement("label");
    label.htmlFor = eingabe.id;
    label.textContent = text;
    feld.append(label, eingabe);
    return feld;
  }

  function beschrifteRadio(eingabe) {
    const label = document.createElement("label");
    label.className = "anwendung-remotes-klon";
    label.append(eingabe, " klonen von");
    return label;
  }

  function baueOptionen(auswahl, gewaehlt) {
    const platzhalter = new Option("Remote wählen", "");
    const optionen = [platzhalter];
    for (const remote of aktion.remotes) {
      optionen.push(new Option(`${remote.name} (${remote.kuerzel})`, remote.kuerzel));
    }

    auswahl.replaceChildren(...optionen);
    auswahl.value = optionen.some(option => option.value === gewaehlt) ? gewaehlt : "";
  }

  function entferneZeile(zeile) {
    const zeilen = Array.from(zeilenliste.children);
    const nachbar = zeilen[zeilen.indexOf(zeile) + 1] || zeilen[zeilen.indexOf(zeile) - 1];
    zeile.remove();
    aktualisiereVorschau();
    if (nachbar) {
      nachbar.querySelector("select").focus();
    } else {
      element("anwendung-remotes-hinzu").focus();
    }
  }

  function zeilenzustand() {
    return Array.from(zeilenliste.children, zeile => ({
      zeile,
      remote: zeile.querySelector("[data-feld=remote]").value,
      pfad: zeile.querySelector("[data-feld=pfad]").value,
      klonenVon: zeile.querySelector("[data-feld=klon]").checked
    }));
  }

  // Reine Verkettung, kein Prüfen und kein Nachschlagen am Remote.
  function aktualisiereVorschau() {
    if (!aktion) {
      return;
    }

    element("anwendung-remotes-leer").hidden = zeilenliste.children.length > 0;
    const quelle = zeilenzustand().find(eintrag => eintrag.klonenVon);
    const vorschau = element("anwendung-remotes-vorschau");
    if (!quelle) {
      vorschau.textContent = zeilenliste.children.length === 0 ? "Keine Klon-Adresse." : "Wähle zuerst „klonen von“.";
      return;
    }

    const remote = aktion.remotes.find(kandidat => kandidat.kuerzel === quelle.remote);
    vorschau.textContent = remote ? remote.basis + quelle.pfad : "Wähle zuerst den Remote.";
  }

  function brichAb(ereignis) {
    ereignis.preventDefault();
    if (aktion && !aktion.sendet) {
      schliesse(true);
    }
  }

  function schliesse(fokusZurueck) {
    const alt = aktion;
    if (!alt) {
      return;
    }

    if (alt.sendet) {
      setzeSendend(false);
    }

    aktion = null;
    dialog.close();
    if (fokusZurueck) {
      alt.ausloeser.focus();
    }
  }

  function verwirf() {
    schliesse(false);
  }

  async function ladeRemotesNeu() {
    if (!aktion || aktion.sendet) {
      return;
    }

    const aktuelle = aktion;
    const antwort = await seite.frage("/api/git-remotes", { cache: "no-cache" });
    if (aktion !== aktuelle) {
      return;
    }

    if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.remotes)) {
      zeigeDialogfehler("Die Git-Remotes konnten nicht geladen werden. Bitte erneut versuchen.");
      return;
    }

    aktuelle.remotes = antwort.inhalt.remotes;
    for (const auswahl of zeilenliste.querySelectorAll("[data-feld=remote]")) {
      baueOptionen(auswahl, auswahl.value);
    }

    loescheFehler();
    dialog.querySelector("[data-remotes-neuladen]").hidden = true;
    aktualisiereVorschau();
    element("anwendung-remotes-hinzu").focus();
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    const aktuelle = aktion;
    if (!aktuelle || aktuelle.sendet) {
      return;
    }

    loescheFehler();
    const liste = zeilenzustand().map(eintrag => ({ remote: eintrag.remote, pfad: eintrag.pfad, klonenVon: eintrag.klonenVon }));
    setzeSendend(true);
    const antwort = await seite.frage(`/api/anwendungen/${encodeURIComponent(aktuelle.anwendung.kuerzel)}/remotes`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ remotes: liste })
    });
    if (aktion !== aktuelle) {
      return;
    }

    setzeSendend(false);
    wendeAntwortAn(aktuelle, antwort);
  }

  function setzeSendend(sendet) {
    if (aktion) {
      aktion.sendet = sendet;
    }

    kanbanE.maskenbausteine.sperreBeimSenden(formular, sendet);
    const knopf = formular.querySelector("[type=submit]");
    const ansage = formular.querySelector("[data-remotes-sendestatus]");
    knopf.textContent = sendet ? "Wird gespeichert …" : "Speichern";
    ansage.textContent = sendet ? "Zuordnungen werden gespeichert …" : "";
  }

  function wendeAntwortAn(aktuelle, antwort) {
    if (antwort.status === 200) {
      const kuerzel = aktuelle.anwendung.kuerzel;
      schliesse(false);
      aktuelle.nachErfolg(kuerzel);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 404 && antwort.inhalt.fehler === "anwendung.unbekannt") {
      schliesse(false);
      aktuelle.nachNeuLaden();
      return;
    }

    zeigeAbweisung(antwort.inhalt.fehler);
  }

  function zeigeAbweisung(code) {
    const text = meldungen.get(code);
    if (!text) {
      zeigeDialogfehler("Die Zuordnungen konnten nicht gespeichert werden. Bitte erneut versuchen.");
      return;
    }

    if (code === "anwendung.klonquelle-ungueltig") {
      zeigeFeldfehler(element("anwendung-remotes-klon-fehler"), text, zeilenliste.querySelector("[data-feld=klon]") || element("anwendung-remotes-hinzu"));
      return;
    }

    if (code === "anwendung.zuordnungen-zu-viele") {
      zeigeDialogfehler(text);
      return;
    }

    const feld = code === "anwendung.pfad-ungueltig" ? "pfad" : "remote";
    let ersteEingabe = null;
    for (const zeile of zeilenliste.children) {
      const eingabe = zeile.querySelector(`[data-feld=${feld}]`);
      eingabe.setAttribute("aria-invalid", "true");
      eingabe.setAttribute("aria-describedby", `${zeile.id || (zeile.id = `anwendung-remotes-zeile-${++zaehler}`)}-fehler`);
      const fehler = zeile.querySelector("[data-zeilenfehler]");
      fehler.id = `${zeile.id}-fehler`;
      fehler.textContent = text;
      fehler.hidden = false;
      ersteEingabe = ersteEingabe || eingabe;
    }

    if (code === "anwendung.remote-unbekannt") {
      const neuLaden = dialog.querySelector("[data-remotes-neuladen]");
      neuLaden.hidden = false;
      neuLaden.focus();
      return;
    }

    (ersteEingabe || element("anwendung-remotes-hinzu")).focus();
  }

  function zeigeFeldfehler(fehler, text, fokus) {
    fehler.textContent = text;
    fehler.hidden = false;
    fokus.focus();
  }

  function zeigeDialogfehler(text) {
    const fehler = dialog.querySelector("[data-remotes-fehler]");
    fehler.textContent = text;
    fehler.hidden = false;
    fehler.focus();
  }

  function loescheFehler() {
    dialog.querySelector("[data-remotes-fehler]").hidden = true;
    element("anwendung-remotes-klon-fehler").hidden = true;
    for (const zeile of zeilenliste.children) {
      zeile.querySelector("[data-zeilenfehler]").hidden = true;
      for (const eingabe of zeile.querySelectorAll("[aria-invalid]")) {
        eingabe.removeAttribute("aria-invalid");
        eingabe.removeAttribute("aria-describedby");
      }
    }
  }

  kanbanE.anwendungRemotes = { oeffne, verwirf };
  init();
}());
