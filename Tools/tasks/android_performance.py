"""Summarize the M5-07 Android Development Build captures and gate device evidence."""
import argparse
import csv
import json
import math
from pathlib import Path
from statistics import fmean, median

REQUIRED_ARENAS = {"BouncyCastleFair", "GiantSandbox", "ToyChestShowdown"}
DRAW_BUDGET = 150
LOW_END_FLOOR_MS = 1000 / 30
TIMING_TOLERANCE_MS = 0.1
SEVERE_THERMAL_STATUS = 3
METADATA = ["arena", "completed", "truncated", "quality", "target_fps", "refresh_hz", "physics_marker"]
COLUMNS = ["frame_ms", "draw_calls", "gc_bytes", "physics_ns", "fixed_steps", "thermal_status"]


def percentile_95(values):
    ordered = sorted(values)
    return ordered[math.ceil(0.95 * len(ordered)) - 1]


def read_capture(path):
    with path.open(encoding="utf-8", newline="") as stream:
        rows = csv.reader(stream)
        if next(rows, None) != METADATA:
            raise ValueError(f"{path.name}: invalid capture metadata header")
        metadata_values = next(rows, [])
        loaded = list(rows)
    if len(metadata_values) != len(METADATA) or not loaded or loaded[0] != COLUMNS:
        raise ValueError(f"{path.name}: invalid capture columns")
    if len(loaded) <= 1:
        raise ValueError(f"{path.name}: no frame samples")

    metadata = dict(zip(METADATA, metadata_values))
    frames = []
    for frame, draw, gc, physics, steps, thermal in loaded[1:]:
        frame_ms = float(frame)
        counters = tuple(map(int, (draw, gc, physics, steps, thermal)))
        if (not math.isfinite(frame_ms) or frame_ms <= 0 or min(counters) < -1
                or counters[3] < 0 or counters[4] > 6):
            raise ValueError(f"{path.name}: invalid frame sample")
        frames.append((frame_ms, *counters))
    return metadata, frames


def summarize(metadata, frames):
    frame_ms = [sample[0] for sample in frames]
    draws = [sample[1] for sample in frames if sample[1] >= 0]
    gc = [sample[2] for sample in frames if sample[2] >= 0]
    physics = [sample[3] / 1_000_000 for sample in frames if sample[3] >= 0 and sample[4] > 0]
    thermal = [sample[5] for sample in frames if sample[5] >= 0]
    return {
        "arena": metadata["arena"],
        "completed": metadata["completed"] == "1",
        "truncated": metadata["truncated"] == "1",
        "quality": int(metadata["quality"]),
        "target_fps": int(metadata["target_fps"]),
        "refresh_hz": float(metadata["refresh_hz"]),
        "samples": len(frames),
        "duration_seconds": round(sum(frame_ms) / 1000, 2),
        "average_fps": round(1000 / fmean(frame_ms), 2),
        "frame_p95_ms": round(percentile_95(frame_ms), 4),
        "frame_max_ms": round(max(frame_ms), 4),
        "draw_calls_peak": max(draws, default=None),
        "gc_median_bytes": median(gc) if gc else None,
        "gc_allocating_frames": sum(value > 0 for value in gc) if gc else None,
        "gc_total_bytes": sum(gc) if gc else None,
        "physics_active_frame_p95_ms": round(percentile_95(physics), 4) if physics else None,
        "physics_marker": metadata["physics_marker"] or None,
        "max_fixed_steps": max(sample[4] for sample in frames),
        "thermal_start": thermal[0] if thermal else None,
        "thermal_peak": max(thermal, default=None),
        "thermal_end": thermal[-1] if thermal else None,
    }


def verify(manifest_path):
    if not manifest_path.is_file():
        print("M5-07: low-end Android evidence is missing. See docs/performance.md.")
        return 3

    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    for field in ("device", "build", "gc_review", "physics_review", "thermal_review"):
        if not isinstance(manifest.get(field), str) or not manifest[field].strip():
            raise ValueError(f"Missing device evidence field: {field}")

    entries = [("baseline", filename) for filename in manifest["baseline_captures"]]
    entries.append(("warm", manifest["warm_boss_capture"]))
    paths = set()
    capture_settings = set()
    baseline_arenas = set()
    failures = []
    for phase, filename in entries:
        path = (manifest_path.parent / filename).resolve()
        if path in paths or not path.is_relative_to(manifest_path.parent.resolve()):
            raise ValueError("Capture paths must be distinct files inside the evidence directory.")
        paths.add(path)
        result = summarize(*read_capture(path))
        print(json.dumps({"file": path.name, "phase": phase, **result}))
        capture_settings.add((result["quality"], result["target_fps"], result["refresh_hz"]))
        if phase == "baseline":
            baseline_arenas.add(result["arena"])
        elif result["arena"] != "ToyChestShowdown":
            failures.append("The warm capture must be a Toy Chest Showdown match.")
        if not result["completed"] or result["truncated"]:
            failures.append(f"{path.name}: capture is incomplete or truncated.")
        if result["frame_p95_ms"] > LOW_END_FLOOR_MS + TIMING_TOLERANCE_MS:
            failures.append(f"{path.name}: frame p95 exceeds the 30 FPS budget.")
        draws = result["draw_calls_peak"]
        if draws is None or draws >= DRAW_BUDGET:
            failures.append(f"{path.name}: draw call evidence is missing or too high.")
        if result["gc_median_bytes"] is None or result["physics_active_frame_p95_ms"] is None:
            failures.append(f"{path.name}: GC or physics counter is missing.")
        thermal = result["thermal_peak"]
        if thermal is not None and thermal >= SEVERE_THERMAL_STATUS:
            failures.append(f"{path.name}: Android reported severe or worse thermal status.")
    if not REQUIRED_ARENAS.issubset(baseline_arenas):
        failures.append("Capture baseline matches on Bouncy Castle Fair, Giant Sandbox, and Toy Chest Showdown.")
    if len(capture_settings) != 1:
        failures.append("Use the same quality, frame-rate target, and display refresh setting for all captures.")
    for message in failures:
        print(message)
    return 1 if failures else 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("captures", type=Path, nargs="*")
    parser.add_argument("--verify", type=Path, metavar="MANIFEST")
    args = parser.parse_args()
    try:
        if args.verify:
            return verify(args.verify)
        if not args.captures:
            parser.error("supply capture CSV files or --verify MANIFEST")
        for path in args.captures:
            print(json.dumps({"file": path.name, **summarize(*read_capture(path))}, indent=2))
        return 0
    except (OSError, TypeError, ValueError, KeyError) as error:
        print(f"Invalid performance evidence: {error}")
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
