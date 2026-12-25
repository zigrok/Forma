# SPDX-License-Identifier: MIT
"""One approved alpha.3 batch from the manual Release workflow."""
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import time

import release

VERSION = "0.1.0-alpha.3"
FIRST = frozenset({
    "Forma.Html.Build.FNA", "Forma.Html.Build.MonoGame",
    "Forma.Html.HotReload.FNA", "Forma.Html.HotReload.MonoGame",
    "Forma.Stories.FNA", "Forma.Stories.MonoGame",
    "Forma.Html.Tool", "Forma.Xaml.Tool",
})
CORES = ("Forma.FNA", "Forma.MonoGame")


def validate(bundle, commit, digest):
    files = release.approved(VERSION)
    if (release.PACKAGE_IDS - release.REGISTERED_IDS != FIRST
            or release.REGISTERED_IDS & FIRST or len(FIRST) != 8):
        raise ValueError("First-registration scope changed")
    if not re.fullmatch("[0-9a-f]{40}", commit):
        raise ValueError("Invalid commit")
    if {p.name for p in bundle.iterdir()} != set(files) | {"SHA256SUMS"}:
        raise ValueError("Unexpected bundle")
    if any(p.is_symlink() or not p.is_file() for p in bundle.iterdir()):
        raise ValueError("Expected regular files")
    checks = (bundle / "SHA256SUMS").read_bytes()
    if hashlib.sha256(checks).hexdigest() != digest:
        raise ValueError("Unapproved checksum manifest")
    expected = {}
    for filename, name in files.items():
        path = bundle / filename
        release.check_identity(path, name, VERSION, commit)
        release.contents(path)
        expected[filename] = hashlib.sha256(path.read_bytes()).hexdigest()
    lines = checks.decode("ascii").splitlines()
    if sorted(lines) != sorted(f"{value}  {key}" for key, value in expected.items()):
        raise ValueError("Checksum mismatch")
    return expected


def require_absent(name):
    if name not in FIRST:
        raise ValueError("Unexpected new ID")
    base = f"https://api.nuget.org/v3-flatcontainer/{name.lower()}"
    for url in (f"{base}/index.json", f"{base}/{VERSION}/{name.lower()}.{VERSION}.nupkg"):
        status = subprocess.check_output(
            ["curl", "-sS", "--max-time", "30", "-o", os.devnull, "-w", "%{http_code}", url],
            text=True)
        if status != "404":
            raise ValueError(f"Expected absence of {name}, got {status}")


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


def execute(bundle, commit, digest, absent, send):
    # A protected reviewer supplies the remaining absent IDs again on each retry.
    if not absent <= FIRST:
        raise ValueError("Invalid registration request")
    hashes = validate(bundle, commit, digest)
    order = [*CORES, *sorted(FIRST), *sorted(release.REGISTERED_IDS - set(CORES))]

    def package(name):
        return bundle / f"{name}.{VERSION}.nupkg"

    def verify(name):
        if name in pending:
            wait_for_index(name)
        if not release.existing(package(name), name, VERSION):
            raise ValueError(f"Not yet indexed: {name}")

    def upload(path, scope):
        if path.is_symlink() or hashlib.sha256(path.read_bytes()).hexdigest() != hashes[path.name]:
            raise ValueError("Artifact changed")
        send(path, scope)

    pending = set()
    for name in order:
        if name in absent:
            require_absent(name)
            pending.add(name)
        elif not release.existing(package(name), name, VERSION):
            if name in FIRST:
                raise ValueError(f"Unexpected existing registration: {name}")
            pending.add(name)

    for name in order:
        if name not in pending:
            continue
        if name in absent:
            require_absent(name)
        upload(package(name), "first" if name in absent else "versions")
        if name in CORES:
            verify(name)
            pending.remove(name)
    # Stop on indexing lag. A retry needs renewed review of the remaining IDs.
    for name in order:
        verify(name)
    for name in sorted(release.SYMBOL_IDS):
        upload(bundle / f"{name}.{VERSION}.snupkg", "symbols")


def main():
    env = os.environ
    commit = env["GITHUB_SHA"]
    if (env["GITHUB_REPOSITORY"] != "zigrok/Forma"
            or env["GITHUB_EVENT_NAME"] != "workflow_dispatch"
            or env["GITHUB_REF"] != "refs/heads/main"
            or env["GITHUB_WORKFLOW_REF"] != "zigrok/Forma/.github/workflows/release.yml@refs/heads/main"
            or env["APPROVED_COMMIT"] != commit):
        raise ValueError("Not an approved first-registration run")
    key = env.pop("NUGET_API_KEY")
    if not key.strip():
        raise ValueError("Missing trusted publishing credential")

    def send(path, scope):
        flag = "--skip-duplicate" if scope == "symbols" else "--no-symbols"
        result = subprocess.run(["dotnet", "nuget", "push", str(path), "--source", release.SOURCE,
                                 "--api-key", key, flag])
        if result.returncode:
            raise SystemExit(f"Stop and reconcile {path.name}")

    execute(Path(release.PACKAGES), commit, env["APPROVED_CHECKSUM_SHA256"],
            frozenset(env["APPROVED_ABSENT_IDS"].split()), send)


if __name__ == "__main__":
    main()
