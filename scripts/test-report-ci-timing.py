#!/usr/bin/env python3
"""Exercise the timing report against deterministic Actions metadata."""

from pathlib import Path
import runpy
import unittest


report = runpy.run_path(str(Path(__file__).with_name("report-ci-timing.py")))
RUN = {
    "id": 42,
    "name": "CI",
    "status": "completed",
    "run_attempt": 1,
    "event": "pull_request",
    "head_sha": "abc123",
    "created_at": "2026-12-16T04:00:00Z",
    "updated_at": "2026-12-16T04:20:00Z",
    "conclusion": "success",
    "html_url": "https://github.com/test/Forma/actions/runs/42",
}
JOB = {
    "name": "MonoGame / Windows",
    "runner_name": "test-agent",
    "conclusion": "success",
    "created_at": "2026-12-16T04:04:00Z",
    "started_at": "2026-12-16T04:07:00Z",
    "completed_at": "2026-12-16T04:19:00Z",
    "steps": [{
        "name": "Validate | both",
        "conclusion": "success",
        "started_at": "2026-12-16T04:08:00Z",
        "completed_at": "2026-12-16T04:11:15Z",
    }],
}


class TimingReportTests(unittest.TestCase):
    def test_budget_includes_wait_and_post_job_completion(self):
        markdown, passes = report["render_run"](RUN, [[JOB]], 1200, include_steps=True)
        self.assertTrue(passes)
        self.assertIn("Elapsed **20:00**", markdown)
        self.assertIn("test-agent | success | 7:00 | 3:00 | 12:00", markdown)
        self.assertIn("Validate &#124; both | success | 3:15", markdown)
        self.assertFalse(report["render_run"](RUN, [[JOB]], 1199)[1])

    def test_missing_and_skipped_jobs_do_not_pass(self):
        markdown, passes = report["render_run"](RUN, [[JOB]], 1200, expected_jobs={"lint"})
        self.assertFalse(passes)
        self.assertIn("Missing reference jobs: lint", markdown)
        skipped = dict(JOB, conclusion="skipped", started_at=None, completed_at=None)
        markdown, passes = report["render_run"](RUN, [[skipped]], 1200)
        self.assertFalse(passes)
        self.assertIn("skipped | — | — | —", markdown)

    def test_all_requested_attempts_and_job_pages_are_reported(self):
        calls = []

        def api(endpoint, *, paginated=False):
            calls.append((endpoint, paginated))
            if not paginated:
                return dict(RUN, run_attempt=2)
            if "/attempts/1/jobs" in endpoint:
                return [{"jobs": [dict(JOB, conclusion="failure")]}, {"jobs": [dict(JOB, name="lint")]}]
            return [{"jobs": [JOB]}]

        run, attempts = report["fetch_run"]("test/Forma", 42, api)
        self.assertEqual([len(attempt) for attempt in attempts], [2, 1])
        self.assertEqual(calls, [
            ("repos/test/Forma/actions/runs/42", False),
            ("repos/test/Forma/actions/runs/42/attempts/1/jobs?per_page=100", True),
            ("repos/test/Forma/actions/runs/42/attempts/2/jobs?per_page=100", True),
        ])
        markdown, passes = report["render_run"](run, attempts, 1200)
        self.assertFalse(passes)
        self.assertIn("Attempt 2", markdown)
        self.assertIn("lint", markdown)


if __name__ == "__main__":
    unittest.main()
