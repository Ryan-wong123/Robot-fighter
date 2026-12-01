"""Validate the owner-reviewed Play closed-test record for M5-09."""
import json
from pathlib import Path
import sys

REPORT = Path(__file__).resolve().parents[2] / "Logs/PlayTesting/M5-09.json"
SCENARIOS = {
    "install_update", "quick_fight", "arcade", "save_privacy",
    "results_ads", "billing_restore", "low_end_stability",
}


def verify(report):
    for key in ("track", "build_revision", "feedback_summary"):
        value = report.get(key)
        if not isinstance(value, str) or not value.strip():
            raise ValueError(f"Record a non-empty {key}.")
    version = report.get("version_code")
    if type(version) is not int or version < 1:
        raise ValueError("Record the positive Play version code of the tested AAB.")
    if report.get("install_from_play_verified") is not True:
        raise ValueError("Verify a Play-delivered installation of the closed build.")
    scenarios = report.get("passed_scenarios")
    if not isinstance(scenarios, list) or not all(isinstance(item, str) for item in scenarios):
        raise ValueError("Record the passed test scenarios.")
    missing = SCENARIOS.difference(scenarios)
    if missing:
        raise ValueError(f"Test scenarios still pending: {', '.join(sorted(missing))}.")
    blockers = report.get("open_release_blockers")
    if type(blockers) is not int or blockers != 0:
        raise ValueError("Resolve and retest all release-blocking issues.")

    gate = report.get("personal_account_gate_applies")
    if type(gate) is not bool:
        raise ValueError("Confirm whether the Play Console personal-account testing gate applies.")
    if gate:
        testers = report.get("continuously_opted_in_testers")
        days = report.get("continuous_days")
        if (report.get("play_console_gate_met") is not True
                or type(testers) is not int or testers < 12
                or type(days) is not int or days < 14):
            raise ValueError("Play Console must confirm the applicable 12-tester, 14-day gate.")


def main():
    if not REPORT.is_file():
        print("M5-09: owner-reviewed Play evidence is missing. See docs/closed_testing.md.")
        return 3

    try:
        report = json.loads(REPORT.read_text(encoding="utf-8-sig"))
        if not isinstance(report, dict):
            raise ValueError("The evidence record must be a JSON object.")
        verify(report)
    except (OSError, ValueError) as error:
        print(f"M5-09: {error}", file=sys.stderr)
        return 1

    print("M5-09 closed-test evidence record passed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
