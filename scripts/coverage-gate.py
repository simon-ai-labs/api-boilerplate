#!/usr/bin/env python3
"""Coverage gate (AGENTS.md section 9), executed by CI.

Merges the Cobertura reports of all test suites line by line (a line counts as covered when any
suite ran it) and fails when the handwritten API code is below the floor, or when a file that
must stay fully covered is not.

    python3 scripts/coverage-gate.py TestResults 100 Middleware/GlobalExceptionMiddleware.cs
"""
import pathlib
import sys
# The reports are written by coverlet in the same CI job, never supplied from outside, and the
# standard parser expands no external entities; defusedxml would add a dependency for nothing.
import xml.etree.ElementTree as ET  # nosemgrep: python.lang.security.use-defused-xml.use-defused-xml


def main() -> int:
    if len(sys.argv) < 3:
        print(__doc__)
        return 2

    root, floor, strict = pathlib.Path(sys.argv[1]), float(sys.argv[2]), sys.argv[3:]
    reports = sorted(root.rglob("coverage.cobertura.xml"))
    if not reports:
        print(f"No coverage.cobertura.xml below {root}.", file=sys.stderr)
        return 1

    lines: dict[tuple[str, int], bool] = {}
    for report in reports:
        root = ET.parse(report).getroot()  # nosemgrep: python.lang.security.use-defused-xml-parse.use-defused-xml-parse
        for cls in root.iter("class"):
            name = cls.get("filename", "").replace("\\", "/")
            for line in cls.iter("line"):
                key = (name, int(line.get("number")))
                lines[key] = lines.get(key, False) or int(line.get("hits", "0")) > 0

    def rate(selected: list[bool]) -> float:
        return 100.0 if not selected else 100.0 * sum(selected) / len(selected)

    total = rate(list(lines.values()))
    print(f"{len(reports)} reports, {len(lines)} lines, line coverage {total:.2f} % (floor {floor:.2f} %)")
    failed = total < floor

    files = sorted({name for name, _ in lines})
    for name in files:
        covered = [hit for (file, _), hit in lines.items() if file == name]
        missing = sorted(number for (file, number), hit in lines.items() if file == name and not hit)
        marker = "  " if not missing else "!!"
        print(f"{marker} {rate(covered):6.2f} %  {name}" + (f"  missing {missing}" if missing else ""))

    for suffix in strict:
        matches = [name for name in files if name.endswith(suffix)]
        if not matches:
            print(f"{suffix} is not in the report.", file=sys.stderr)
            failed = True
        for name in matches:
            if rate([hit for (file, _), hit in lines.items() if file == name]) < 100.0:
                print(f"{name} must stay at 100 %.", file=sys.stderr)
                failed = True

    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
