#!/usr/bin/env python3
"""Generate nontrivial zeta zeros and append them to a resumable text file."""

import argparse
import re
import sys
from pathlib import Path

import mpmath as mp


LINE_RE = re.compile(
    r"^\s*m\s*=\s*(\d+)\s*,\s*k\s*=\s*([+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?)\s*$"
)


def read_existing(path: Path):
    """Return the number of valid records and the largest m found."""
    if not path.exists():
        return 0, None

    valid_count = 0
    largest_m = None

    with path.open("r", encoding="utf-8") as file:
        for line in file:
            match = LINE_RE.match(line)
            if match:
                m = int(match.group(1))
                valid_count += 1
                largest_m = m if largest_m is None else max(largest_m, m)

    return valid_count, largest_m


def main():
    parser = argparse.ArgumentParser(
        description="Generate zeta zeros, saving each result so the run can resume."
    )
    parser.add_argument(
        "--max",
        type=int,
        default = 100000,
        required=False,
        help="max number of m desired in the output file",
    )
    parser.add_argument(
        "--count",
        type=int,
        default = -1,
        required=False,
        help="total number of records desired in the output file",
    )
    parser.add_argument(
        "--start",
        type=int,
        default=1,
        help="first zero index m to use if the output file is empty (default: 1)",
    )
    parser.add_argument(
        "--output",
        type=Path,
        default=Path("zeta_zeros.txt"),
        help="output file (default: zeta_zeros.txt)",
    )
    parser.add_argument(
        "--dps",
        type=int,
        default=50,
        help="mpmath decimal precision (default: 50)",
    )
    parser.add_argument(
        "--digits",
        type=int,
        default=33,
        help="significant digits to print for k (default: 33)",
    )
    args = parser.parse_args()

    #if args.count < 0:
    #    parser.error("--count must be non-negative")
    if args.start < 1:
        parser.error("--start must be at least 1")
    if args.dps < 1 or args.digits < 1:
        parser.error("--dps and --digits must be positive")

    mp.mp.dps = args.dps
    args.output.parent.mkdir(parents=True, exist_ok=True)

    existing_count, largest_m = read_existing(args.output)
    
    largest_m = 0 if largest_m is None else largest_m

    if largest_m>=args.max:
        print(
            f"Already have {largest_m} index; "
            f"requested total is {args.max}. Nothing to do."
        )
        return

    next_m = largest_m + 1 if largest_m is not None else args.start

    if args.count>0 and existing_count >= args.count:
        print(
            f"Already have {existing_count} valid records; "
            f"requested total is {args.count}. Nothing to do."
        )
        return

    print(
        f"Continuing at m={next_m}; "
        f"{existing_count}/{args.count} valid records already exist."
    )

    try:
        with args.output.open("a", encoding="utf-8", buffering=1) as file:
            while next_m < args.max: # existing_count < args.count:
                zero = mp.zetazero(next_m)
                k = mp.im(zero)
                line = f"m = {next_m}, k = {mp.nstr(k, n=args.digits)}"

                file.write(line + "\n")
                file.flush()

                print(line, flush=True)
                existing_count += 1
                next_m += 1

    except KeyboardInterrupt:
        print(
            f"\nInterrupted. Saved records are in {args.output}; "
            "run the command again to resume.",
            file=sys.stderr,
        )


if __name__ == "__main__":
    main()
