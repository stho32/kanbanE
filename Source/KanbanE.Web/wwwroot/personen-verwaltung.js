(function () {
  "use strict";

  // Die Zeilenaktionen der Verwaltung auf der Seite „Benutzer“ (R00094 I0234, Artboard D0015): Passwort setzen, Verlauf, Löschen — die bestehenden Dialoge,
  // hier nur eingehängt. Die Oberfläche zeigt an, der Server entscheidet bei jedem Aufruf (403 für jeden außer dem Superadmin mit Sitzung).
  // Die Regel, welche Zeile welche Aktion trägt, steht an genau einer Stelle (`aktionenFuer`) und liest nur die Antwort des Servers, nie das Kürzel:
  // `anmeldung` steht nur in der Liste des Superadmin mit Sitzung, `istSuperadmin` und `zustand` gehören zur Anmeldung der Zeile.
  const kanbanE = window.kanbanE;
  const passwort = { aktion: "passwort", text: "Passwort setzen" };
  const verlauf = { aktion: "verlauf", text: "Verlauf" };
  const loeschen = { aktion: "loeschen", text: "Löschen" };
  const einrichten = { aktion: "einrichten", text: "Anmeldung einrichten" };
  // Ändern lässt sich nur eine Anmeldung, die ausdrücklich keine des Superadmin ist, in einem bekannten, lebenden Zustand; alles andere bekommt nur den Verlauf (fail-closed).
  const aenderbareZustaende = ["aktiv", "muss-passwort-aendern"];

  // „Anmeldung einrichten“ und die Verwaltung einer Anmeldung kommen nie in derselben Zeile vor: die eine gehört einem aktiven Menschen ohne Anmeldung, die
  // andere einer Zeile mit Anmeldung. darfEinrichten kommt aus GET /api/wer (darfBenutzerVerwalten), nie aus dem Kürzel; fehlt es, gilt Nein.
  function aktionenFuer(eintrag, darfEinrichten) {
    if (darfEinrichten === true && istAktiverMenschOhneAnmeldung(eintrag)) {
      return [einrichten];
    }

    const angaben = eintrag.anmeldung;
    const hatAnmeldung = angaben !== undefined && angaben !== null && typeof angaben === "object" && !Array.isArray(angaben);
    if (!hatAnmeldung) {
      return [];
    }

    const istAenderbar = angaben.istSuperadmin === false && aenderbareZustaende.includes(angaben.zustand);
    if (!istAenderbar) {
      return [verlauf];
    }

    return [passwort, verlauf, loeschen];
  }

  // Zustand 1 der Tabelle in ADR-0051: Mensch, aktiv, ohne Benutzerzeile. Alles andere, auch ein unbekannter Wert, bekommt die Aktion nicht.
  function istAktiverMenschOhneAnmeldung(eintrag) {
    return eintrag.art === "human" && eintrag.mitBenutzer === false && eintrag.zustand === "aktiv";
  }

  // Der Name steht nur als vorgelesener Text im Knopf, nie in einem Attribut (Fremdtext bleibt Text).
  function baueKnoepfe(eintrag, neuesElement, beimKlick, darfEinrichten) {
    return aktionenFuer(eintrag, darfEinrichten).map(vorgabe => {
      const knopfDomElement = neuesElement("button", "btn", vorgabe.text);
      knopfDomElement.type = "button";
      knopfDomElement.dataset.kuerzel = String(eintrag.kuerzel);
      knopfDomElement.dataset.aktion = vorgabe.aktion;
      knopfDomElement.setAttribute("aria-haspopup", "dialog");
      knopfDomElement.append(neuesElement("span", "personen-vorgelesen", ` · ${String(eintrag.name)}`));
      knopfDomElement.addEventListener("click", () => beimKlick(vorgabe.aktion, eintrag));
      return knopfDomElement;
    });
  }

  // auftrag: { eintrag, fokusziel, nachErfolg(text, verwaisteBoards), nachNeuLaden(), nachAbgelaufenerSitzung() }
  // fokusziel ist die Beschreibung des Knopfs (Kürzel, Aktion), kein Element: die Liste lädt unter dem offenen Dialog neu, der Knopf von eben ist dann ein anderer.
  function oeffne(aktion, auftrag) {
    const kuerzel = String(auftrag.eintrag.kuerzel);
    const name = String(auftrag.eintrag.name);
    const gemeinsam = { kuerzel, name, ausloeserDomElement: auftrag.fokusziel, nachAbgelaufenerSitzung: auftrag.nachAbgelaufenerSitzung };
    if (aktion === einrichten.aktion) {
      kanbanE.anmeldungEinrichten.oeffne({
        ...gemeinsam,
        nachErfolg: (eingerichtet, eingerichtetKuerzel) => auftrag.nachErfolg(`Anmeldung für ${eingerichtet} (${eingerichtetKuerzel}) eingerichtet.`),
        nachNeuLaden: auftrag.nachNeuLaden
      });
      return;
    }

    if (aktion === passwort.aktion) {
      kanbanE.passwortNeuSetzen.oeffne({
        ...gemeinsam,
        nachErfolg: gesetzt => auftrag.nachErfolg(`Das Passwort von ${gesetzt} wurde neu gesetzt.`),
        nachUnbekannt: auftrag.nachNeuLaden
      });
      return;
    }

    if (aktion === verlauf.aktion) {
      kanbanE.benutzerverlauf.oeffne(gemeinsam);
      return;
    }

    if (aktion === loeschen.aktion) {
      kanbanE.benutzerLoeschen.oeffne({
        ...gemeinsam,
        nachErfolg: (geloescht, verwaisteBoards) => auftrag.nachErfolg(`${geloescht} wurde gelöscht.`, verwaisteBoards),
        nachBereitsGeloescht: auftrag.nachNeuLaden,
        nachUnbekannt: auftrag.nachNeuLaden
      });
    }
  }

  // Ein Klartext-Passwort (Vorschlag) darf nicht aus dem Rückwärts-Cache zurückkehren: beim Verlassen der Seite ist es weg, in allen vier Dialogen.
  function verwirf() {
    kanbanE.passwortNeuSetzen.verwirf();
    kanbanE.benutzerverlauf.verwirf();
    kanbanE.benutzerLoeschen.verwirf();
    kanbanE.anmeldungEinrichten.verwirf();
  }

  kanbanE.personenVerwaltung = { aktionenFuer, baueKnoepfe, oeffne, verwirf };
}());
