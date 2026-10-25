# Save Sync Linker

Double-click:

```text
SaveSyncLinker.exe
```

Enter or browse to a game's save folder. The app fills a default folder name from the last folder in the path, but you can edit it.

Example input:

```text
C:\Users\cojos\AppData\LocalLow\Disney\Disney Illusion Island
```

Default folder name:

```text
disney_illusion_island_save
```

The app creates this real synced source folder:

```text
C:\synching\disney_illusion_island_save
```

Then it safe-copies the save contents there, renames the original folder as a backup, and creates the link at the original game save path.

The command shown in the GUI will look like this:

```cmd
cmd.exe /c mklink /D "C:\Users\cojos\AppData\LocalLow\Disney\Disney Illusion Island" "C:\synching\disney_illusion_island_save"
```

Meaning:

```text
Link source / real folder: C:\synching\disney_illusion_island_save
Link location / game path: C:\Users\cojos\AppData\LocalLow\Disney\Disney Illusion Island
```

## Saved locations and linking on another PC

Every folder the app links is recorded in `saving_location.json` inside the sync folder (for example `C:\synching\saving_location.json`). It maps each synced folder name to the game's save location:

```json
{
  "disney_illusion_island_save": "C:\\Users\\cojos\\AppData\\LocalLow\\Disney\\Disney Illusion Island"
}
```

The **Synced folders** list shows every folder in the sync folder. Folders already linked on this PC are checked. Check the ones you want and click **Link all chosen folders** to create their links from `saving_location.json`. This never writes into the sync folder. If a local save folder already exists, it is renamed to a backup next to it before the link is created. Save locations that are already a link to somewhere else are left unchanged.

If the sync folder path has a small typo (for example `C:\synching` vs `C:\syncthing`), the app uses the existing folder with the closest name instead of creating a new one.

## Syncthing

The **Add sync folder to Syncthing** checkbox is enabled by default. It adds `C:\synching` as a Syncthing folder. If that setup fails, the save link still continues and the warning is written to the log.

## Notes

The app keeps a backup next to the original folder unless you check **Delete backup after successful link**.

Because Windows directory symlinks usually need elevated permissions, the EXE asks for Administrator access when opened.
