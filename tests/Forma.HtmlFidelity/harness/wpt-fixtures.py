# Copyright (c) 2026 Igor Hipólito Vieira
# SPDX-License-Identifier: MIT

import argparse
import hashlib
import json
from pathlib import Path
from urllib.request import urlopen


def main():
    fixtures = Path(__file__).resolve().parent.parent / "fixtures/wpt"
    parser = argparse.ArgumentParser(description="Verify or populate the pinned WPT fixture cache.")
    parser.add_argument("cache", type=Path, help="Directory containing the upstream WPT files")
    parser.add_argument("--fetch", action="store_true", help="Download missing files at the pinned revision")
    parser.add_argument("--inventory", type=Path, default=fixtures / "inventory.json",
                        help="Fixture inventory to verify")
    args = parser.parse_args()

    inventory = json.loads(args.inventory.read_text(encoding="utf-8"))
    revision = inventory["upstreamRevision"]
    upstream = f"https://raw.githubusercontent.com/web-platform-tests/wpt/{revision}/"
    files = {}
    for path, expected in inventory["files"].items():
        target = args.cache / path
        result = {"expectedSha256": expected}
        try:
            try:
                content = target.read_bytes()
                downloaded = False
            except FileNotFoundError:
                if not args.fetch:
                    raise
                with urlopen(upstream + path, timeout=20) as response:
                    content = response.read()
                downloaded = True

            actual = hashlib.sha256(content).hexdigest()
            result["actualSha256"] = actual
            result["verified"] = actual == expected
            if downloaded and result["verified"]:
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(content)
        except OSError as error:
            result.update(verified=False, error=str(error))
        files[path] = result

    verified = all(result["verified"] for result in files.values())
    print(json.dumps({
        "schemaVersion": inventory["schemaVersion"],
        "kind": "wpt-fixture-integrity",
        "upstreamRevision": revision,
        "verified": verified,
        "files": files,
    }, indent=2))
    return 0 if verified else 1


if __name__ == "__main__":
    raise SystemExit(main())
