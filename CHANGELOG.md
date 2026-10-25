# Changelog

## 1.0.1

- Added `saving_location.json` in the sync folder. It maps each synced folder name to its game save location and is updated every time a folder is linked.
- Added a **Synced folders** checklist. Folders already linked on this PC are checked; check others and click **Link all chosen folders** to link them from `saving_location.json`. This never writes into the sync folder. Existing local save folders are renamed to backups.
- The sync folder path now tolerates small typos (for example `C:\synching` vs `C:\syncthing`) and uses the existing folder instead of creating a new one.
- The version number is shown in the window title and in the EXE file properties.

## 1.0.0

- Initial version: copy a game's save folder into the sync folder, keep a backup, link the original path to the synced copy and optionally add the sync folder to Syncthing.
