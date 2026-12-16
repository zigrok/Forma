# Continuous integration runners

The `CI` workflow targets the self-hosted fleet directly through `runs-on`.
Run reviewed public fork contributions from a maintainer-owned branch so the
jobs have an eligible runner.

## Where each job runs

| Job | Runner labels | Notes |
| --- | --- | --- |
| `lint` | `self-hosted, Linux, X64, yiazmat-linux-x64-emulated` | Compliance, timing-report tests, and deterministic icons. |
| `parity` | `self-hosted, Linux, X64, yiazmat-linux-x64-emulated` | Runtime parity builds and public API review. |
| `runtime` (`ubuntu-latest` legs) | `self-hosted, Linux, X64, yiazmat-linux-x64-native` | Native x64 Linux server. |
| `runtime` (`macos-latest` legs) | `self-hosted, macOS, ARM64` | Native arm64 macOS. |
| `runtime` (`windows-latest` legs) | `self-hosted, Windows, X64` | Windows VM runs MonoGame WindowsDX and FNA. |
| `thorvg-linux` | `self-hosted, Linux, X64, yiazmat-linux-x64-native` | ThorVG adapter and its software Vulkan tests. |
| `thorvg-macos`, `nativeaot`, `html-fidelity` | `self-hosted, macOS, ARM64` | Native arm64 macOS. |
| `package-consumers` | `self-hosted, Linux, X64, yiazmat-linux-x64-native` | Builds and inspects the shipped packages. |

The desktop Vulkan smoke needs a compatible display. MonoGame DesktopVK aborts
on the fleet's llvmpipe/Xvfb setup. The native Linux ThorVG job exercises the
Vulkan adapter. The package consumer disables the byte-exact font XNB check
because the reference assets require the original font toolchain. Its consumer
and text tests still run.

The workflow disables MSBuild node reuse and the .NET CLI MSBuild server.
Each ephemeral runner serves one job before exiting. The configured pool size
determines how many eligible jobs can execute in parallel.

## Measure workflow time

Use an authenticated GitHub CLI session and Python 3.10 or later to report
completed runs. The script reads metadata from Actions.

```sh
python3 scripts/report-ci-timing.py --steps 49450915563
python3 scripts/report-ci-timing.py --check --reference 49450915563 <run-id> <run-id>
```

The first command opens the historical baseline in Markdown. Replace each
`<run-id>` in the second command with a main or PR run to verify. Pass `--repo`
to report from another Forma repository. Use `--reference` to require the same
job names as a prior full run. The default budget is 1,200 seconds. A check
requires an overall success on the first attempt and successful jobs. A rerun
appears in the report and fails the first-attempt timing check.

Elapsed time starts at workflow creation and ends at the completed run's last
update in the Actions API. The run-to-start column includes workflow scheduling
and runner wait. Job wait starts at that job's creation. Execution is measured
from job start to completion. `--steps` lists step timing and conclusions,
including skipped steps. Runner names identify individual agents and can change
between jobs on the same physical machine.

Select representative runs on main and on a PR during normal fleet activity.
Include a first-attempt cold-cache run and record the cache and fleet conditions
alongside its timing. Review step inventory and skipped checks against the
reference before accepting the series for the 20-minute target. The job API
cannot determine whether build caches were cold or whether a step retried a
command internally. Check the runner setup and the step log for those details.
