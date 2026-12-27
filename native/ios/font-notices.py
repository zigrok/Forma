# SPDX-License-Identifier: MIT
"""Collect component notices from the two SHA-256-pinned CMake downloads."""
from pathlib import Path
import re
import sys


def notices(deps):
    sections = [b"""The iOS text backend uses FreeType 2.14.3 under the FreeType Project
License and HarfBuzz 14.4.0 under its Old MIT license and component licenses.
This software is based in part on the work of the FreeType Team.
The source trees include optional components. Identical notices appear once."""]
    for path in ("freetype-src/LICENSE.TXT", "freetype-src/src/bdf/README",
                 "freetype-src/src/pcf/README", "harfbuzz-src/src/ms-use/COPYING"):
        text = (deps / path).read_bytes()
        if path.endswith("/README"):
            text = text[text.index(b"\nLicense\n") + 1:]
        sections.append(path.encode() + b"\n\n" + text)

    # Include the individual driver, hash, shaping and other embedded
    # copyright grants alongside the umbrella licenses in the package.
    blocks = {}
    for folder in ("freetype-src/include", "freetype-src/src", "harfbuzz-src/src"):
        for path in sorted((deps / folder).rglob("*")):
            if path.suffix not in (".c", ".cc", ".h", ".hh") or "tools" in path.relative_to(deps).parts:
                continue
            for block in re.findall(rb"/\*.*?\*/", path.read_bytes(), re.S):
                if (re.search(rb"copyright[ \t]+(?:\(c\)|[12]\d{3}|\xc2\xa9)", block, re.I)
                        and re.search(rb"permission|redistribution", block, re.I)):
                    blocks.setdefault(block, []).append(path.relative_to(deps).as_posix())
    for block, paths in blocks.items():
        sections.append("\n".join(paths).encode() + b"\n\n" + block)
    return b"\n\n".join(sections) + b"\n"


if __name__ == "__main__":
    root = Path(sys.argv[1])
    platform = sys.argv[2] if len(sys.argv) > 2 else "iOS"
    prefix = {"iOS": "iphone", "tvOS": "appletv"}[platform]
    data = notices(root / f"{prefix}os/text/_deps")
    if data != notices(root / f"{prefix}simulator/text/_deps"):
        raise ValueError("Inconsistent font library notices between device and simulator")
    output = root / platform
    output.mkdir(exist_ok=True)
    (output / "Font-components.txt").write_bytes(data.replace(b"The iOS", b"The " + platform.encode(), 1))
