# SPDX-License-Identifier: MIT
"""Use the real local batch, replacing network reads and writes with test doubles."""
from contextlib import ExitStack
import hashlib
import os
import shutil
import tempfile
import unittest
from unittest.mock import patch

import companions as c


class RegistrationTests(unittest.TestCase):
    """No artifacts required. These checks also run in pull request CI."""

    def test_disjoint_ids(self):
        self.assertEqual(len(c.IDS), 4)
        self.assertFalse(c.IDS & (c.release.PACKAGE_IDS | c.release.REGISTERED_IDS))

    @patch("subprocess.check_output")
    def test_confirm_absent(self, fetch):
        with self.assertRaises(ValueError):
            c.absent("Forma.MonoGame")
        fetch.assert_not_called()
        for status in ("200", "403", "500", "000"):
            for responses in ([status], ["404", status]):
                with self.subTest(responses=responses), self.assertRaises(ValueError):
                    fetch.side_effect = responses
                    c.absent(c.ACCESS)
        fetch.side_effect = ["404", "404"]
        c.absent(c.ACCESS)

    @patch("time.sleep")
    def test_index_lag_after_upload(self, sleep):
        with patch("subprocess.check_output", side_effect=[
            "\n404", '{"versions":["0.1.0-alpha.2"]}\n200', '{"versions":["' + c.VERSION + '"]}\n200'
        ]):
            c.wait_for_index(c.ACCESS)
        self.assertEqual(sleep.call_count, 2)
        for response in ("\n404", "\n403", "bad\n200"):
            with patch("subprocess.check_output", return_value=response), self.assertRaises(ValueError):
                c.wait_for_index(c.ACCESS)

    @patch("subprocess.run")
    @patch("time.sleep")
    def test_ten_minute_index_delay_only_retries_reads(self, sleep, push):
        responses = ["\n404"] * 40 + ['{"versions":["' + c.VERSION + '"]}\n200']
        with patch("subprocess.check_output", side_effect=responses):
            c.wait_for_index(c.ACCESS)
        self.assertEqual(sleep.call_count, 40)
        self.assertTrue(all(call.args == (15,) for call in sleep.call_args_list))
        push.assert_not_called()


class CompanionTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.folder = c.Path(temp.name) / "bundle"
        shutil.copytree(c.release.ROOT / "Artifacts/companions", self.folder)
        digest = hashlib.sha256((self.folder / "SHA256SUMS").read_bytes()).hexdigest()
        commit = os.environ["GITHUB_SHA"]
        self.env = dict(GITHUB_REPOSITORY="zigrok/Forma", GITHUB_EVENT_NAME="workflow_dispatch",
                        GITHUB_REF="refs/heads/main", GITHUB_SHA=commit, APPROVED_COMMIT=commit,
                        GITHUB_WORKFLOW_REF="zigrok/Forma/.github/workflows/companions.yml@refs/heads/main",
                        APPROVED_CHECKSUM_SHA256=digest, APPROVED_ABSENT_IDS=" ".join(c.IDS))
        self.sent = []
        stack = ExitStack()
        self.addCleanup(stack.close)
        for target in ("companions.absent", "release.verify_registration",
                       "companions.wait_for_index", "release.existing"):
            stack.enter_context(patch(target, return_value=True))

    def publish(self):
        c.publish(self.folder, self.env, lambda path, flag: self.sent.append((path.name, flag)))

    def test_first(self):
        self.publish()
        self.assertEqual([flag for _, flag in self.sent], ["--no-symbols"] * 4 + ["--skip-duplicate"] * 4)

    def test_partial(self):
        self.env["APPROVED_ABSENT_IDS"] = c.ACCESS
        self.publish()
        self.assertEqual(len(self.sent), 5)
        self.assertEqual(self.sent[0][0], f"{c.ACCESS}.{c.VERSION}.nupkg")

    def test_symbols_only_after_indexing(self):
        with patch("companions.wait_for_index", side_effect=ValueError("index lag")), \
                self.assertRaisesRegex(ValueError, "index lag"):
            self.publish()
        self.assertEqual([flag for _, flag in self.sent], ["--no-symbols"] * 4)
        self.sent.clear()
        self.env["APPROVED_ABSENT_IDS"] = ""
        self.publish()
        self.assertEqual([flag for _, flag in self.sent], ["--skip-duplicate"] * 4)

    def test_race_stops_before_upload(self):
        with patch("companions.absent", side_effect=[None] * 4 + [ValueError("race")]), \
                self.assertRaisesRegex(ValueError, "race"):
            self.publish()
        self.assertFalse(self.sent)

    def test_artifact_changed_during_preflight(self):
        path = self.folder / f"{min(c.IDS)}.{c.VERSION}.nupkg"
        with patch("release.verify_registration", side_effect=lambda *a, **kw: path.write_bytes(b"changed")), \
                self.assertRaisesRegex(ValueError, "Changed artifact"):
            self.publish()
        self.assertFalse(self.sent)

    def test_conflict_stops_batch(self):
        self.env["APPROVED_ABSENT_IDS"] = c.ACCESS
        with patch("release.existing", return_value=False), self.assertRaises(ValueError):
            self.publish()
        self.assertFalse(self.sent)

    def test_unapproved(self):
        for key in ("APPROVED_COMMIT", "APPROVED_CHECKSUM_SHA256", "APPROVED_ABSENT_IDS",
                    "GITHUB_REF", "GITHUB_WORKFLOW_REF", "GITHUB_EVENT_NAME", "GITHUB_REPOSITORY"):
            with self.subTest(key=key), patch.dict(self.env, {key: "unexpected"}), self.assertRaises(ValueError):
                self.publish()
        self.assertFalse(self.sent)

    def test_checksum_symlink(self):
        manifest = self.folder / "SHA256SUMS"
        target = manifest.rename(self.folder.parent / "manifest")
        manifest.symlink_to(target)
        with self.assertRaisesRegex(ValueError, "Checksum mismatch"):
            self.publish()
        self.assertFalse(self.sent)

    def test_changed_font_notices(self):
        with patch("companions.FONT_NOTICES_SHA256", "0" * 64), self.assertRaisesRegex(ValueError, "font component"):
            self.publish()
        self.assertFalse(self.sent)

    def test_unexpected_archive(self):
        (self.folder / "extra.nupkg").touch()
        with self.assertRaises(ValueError):
            self.publish()
        self.assertFalse(self.sent)


if __name__ == "__main__":
    unittest.main()
