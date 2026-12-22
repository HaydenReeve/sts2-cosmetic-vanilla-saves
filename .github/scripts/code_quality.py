"""Reports the Code quality workflow's three checks as one pull request comment, and fails on any finding or unfinished check.

Reads `build.log`, `inspection.sarif`, and `cleanup.txt` from the runner's temporary folder. Writes `quality.md` for
the comment, the same report to the job summary, and `counts/counts.json` for later pull requests to compare with.
"""

import html
import json
import os
import re
import sys
from collections.abc import Callable
from dataclasses import dataclass
from pathlib import Path
from typing import TypeVar
from urllib.parse import quote, unquote

T = TypeVar("T")

RED, GREEN, GREY = "cf222e", "1a7f37", "6e7781"
CHECKS = ("compiler", "inspection", "cleanup")
# Keeps the comment short and within GitHub's 65,536-character limit. The job log lists every finding.
LIST_LIMIT = 10
MESSAGE_LIMIT = 300
# One MSBuild line, such as `/repo/src/A.cs(4,2): warning CS8602: Text. [/repo/src/A.csproj]`.
DIAGNOSTIC = re.compile(
    r"^\s*(?:(?P<origin>.+?)(?:\((?P<line>\d+)[\d,-]*\))?\s*:\s+)?(?:[\w ]+ )?(?P<level>warning|error)"
    r"(?: (?P<rule>[\w.-]+))?\s*: (?P<message>.*?)(?: \[[^\[\]]+\])?$")


@dataclass(frozen=True)
class Finding:
    path: str
    line: int
    rule: str
    message: str
    error: bool = False


@dataclass(frozen=True)
class Report:
    """The findings of each check. A check that did not finish is None."""

    compiler: list[Finding] | None
    inspection: list[Finding] | None
    # Each file that cleanup changes, with its count of changed lines.
    cleanup: dict[str, int] | None

    @property
    def counts(self) -> dict[str, int | None]:
        return {name: None if (found := getattr(self, name)) is None else len(found) for name in CHECKS}

    @property
    def broken(self) -> bool:
        return any(finding.error for finding in self.compiler or [])

    @property
    def passes(self) -> bool:
        return all(count == 0 for count in self.counts.values())


@dataclass(frozen=True)
class Context:
    solution: str
    # The files at the checked commit, such as `https://github.com/owner/repo/blob/<sha>`.
    blob: str
    # The page of the workflow run.
    run: str
    sha: str


def relative(path: str, root: str) -> str:
    path, root = path.replace("\\", "/"), root.replace("\\", "/").rstrip("/") + "/"
    return path[len(root):] if path.startswith(root) else path


def parse_build(log: str, root: str) -> list[Finding]:
    """Reads the warnings and errors, once each, because a build repeats a warning for each target framework."""
    findings: dict[Finding, None] = {}
    last: Finding | None = None
    for line in filter(str.strip, log.splitlines()):
        match = DIAGNOSTIC.match(line)
        if match:
            last = Finding(relative(match["origin"] or "", root), int(match["line"] or 0), match["rule"] or "",
                           match["message"], match["level"] == "error")
            findings[last] = None
        elif last is None:
            raise ValueError(f"The build log opens with a line that is neither a warning nor an error: {line}")
    return list(findings)


def parse_inspection(sarif: dict, root: str) -> list[Finding]:
    if not sarif["runs"]:
        raise ValueError("The inspection report holds no run.")
    findings = []
    for result in (result for run in sarif["runs"] for result in run.get("results") or []):
        place = (result.get("locations") or [{}])[0].get("physicalLocation", {})
        path = unquote(place.get("artifactLocation", {}).get("uri", "")).removeprefix("file://")
        findings.append(Finding(relative(path, root), place.get("region", {}).get("startLine", 0),
                                result.get("ruleId", ""), result["message"]["text"]))
    return sorted(findings, key=lambda finding: (finding.path, finding.line))


def without_repeats(inspection: list[Finding], compiler: list[Finding]) -> list[Finding]:
    """Drops each inspection finding that repeats a compiler warning, such as `CSharpWarnings::CS1030`."""
    known = {(finding.path, finding.line, finding.rule) for finding in compiler}
    return [finding for finding in inspection
            if (finding.path, finding.line, finding.rule.removeprefix("CSharpWarnings::")) not in known]


