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

    def test_queue_occupancy_separates_repo_overlap_and_deduplicates_slots(self):
        observed_wait = report["observed_queue_wait"]
        job = dict(JOB, created_at="2026-12-16T04:00:00Z", started_at="2026-12-16T04:10:00Z")

        def slot(name, start, end, label="Windows"):
            return dict(runner_name=name, labels=[label],
                        started_at=f"2026-12-16T04:{start}:00Z", completed_at=f"2026-12-16T04:{end}:00Z")

        observed = [
            ("test/Forma", slot("runner-a", "00", "08")),
            ("test/forma", slot("runner-a", "00", "09")),
            ("test/Forma", slot("runner-b", "01", "03")),
            ("test/TraceArena", slot("runner-b", "04", "08")),
            ("test/TraceArena", slot("unrelated", "00", "15", label="Linux")),
        ]
        self.assertEqual(observed_wait(job, "Windows", 2, "test/Forma", observed), (120, 240, 240))
        self.assertEqual(observed_wait(job, "Windows", 1, "test/Forma", observed), (300, 240, 60))

    def test_occupancy_clips_running_jobs_to_the_queue_window(self):
        observed_wait = report["observed_queue_wait"]
        peer = dict(JOB, labels=["Windows"], started_at=RUN["created_at"], completed_at=RUN["updated_at"])
        self.assertEqual(observed_wait(JOB, "Windows", 1, "test/Forma", [("test/TraceArena", peer)]),
                         (0, 180, 0))


if __name__ == "__main__":
    unittest.main()
