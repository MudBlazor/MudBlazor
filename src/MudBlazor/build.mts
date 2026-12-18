/**
 * Build script for MudBlazor JS and SCSS assets.
 *
 * Usage:
 *   bun run build.mts
 * Or if you don't have bun installed:
 *   dotnet tool run bun -- wrapper -- run build.mts
 *
 * Parameters:
 *   watch: Watch for changes and rebuild on change.
 *   fix: Apply oxlint fixes.
 */

/// <reference types="bun" />

import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import * as sass from "sass";

const bunExecutable = process.execPath;
const scriptFilename = fileURLToPath(import.meta.url);
const scriptDirectory = path.dirname(scriptFilename);
const jsDirectory = path.join(scriptDirectory, "TScripts");
const jsEntrypoint = path.join(scriptDirectory, "TScripts/entrypoint.ts");
const jsOutputFile = path.join(scriptDirectory, "wwwroot/MudBlazor.min.js");
const scssInput = path.join(scriptDirectory, "Styles/MudBlazor.scss");
const scssInputDir = path.dirname(scssInput);
const scssOutput = path.join(scriptDirectory, "wwwroot/MudBlazor.min.css");
const lintConfig = path.join(scriptDirectory, "../.oxlintrc.json");

type TimingEntry = {
    step: string;
    ms: number;
};
const timings: TimingEntry[] = [];
function startTimer(label: string) {
    return {
        label,
        start: process.hrtime.bigint(),
        stop() {
            const end = process.hrtime.bigint();
            const duration = Number(end - this.start) / 1e6;
            const entry = { step: this.label, ms: Math.round(duration * 100) / 100 };
            timings.push(entry);
            return entry;
        },
    };
}
function printTimings() {
    if (timings.length === 0) return;
    console.log("Timings:");
    for (const timing of timings) {
        console.log(`  ${timing.step}: ${timing.ms} ms`);
    }
    timings.length = 0;
}

async function buildJS() {
    console.log("Building JS bundle", jsEntrypoint);
    const timer = startTimer("build-js");

    if (!fs.existsSync(jsEntrypoint)) {
        console.error("JS entrypoint missing:", jsEntrypoint);
        process.exit(1);
    }

    await Bun.build({
        entrypoints: [jsEntrypoint],
        outdir: path.dirname(jsOutputFile),
        minify: true,
        format: "iife", // Keep bundle scope isolated so repeated/parallel script loads cannot clash on minified symbol names (#12728).
        target: "browser",
        naming: {
            entry: path.basename(jsOutputFile),
        },
        sourcemap: "linked",
    });

    timer.stop();
}

async function typecheck(): Promise<number> {
    console.log("Typechecking Scripts");
    const timer = startTimer("typescript");

    const proc = Bun.spawn({
        cmd: [bunExecutable, "run", "tsc"],
        cwd: scriptDirectory,
        stdout: "inherit",
        stderr: "inherit",
    });

    // exitCode is null when tsc is killed by a signal, and process.exit(null) exits 0.
    // The awaited value is always a number and carries the conventional 128+n for signals.
    const exitCode = await proc.exited;
    timer.stop();
    return exitCode;
}

async function test(): Promise<number> {
    console.log("Running Tests");
    // --isolate gives each test file a fresh global object, which apiSurface.test.ts relies on to see exactly what entrypoint.ts adds to window.
    const timer = startTimer("tests");

    const proc = Bun.spawn({
        cmd: [bunExecutable, "test", "--isolate"],
        cwd: scriptDirectory,
        stdout: "ignore",
        stderr: "ignore",
    });
    const exitCode = await proc.exited;

    if (exitCode !== 0) {
        // The bun test runner is very verbose, so we re-run it with stdout/stderr attached to the console to show the errors.
        const retryProc = Bun.spawn({
            cmd: [bunExecutable, "test", "--isolate"],
            cwd: scriptDirectory,
            stdout: "inherit",
            stderr: "inherit",
        });
        const retryExitCode = await retryProc.exited;
        timer.stop();

        if (retryExitCode !== 0) {
            return retryExitCode;
        }

        console.error(
            "Tests failed, but re-run succeeded. This should never happen.",
        );
        return 1;
    }

    timer.stop();
    return 0;
}