def parse_cleanup(numstat: str) -> dict[str, int]:
    """Reads `git diff --numstat`. A changed line counts once, though git lists it as one added and one removed."""
    files = {}
    for line in numstat.splitlines():
        added, removed, path = line.split("\t", 2)
        files[path] = max(int(added), int(removed)) if added != "-" else 0
    return files


def plural(number: int, noun: str) -> str:
    return f"{number:,} {noun}{'' if number == 1 else 's'}"


def text(value: str) -> str:
    """Escapes tool text for Markdown. The empty comment stops GitHub reading a mention or an issue number."""
    value = " ".join(value.split())
    value = value if len(value) <= MESSAGE_LIMIT else value[:MESSAGE_LIMIT] + "…"
    value = re.sub(r"([\\`*_\[\]~|])", r"\\\1", html.escape(value, quote=False))
    return re.sub(r"([@#])", r"\1<!-- -->", value)


def badge(label: str, message: str, colour: str, link: str) -> str:
    path = "-".join(quote(part.replace("-", "--").replace("_", "__"), safe="") for part in (label, message))
    image = f"https://img.shields.io/badge/{path}-{colour}?labelColor=30363d&style=flat"
    return f"[![{label}: {message};]({image})]({link})"


def link(path: str, line: int, context: Context) -> str:
    name = f"`{path.rsplit('/', 1)[-1]}{f':{line}' if line else ''}`"
    if not path or path.startswith("/") or ":" in path:
        return name if path else ""
    return f"[{name}]({context.blob}/{quote(path)}{f'#L{line}' if line else ''})"


def cleared(report: Report, base: dict[str, int | None]) -> dict[str, int]:
    """Gives how far each count fell from the base commit's, or zero for a check that did not finish."""
    return {name: max((base.get(name) or 0) - count, 0) if count is not None else 0
            for name, count in report.counts.items()}


def badges(report: Report, fell: dict[str, int], context: Context) -> str:
    strip = []
    for name, count in report.counts.items():
        if name == "compiler" and report.broken:
            strip.append(badge("build", "failed", RED, context.run))
        elif count is None:
            strip.append(badge(name, "not run", GREY, context.run))
        else:
            message = " ".join(filter(None, (f"{count:,}" if count or not fell[name] else "",
                                             f"−{fell[name]:,}" if fell[name] else "")))
            strip.append(badge(name, message, RED if count else GREEN if fell[name] else GREY, context.run))
    return " ".join(strip)


def limited(lines: list[str]) -> list[str]:
    rest = len(lines) - LIST_LIMIT
    return lines[:LIST_LIMIT] + ([f"  - {rest:,} more in the job log"] if rest > 0 else [])


def finding_lines(findings: list[Finding], context: Context) -> list[str]:
    return limited(["  - " + " ".join(filter(None, (
        link(finding.path, finding.line, context), text(finding.message), f"`{finding.rule}`" if finding.rule else "")))
        for finding in findings])


def results(report: Report, context: Context) -> list[str]:
    lines = []
    if report.compiler:
        shown = [finding for finding in report.compiler if finding.error] or report.compiler
        noun = "build error" if report.broken else "compiler warning"
        lines += [f"- ❌ **{plural(len(shown), noun)}**", *finding_lines(shown, context)]
    if report.inspection:
        lines += [f"- ❌ **{plural(len(report.inspection), 'inspection warning')}**",
                  *finding_lines(report.inspection, context)]
    if report.cleanup:
        command = (f'dotnet jb cleanupcode {context.solution} --profile="Custom: Full Cleanup" '
                   '--disable-settings-layers="GlobalAll;GlobalPerProduct"')
        lines += [f"- ❌ **{plural(len(report.cleanup), 'file')} to clean up**",
                  *limited([f"  - {link(path, 0, context)} {plural(count, 'line')}"
                            for path, count in report.cleanup.items()]),
                  "", "  ```sh", "  dotnet tool restore", f"  {command}", "  ```"]
    return lines


