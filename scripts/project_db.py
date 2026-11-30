"""Read and update the public RingPocket milestone database (Python standard library)."""
import argparse
import json
import re
import sqlite3
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DB = ROOT / "project.sqlite3"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("show", help="Export all records to stdout as JSON")
    commands.add_parser("check", help="Validate integrity, relations, and current version")
    version = commands.add_parser("version", help="Register a prototype or release")
    version.add_argument("version")
    version.add_argument("kind", choices=("prototype", "release"))
    version.add_argument("summary")
    version.add_argument("--current", action="store_true")
    note = commands.add_parser("milestone", help="Append an implemented and verified milestone")
    note.add_argument("version")
    for field in ("what", "how", "verification"):
        note.add_argument("--" + field, required=True)
    args = parser.parse_args()
    mode = "ro" if args.command in ("check", "show") else "rw"
    with sqlite3.connect(DB.as_uri() + "?mode=" + mode, uri=True, timeout=15) as db:
        db.execute("PRAGMA foreign_keys=ON")
        db.row_factory = sqlite3.Row
        if args.command == "show":
            data = {}
            for table, order in (("project", "id"), ("versions", "id"), ("milestones", "id")):
                data[table] = [dict(row) for row in db.execute(f"SELECT * FROM {table} ORDER BY {order}")]
            print(json.dumps(data, ensure_ascii=False, indent=2))
        elif args.command == "version":
            if not re.fullmatch(r"\d+(?:\.\d+){2,3}", args.version):
                parser.error("Use a three- or four-part version number")
            db.execute("INSERT INTO versions(version, kind, summary) VALUES(?,?,?)",
                       (args.version, args.kind, args.summary))
            if args.current:
                if args.kind != "release":
                    parser.error("The current public release must have kind 'release'")
                db.execute("UPDATE project SET current_version=? WHERE id=1", (args.version,))
        elif args.command == "milestone":
            db.execute("INSERT INTO milestones(version,what_changed,implementation,verification) VALUES(?,?,?,?)",
                       (args.version, args.what, args.how, args.verification))
        else:
            if db.execute("PRAGMA integrity_check").fetchone()[0] != "ok" or db.execute("PRAGMA foreign_key_check").fetchall():
                raise SystemExit("SQLite integrity check failed")
            row = db.execute("SELECT version FROM current_release WHERE kind='release'").fetchone()
            expected = re.search(r'AssemblyInformationalVersion\("([^"]+)"\)', (ROOT / "src/Version.cs").read_text(encoding="utf-8")).group(1)
            if not row or row[0] != expected:
                raise SystemExit("Current release does not match the application")
            if db.execute("SELECT 1 FROM versions v WHERE NOT EXISTS (SELECT 1 FROM milestones m WHERE m.version=v.version)").fetchone():
                raise SystemExit("Missing milestone for a version")
            print("Project history OK, current release " + expected)


if __name__ == "__main__":
    main()
