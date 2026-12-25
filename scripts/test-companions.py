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
                       "first_registration.wait_for_index", "release.existing"):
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

    def test_conflict_stops_batch(self):
        self.env["APPROVED_ABSENT_IDS"] = c.ACCESS
        with patch("release.existing", return_value=False), self.assertRaises(ValueError):
            self.publish()
        self.assertFalse(self.sent)

    def test_unapproved(self):
        for key in ("APPROVED_COMMIT", "APPROVED_CHECKSUM_SHA256", "APPROVED_ABSENT_IDS", "GITHUB_REF"):
            with self.subTest(key=key), patch.dict(self.env, {key: "unexpected"}), self.assertRaises(ValueError):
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
