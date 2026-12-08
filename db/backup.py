"""Create a SQLite backup and test restore into a separate database."""
import argparse
import hashlib
from pathlib import Path
import sqlite3
from tempfile import TemporaryDirectory


def connect_readonly(path):
    return sqlite3.connect(path.resolve().as_uri() + "?mode=ro", uri=True)


def verify(source, restored):
    assert restored.execute("PRAGMA integrity_check").fetchall() == [("ok",)]
    assert restored.execute("PRAGMA foreign_key_check").fetchall() == []
    assert list(source.iterdump()) == list(restored.iterdump())
    print("integrity_check: ok")
    print("foreign_key_check: 0")
    print("schema and data: match")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="Existing initial.db or shop.db")
    parser.add_argument("backup", type=Path, help="Path to a .bak file")
    parser.add_argument("--verify-only", action="store_true", help="Verify an existing backup")
    args = parser.parse_args()
    if args.source.resolve() == args.backup.resolve():
        parser.error("Backup and source must be separate files")

    with connect_readonly(args.source) as source:
        # Snapshot the database once, so an active app cannot change the comparison.
        with sqlite3.connect(":memory:") as snapshot:
            source.backup(snapshot)
            if not args.verify_only:
                try:
                    with args.backup.open("xb"):
                        pass
                except FileExistsError:
                    parser.error("Backup already exists. Choose another filename.")
                try:
                    with sqlite3.connect(args.backup) as target:
                        snapshot.backup(target)
                except Exception:
                    args.backup.unlink()
                    raise
            with connect_readonly(args.backup) as copy, TemporaryDirectory() as directory:
                with sqlite3.connect(Path(directory) / "restore-test.db") as restored:
                    copy.backup(restored)
                    verify(snapshot, restored)
    print("SHA-256:", hashlib.sha256(args.backup.read_bytes()).hexdigest())


if __name__ == "__main__":
    main()
