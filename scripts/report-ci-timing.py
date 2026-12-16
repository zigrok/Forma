#!/usr/bin/env python3
"""Report workflow elapsed time, job wait and execution from read-only Actions metadata."""

import argparse
from collections import defaultdict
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


def fetch_run(repository, run_id, api=actions_api, *, expected_workflow="CI"):
    endpoint = f"repos/{repository}/actions/runs/{run_id}"
    run = api(endpoint)
    if run["status"] != "completed" or (expected_workflow and run["name"] != expected_workflow):
        workflow = f"{expected_workflow} workflow" if expected_workflow else "workflow"
        raise ValueError(f"run {run_id} must be a completed {workflow}")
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


def pool_intervals(job, pool_label, observed):
    created, started = job.get("created_at"), job.get("started_at")
    wait = seconds(created, started)
    if wait is None or wait <= 0:
        return 0, []
    changes = [(0, None), (wait, None)]
    for repository, peer in observed:
        if (pool_label not in peer["labels"] or not peer["runner_name"]
                or not peer["started_at"] or not peer["completed_at"]):
            continue
        start = max(0, seconds(created, peer["started_at"]))
        end = min(wait, seconds(created, peer["completed_at"]))
        if start < end:
            runner = repository.casefold(), peer["runner_name"]
            changes.extend(((start, (runner, 1)), (end, (runner, -1))))
    return wait, sorted(changes, key=lambda event: event[0])


def observed_queue_wait(job, pool_label, capacity, repository, observed):
    wait, changes = pool_intervals(job, pool_label, observed)
    active = defaultdict(int)
    same_repo, shared_pool, previous = 0, 0, 0
    for moment, change in changes:
        # Names identify pool slots across the selected repositories. Count a
        # slot once even if the API intervals overlap during handoff.
        if moment > previous and len({runner for _, runner in active}) >= capacity:
            if any(owner != repository.casefold() for owner, _ in active):
                shared_pool += moment - previous
            else:
                same_repo += moment - previous
        if change:
            slot, delta = change
            active[slot] += delta
            if active[slot] == 0:
                del active[slot]
        previous = moment
    return same_repo, shared_pool, wait - same_repo - shared_pool


def render_queue_occupancy(runs, repository, capacities, observed):
    lines = [
        "## Observed runner occupancy", "",
        "Full-pool time counts the supplied runner jobs only. Unattributed time may include",
        "runner startup, scheduling delay, or jobs from runs outside this report.", "",
        "| Run | Attempt | Job | Pool | Full, same repo | Full, with another repo | Unattributed |",
        "| --- | ---: | --- | --- | ---: | ---: | ---: |",
    ]
    for run, attempts in runs:
        for attempt, jobs in enumerate(attempts, start=1):
            for job in jobs:
                for label in job["labels"]:
                    if label not in capacities or not job["runner_name"] or not job.get("created_at"):
                        continue
                    durations = observed_queue_wait(job, label, capacities[label], repository, observed)
                    fields = [run["id"], attempt, job["name"], label, *map(format_time, durations)]
                    lines.append("| " + " | ".join(map(markdown_cell, fields)) + " |")
    return "\n".join(lines)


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
    parser.add_argument("--peer-run", action="append", default=[], metavar="OWNER/REPO:RUN",
                        help="include this run when measuring runner occupancy")
    parser.add_argument("--runner-capacity", action="append", default=[], metavar="LABEL=COUNT",
                        help="measure queue occupancy for runners with this label")
    parser.add_argument("--check", action="store_true", help="exit 1 if any run fails the first-attempt timing check")
    args = parser.parse_args()
    if not re.fullmatch(r"[\w.-]+/[\w.-]+", args.repo, re.ASCII):
        parser.error("--repo must be owner/repo")
    if args.budget_seconds <= 0 or min(args.run) <= 0 or (args.reference is not None and args.reference <= 0):
        parser.error("budget and run IDs must be positive")
    capacities = {}
    for value in args.runner_capacity:
        label, sep, count = value.rpartition("=")
        if not sep or not label or not count.isdecimal() or int(count) < 1 or label in capacities:
            parser.error("--runner-capacity requires a unique LABEL and a positive COUNT")
        capacities[label] = int(count)
    peers = set()
    for value in args.peer_run:
        entry = re.fullmatch(r"([\w.-]+/[\w.-]+):([1-9][0-9]*)", value, re.ASCII)
        if not entry or not capacities:
            parser.error("--peer-run requires OWNER/REPO:RUN and --runner-capacity")
        peers.add((entry[1].casefold(), int(entry[2])))

    try:
        expected_jobs = set()
        if args.reference is not None:
            reference, reference_attempts = fetch_run(args.repo, args.reference)
            latest_reference_jobs = reference_attempts[-1]
            if (reference["conclusion"] != "success" or len(reference_attempts) != 1 or not latest_reference_jobs
                    or any(job["conclusion"] != "success" for job in latest_reference_jobs)):
                raise ValueError("reference must be a successful first attempt with every job passed")
            expected_jobs = {job["name"] for job in latest_reference_jobs}
        runs = [fetch_run(args.repo, run_id) for run_id in dict.fromkeys(args.run)]
        reports = [render_run(*run, args.budget_seconds, args.steps, expected_jobs) for run in runs]
        occupancy = None
        if capacities:
            observed = [(args.repo, job) for _, attempts in runs for jobs in attempts for job in jobs]
            for peer_repo, peer_run in sorted(peers - {(args.repo.casefold(), run_id) for run_id in args.run}):
                _, attempts = fetch_run(peer_repo, peer_run, expected_workflow=None)
                observed.extend((peer_repo, job) for jobs in attempts for job in jobs)
            occupancy = render_queue_occupancy(runs, args.repo, capacities, observed)
    except (ValueError, OSError, subprocess.CalledProcessError) as error:
        print(f"CI timing report: {error}", file=sys.stderr)
        return 2

    print("# Forma CI timing\n")
    print("Elapsed uses workflow creation and the completed run's last update. Job wait begins when GitHub creates the job.")
    print("Run-to-start includes dependency scheduling and queue wait. Runner names identify ephemeral agents.\n")
    print("\n".join(report for report, _ in reports))
    if occupancy:
        print(occupancy)
    return int(args.check and not all(qualifies for _, qualifies in reports))


if __name__ == "__main__":
    sys.exit(main())
