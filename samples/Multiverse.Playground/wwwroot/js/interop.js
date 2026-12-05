// Browser helpers for the playground. The C# editor is Monaco, loaded from a CDN only when the
// Run C# page opens; if it cannot load, the page falls back to a plain textarea.
window.multiverse = (() => {
    const monacoBase = "https://cdn.jsdelivr.net/npm/monaco-editor@0.52.2/min/vs";
    let monacoReady = null;
    let editor = null;

    function loadScript(src) {
        return new Promise((resolve, reject) => {
            const s = document.createElement("script");
            s.src = src;
            s.onload = resolve;
            s.onerror = () => reject(new Error("Could not load " + src));
            document.head.appendChild(s);
        });
    }

    function loadMonaco() {
        if (!monacoReady) {
            monacoReady = (async () => {
                await loadScript(monacoBase + "/loader.js");
                // Monaco's web workers are cross-origin; route them through a same-origin blob.
                window.MonacoEnvironment = {
                    getWorkerUrl: () => URL.createObjectURL(new Blob(
                        [`self.MonacoEnvironment={baseUrl:"${monacoBase}/../"};importScripts("${monacoBase}/base/worker/workerMain.js");`],
                        { type: "text/javascript" }))
                };
                window.require.config({ paths: { vs: monacoBase } });
                await new Promise((resolve, reject) => window.require(["vs/editor/editor.main"], resolve, reject));
            })();
            monacoReady.catch(() => { monacoReady = null; });
        }
        return monacoReady;
    }

    const prefersDark = () => window.matchMedia("(prefers-color-scheme: dark)").matches;

    return {
        // GitHub Pages answers every unknown URL with the site's 404.html, which is a copy of this
        // page so that deep links such as /playground/countries/JP work. Only start the app for
        // playground URLs; anywhere else, say the page does not exist.
        boot() {
            const base = document.baseURI;
            if (location.href.startsWith(base) || location.href + "/" === base) {
                Blazor.start();
                return;
            }
            const docs = new URL("../", base).href;
            document.title = "Page not found";
            document.getElementById("app").innerHTML =
                `<main><div class="page-head"><h1>Page not found</h1>` +
                `<p class="lede">There is nothing at this address. Try the <a href="${docs}">documentation</a> ` +
                `or the <a href="${base}">playground</a>.</p></div></main>`;
        },

        async createEditor(host, value, dotnet) {
            try {
                await Promise.race([
                    loadMonaco(),
                    new Promise((_, reject) => setTimeout(() => reject(new Error("timeout")), 25000))
                ]);
            } catch {
                return false;
            }

            editor?.dispose();
            editor = monaco.editor.create(host, {
                value,
                language: "csharp",
                theme: prefersDark() ? "vs-dark" : "vs",
                automaticLayout: true,
                minimap: { enabled: false },
                fontSize: 14,
                lineNumbersMinChars: 3,
                scrollBeyondLastLine: false,
                tabSize: 4,
                renderLineHighlight: "line",
                padding: { top: 12, bottom: 12 }
            });
            editor.addCommand(monaco.KeyMod.CtrlCmd | monaco.KeyCode.Enter, () => dotnet.invokeMethodAsync("RunFromEditor"));
            editor.onDidChangeModelContent(() => monaco.editor.setModelMarkers(editor.getModel(), "csharp", []));
            window.matchMedia("(prefers-color-scheme: dark)")
                .addEventListener("change", e => monaco.editor.setTheme(e.matches ? "vs-dark" : "vs"));
            return true;
        },

        getValue: () => editor ? editor.getValue() : null,

        setValue(value) {
            if (!editor) return;
            editor.setValue(value);
            editor.setScrollTop(0);
        },

        setMarkers(markers) {
            if (!editor) return;
            monaco.editor.setModelMarkers(editor.getModel(), "csharp", markers.map(m => ({
                startLineNumber: m.line, startColumn: m.column,
                endLineNumber: m.endLine, endColumn: Math.max(m.endColumn, m.column + 1),
                message: `${m.id}: ${m.message}`,
                severity: m.isError ? monaco.MarkerSeverity.Error : monaco.MarkerSeverity.Warning
            })));
        },

        revealLine(line, column) {
            if (!editor) return;
            editor.revealLineInCenter(line);
            editor.setPosition({ lineNumber: line, column });
            editor.focus();
        },

        disposeEditor() {
            editor?.dispose();
            editor = null;
        },

        // Ctrl/Cmd+Enter in the fallback textarea, and Tab inserting spaces instead of leaving the field.
        wireTextarea(textarea, dotnet) {
            textarea.addEventListener("keydown", e => {
                if ((e.ctrlKey || e.metaKey) && e.key === "Enter") {
                    e.preventDefault();
                    dotnet.invokeMethodAsync("RunFromEditor");
                } else if (e.key === "Tab" && !e.shiftKey) {
                    e.preventDefault();
                    textarea.setRangeText("    ", textarea.selectionStart, textarea.selectionEnd, "end");
                    textarea.dispatchEvent(new Event("input", { bubbles: true }));
                }
            });
        },

        async copy(text) {
            try {
                await navigator.clipboard.writeText(text);
                return true;
            } catch {
                return false;
            }
        },

        // Updates the address bar without asking Blazor's router to navigate.
        replaceHash(hash) {
            history.replaceState(history.state, "", location.pathname + location.search + (hash ? "#" + hash : ""));
        }
    };
})();
