# RingPocket project instructions

RingPocket is a per-user Windows 11 x64 radial shortcut launcher. MaximusStalsky created the concept and maintains the official repository. The public license is GPL-3.0-only.

## Start here

Read README.md, docs/BUILD.md and the current project database before changing the project. Run `python scripts/project_db.py show` or read `SELECT * FROM current_release` in root-level `project.sqlite3`. Use the source and tests to verify current behavior. Historical milestone timestamps record entry time, including retrospective entries.

## Every milestone

- At each completed milestone, update the root SQLite database in the same commit as the work. Record **what changed**, **how it was implemented** and **what was actually verified**. Record any remaining limitation in the verification field. Use public-safe technical summaries.
- Append a record with `python scripts/project_db.py milestone VERSION --what "..." --how "..." --verification "..."`. The version must already exist. For a new release, use `python scripts/project_db.py version VERSION release "Summary" --current` and add its milestone. Pass `prototype` without `--current` for a development version. Keep the public release current until another release is ready.
- Run `python scripts/project_db.py check`. Update CHANGELOG.md for user-visible changes. Coordinate database writes when several contributors work in parallel, and commit a closed database after the update.
- The development database is public. The per-user runtime profile in `%LOCALAPPDATA%\Orbit` is private and independent. Keep shortcut targets, user profiles, screenshots of personal desktops, machine-specific paths and credentials out of Git and release artifacts.

## Development and release

- `src/` contains current sources. Keep assets in `assets/`, tests in `tests/` and the installer in `packaging/`. Use the root build script as the normal entry point.
- Preserve existing shortcut arguments, working directories and group positions. Import and export must remain recoverable on failure. Desktop placement must work with negative monitor coordinates. The Public Desktop is shared across users; keep its original shortcuts.
- Keep idle groups event-driven. Use private fixtures for integration tests, check errors and cancellations, and remove temporary profiles, shortcuts, test windows and processes afterward.
- Deliver interactive builds at Explorer's normal integrity level. Obtain explicit permission before taking over a user's desktop for a manual UI test.
- Local maintainer archives live under `Прототипы/<version>/` (up to three) and `Релизы/<version>/` (up to two). Each archived release retains its source snapshot and build outputs. `Дизайн/` contains design explorations. These local directories are outside the public source tree.
- For release, reconcile the product version, changelog and current database record; build and run the checks; package the installer, ZIP and SHA-256 manifest. Tag the exact source commit and verify the published asset digests. Source changes are proposed through pull requests; the maintainer decides what ships.
