# SPDX-License-Identifier: MIT
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
import zipfile

import release


class Policy(unittest.TestCase):
    def test_events(self):
        base = "0.1.0-alpha.2"
        main = "refs/heads/main"
        tag = "refs/tags/v" + base
        cases = [
            ("pull_request", main, True, True, "skip"),
            ("workflow_dispatch", tag, True, True, "validate"),
            ("push", main, False, True, "skip"),
            ("push", "refs/heads/topic", True, True, "skip"),
            ("push", main, True, False, "validate"),
            ("push", main, True, True, "preview"),
            ("push", tag, False, False, "production"),
        ]
        for event, ref, merged, enabled, mode in cases:
            with self.subTest(event=event, ref=ref, mode=mode):
                self.assertEqual(release.plan(event, ref, base, "12", merged, enabled)[0], mode)
        with self.assertRaises(ValueError):
            release.plan("push", tag + ".1", base, "12")
        self.assertEqual(release.plan("push", main, "1.0.0", "1", True, True)[0], "skip")
        self.assertEqual(release.plan("push", "refs/tags/v1.0.0", "1.0.0", "1")[0], "production")

    @patch("release.subprocess.check_output")
    def test_exact_merge_and_retry(self, api):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            event = root / "push.json"
            output = root / "output"
            event.write_text(json.dumps(dict(repository={"default_branch": "main"}, created=False, deleted=False, forced=False)))
            (root / "Directory.Build.props").write_text(
                "<Project><FormaVersion>0.1.0-alpha.2</FormaVersion></Project>")
            pull = dict(merged_at="today", merge_commit_sha="abc",
                        base=dict(ref="main", repo=dict(full_name="zigrok/Forma")))
            api.return_value = json.dumps([pull])
            with patch.object(release, "ROOT", root), patch.dict(
                os.environ, GITHUB_REPOSITORY="zigrok/Forma", GITHUB_EVENT_NAME="push",
                GITHUB_REF="refs/heads/main", GITHUB_SHA="abc", GITHUB_RUN_NUMBER="12",
                GITHUB_OUTPUT=str(output), GITHUB_EVENT_PATH=str(event), ENABLE_PREVIEWS="true"
            ):
                for attempt in ("1", "2"):
                    os.environ["GITHUB_RUN_ATTEMPT"] = attempt
                    release.prepare()
                self.assertEqual(output.read_text(), "mode=preview\nversion=0.1.0-alpha.3.12\n" * 2)
                release.set_version("0.1.0-alpha.3.12")
                self.assertIn(">0.1.0-alpha.3.12<", (root / "Directory.Build.props").read_text())
                os.environ["GITHUB_SHA"] = "other"
                release.set_version("0.1.0-alpha.2")
                release.prepare()
                self.assertTrue(output.read_text().endswith("mode=skip\nversion=0.1.0-alpha.2\n"))
                event.write_text(json.dumps(dict(repository={"default_branch": "main"}, created=False, deleted=False, forced=True)))
                release.prepare()
                self.assertEqual(api.call_count, 3)

    @patch("release.subprocess.check_output")
    def test_tag_creation_and_retry(self, api):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            event = root / "push.json"
            output = root / "output"
            (root / "Directory.Build.props").write_text(
                "<Project><FormaVersion>1.0.0</FormaVersion></Project>")
            tag = "refs/tags/v1.0.0"
            creation = dict(ref=tag, created=True, deleted=False, forced=False)
            api.return_value = ""
            with patch.object(release, "ROOT", root), patch.dict(
                os.environ, GITHUB_REPOSITORY="zigrok/Forma", GITHUB_EVENT_NAME="push",
                GITHUB_REF=tag, GITHUB_RUN_NUMBER="12", GITHUB_OUTPUT=str(output),
                GITHUB_EVENT_PATH=str(event)
            ):
                for change in (dict(created=False, forced=True), dict(created=False, deleted=True),
                               dict(forced=True), dict(deleted=True), dict(created=False),
                               dict(ref="refs/tags/v2.0.0"), dict(forced=None)):
                    with self.subTest(change=change):
                        event.write_text(json.dumps({**creation, **change}))
                        with self.assertRaisesRegex(ValueError, "tag creation"):
                            release.prepare()
                        self.assertFalse(output.exists())
                        api.assert_not_called()

                event.write_text(json.dumps(creation))
                for attempt in ("1", "2"):
                    os.environ["GITHUB_RUN_ATTEMPT"] = attempt
                    release.prepare()
                expected = "mode=production\nversion=1.0.0\n" * 2
                self.assertEqual(output.read_text(), expected)
                api.return_value = "v1.0.0\n"
                with self.assertRaisesRegex(ValueError, "already published"):
                    release.prepare()
                self.assertEqual(output.read_text(), expected)
                self.assertEqual(api.call_count, 3)

    @patch("release.subprocess.run")
    @patch("release.existing")
    def test_manifest_and_resume(self, existing, push):
        version = "0.1.0-alpha.3.12"
        files = release.approved(version)
        self.assertEqual(len(files), 38)
        with tempfile.TemporaryDirectory() as directory, patch.object(release, "PACKAGES", Path(directory)), \
                patch.dict(os.environ, NUGET_API_KEY="fake", GITHUB_SHA="abc"):
            for filename in [*files, "SHA256SUMS", "Extra.nupkg"]:
                (release.PACKAGES / filename).touch()
            with self.assertRaises(ValueError):
                release.publish(version)
            (release.PACKAGES / "Extra.nupkg").unlink()
            with self.assertRaises(zipfile.BadZipFile):
                release.publish(version)
            for filename, name in files.items():
                with zipfile.ZipFile(release.PACKAGES / filename, "w") as archive:
                    archive.writestr(name + ".nuspec", (
                        f"<package><metadata><id>{name}</id><version>{version}</version>"
                        '<repository url="https://github.com/zigrok/Forma" commit="abc"/>'
                        "</metadata></package>"))
            with patch.dict(os.environ, GITHUB_SHA="wrong"):
                with self.assertRaises(ValueError):
                    release.publish(version)
            held = set(files.values()) - release.REGISTERED_IDS
            self.assertEqual(held, {
                "Forma.Html.Build.MonoGame", "Forma.Html.Build.FNA",
                "Forma.Html.HotReload.MonoGame", "Forma.Html.HotReload.FNA",
                "Forma.Stories.MonoGame", "Forma.Stories.FNA",
                "Forma.Html.Tool", "Forma.Xaml.Tool",
            })
            with self.assertRaisesRegex(ValueError, "Registration review required"):
                release.publish(version)
            existing.assert_not_called()
            push.assert_not_called()
            with patch.object(release, "REGISTERED_IDS", frozenset(files.values())):
                existing.side_effect = [False, ValueError("different")]
                with self.assertRaises(ValueError):
                    release.publish(version)
                push.assert_not_called()
                existing.side_effect = [True] + [False] * 21
                push.return_value.returncode = 0
                release.publish(version)
                self.assertEqual(push.call_count, 37)
                for call in push.call_args_list:
                    args = call[0][0]
                    self.assertEqual(args[3].endswith(".snupkg"), "--skip-duplicate" in args)

    @patch("release.subprocess.run")
    @patch("release.subprocess.check_output")
    @patch("release.check_identity")
    def test_new_version_requires_registered_id_before_any_upload(self, identity, fetch, push):
        version = "1.0.0"
        files = release.approved(version)
        registered = '{"versions":["0.1.0-alpha.2"]}\n200'
        with tempfile.TemporaryDirectory() as directory, patch.object(release, "PACKAGES", Path(directory)), \
                patch.object(release, "REGISTERED_IDS", frozenset(files.values())), \
                patch.dict(os.environ, NUGET_API_KEY="fake", GITHUB_SHA="abc"):
            for filename in [*files, "SHA256SUMS"]:
                (release.PACKAGES / filename).touch()
            # The last ID fails after 21 eligible versions. No packages or symbols may escape.
            for index in ("missing\n404", "error\n503", "bad\n200", '{"versions":[]}\n200',
                          '{"versions":["invalid"]}\n200', '{"versions":["1.0.0"]}\n200'):
                with self.subTest(index=index):
                    fetch.side_effect = ["404", registered] * 21 + ["404", index]
                    with self.assertRaises(ValueError):
                        release.publish(version)
                    self.assertEqual(fetch.call_args.args[0][-1],
                                     "https://api.nuget.org/v3-flatcontainer/forma.xaml.tool/index.json")
                    push.assert_not_called()
            fetch.side_effect = ["404", registered] * 22
            push.return_value.returncode = 0
            release.publish(version)
            self.assertEqual(push.call_count, len(files))

    @patch("release.subprocess.run")
    @patch("release.existing", return_value=False)
    @patch("release.check_identity")
    def test_matching_manifest_and_bundle_cannot_redefine_inventory(self, identity, existing, push):
        original = (release.ROOT / "scripts/release-packages.json").read_text()
        push.return_value.returncode = 0
        for mode, version in (("preview", "0.1.0-alpha.3.12"), ("production", "1.0.0")):
            for case in ("registered-only", "missing-symbol", "swapped-symbol", "renamed"):
                with self.subTest(mode=mode, case=case), tempfile.TemporaryDirectory() as directory:
                    root = Path(directory)
                    manifest = json.loads(original)
                    entries = manifest["packages"]
                    if case == "registered-only":
                        manifest["packages"] = [e for e in entries if e["id"] in release.REGISTERED_IDS]
                        manifest["tools"] = []
                    elif case == "renamed":
                        entries[0]["id"] = "Forma.Other"
                    else:
                        entries[0]["symbols"] = False
                        if case == "swapped-symbol":
                            manifest["tools"][0]["symbols"] = True
                    (root / "scripts").mkdir()
                    (root / "scripts/release-packages.json").write_text(json.dumps(manifest))
                    bundle = root / "bundle"
                    bundle.mkdir()
                    (bundle / "SHA256SUMS").touch()
                    ids = set()
                    for entry in manifest["packages"] + manifest["tools"]:
                        name = entry["id"]
                        ids.add(name)
                        (bundle / f"{name}.{version}.nupkg").touch()
                        if entry.get("symbols", True):
                            (bundle / f"{name}.{version}.snupkg").touch()
                    with patch.object(release, "ROOT", root), patch.object(release, "PACKAGES", bundle), \
                            patch.object(release, "REGISTERED_IDS", ids), \
                            patch.dict(os.environ, GITHUB_SHA="abc", NUGET_API_KEY="fake"):
                        with self.assertRaisesRegex(ValueError, "inventory"):
                            release.publish(version)
                        existing.assert_not_called()
                        push.assert_not_called()

    @patch("release.subprocess.run")
    @patch("release.subprocess.check_output")
    @patch("release.print", create=True)
    def test_symbol_retries_require_matching_indexes(self, log, fetch, push):
        for mode, version in (("preview", "0.1.0-alpha.3.12"), ("production", "1.0.0")):
            files = release.approved(version)
            with self.subTest(mode=mode), tempfile.TemporaryDirectory() as directory, \
                    patch.object(release, "PACKAGES", Path(directory)), \
                    patch.object(release, "REGISTERED_IDS", frozenset(files.values())), \
                    patch.dict(os.environ, GITHUB_SHA="abc", NUGET_API_KEY="fake"):
                (release.PACKAGES / "SHA256SUMS").touch()
                for filename, name in files.items():
                    with zipfile.ZipFile(release.PACKAGES / filename, "w") as archive:
                        archive.writestr(name + ".nuspec", (
                            f"<package><metadata><id>{name}</id><version>{version}</version>"
                            '<repository url="https://github.com/zigrok/Forma" commit="abc"/>'
                            "</metadata></package>"))
                valid = json.dumps({"versions": [version]}) + "\n200"
                indexes = []
                new_id = None

                def download(args, text):
                    url = args[-1]
                    if url.endswith("/index.json"):
                        indexes.append(url)
                        if new_id and new_id in url:
                            return '{"versions":["0.0.1"]}\n200'
                        return last if len(indexes) == 22 else valid
                    if new_id and new_id in url:
                        return "404"
                    filename = next(f for f in files if url.endswith("/" + f.lower()))
                    remote = args[args.index("-o") + 1]
                    remote.write_bytes((release.PACKAGES / filename).read_bytes())
                    with zipfile.ZipFile(remote, "a") as archive:
                        archive.writestr(".signature.p7s", "signature")
                    return "200"

                fetch.side_effect = download
                push.return_value.returncode = 0
                for last in ("missing\n404", "bad\n200", '{"versions":["0.0.1"]}\n200'):
                    indexes.clear()
                    with self.assertRaises(ValueError):
                        release.publish(version)
                    push.assert_not_called()
                last = valid
                indexes.clear()
                release.publish(version)
                self.assertEqual(len(set(indexes)), 22)
                self.assertEqual(push.call_count, 16)
                self.assertTrue(all(c.args[0][3].endswith(".snupkg") for c in push.call_args_list))
                push.reset_mock()

                new_id = "/forma.monogame/"
                indexes.clear()
                release.publish(version)
                self.assertEqual(len(set(indexes)), 22)
                expected = {f for f in files if f.endswith(".snupkg")} | {f"Forma.MonoGame.{version}.nupkg"}
                self.assertCountEqual([Path(c.args[0][3]).name for c in push.call_args_list], expected)
                push.reset_mock()

    def test_repository_signature(self):
        with tempfile.TemporaryDirectory() as directory:
            paths = [Path(directory) / name for name in ("original", "signed", "altered")]
            for i, path in enumerate(paths):
                with zipfile.ZipFile(path, "w") as archive:
                    archive.writestr("file", "different" if i == 2 else "same")
                    if i:
                        archive.writestr(".signature.p7s", "signature")
            self.assertEqual(release.contents(paths[0]), release.contents(paths[1]))
            self.assertNotEqual(release.contents(paths[0]), release.contents(paths[2]))


if __name__ == "__main__":
    unittest.main()
