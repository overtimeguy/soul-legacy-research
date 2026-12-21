"""Recompute the four paired trials in Table 1 from the Run2 Post frames."""
import csv
from decimal import Decimal
from pathlib import Path
from statistics import median

def summarize(path):
    trials = {(r, mode): {} for r in range(4) for mode in ("GranTurismo", "Bloom")}
    with path.open(encoding="utf-8", newline="") as stream:
        for row in csv.DictReader(stream):
            group = trials[int(row["round"]), row["mode"]]
            index, ms = int(row["index"]), Decimal(row["gpu_ms"])
            if index in group or not ms.is_finite() or ms <= 0:
                raise ValueError(f"Invalid frame: {row}")
            group[index] = ms

    for key, group in trials.items():
        if set(group) != set(range(72)):
            raise ValueError(f"Expected 72 unique frames (0..71) in {key}")
    off = [median(trials[r, "GranTurismo"].values()) for r in range(4)]
    on = [median(trials[r, "Bloom"].values()) for r in range(4)]
    # Subtract before rounding, within each paired trial.
    return off, on, [b - a for a, b in zip(off, on)]

if __name__ == "__main__":
    print("GPU ms       Run 1    Run 2    Run 3    Run 4   Median")
    rows = summarize(Path(__file__).with_name("frames.csv"))
    for label, samples in zip(("Off", "On", "Delta"), rows):
        print(f"{label:<9}" + "".join(f"{x:9.3f}" for x in samples + [median(samples)]))
