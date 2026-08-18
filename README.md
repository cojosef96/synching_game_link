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

## Syncthing

The **Add sync folder to Syncthing** checkbox is enabled by default. It adds `C:\synching` as a Syncthing folder. If that setup fails, the save link still continues and the warning is written to the log.

## Notes

The app keeps a backup next to the original folder unless you check **Delete backup after successful link**.

Because Windows directory symlinks usually need elevated permissions, the EXE asks for Administrator access when opened.
