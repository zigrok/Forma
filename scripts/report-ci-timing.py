#!/usr/bin/env python3
"""Report workflow elapsed time, job wait and execution from read-only Actions metadata."""

import argparse
from datetime import datetime
import json
import re
import subprocess
import sys


def actions_api(endpoint, *, paginated=False):
    command = ["gh", "api", endpoint]
    if paginated:
        command += ["--paginate", "--slurp"]
    return json.loads(subprocess.check_output(command, text=True))


def fetch_run(repository, run_id, api=actions_api):
    endpoint = f"repos/{repository}/actions/runs/{run_id}"
    run = api(endpoint)
    if run["name"] != "CI" or run["status"] != "completed":
        raise ValueError(f"run {run_id} must be a completed CI workflow")
    attempts = []
    for attempt in range(1, run["run_attempt"] + 1):
        pages = api(f"{endpoint}/attempts/{attempt}/jobs?per_page=100", paginated=True)
        attempts.append([job for page in pages for job in page["jobs"]])
    return run, attempts


def seconds(start, end):
    if start is None or end is None:
        return None
    start = datetime.fromisoformat(start.replace("Z", "+00:00"))
    end = datetime.fromisoformat(end.replace("Z", "+00:00"))
    return int((end - start).total_seconds())


def format_time(duration):
    if duration is None:
        return "—"
    minutes, remaining = divmod(abs(duration), 60)
    return f"{'-' if duration < 0 else ''}{minutes}:{remaining:02d}"


def markdown_cell(value):
    return str(value or "—").replace("|", "&#124;").replace("\n", " ")


def render_run(run, attempts, budget, include_steps=False, expected_jobs=()):
    created = run["created_at"]
    elapsed = seconds(created, run["updated_at"])
    latest_jobs = attempts[-1]
    all_jobs_succeeded = bool(latest_jobs) and all(job["conclusion"] == "success" for job in latest_jobs)
    missing = set(expected_jobs).difference(job["name"] for job in latest_jobs)
    qualifies = (
        run["conclusion"] == "success"
        and len(attempts) == 1
        and all_jobs_succeeded
        and not missing
        and 0 <= elapsed <= budget
    )
    lines = [
        f"### [CI run {run['id']}]({run['html_url']})",
        "",
        f"`{run['event']}` · `{run['head_sha']}` · {created} · {run['conclusion']}",
        f"Elapsed **{format_time(elapsed)}** · budget **{format_time(budget)}** · "
        f"first-attempt timing check **{'pass' if qualifies else 'fail'}**",
        "",
    ]
    if missing:
        lines += ["Missing reference jobs: " + ", ".join(markdown_cell(name) for name in sorted(missing)), ""]

    for attempt, jobs in enumerate(attempts, start=1):
        finished = [job for job in jobs if job["started_at"] and job["completed_at"]]
        critical = max(finished, key=lambda job: seconds(created, job["completed_at"]), default=None)
        lines += [f"Attempt {attempt}" + (f" · last finish: {markdown_cell(critical['name'])}" if critical else ""), "",
                  "| Job | Runner | Conclusion | Run → start | Job wait | Execution |",
                  "| --- | --- | --- | ---: | ---: | ---: |"]
        for job in jobs:
            started = job["started_at"]
            fields = [
                job["name"], job["runner_name"], job["conclusion"],
                format_time(seconds(created, started)),
                format_time(seconds(job.get("created_at"), started)),
                format_time(seconds(started, job["completed_at"])),
            ]
            lines.append("| " + " | ".join(map(markdown_cell, fields)) + " |")
        lines.append("")
        if include_steps:
            lines += ["| Job | Step | Conclusion | Execution |", "| --- | --- | --- | ---: |"]
            for job in jobs:
                for step in job["steps"]:
                    duration = format_time(seconds(step.get("started_at"), step.get("completed_at")))
                    fields = [job["name"], step["name"], step["conclusion"], duration]
                    lines.append("| " + " | ".join(map(markdown_cell, fields)) + " |")
            lines.append("")
    return "\n".join(lines), qualifies


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("run", nargs="+", type=int, help="completed CI workflow run IDs")
    parser.add_argument("--repo", default="zigrok/Forma", help="GitHub owner/repo")
    parser.add_argument("--budget-seconds", type=int, default=1200)
    parser.add_argument("--reference", type=int, help="require successful jobs from this reference run by name")
    parser.add_argument("--steps", action="store_true", help="include step timings and conclusions")
    parser.add_argument("--check", action="store_true", help="exit 1 if any run fails the first-attempt timing check")
    args = parser.parse_args()
    if not re.fullmatch(r"[\w.-]+/[\w.-]+", args.repo, re.ASCII):
        parser.error("--repo must be owner/repo")
    if args.budget_seconds <= 0 or min(args.run) <= 0 or (args.reference is not None and args.reference <= 0):
        parser.error("budget and run IDs must be positive")

    try:
        expected_jobs = set()
        if args.reference is not None:
            reference, reference_attempts = fetch_run(args.repo, args.reference)
            latest_reference_jobs = reference_attempts[-1]
            if (reference["conclusion"] != "success" or len(reference_attempts) != 1 or not latest_reference_jobs
                    or any(job["conclusion"] != "success" for job in latest_reference_jobs)):
                raise ValueError("reference must be a successful first attempt with every job passed")
            expected_jobs = {job["name"] for job in latest_reference_jobs}
        reports = [
            render_run(*fetch_run(args.repo, run_id), args.budget_seconds, args.steps, expected_jobs)
            for run_id in args.run
        ]
    except (ValueError, OSError, subprocess.CalledProcessError) as error:
        print(f"CI timing report: {error}", file=sys.stderr)
        return 2

    print("# Forma CI timing\n")
    print("Elapsed uses workflow creation and the completed run's last update. Job wait begins when GitHub creates the job.")
    print("Run-to-start includes dependency scheduling and queue wait. Runner names identify ephemeral agents.\n")
    print("\n".join(report for report, _ in reports))
    return int(args.check and not all(qualifies for _, qualifies in reports))


if __name__ == "__main__":
    sys.exit(main())
