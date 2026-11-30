# Building a release

Use 64-bit Windows 11 and Windows PowerShell. Run the following in the root of a clean checkout.

```powershell
.\build.ps1
```

The script compiles the C# sources, embeds the artwork and seven-language interface catalog, copies the icon used by the self-test, and checks the resulting executable. The application version is set in `src/Version.cs`.

## Desktop integration tests

Run `scripts\test-desktop.ps1` from an interactive **ordinary user** session with Explorer running and exposed desktop space. It creates uniquely named temporary shortcuts on the personal desktop and uses a separate group profile. It exercises the Windows Shell data object and mouse handlers, launches a test target with arguments, checks persistence and verifies drop coordinates. Test placement with automatic arrangement disabled. The helper removes its temporary files on completion. The built-in self-test can run separately via `RingPocket.exe --self-test`.

## Package

Install or unpack Inno Setup 6 (the release uses 6.7.4). After building, run:

```powershell
.\scripts\package.ps1 -Compiler 'C:\path\to\ISCC.exe'
```

The installer, portable ZIP and `SHA256SUMS.txt` are written to `dist`. Build from the Git tag matching the download to inspect the exact application and installer sources. Compiler and packaging timestamps can affect binary hashes.

## Project database

The root `project.sqlite3` is development metadata, separate from the application's per-user groups. Any SQLite reader can open it in read-only mode. The `project`, `versions`, and `milestones` tables record ownership, the current release, release summaries, implementation notes and verification. Examples:

```sql
SELECT * FROM current_release;
SELECT version, what_changed, implementation, verification
FROM milestones ORDER BY id;
```

Use `python scripts/project_db.py check` to validate it, or `python scripts/project_db.py show` for JSON output. See [AGENTS.md](../AGENTS.md) for the update procedure.