// Scripts are TypeScript only, so tsc type-checks everything that ends up in the bundle.
// tsc never sees a JavaScript file that nothing imports, so this check covers those too.
function rejectJavaScript() {
    const javaScriptFiles = fs.readdirSync(jsDirectory, { recursive: true, encoding: "utf8" })
        .filter(file => /\.[cm]?jsx?$/.test(file));
    if (javaScriptFiles.length > 0) {
        console.error(
            `JavaScript files are not allowed in ${jsDirectory}, write them in TypeScript instead:\n`
            + javaScriptFiles.map(file => `  ${file}`).join("\n"),
        );
        process.exit(1);
    }
}

async function lint(): Promise<number> {
    console.log("Linting Scripts");
    const timer = startTimer("oxlint");

    const fix = process.argv.includes("fix");
    const proc = Bun.spawn({
        cmd: [
            bunExecutable, "run", "oxlint",
            "--config", lintConfig,
            "--deny-warnings",
            ...(fix ? ["--fix"] : []),
            jsDirectory, scriptFilename, path.join(scriptDirectory, "test-setup.ts"),
        ],
        cwd: scriptDirectory,
        stdout: "inherit",
        stderr: "inherit",
    });

    // See typecheck for why the awaited exit code is used instead of proc.exitCode.
    const exitCode = await proc.exited;
    timer.stop();
    return exitCode;
}

function compileSCSS(): string {
    console.log("Building SCSS bundle", scssInput);
    const timer = startTimer("build-scss");

    const result = sass.compile(scssInput, {
        style: "compressed",
        sourceMap: false,
    });

    timer.stop();
    return result.css;
}

function writeSCSS(css: string) {
    console.log("Writing SCSS bundle", scssOutput);
    fs.mkdirSync(path.dirname(scssOutput), { recursive: true });
    fs.writeFileSync(scssOutput, css);
}

function buildSCSS() {
    writeSCSS(compileSCSS());
}

async function buildAll() {
    const totalTimer = startTimer("total");
    rejectJavaScript();

    // Spawn subprocess checks first so they execute in parallel with SCSS compilation.
    const lintPromise = lint();
    const typecheckPromise = typecheck();
    const testPromise = test();
    const css = compileSCSS();

    const exitCodes = await Promise.all([lintPromise, typecheckPromise, testPromise]);
    const failedExitCode = exitCodes.find(code => code !== 0);
    if (failedExitCode !== undefined) {
        process.exit(failedExitCode);
    }

    // Write bundle outputs only after all checks pass so MSBuild does not cache outputs from a failed build.
    writeSCSS(css);
    await buildJS();
    totalTimer.stop();
    printTimings();
}

if (process.argv.includes("watch")) {
    console.log("Initial build...");
    try {
        await buildAll();
    } catch (e) {
        console.error("Initial build failed:", e);
    }

    console.log("Watching for changes, press Ctrl+C to stop...");

    const jsWatcher = fs.watch(
        jsDirectory,
        { recursive: true },
        async (eventType, filename) => {
            console.log(`JS file changed: ${eventType} ${filename}`);
            try {
                rejectJavaScript();
                const exitCodes = await Promise.all([lint(), typecheck(), test()]);
                if (exitCodes.some(code => code !== 0)) {
                    printTimings();
                    return;
                }
                await buildJS();
                printTimings();
            } catch (e) {
                console.error("JS build failed:", e);
            }
        },
    );

    const scssWatcher = fs.watch(
        scssInputDir,
        { recursive: true },
        (eventType, filename) => {
            if (filename?.endsWith(".scss")) {
                console.log(`SCSS file changed: ${eventType} ${filename}`);
                try {
                    buildSCSS();
                    printTimings();
                } catch (e) {
                    console.error("SCSS build failed:", e);
                }
            }
        },
    );

    process.on("SIGINT", () => {
        console.log("Stopping...");
        jsWatcher.close();
        scssWatcher.close();
        process.exit(0);
    });
} else {
    await buildAll();
}
