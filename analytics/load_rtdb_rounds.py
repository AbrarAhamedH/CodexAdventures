"""
Load Codex Adventures / FantasyCardGame Firebase RTDB export JSON into a pandas DataFrame.

Expected structure:
  users/{uid}/rounds/{1..12}  OR  users/{uid}/rounds[] (array, index = round number)

Primary columns: uid, roundNumber, then all other round fields (scalars as-is;
lists/dicts stored as JSON strings for a flat tabular shape).
"""

from __future__ import annotations

import json
from pathlib import Path
from typing import Any, Iterable

import pandas as pd


def _serialize_value(value: Any) -> Any:
    """Keep scalars; encode nested structures as JSON strings."""
    if value is None:
        return None
    if isinstance(value, (str, int, float, bool)):
        return value
    if isinstance(value, list) and len(value) == 0:
        return None
    return json.dumps(value, ensure_ascii=False)


def _flatten_round_record(uid: str, round_number: int, record: dict[str, Any]) -> dict[str, Any]:
    row: dict[str, Any] = {"uid": uid, "roundNumber": int(round_number)}
    for key, value in record.items():
        if key == "roundNumber":
            continue
        row[key] = _serialize_value(value)
    if "roundNumber" not in record:
        row["roundNumber"] = int(round_number)
    return row


def _iter_round_entries(rounds_node: Any) -> Iterable[tuple[int, dict[str, Any]]]:
    """Yield (round_number, record) from RTDB rounds as dict or list."""
    if rounds_node is None:
        return

    if isinstance(rounds_node, dict):
        for key, record in rounds_node.items():
            if record is None or not isinstance(record, dict):
                continue
            try:
                round_num = int(record.get("roundNumber", key))
            except (TypeError, ValueError):
                continue
            yield round_num, record
        return

    if isinstance(rounds_node, list):
        for index, record in enumerate(rounds_node):
            if record is None or not isinstance(record, dict):
                continue
            round_num = int(record.get("roundNumber", index))
            yield round_num, record


def load_rounds_dataframe(
    json_path: str | Path,
    *,
    min_completed_round: int | None = None,
    status: str | None = None,
) -> pd.DataFrame:
    """
    Parse a Firebase Realtime Database JSON export into one row per (uid, round).

    Parameters
    ----------
    json_path : path to fantasycardgame-*-default-rtdb-export.json
    min_completed_round : if set, keep only users who have at least one row for this
        round with status ``completed`` (or roundWon true). Example: 6 = finished global round 6.
    status : if set, keep only rows with this status (e.g. ``completed``).

    Returns
    -------
    pd.DataFrame
        Columns ordered: uid, roundNumber, then remaining fields alphabetically.
        Composite key: (uid, roundNumber).
    """
    path = Path(json_path)
    with path.open(encoding="utf-8") as f:
        root = json.load(f)

    users = root.get("users") or {}
    rows: list[dict[str, Any]] = []

    for uid, user_node in users.items():
        if not isinstance(user_node, dict):
            continue
        rounds_node = user_node.get("rounds")
        for round_number, record in _iter_round_entries(rounds_node):
            rows.append(_flatten_round_record(uid, round_number, record))

    if not rows:
        return pd.DataFrame(columns=["uid", "roundNumber"])

    df = pd.DataFrame(rows)

    if min_completed_round is not None:
        target = int(min_completed_round)
        completed_mask = (df["roundNumber"] == target) & (
            (df.get("status") == "completed")
            | (df.get("roundWon") == True)  # noqa: E712
            | (df.get("roundWon") == "True")
        )
        eligible_uids = set(df.loc[completed_mask, "uid"])
        df = df[df["uid"].isin(eligible_uids)].copy()

    if status is not None:
        df = df[df["status"] == status].copy()

    # uid, roundNumber first; then stable column order for the rest
    fixed = ["uid", "roundNumber"]
    other = sorted(c for c in df.columns if c not in fixed)
    df = df[fixed + other]

    df = df.sort_values(["uid", "roundNumber"], kind="stable").reset_index(drop=True)
    return df


def save_rounds_csv(df: pd.DataFrame, csv_path: str | Path) -> None:
    """Write dataframe to CSV (nested fields remain JSON strings)."""
    Path(csv_path).parent.mkdir(parents=True, exist_ok=True)
    df.to_csv(csv_path, index=False)


if __name__ == "__main__":
    import argparse

    parser = argparse.ArgumentParser(description="RTDB export → rounds DataFrame")
    parser.add_argument(
        "json_path",
        nargs="?",
        default=r"C:\Users\Abrar\Downloads\fantasycardgame-c4c73-default-rtdb-export (1).json",
        help="Path to Firebase RTDB export JSON (use the latest export with all users)",
    )
    parser.add_argument(
        "-o",
        "--output",
        default="rounds_flat.csv",
        help="Optional CSV output path",
    )
    parser.add_argument(
        "--min-completed-round",
        type=int,
        default=None,
        help="Keep only users who completed this global round number (e.g. 6)",
    )
    parser.add_argument(
        "--status",
        default=None,
        help="Keep only rows with this status (e.g. completed)",
    )
    args = parser.parse_args()

    frame = load_rounds_dataframe(
        args.json_path,
        min_completed_round=args.min_completed_round,
        status=args.status,
    )
    print(f"Users: {frame['uid'].nunique() if len(frame) else 0}, rows: {len(frame)}, columns: {len(frame.columns)}")
    print(frame.head())
    save_rounds_csv(frame, args.output)
    print(f"Wrote {args.output}")
