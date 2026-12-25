# SPDX-License-Identifier: MIT
import hashlib
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import Mock, patch
import zipfile

import first_registration as batch
import release


class FirstRegistration(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.bundle = Path(temp.name)
        self.commit = "a" * 40
        lines = []
        for filename, name in release.approved(batch.VERSION).items():
            path = self.bundle / filename
            with zipfile.ZipFile(path, "w") as archive:
                archive.writestr(name + ".nuspec",
                    f'<package><metadata><id>{name}</id><version>{batch.VERSION}</version>'
                    f'<repository url="https://github.com/zigrok/Forma" commit="{self.commit}"/>'
                    '</metadata></package>')
            lines.append(hashlib.sha256(path.read_bytes()).hexdigest() + "  " + filename)
        data = ("\n".join(lines) + "\n").encode()
        (self.bundle / "SHA256SUMS").write_bytes(data)
        self.digest = hashlib.sha256(data).hexdigest()
        self.published = set()
        self.send = Mock(side_effect=self.record)
        self.status = "404"
        for key, effect in [("subprocess.check_output", self.fetch), ("release.existing", self.exists)]:
            hook = patch(key, side_effect=effect)
            hook.start()
            self.addCleanup(hook.stop)

    def record(self, path, scope):
        if scope != "symbols":
            self.published.add(path.name.removesuffix("." + batch.VERSION + ".nupkg"))

    def fetch(self, args, **kwargs):
        self.assertEqual(args[0], "curl")
        self.assertIn(args[-1].split("/")[4], {s.lower() for s in batch.FIRST})
        return self.status

    def exists(self, path, name, version):
        return name in self.published

    def run_batch(self, absent=batch.FIRST):
        with patch.object(batch, "wait_for_index"):
            batch.execute(self.bundle, self.commit, self.digest, absent, self.send)

    @patch("time.sleep")
    def test_index_lag_after_upload(self, sleep):
        with patch("subprocess.check_output", side_effect=[
            "\n404", '{"versions":["0.1.0-alpha.2"]}\n200', '{"versions":["0.1.0-alpha.3"]}\n200'
        ]):
            batch.wait_for_index("Forma.FNA")
        self.assertEqual(sleep.call_count, 2)
        with patch("subprocess.check_output", return_value="\n404"), self.assertRaises(ValueError):
            batch.wait_for_index("Forma.FNA")
        with patch("subprocess.check_output", return_value="\n403"), self.assertRaises(ValueError):
            batch.wait_for_index("Forma.FNA")

    @patch("time.sleep")
    def test_six_minute_index_delay_only_retries_reads(self, sleep):
        responses = ["\n404"] * 24 + ['{"versions":["0.1.0-alpha.3"]}\n200']
        with patch("subprocess.check_output", side_effect=responses):
            batch.wait_for_index("Forma.FNA")
        self.assertEqual(sleep.call_count, 24)
        self.send.assert_not_called()

    def test_scopes_order_and_retry(self):
        self.run_batch()
        calls = self.send.call_args_list
        self.assertEqual([c.args[1] for c in calls],
                         ["versions"] * 2 + ["first"] * 8 + ["versions"] * 12 + ["symbols"] * 16)
        self.assertEqual(self.published, release.PACKAGE_IDS)
        self.send.reset_mock()
        self.run_batch(set())
        self.assertEqual(self.send.call_count, 16)
        self.assertTrue(all(c.args[1] == "symbols" for c in self.send.call_args_list))

    def test_no_partial_preflight(self):
        for self.status in ("200", "403", "500", "000"):
            with self.assertRaises(ValueError):
                self.run_batch()
        self.status = "404"
        for absent in (set(), batch.FIRST | {"Forma.FNA"}):
            with self.assertRaises(ValueError):
                self.run_batch(absent)
        with patch.object(release, "existing", side_effect=[False] * 13 + [ValueError("conflict")]):
            with self.assertRaises(ValueError):
                self.run_batch()
        with patch("subprocess.check_output", side_effect=["404", "200"]):
            with self.assertRaises(ValueError):
                self.run_batch()
        self.send.assert_not_called()

    def test_bundle_commit_and_digest(self):
        for commit, digest in [("b" * 40, self.digest), (self.commit, "0" * 64)]:
            with self.assertRaises(ValueError):
                batch.execute(self.bundle, commit, digest, batch.FIRST, self.send)
        path = next(self.bundle.glob("*.snupkg"))
        with zipfile.ZipFile(path, "a") as archive:
            archive.writestr("extra", "changed")
        with self.assertRaises(ValueError):
            self.run_batch()
        path.unlink()
        with self.assertRaises(ValueError):
            self.run_batch()
        self.send.assert_not_called()

    def test_partial_review_and_resume(self):
        def fail(path, scope):
            if len(self.published) == 3:
                raise RuntimeError("stop")
            self.record(path, scope)
        self.send.side_effect = fail
        with self.assertRaises(RuntimeError):
            self.run_batch()
        self.send.reset_mock()
        self.send.side_effect = self.record
        self.run_batch(batch.FIRST - self.published)
        self.assertEqual(self.send.call_count, 35)
        self.assertEqual(sum(c.args[1] == "first" for c in self.send.call_args_list), 7)

    def test_manual_entry_only(self):
        env = dict(GITHUB_SHA=self.commit, GITHUB_REPOSITORY="zigrok/Forma",
                   GITHUB_EVENT_NAME="workflow_dispatch", GITHUB_REF="refs/heads/main",
                   GITHUB_WORKFLOW_REF="zigrok/Forma/.github/workflows/release.yml@refs/heads/main",
                   APPROVED_COMMIT=self.commit, APPROVED_CHECKSUM_SHA256=self.digest,
                   APPROVED_ABSENT_IDS=" ".join(batch.FIRST),
                   NUGET_API_KEY="temporary")
        with patch.object(release, "PACKAGES", self.bundle), patch("subprocess.run") as push:
            for setting in ("GITHUB_REPOSITORY", "GITHUB_REF", "GITHUB_EVENT_NAME",
                            "GITHUB_WORKFLOW_REF", "APPROVED_COMMIT", "NUGET_API_KEY"):
                with patch.dict(os.environ, {**env, setting: ""}), self.assertRaises(ValueError):
                    batch.main()
            push.assert_not_called()
            push.return_value.returncode = 1
            with patch.dict(os.environ, env), self.assertRaises(SystemExit):
                batch.main()
            self.assertEqual(push.call_count, 1)
            self.assertEqual(push.call_args.args[0][-2:], ["temporary", "--no-symbols"])

    def test_lag_and_race(self):
        with patch("subprocess.check_output", side_effect=["404"] * 16 + ["200"]):
            with self.assertRaises(ValueError):
                self.run_batch()
        self.assertEqual(self.published, set(batch.CORES))
        self.send.reset_mock()
        self.send.side_effect = None
        with self.assertRaisesRegex(ValueError, "Not yet indexed"):
            self.run_batch()
        self.assertFalse(any(c.args[1] == "symbols" for c in self.send.call_args_list))


if __name__ == "__main__":
    unittest.main()
