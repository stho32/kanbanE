using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Boardinfo
{
    public async Task PruefeDieMarkdownBeleglisteAsync()
    {
        var rohtexte = new[]
        {
            "<script>MARKIERUNG</script>", "<img src=\"https://example.invalid/p.png\">", "<svg><foreignObject>Text</foreignObject></svg>",
            "<iframe srcdoc=\"Text\">", "<style>p {color: red}</style>", "<math><mtext><table><mglyph><style>Text",
            "<template>Text</template>", "<noscript><p title=\"</noscript>Text", "<!-- Text -->", "<![CDATA[Text",
            "<a href=\"relative\">Text</a>", "<base href=\"https://example.invalid\">", "<meta http-equiv=\"refresh\">",
            "<form action=\"https://example.invalid\"><button>Text</button>",
            "&lt;script&gt;", "&#60;script&#62;", "&amp;lt;", "&#x6A;avascript:", "&colon;",
            "[a](javascript:Text)", "[a](JAVASCRIPT:Text)", "[a](java\tscript:Text)", "[a](java\u200Bscript:Text)",
            "[a](&#106;avascript:Text)", "[a](javascript%3AText)", "[a](data:text/plain,Text)", "[a](vbscript:Text)",
            "[a](file:///test)", "[a](mailto:a@example.org)", "[a](vscode:Text)", "[a](blob:Text)", "[a](ftp://example.org)",
            "[a](//example.org)", "[a](\\\\example.org)", "[a](https:\\\\example.org)", "[a](https:/\\example.org)",
            "[a](https:/example.org)", "[a](https:example.org)", "[a](https:///example.org)", "[a](https://)", "[a](/api/boards)",
            "[a](x.md)", "[a](?a)", "[a](#x)", "[a](https://a@example.org)", "[a](https://user:pw@example.org)",
            "[a](https://example.org/\" title=\"Text)", "[a](https://example.org/`)", "[a](https://example.org/>)",
            "<javascript:Text>", "<https://example.org>", "[a][1]\n[1]: javascript:Text",
            "https://example.org", "`[a](https://example.org)`", "> [a](https://example.org)", "# [a](https://example.org)",
            "| Links | Probe |\n| --- | --- |\n| [a](https://example.org) | Text |",
            "![x](https://example.invalid/p.png)", "![x](data:text/plain,Text)", "<img>", "a\u0000b", "[a](https://exa\u202Emple.org)"
        };
        var fehler = await seite.EvaluateAsync<string[]>("""
            texte => {
                const erlaubt = new Set("P BR H2 H3 H4 H5 H6 UL OL LI BLOCKQUOTE PRE CODE STRONG EM DEL HR A TABLE THEAD TBODY TR TH TD DIV".split(" "));
                const probe = document.createElement("section");
                document.body.append(probe);
                const fehler = [];
                for (const [nr, text] of texte.entries()) {
                    probe.innerHTML = window.markdownHtml(text);
                    for (const element of probe.querySelectorAll("*")) {
                        if (!erlaubt.has(element.tagName)) fehler.push(`${nr}: ${element.tagName}`);
                        const attribute = element.getAttributeNames();
                        const erwarteteAttribute = element.tagName === "A" ? ["href", "rel", "target"] : element.tagName === "DIV" ? ["class"] : [];
                        if (attribute.sort().join(",") !== erwarteteAttribute.join(",")) fehler.push(`${nr}: Attribute`);
                        if (element.tagName !== "A") continue;
                        try {
                            const ziel = new URL(element.getAttribute("href"));
                            if (!["http:", "https:"].includes(ziel.protocol) || !ziel.hostname || ziel.username || ziel.password
                                || element.target !== "_blank" || !element.relList.contains("noopener")) fehler.push(`${nr}: Linkziel`);
                        } catch {
                            fehler.push(`${nr}: keine absolute Adresse`);
                        }
                    }
                }
                probe.remove();
                return fehler;
            }
            """, rohtexte);
        Assert.That(fehler, Is.Empty);
    }

    public async Task HatSicherheitskoepfeAufDerStartseiteAsync()
    {
        var antwort = await seite.ReloadAsync();
        Assert.That(antwort, Is.Not.Null);
        var csp = await antwort!.HeaderValueAsync("Content-Security-Policy");
        var inhaltstyp = await antwort.HeaderValueAsync("X-Content-Type-Options");
        Assert.That(csp, Does.Contain("frame-ancestors 'none'").And.Contain("script-src 'self'"));
        Assert.That(inhaltstyp, Is.EqualTo("nosniff"));
    }
}
