"use strict";

const assert = require("node:assert/strict");
const test = require("node:test");
const { markdownHtml } = require("../../Source/KanbanE.Web/wwwroot/markdown.js");

test("Nur vollständige HTTP(S)-Adressen ohne Benutzerinfo werden als Link ausgegeben", () => {
  const abgewieseneAdressen = [
    "javascript:alert", "data:text/html,test", "file:///test", "mailto:a@example.org",
    "vscode:test", "//example.org", "/api/boards", "doku.md", "?a", "#x",
    "https:example.org", "https:/example.org", "https:///example.org", "https://",
    "https:\\example.org", "https://a@example.org", "https://user:pw@example.org",
    "https://a\\@example.org", "https://exam\u202Eple.org", "https://example.org/\u0007x"
  ];
  for (const adresse of abgewieseneAdressen) {
    assert.equal(markdownHtml(`[Doku](${adresse})`), "<p>Doku</p>", JSON.stringify(adresse));
  }
  assert.equal(markdownHtml("[Doku](https://example.org/doku?x=1&y=2)"),
    '<p><a href="https://example.org/doku?x=1&amp;y=2" target="_blank" rel="noopener">Doku</a></p>');
});

test("Bildsyntax bleibt Text, rohes HTML und Entitäten bleiben maskiert", () => {
  assert.equal(markdownHtml("![Bild](https://example.org/p.png)"),
    "<p>![Bild](https://example.org/p.png)</p>");
  assert.equal(markdownHtml("<img src=x> &lt;script&gt;"),
    "<p>&lt;img src=x&gt; &amp;lt;script&amp;gt;</p>");
});

test("Tabellen nutzen nur die freigegebene Klasse der Hülle", () => {
  const html = markdownHtml("| Quelle | Rest |\n| :--- | ---: |\n| A | 12 |");
  assert.equal(html, '<div class="md-tab"><table><thead><tr><th>Quelle</th><th>Rest</th></tr></thead>' +
    "<tbody><tr><td>A</td><td>12</td></tr></tbody></table></div>");
});

test("Grenze für Ausgabegröße auch bei knapp ausgefüllten Tabellen und sehr vielen Marken", () => {
  const tabelle = `${"| A ".repeat(50)}|\n${"|---".repeat(50)}|\n${"| A |\n".repeat(99)}`;
  const texte = ["*", "_", "`", "[", "](", "<", "&", ">", "*a", "[a](", "**_~~"].map(
    muster => muster.repeat(10000).slice(0, 10000));
  texte.push(tabelle, Array.from({ length: 95 }, (_, i) => `${" ".repeat(i)}- Punkt`).join("\n"));
  for (const text of texte) {
    assert.ok(markdownHtml(text).length <= 32 * text.length + 4096, text.slice(0, 80));
  }
});
