# SPDX-License-Identifier: MIT
"""Check both tools and all four build tasks before freezing a release."""
from hashlib import sha256
import json
from pathlib import Path
import re
import sys
from zipfile import ZipFile


# Only assemblies built from this checkout vary between commits.
LOCAL = {
    "Forma.dll", "Forma.Html.Build.dll", "Forma.Xaml.Build.dll", "Forma.View.Build.dll",
    "Forma.Html.Compiler.dll", "Forma.Xaml.Compiler.dll", "Forma.ViewCompiler.dll",
    "Forma.ViewEmitter.dll", "Forma.ViewEmitter.Backend.dll", "forma-html.dll", "forma-xaml.dll",
}


def fingerprint(archive, paths):
    # Independent of ZIP timestamps, signing, compression and entry order.
    manifest = "".join(f"{sha256(archive.read(path)).hexdigest()}  {path}\n" for path in sorted(paths))
    return sha256(manifest.encode()).hexdigest()


def check(archive, name, expected):
    paths = archive.namelist()
    if len(paths) != len({p.casefold() for p in paths}):
        raise ValueError(f"{name}: duplicate entries")
    third_party = []
    notices = []
    for path in paths:
        lower = path.lower()
        if "/native/" in lower or re.search(r"\.(?:a|dylib|so(?:\.\d+)*)$", lower):
            raise ValueError(f"{name}: unexpected native library {path}")
        if lower.startswith("licenses/"):
            notices.append(path)
        if lower.endswith((".dll", ".exe")) and Path(path).name not in LOCAL:
            third_party.append(path)
        if lower.endswith(".deps.json"):
            dependencies = json.loads(archive.read(path))["libraries"]
            if any(k.lower().startswith(("monogame.library.openal/", "monogame.library.sdl/")) for k in dependencies):
                raise ValueError(f"{name}: unexpected native dependency in {path}")

    for group, members in (("assemblies", third_party), ("licenses", notices)):
        actual = fingerprint(archive, members)
        if actual != expected[group]:
            raise ValueError(f"{name}: review {group} against licenses/authoring/Sources.md ({actual})")


def main(directory, version):
    reviewed = json.loads(Path(__file__).with_name("authoring-notices.json").read_text())
    for frontend in ("Html", "Xaml"):
        for suffix in ("Tool", "Build.MonoGame", "Build.FNA"):
            name = f"Forma.{frontend}.{suffix}"
            with ZipFile(directory / f"{name}.{version}.nupkg") as archive:
                check(archive, name, reviewed[name])
            print("Verified bundled assemblies and notices for", name)


if __name__ == "__main__":
    main(Path(sys.argv[1]), sys.argv[2])
