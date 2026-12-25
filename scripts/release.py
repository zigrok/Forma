# SPDX-License-Identifier: MIT
"""Release eligibility, package allowlist and immutable retry checks."""
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
PACKAGES = ROOT / "Artifacts/release-packages"
SOURCE = "https://api.nuget.org/v3/index.json"
# Pin the complete batch independently of the build manifest and registration approvals.
SYMBOL_IDS = frozenset(
    f"{family}.{runtime}"
    for family in ("Forma", "Forma.DynamicText", "Forma.Media", "Forma.Svg.Skia",
                   "Forma.Svg.ThorVG", "Forma.Html.HotReload", "Forma.Xaml.HotReload", "Forma.Stories")
    for runtime in ("MonoGame", "FNA")
)
PACKAGE_IDS = SYMBOL_IDS | {
    "Forma.Html.Build.MonoGame", "Forma.Html.Build.FNA",
    "Forma.Xaml.Build.MonoGame", "Forma.Xaml.Build.FNA",
    "Forma.Html.Tool", "Forma.Xaml.Tool",
}

# Changes require ownership and release review.
REGISTERED_IDS = frozenset({
    "Forma.MonoGame", "Forma.FNA",
    "Forma.DynamicText.MonoGame", "Forma.DynamicText.FNA",
    "Forma.Media.MonoGame", "Forma.Media.FNA",
    "Forma.Svg.Skia.MonoGame", "Forma.Svg.Skia.FNA",
    "Forma.Svg.ThorVG.MonoGame", "Forma.Svg.ThorVG.FNA",
    "Forma.Html.Build.MonoGame", "Forma.Html.Build.FNA",
    "Forma.Html.HotReload.MonoGame", "Forma.Html.HotReload.FNA",
    "Forma.Xaml.Build.MonoGame", "Forma.Xaml.Build.FNA",
    "Forma.Xaml.HotReload.MonoGame", "Forma.Xaml.HotReload.FNA",
    "Forma.Stories.MonoGame", "Forma.Stories.FNA",
    "Forma.Html.Tool", "Forma.Xaml.Tool",
})
NUMBER = r"(?:0|[1-9][0-9]*)"
VERSION = rf"({NUMBER}\.{NUMBER}\.{NUMBER})(?:-(alpha|beta|rc)\.({NUMBER}))?"


def plan(event, ref, base, number, merged=False, enabled=False):
    match = re.fullmatch(VERSION, base)
    if not match:
        raise ValueError("Expected a stable version or numbered alpha, beta or rc")
    if event == "workflow_dispatch":
        return "validate", base
    if event != "push":
        return "skip", base
    if ref.startswith("refs/tags/"):
        if ref != "refs/tags/v" + base:
            raise ValueError("Tag does not match FormaVersion")
        return "production", base
    if ref != "refs/heads/main" or not merged or not match[2]:
        return "skip", base
    if not re.fullmatch("[1-9][0-9]*", number):
        raise ValueError("Invalid run number")
    version = f"{match[1]}-{match[2]}.{int(match[3]) + 1}.{number}"
    return ("preview" if enabled else "validate"), version


def prepare():
    env = os.environ
    event, ref = env["GITHUB_EVENT_NAME"], env["GITHUB_REF"]
    if env["GITHUB_REPOSITORY"] != "zigrok/Forma":
        raise ValueError("Unexpected repository")
    merged = False
    if event == "push" and ref == "refs/heads/main":
        payload = json.loads(Path(env["GITHUB_EVENT_PATH"]).read_text())
        if payload["repository"]["default_branch"] == "main" and not (payload["created"] or payload["deleted"] or payload["forced"]):
            sha = env["GITHUB_SHA"]
            pulls = json.loads(subprocess.check_output(
                ["gh", "api", f"repos/zigrok/Forma/commits/{sha}/pulls"]))
            merged = any(p["merged_at"] and p["merge_commit_sha"] == sha
                         and p["base"]["ref"] == "main"
                         and p["base"]["repo"]["full_name"] == "zigrok/Forma" for p in pulls)
    base = ET.parse(ROOT / "Directory.Build.props").findtext(".//FormaVersion")
    mode, version = plan(event, ref, base, env["GITHUB_RUN_NUMBER"], merged,
                         env.get("ENABLE_PREVIEWS") == "true")
    if mode == "production":
        payload = json.loads(Path(env["GITHUB_EVENT_PATH"]).read_text())
        if (payload.get("ref") != ref or payload.get("created") is not True
                or payload.get("forced") is not False or payload.get("deleted") is not False):
            raise ValueError("Production requires an unforced tag creation")
        tags = subprocess.check_output(
            ["gh", "api", "--paginate", "repos/zigrok/Forma/releases",
             "--jq", ".[] | select(.draft == false) | .tag_name"], text=True)
        if ref.removeprefix("refs/tags/") in tags.splitlines():
            raise ValueError("This GitHub release is already published")
    print(mode, version)
    with open(env["GITHUB_OUTPUT"], "a") as output:
        print(f"mode={mode}\nversion={version}", file=output)


