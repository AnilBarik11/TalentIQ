self.MonacoEnvironment = {
    getWorkerUrl: function (moduleId, label) {
        return `data:text/javascript;charset=utf-8,${encodeURIComponent(`
            self.MonacoEnvironment = { baseUrl: 'https://cdn.jsdelivr.net/npm/monaco-editor@0.45.0/min/' };
            importScripts('https://cdn.jsdelivr.net/npm/monaco-editor@0.45.0/min/vs/base/worker/workerMain.js');
        `)}`;
    }
};

import * as monaco from 'https://cdn.jsdelivr.net/npm/monaco-editor@0.45.0/+esm';

let editor = null;

export function initMonaco(containerId, language, initialCode) {
    const container = document.getElementById(containerId);
    if (!container) return;

    // Dispose existing editor if any
    if (editor) {
        editor.dispose();
        editor = null;
    }

    editor = monaco.editor.create(container, {
        value:    initialCode || getStarterCode(language),
        language: mapLanguage(language),
        theme:    'vs-dark',
        fontSize: 14,
        minimap:  { enabled: false },
        scrollBeyondLastLine: false,
        automaticLayout: true,
        padding: { top: 12 }
    });
}

export function getCode() {
    return editor ? editor.getValue() : '';
}

export function setLanguage(language) {
    if (!editor) return;

    const model = editor.getModel();
    if (model) {
        monaco.editor.setModelLanguage(model, mapLanguage(language));
    }

    // Always set starter code on language change
    editor.setValue(getStarterCode(language));
}

export function setCode(code) {
    if (editor) editor.setValue(code);
}

export function disposeEditor() {
    if (editor) {
        editor.dispose();
        editor = null;
    }
}

function mapLanguage(lang) {
    const map = {
        csharp:     'csharp',
        javascript: 'javascript',
        python:     'python',
        java:       'java',
        cpp:        'cpp',
        typescript: 'typescript',
        go:         'go',
        rust:       'rust'
    };
    return map[lang] ?? 'plaintext';
}

function getStarterCode(lang) {
    const starters = {
        csharp:     'using System;\n\nclass Solution {\n    static void Main() {\n        Console.WriteLine("Hello, TalentIQ!");\n    }\n}',
        python:     'def solution():\n    print("Hello, TalentIQ!")\n\nsolution()',
        javascript: 'function solution() {\n    console.log("Hello, TalentIQ!");\n}\n\nsolution();',
        java:       'public class Main {\n    public static void main(String[] args) {\n        System.out.println("Hello, TalentIQ!");\n    }\n}',
        cpp:        '#include <iostream>\nusing namespace std;\n\nint main() {\n    cout << "Hello, TalentIQ!" << endl;\n    return 0;\n}',
        typescript: 'function solution(): void {\n    console.log("Hello, TalentIQ!");\n}\n\nsolution();',
        go:         'package main\n\nimport "fmt"\n\nfunc main() {\n    fmt.Println("Hello, TalentIQ!")\n}',
        rust:       'fn main() {\n    println!("Hello, TalentIQ!");\n}'
    };
    return starters[lang] ?? '// Start coding here';
}