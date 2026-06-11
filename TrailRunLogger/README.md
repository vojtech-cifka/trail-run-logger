# TrailRunLogger Sample Import Data

Use these files from the app's Settings page:

1. Log in or create a user.
2. Open Settings.
3. Click `Import sample CSV` or `Import sample JSON`.

You can also paste a `.csv` or `.json` file path into the import path field and click `Import from path`.

## Files

- `import-sample-activities.csv`
  - Large sample with 71 activities from January 2025 to May 2026.
  - Creates many tags automatically from the `Tags` column.
  - Designed to exercise filters, stats, import/export, and similar-activity matching.
  - Repeated route tags include `Home 5K`, `Luzanky Loop`, `Forest Climb`, `Campus Tempo`, `Brno Lake Loop`, `City 10K`, and `Reservoir Trail`.

- `import-sample-portable.json`
  - Smaller portable JSON sample using tag names.
  - Useful for checking the newer JSON import/export behavior.
  - Import this after the CSV if you want extra very recent comparison entries.

## Notes

- Import always creates new activity IDs, so importing the same file twice will duplicate activities.
- CSV import resolves or creates tags by name.
- Portable JSON import also resolves or creates tags by name.
- Some rows include location names and coordinates so saving edited activities can exercise weather lookup behavior.