def set_version(version):
    if not re.fullmatch(VERSION + r"(?:\.[1-9][0-9]*)?", version):
        raise ValueError("Invalid version")
    props = ROOT / "Directory.Build.props"
    updated, count = re.subn(r"<FormaVersion>[^<]+</FormaVersion>",
                             f"<FormaVersion>{version}</FormaVersion>", props.read_text())
    if count != 1:
        raise ValueError("Ambiguous version")
    props.write_text(updated)


def approved(version):
    manifest = json.loads((ROOT / "scripts/release-packages.json").read_text())
    files = {}
    for entry in manifest["packages"] + manifest["tools"]:
        name = entry["id"]
        if not re.fullmatch(r"Forma(?:\.[A-Za-z]+)+", name):
            raise ValueError(name)
        for suffix in (["nupkg", "snupkg"] if entry.get("symbols", True) else ["nupkg"]):
            filename = f"{name}.{version}.{suffix}"
            if filename in files:
                raise ValueError(filename)
            files[filename] = name
    expected = {f"{name}.{version}.nupkg" for name in PACKAGE_IDS}
    expected.update(f"{name}.{version}.snupkg" for name in SYMBOL_IDS)
    if set(files) != expected:
        raise ValueError("Release manifest does not match the required package and symbol inventory")
    return files


def contents(path):
    # NuGet repository signing changes the archive and adds a signature.
    with zipfile.ZipFile(path) as archive:
        names = archive.namelist()
        if len(names) != len(set(names)):
            raise ValueError("Duplicate archive entries")
        return {key: hashlib.sha256(archive.read(key)).digest()
                for key in names if key != ".signature.p7s"}


def verify_registration(name, version, *, published):
    url = f"https://api.nuget.org/v3-flatcontainer/{name.lower()}/index.json"
    response = subprocess.check_output(
        ["curl", "-sS", "--max-time", "30", "-w", "\n%{http_code}", url], text=True)
    body, _, status = response.rpartition("\n")
    if status != "200":
        raise ValueError(f"Cannot verify registration for {name} ({status})")
    index = json.loads(body)
    versions = index.get("versions") if isinstance(index, dict) else None
    if (not isinstance(versions, list) or not versions
            or not all(isinstance(v, str) and re.fullmatch(VERSION + r"(?:\.[1-9][0-9]*)?", v)
                       for v in versions)):
        raise ValueError(f"Invalid registration index for {name}")
    if (version in versions) != published:
        raise ValueError(f"Registration index and archive disagree for {name} {version}")


def existing(path, name, version):
    url = f"https://api.nuget.org/v3-flatcontainer/{name.lower()}/{version}/{path.name.lower()}"
    with tempfile.TemporaryDirectory() as directory:
        remote = Path(directory) / "remote.nupkg"
        code = subprocess.check_output(["curl", "-sSL", "--max-time", "120", "-o", remote,
                                        "-w", "%{http_code}", url], text=True)
        if code == "404":
            # The archive alone cannot distinguish a new version from a new ID.
            verify_registration(name, version, published=False)
            return False
        if code != "200" or contents(remote) != contents(path):
            raise ValueError(f"Cannot confirm identical published package {name} ({code})")
        verify_registration(name, version, published=True)
        return True


def check_identity(path, name, version, commit):
    with zipfile.ZipFile(path) as archive:
        specs = [key for key in archive.namelist() if key.lower().endswith(".nuspec")]
        if specs != [name + ".nuspec"]:
            raise ValueError(f"Unexpected package metadata in {path.name}")
        metadata = ET.fromstring(archive.read(specs[0])).find("{*}metadata")
        repository = metadata.find("{*}repository")
        if (metadata.findtext("{*}id") != name or metadata.findtext("{*}version") != version
                or repository is None or repository.get("commit") != commit
                or repository.get("url") != "https://github.com/zigrok/Forma"):
            raise ValueError(f"Unexpected identity or source in {path.name}")


def publish(version):
    files = approved(version)
    if set(p.name for p in PACKAGES.iterdir()) != set(files) | {"SHA256SUMS"}:
        raise ValueError("Unexpected release file set")
    # Preflight the entire batch before pushing anything. A race fails closed.
    for filename, name in files.items():
        check_identity(PACKAGES / filename, name, version, os.environ["GITHUB_SHA"])
    held = set(files.values()) - REGISTERED_IDS
    if held:
        raise ValueError("Registration review required: " + ", ".join(sorted(held)))
    pending = []
    for filename, name in files.items():
        path = PACKAGES / filename
        if path.suffix == ".nupkg" and existing(path, name, version):
            print("Already published and identical:", name)
            continue
        pending.append(path)
    for path in pending:
        args = ["dotnet", "nuget", "push", str(path), "--source", SOURCE,
                "--api-key", os.environ["NUGET_API_KEY"]]
        args.append("--no-symbols" if path.suffix == ".nupkg" else "--skip-duplicate")
        if subprocess.run(args).returncode:
            sys.exit(f"Push failed for {path.name}")


if __name__ == "__main__":
    {"prepare": prepare, "set-version": set_version, "publish": publish}[sys.argv[1]](*sys.argv[2:])
