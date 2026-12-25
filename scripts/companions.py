# SPDX-License-Identifier: MIT
"""Validate a separate, fixed batch of MonoGame development and iOS packages."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
import zipfile

import release

VERSION = "0.1.0-alpha.3"
NATIVE = {
    "Forma.DynamicText.MonoGame.iOS": {"forma_dynamictext", "freetype", "harfbuzz"},
    "Forma.Svg.ThorVG.MonoGame.iOS": {"forma_thorvg"},
}
ACCESS = "Forma.Accessibility.MonoGame"
IDS = frozenset({ACCESS, "Forma.Testing.MonoGame", *NATIVE})
FONT_NOTICES = "licenses/Font-components.txt"
FONT_NOTICES_SHA256 = "18245a96c47b30ab888dab44b8715afac511e589301f0c1415043f8e46967867"
LICENSES = {
    ACCESS: {"third-party/accesskit/LICENSE-" + key for key in ("APACHE", "MIT")} |
            {"third-party/accesskit/LICENSE.chromium", "runtimes/osx/native/libaccesskit.dylib"},
    "Forma.DynamicText.MonoGame.iOS": {FONT_NOTICES, "licenses/FreeType.txt", "licenses/harfbuzz/COPYING",
                                       "licenses/fonts/LICENSE.Inter.txt"},
    "Forma.Svg.ThorVG.MonoGame.iOS": {"licenses/thorvg/ThorVG.LICENSE/LICENSE"},
}


def inventory(folder, commit):
    expected = {f"{name}.{VERSION}.{ext}": name for name in IDS for ext in ("nupkg", "snupkg")}
    if {p.name for p in folder.iterdir()} - {"SHA256SUMS"} != set(expected):
        raise ValueError("Unexpected companion files")
    sums = {}
    for filename, name in expected.items():
        path = folder / filename
        if not path.is_file() or path.is_symlink():
            raise ValueError(filename)
        release.check_identity(path, name, VERSION, commit)
        contents = release.contents(path)
        members = set(contents)
        symbols = filename.endswith(".snupkg")
        ext = ".pdb" if symbols else ".dll"
        tfm = "net10.0-ios26.0" if name in NATIVE else "net10.0"
        library = f"lib/{tfm}/{name.split('.MonoGame')[0]}{ext}"
        if {f for f in members if f.endswith((".dll", ".pdb"))} != {library}:
            raise ValueError(f"Unexpected managed assets in {path}")
        static = set() if symbols else {
            f"buildTransitive/ios/{rid}/lib{lib}.a" for rid in ("ios-arm64", "iossimulator-arm64")
            for lib in NATIVE.get(name, ())
        }
        if {f for f in members if f.endswith(".a")} != static:
            raise ValueError(f"Incorrect static library inventory for {path}")
        if not symbols:
            needed = {"LICENSE", "NOTICE.md", "THIRD-PARTY-NOTICES.md", "README.md"} | LICENSES.get(name, set())
            if static:
                needed.update({"buildTransitive/ios/Native.targets", f"buildTransitive/{name}.targets"})
            with zipfile.ZipFile(path) as package:
                if not needed <= members or not all(package.getinfo(p).file_size for p in needed | static):
                    raise ValueError(f"Missing required files in {path}")
                if FONT_NOTICES in needed and contents[FONT_NOTICES].hex() != FONT_NOTICES_SHA256:
                    raise ValueError("Review iOS font component notices against the pinned sources")
                spec = ET.fromstring(package.read(name + ".nuspec"))
                dependencies = [(node.get("id"), node.get("version"))
                                for node in spec.findall("./{*}metadata/{*}dependencies/{*}group/{*}dependency")]
                if dependencies != [("Forma.MonoGame", VERSION)]:
                    raise ValueError(f"Unexpected dependencies {dependencies}")
        sums[filename] = hashlib.sha256(path.read_bytes()).hexdigest()
    return "".join(f"{sums[f]}  {f}\n" for f in sorted(sums)).encode("ascii")


def absent(name):
    if name not in IDS:
        raise ValueError(name)
    base = f"https://api.nuget.org/v3-flatcontainer/{name.lower()}"
    for tail in ("index.json", f"{VERSION}/{name.lower()}.{VERSION}.nupkg"):
        status = subprocess.check_output(["curl", "-sS", "--max-time", "30", "-o", os.devnull,
                                          "-w", "%{http_code}", f"{base}/{tail}"], text=True)
        if status != "404":
            raise ValueError(f"Expected absent package {name}, received {status}")


def wait_for_index(name):
    # Only poll reads after an acknowledged push. Never retry a write here.
    base = f"https://api.nuget.org/v3-flatcontainer/{name.lower()}"
    # Indexing can exceed five minutes. Allow ten minutes of polling per package.
    for attempt in range(41):
        if attempt:
            time.sleep(15)
        response = subprocess.check_output(
            ["curl", "-sS", "--max-time", "30", "-w", "\n%{http_code}", f"{base}/index.json"],
            text=True)
        body, _, status = response.rpartition("\n")
        if status == "200":
            if VERSION in json.loads(body)["versions"]:
                return
        elif status != "404":
            raise ValueError(f"Error checking {name} ({status})")
    raise ValueError(f"Not yet indexed: {name}")


def publish(folder, env, send):
    commit = env["GITHUB_SHA"]
    if (env["GITHUB_REPOSITORY"] != "zigrok/Forma" or env["GITHUB_EVENT_NAME"] != "workflow_dispatch"
            or env["GITHUB_REF"] != "refs/heads/main" or env["APPROVED_COMMIT"] != commit
            or env["GITHUB_WORKFLOW_REF"] != "zigrok/Forma/.github/workflows/companions.yml@refs/heads/main"):
        raise ValueError("Unapproved source")
    checks = inventory(folder, commit)
    manifest = folder / "SHA256SUMS"
    if (manifest.is_symlink() or not manifest.is_file() or manifest.read_bytes() != checks
            or hashlib.sha256(checks).hexdigest() != env["APPROVED_CHECKSUM_SHA256"]):
        raise ValueError("Checksum mismatch")
    pending = set(env["APPROVED_ABSENT_IDS"].split())
    if not pending <= IDS:
        raise ValueError("Invalid scope")
    release.verify_registration("Forma.MonoGame", VERSION, published=True)

    hashes = {name: digest for digest, name in (line.split() for line in checks.decode("ascii").splitlines())}

    def upload(path, flag):
        if path.is_symlink() or hashlib.sha256(path.read_bytes()).hexdigest() != hashes[path.name]:
            raise ValueError(f"Changed artifact {path.name}")
        send(path, flag)

    def archive(name):
        return folder / f"{name}.{VERSION}.nupkg"

    def verify(name):
        if not release.existing(archive(name), name, VERSION):
            raise ValueError(f"Missing approved publication {name}")

    for name in sorted(IDS):
        if name in pending:
            absent(name)
        else:
            verify(name)
    for name in sorted(pending):
        absent(name)
        upload(archive(name), "--no-symbols")
    for name in sorted(IDS):
        if name in pending:
            wait_for_index(name)
        verify(name)
    for name in sorted(IDS):
        upload(folder / f"{name}.{VERSION}.snupkg", "--skip-duplicate")


if __name__ == "__main__":
    folder = release.ROOT / "Artifacts/companions"
    if sys.argv[1:] == ["validate"]:
        (folder / "SHA256SUMS").write_bytes(inventory(folder, os.environ["GITHUB_SHA"]))
    elif sys.argv[1:] == ["publish"]:
        key = os.environ.pop("NUGET_API_KEY")
        if not key.strip():
            raise ValueError("No trusted publishing credential")

        def push(path, flag):
            result = subprocess.run(["dotnet", "nuget", "push", str(path), "--source", release.SOURCE,
                                     "--api-key", key, flag])
            if result.returncode:
                raise SystemExit(f"Stop and reconcile {path.name}")

        publish(folder, os.environ, push)
    else:
        raise SystemExit("Expected validate or publish")