def markdown(report: Report, base: dict[str, int | None], context: Context) -> str:
    fell = cleared(report, base)
    improved = sum(fell.values())
    clears = f"This pull request clears {plural(improved, 'finding')} from the base branch."
    missing = [name for name, count in report.counts.items() if count is None]
    total = sum(count or 0 for count in report.counts.values())
    if report.passes:
        title = f"✅ Code quality passes: {f'{improved:,} fixed' if improved else 'nothing to fix'}"
    elif report.broken:
        title = "❌ Code quality fails: the build is broken"
    else:
        title = f"❌ Code quality fails: {f'{total:,} to fix' if total else 'a check did not finish'}"
    lines = [f"## {title}", "", badges(report, fell, context), ""]
    if report.passes:
        lines += [f"{clears} Nice work." if improved else
                  "No compiler warnings, inspection warnings, or cleanup changes.", ""]
    else:
        reason = ("Inspection and cleanup need a build, so they did not run." if report.broken else
                  f"No result from {' or '.join(missing)}. The job log says why." if missing else
                  "Every item below needs a fix.")
        lines += ["### Results", "", "> [!CAUTION]", f"> **Blocks merging.** {reason}", "",
                  *results(report, context), "", *([clears, ""] if improved else [])]
    lines += ["### Details", "", "<details><summary>What this check enforces</summary>", "",
              "- Any compiler warning, inspection warning, or cleanup change in the solution fails the check.",
              "- Compiler warnings include those from the .NET analysers and the code style rules.",
              "- Inspection runs `jb inspectcode`. Cleanup runs `jb cleanupcode` and fails on any file it changes.",
              "- `.editorconfig` and the solution's `.DotSettings` file hold the rules.", "", "</details>", "",
              f"<sub>Checked {context.solution} at {context.sha[:9]} · [Workflow run]({context.run})</sub>", ""]
    return "\n".join(lines)


def attempt(read: Callable[[], T]) -> T | None:
    """Gives None for a result the script cannot read, so the comment says that the check did not finish."""
    try:
        return read()
    except (OSError, ValueError, KeyError) as error:
        print(f"::error::{type(error).__name__}: {error}")
        return None


def read_report(temp: Path, root: str, outcomes: dict[str, str]) -> Report:
    """Reads each check's output. A step that failed gives no result, except a build, whose log holds the errors."""
    compiler = inspection = cleanup = None
    if outcomes["BUILD"] != "skipped":
        compiler = attempt(lambda: parse_build((temp / "build.log").read_text(encoding="utf-8-sig"), root))
    if outcomes["BUILD"] == "failure" and not any(finding.error for finding in compiler or []):
        compiler = None
    if outcomes["INSPECT"] == "success":
        inspection = attempt(lambda: without_repeats(parse_inspection(
            json.loads((temp / "inspection.sarif").read_text(encoding="utf-8-sig")), root), compiler or []))
    if outcomes["CLEANUP"] == "success":
        cleanup = attempt(lambda: parse_cleanup((temp / "cleanup.txt").read_text(encoding="utf-8")))
    return Report(compiler, inspection, cleanup)


def main() -> int:
    env = os.environ
    temp = Path(env["RUNNER_TEMP"])
    report = read_report(temp, env["GITHUB_WORKSPACE"], {name: env[name] for name in ("BUILD", "INSPECT", "CLEANUP")})
    repository, sha = f"{env['GITHUB_SERVER_URL']}/{env['GITHUB_REPOSITORY']}", env["GITHUB_SHA"]
    context = Context(env["SOLUTION"], f"{repository}/blob/{sha}", f"{repository}/actions/runs/{env['GITHUB_RUN_ID']}",
                      sha)

    counts = temp / "counts" / "counts.json"
    base = json.loads(counts.read_text(encoding="utf-8")) if counts.exists() else {}
    body = markdown(report, base, context)
    (temp / "quality.md").write_text(body, encoding="utf-8")
    with open(env["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as summary:
        summary.write(body)
    counts.parent.mkdir(exist_ok=True)
    counts.write_text(json.dumps(report.counts), encoding="utf-8")

    # The build and cleanup steps already print their own findings.
    for finding in report.inspection or []:
        print(f"{finding.path}:{finding.line}: {finding.rule}: {finding.message}")
    return 0 if report.passes else 1


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
