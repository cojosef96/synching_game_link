using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Xml;

[assembly: AssemblyTitle("Save Sync Linker")]
[assembly: AssemblyProduct("Save Sync Linker")]
[assembly: AssemblyVersion(SaveSyncLinker.Program.Version + ".0")]
[assembly: AssemblyFileVersion(SaveSyncLinker.Program.Version + ".0")]
[assembly: AssemblyInformationalVersion(SaveSyncLinker.Program.Version)]

namespace SaveSyncLinker
{
    internal static class Program
    {
        // Release version. Bump this and add a CHANGELOG.md entry for each release.
        public const string Version = "1.0.1";

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TextBox saveLocationBox;
        private readonly TextBox syncRootBox;
        private readonly TextBox folderNameBox;
        private readonly TextBox targetBox;
        private readonly TextBox linkCommandBox;
        private string currentSyncedFolder;
        private bool folderNameEditedByUser;
        private bool updatingFolderName;
        private readonly TextBox logBox;
        private readonly Button browseSaveButton;
        private readonly Button browseSyncButton;
        private readonly Button runButton;
        private readonly Button openTargetButton;
        private readonly CheckBox addSyncthingBox;
        private readonly CheckBox deleteBackupBox;
        private readonly CheckedListBox folderList;
        private readonly Button linkChosenButton;
        private readonly Button refreshFoldersButton;
        private readonly Label statusLabel;

        public MainForm()
        {
            Text = "Save Sync Linker v" + Program.Version;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(860, 860);
            MinimumSize = new Size(760, 780);
            Font = new Font("Segoe UI", 10f);

            var saveLabel = NewLabel("Save location", 18, 22, 120);
            saveLocationBox = NewTextBox(145, 20, 535);
            saveLocationBox.AllowDrop = true;
            saveLocationBox.TextChanged += SaveLocationBox_TextChanged;
            saveLocationBox.DragEnter += TextBox_DragEnter;
            saveLocationBox.DragDrop += TextBox_DragDrop;

            browseSaveButton = NewButton("Browse", 695, 18, 100, 30);
            browseSaveButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            browseSaveButton.Click += delegate { BrowseForFolder(saveLocationBox); };

            var syncLabel = NewLabel("Syncthing folder", 18, 62, 120);
            syncRootBox = NewTextBox(145, 60, 535);
            syncRootBox.Text = TryResolveSyncRoot(@"C:\synching");
            syncRootBox.TextChanged += delegate { UpdateTargetPreview(); };
            syncRootBox.Leave += delegate { RefreshFolderList(); };

            browseSyncButton = NewButton("Browse", 695, 58, 100, 30);
            browseSyncButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            browseSyncButton.Click += delegate
            {
                BrowseForFolder(syncRootBox);
                RefreshFolderList();
            };

            var folderNameLabel = NewLabel("Folder name", 18, 102, 120);
            folderNameBox = NewTextBox(145, 100, 650);
            folderNameBox.TextChanged += FolderNameBox_TextChanged;

            var targetLabel = NewLabel("Synced source", 18, 142, 120);
            targetBox = NewTextBox(145, 140, 650);
            targetBox.ReadOnly = true;

            var commandLabel = NewLabel("Link command", 18, 182, 120);
            linkCommandBox = NewTextBox(145, 180, 650);
            linkCommandBox.ReadOnly = true;

            addSyncthingBox = new CheckBox();
            addSyncthingBox.Text = "Add sync folder to Syncthing";
            addSyncthingBox.Checked = true;
            addSyncthingBox.Location = new Point(145, 217);
            addSyncthingBox.Size = new Size(300, 26);

            deleteBackupBox = new CheckBox();
            deleteBackupBox.Text = "Delete backup after successful link";
            deleteBackupBox.Location = new Point(145, 245);
            deleteBackupBox.Size = new Size(300, 26);

            runButton = NewButton("Create linked save folder", 145, 284, 210, 36);
            runButton.Click += RunButton_Click;

            openTargetButton = NewButton("Open synced folder", 368, 284, 150, 36);
            openTargetButton.Enabled = false;
            openTargetButton.Click += delegate
            {
                if (!String.IsNullOrWhiteSpace(currentSyncedFolder) && Directory.Exists(currentSyncedFolder))
                {
                    Process.Start("explorer.exe", currentSyncedFolder);
                }
            };

            var folderListLabel = NewLabel("Synced folders (checked = linked on this PC)", 18, 336, 500);

            folderList = new CheckedListBox();
            folderList.Location = new Point(18, 362);
            folderList.Size = new Size(777, 190);
            folderList.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            folderList.CheckOnClick = true;
            folderList.HorizontalScrollbar = true;
            folderList.ItemCheck += FolderList_ItemCheck;

            linkChosenButton = NewButton("Link all chosen folders", 18, 560, 210, 34);
            linkChosenButton.Click += LinkChosenButton_Click;

            refreshFoldersButton = NewButton("Refresh", 240, 560, 100, 34);
            refreshFoldersButton.Click += delegate { RefreshFolderList(); };

            logBox = new TextBox();
            logBox.Location = new Point(18, 606);
            logBox.Size = new Size(777, 154);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;

            statusLabel = new Label();
            statusLabel.Location = new Point(18, 795);
            statusLabel.Size = new Size(777, 24);
            statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            Controls.Add(saveLabel);
            Controls.Add(saveLocationBox);
            Controls.Add(browseSaveButton);
            Controls.Add(syncLabel);
            Controls.Add(syncRootBox);
            Controls.Add(browseSyncButton);
            Controls.Add(folderNameLabel);
            Controls.Add(folderNameBox);
            Controls.Add(targetLabel);
            Controls.Add(targetBox);
                        Controls.Add(commandLabel);
            Controls.Add(linkCommandBox);
            Controls.Add(addSyncthingBox);
            Controls.Add(deleteBackupBox);
            Controls.Add(runButton);
            Controls.Add(openTargetButton);
            Controls.Add(folderListLabel);
            Controls.Add(folderList);
            Controls.Add(linkChosenButton);
            Controls.Add(refreshFoldersButton);
            Controls.Add(logBox);
            Controls.Add(statusLabel);

            UpdateTargetPreview();
            RefreshFolderList();
        }

        private static Label NewLabel(string text, int x, int y, int width)
        {
            var label = new Label();
            label.Text = text;
            label.Location = new Point(x, y);
            label.Size = new Size(width, 24);
            label.TextAlign = ContentAlignment.MiddleLeft;
            return label;
        }

        private static TextBox NewTextBox(int x, int y, int width)
        {
            var box = new TextBox();
            box.Location = new Point(x, y);
            box.Size = new Size(width, 24);
            box.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            return box;
        }

        private static Button NewButton(string text, int x, int y, int width, int height)
        {
            var button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            return button;
        }


        private void SaveLocationBox_TextChanged(object sender, EventArgs e)
        {
            if (!folderNameEditedByUser)
            {
                updatingFolderName = true;
                folderNameBox.Text = CreateDefaultFolderNameFromPath(saveLocationBox.Text);
                updatingFolderName = false;
            }

            UpdateTargetPreview();
        }

        private void FolderNameBox_TextChanged(object sender, EventArgs e)
        {
            if (!updatingFolderName)
            {
                folderNameEditedByUser = true;
            }

            UpdateTargetPreview();
        }
        private static void TextBox_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void TextBox_DragDrop(object sender, DragEventArgs e)
        {
            string[] paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (paths != null && paths.Length > 0)
            {
                saveLocationBox.Text = paths[0];
            }
        }

        private void BrowseForFolder(TextBox target)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.ShowNewFolderButton = true;
                if (Directory.Exists(target.Text))
                {
                    dialog.SelectedPath = target.Text;
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    target.Text = dialog.SelectedPath;
                }
            }
        }

        private void RunButton_Click(object sender, EventArgs e)
        {
            runButton.Enabled = false;
            openTargetButton.Enabled = false;
            statusLabel.Text = "Working...";
            logBox.Clear();

            try
            {
                SyncSaveFolder(saveLocationBox.Text, syncRootBox.Text, folderNameBox.Text, deleteBackupBox.Checked, addSyncthingBox.Checked);
                statusLabel.Text = "Linked successfully.";
                openTargetButton.Enabled = !String.IsNullOrWhiteSpace(currentSyncedFolder) && Directory.Exists(currentSyncedFolder);
                MessageBox.Show(this, "The save folder is now linked to the sync folder.", "Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Failed.";
                Log(ex.Message);
                MessageBox.Show(this, ex.Message, "Could not create linked folder", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                runButton.Enabled = true;
                RefreshFolderList();
            }
        }

        private void FolderList_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            var entry = folderList.Items[e.Index] as SyncedFolderEntry;
            if (entry == null)
            {
                return;
            }

            if (entry.IsLinked)
            {
                e.NewValue = CheckState.Checked;
            }
            else if (!entry.CanLink)
            {
                e.NewValue = CheckState.Unchecked;
            }
        }

        private void RefreshFolderList()
        {
            folderList.Items.Clear();

            string root;
            try
            {
                root = ResolveSyncRoot(syncRootBox.Text);
            }
            catch
            {
                return;
            }

            if (!Directory.Exists(root))
            {
                return;
            }

            Dictionary<string, string> locations;
            try
            {
                locations = SavingLocations.Load(root);
            }
            catch (Exception ex)
            {
                Log("Could not read " + SavingLocations.FileName + ": " + ex.Message);
                locations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            string[] directories = Directory.GetDirectories(root);
            Array.Sort(directories, StringComparer.OrdinalIgnoreCase);
            foreach (string directory in directories)
            {
                string name = Path.GetFileName(directory);
                if (name.StartsWith("."))
                {
                    continue;
                }

                var entry = new SyncedFolderEntry();
                entry.Name = name;
                entry.SyncedFolder = directory;

                string saveLocation;
                if (!locations.TryGetValue(name, out saveLocation) || String.IsNullOrWhiteSpace(saveLocation))
                {
                    entry.Status = "no save location in " + SavingLocations.FileName;
                }
                else
                {
                    entry.SaveLocation = saveLocation;
                    if (IsDirectoryLink(saveLocation))
                    {
                        string target = GetDirectoryLinkTargetWithDir(NormalizeFolderPath(saveLocation));
                        if (PathsEqual(target, directory))
                        {
                            entry.IsLinked = true;
                            entry.Status = "linked";
                        }
                        else
                        {
                            entry.Status = "already a link to " + (target.Length == 0 ? "an unknown target" : target) + " (left unchanged)";
                        }
                    }
                    else
                    {
                        entry.CanLink = true;
                        entry.Status = Directory.Exists(saveLocation) ? "not linked (local folder will be kept as backup)" : "not linked";
                    }
                }

                folderList.Items.Add(entry, entry.IsLinked);
            }
        }

        private void LinkChosenButton_Click(object sender, EventArgs e)
        {
            var chosen = new List<SyncedFolderEntry>();
            foreach (object item in folderList.CheckedItems)
            {
                var entry = item as SyncedFolderEntry;
                if (entry != null && entry.CanLink && !entry.IsLinked)
                {
                    chosen.Add(entry);
                }
            }

            if (chosen.Count == 0)
            {
                MessageBox.Show(this, "Check at least one folder that is not linked yet.", "Nothing to link", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var summary = new StringBuilder();
            summary.AppendLine("These save locations will be linked to the synced folders:");
            summary.AppendLine();
            foreach (SyncedFolderEntry entry in chosen)
            {
                summary.AppendLine(entry.Name + "  ->  " + entry.SaveLocation);
            }
            summary.AppendLine();
            summary.AppendLine("Nothing inside the sync folder is changed. If a local save folder already exists, it is renamed to a backup next to it.");

            if (MessageBox.Show(this, summary.ToString(), "Link chosen folders?", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                return;
            }

            linkChosenButton.Enabled = false;
            runButton.Enabled = false;
            logBox.Clear();
            int failed = 0;

            foreach (SyncedFolderEntry entry in chosen)
            {
                try
                {
                    Log("Linking " + entry.Name + "...");
                    LinkToExistingSyncedFolder(entry.SaveLocation, entry.SyncedFolder);
                }
                catch (Exception ex)
                {
                    failed++;
                    Log("Failed to link " + entry.Name + ": " + ex.Message);
                }
            }

            linkChosenButton.Enabled = true;
            runButton.Enabled = true;
            RefreshFolderList();

            statusLabel.Text = failed == 0
                ? "Linked " + chosen.Count + " folder(s)."
                : "Linked " + (chosen.Count - failed) + " folder(s), " + failed + " failed. See the log.";
        }

        // Links a save location to a synced folder that already exists, without writing anything into the sync folder.
        private void LinkToExistingSyncedFolder(string saveLocation, string syncedFolder)
        {
            string link = NormalizeFolderPath(saveLocation);

            if (!Directory.Exists(syncedFolder))
            {
                throw new InvalidOperationException("The synced folder does not exist: " + syncedFolder);
            }

            if (IsDirectoryLink(link))
            {
                string existingTarget = GetDirectoryLinkTargetWithDir(link);
                if (PathsEqual(existingTarget, syncedFolder))
                {
                    Log("Already linked: " + link);
                    return;
                }

                throw new InvalidOperationException("The save location is already a link to " + existingTarget + ". It was left unchanged.");
            }

            if (File.Exists(link))
            {
                throw new InvalidOperationException("A file exists at the save location: " + link);
            }

            if (Directory.Exists(link))
            {
                string backup = GetBackupPath(link);
                Log("Renaming existing local save folder to backup: " + backup);
                Directory.Move(link, backup);

                try
                {
                    Log(BuildMklinkCommand(link, syncedFolder));
                    CreateDirectorySymlink(link, syncedFolder);
                }
                catch
                {
                    if (!Directory.Exists(link) && Directory.Exists(backup))
                    {
                        Directory.Move(backup, link);
                        Log("Link creation failed. The original folder was restored from backup.");
                    }

                    throw;
                }

                Log("Backup kept at: " + backup);
            }
            else
            {
                string parent = Path.GetDirectoryName(link);
                if (!String.IsNullOrEmpty(parent))
                {
                    Directory.CreateDirectory(parent);
                }

                Log(BuildMklinkCommand(link, syncedFolder));
                CreateDirectorySymlink(link, syncedFolder);
            }

            Log("Linked: " + link);
        }

        private void RecordSavingLocation(string syncRoot, string folderName, string saveLocation)
        {
            try
            {
                SavingLocations.Set(syncRoot, folderName, saveLocation);
                Log("Recorded save location in " + SavingLocations.FileName + ".");
            }
            catch (Exception ex)
            {
                Log("Could not update " + SavingLocations.FileName + ": " + ex.Message);
            }
        }

        private static bool IsDirectoryLink(string path)
        {
            try
            {
                FileAttributes attributes = File.GetAttributes(NormalizeFolderPath(path));
                return (attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint &&
                       (attributes & FileAttributes.Directory) == FileAttributes.Directory;
            }
            catch
            {
                return false;
            }
        }

        private static string TryResolveSyncRoot(string path)
        {
            try
            {
                return ResolveSyncRoot(path);
            }
            catch
            {
                return path;
            }
        }

        // If the typed sync folder does not exist, use an existing sibling folder whose name differs only by a small typo
        // (for example C:\synching -> C:\syncthing), so a misspelling never creates a second sync folder.
        private static string ResolveSyncRoot(string path)
        {
            string full = NormalizeFolderPath(path);
            if (Directory.Exists(full))
            {
                return full;
            }

            string parent = Path.GetDirectoryName(full);
            string name = Path.GetFileName(full);
            if (String.IsNullOrEmpty(parent) || String.IsNullOrEmpty(name) || !Directory.Exists(parent))
            {
                return full;
            }

            int maxDistance = Math.Min(2, Math.Max(1, name.Length / 4));
            string best = null;
            int bestDistance = Int32.MaxValue;
            foreach (string candidate in Directory.GetDirectories(parent))
            {
                int distance = EditDistance(name.ToLowerInvariant(), Path.GetFileName(candidate).ToLowerInvariant());
                if (distance <= maxDistance && distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best ?? full;
        }

        private static int EditDistance(string first, string second)
        {
            var previous = new int[second.Length + 1];
            var current = new int[second.Length + 1];
            for (int j = 0; j <= second.Length; j++)
            {
                previous[j] = j;
            }

            for (int i = 1; i <= first.Length; i++)
            {
                current[0] = i;
                for (int j = 1; j <= second.Length; j++)
                {
                    int cost = first[i - 1] == second[j - 1] ? 0 : 1;
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
                }

                int[] swap = previous;
                previous = current;
                current = swap;
            }

            return previous[second.Length];
        }

        private void SyncSaveFolder(string sourcePath, string syncRoot, string folderName, bool deleteBackup, bool addToSyncthing)
        {
            string source = NormalizeFolderPath(sourcePath);
            string root = ResolveSyncRoot(syncRoot);
            string cleanFolderName = NormalizeFolderName(folderName);
            string destination = GetSyncedFolderDestination(root, cleanFolderName);
            currentSyncedFolder = destination;

            if (!PathsEqual(root, syncRoot))
            {
                Log("Sync folder \"" + syncRoot.Trim() + "\" not found. Using closest match: " + root);
            }

            Log("Link location (game save path): " + source);
            Log("Syncthing folder: " + root);
            Log("Folder name: " + cleanFolderName);
            Log("Link source (real synced folder): " + destination);
            Log("Link command: " + BuildMklinkCommand(source, destination));

            if (!Directory.Exists(source))
            {
                throw new InvalidOperationException("The save folder does not exist: " + source);
            }

            if (IsSameOrInside(source, root))
            {
                throw new InvalidOperationException("The save folder is already inside the Syncthing folder.");
            }

            var sourceInfo = new DirectoryInfo(source);
            if ((sourceInfo.Attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
            {
                HandleExistingSaveLink(source, root, destination, deleteBackup, addToSyncthing);
                RecordSavingLocation(root, cleanFolderName, source);
                return;
            }

            Log("Creating Syncthing root folder if needed: " + root);
            Directory.CreateDirectory(root);

            Log("Creating synced source folder if needed: " + destination);
            Directory.CreateDirectory(destination);
            if (!Directory.Exists(destination))
            {
                throw new InvalidOperationException("Could not create synced source folder: " + destination);
            }

            if (addToSyncthing)
            {
                TryEnsureSyncthingFolder(root);
            }

            if (DirectoryHasContent(destination))
            {
                var result = MessageBox.Show(
                    this,
                    "The synced source folder already has files. Continue and overwrite matching files?",
                    "Synced source folder already exists",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result != DialogResult.Yes)
                {
                    throw new InvalidOperationException("Canceled. The existing synced source folder was left unchanged.");
                }
            }

            Log("Copying save files into synced source folder...");
            CopyDirectoryContents(source, destination);

            string backup = GetBackupPath(source);
            Log("Safe copy made. Renaming original folder to backup:");
            Log(backup);
            Directory.Move(source, backup);

            try
            {
                Log("Creating symbolic link at the original save location...");
                Log(BuildMklinkCommand(source, destination));
                CreateDirectorySymlink(source, destination);
            }
            catch
            {
                if (!Directory.Exists(source) && Directory.Exists(backup))
                {
                    Directory.Move(backup, source);
                    Log("Link creation failed. The original folder was restored from backup.");
                }

                throw;
            }

            if (deleteBackup && Directory.Exists(backup))
            {
                Log("Deleting backup folder...");
                Directory.Delete(backup, true);
            }
            else
            {
                Log("Backup kept at: " + backup);
            }

            RecordSavingLocation(root, cleanFolderName, source);
            Log("Done.");
        }
        private void HandleExistingSaveLink(string linkLocation, string syncRoot, string destination, bool deleteBackup, bool addToSyncthing)
        {
            string existingTarget = GetDirectoryLinkTarget(linkLocation);
            Log("The save location is already a link.");
            Log("Existing link target: " + existingTarget);

            if (PathsEqual(existingTarget, destination))
            {
                Log("Existing link already points to the requested synced source folder. Nothing changed.");
                if (addToSyncthing)
                {
                    TryEnsureSyncthingFolder(syncRoot);
                }
                return;
            }

            var result = MessageBox.Show(
                this,
                "The save location is already a link, but it points somewhere else. Replace it so it points to the new synced source folder?",
                "Replace existing link?",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                throw new InvalidOperationException("Canceled. Existing link was left unchanged.");
            }

            Log("Creating Syncthing root folder if needed: " + syncRoot);
            Directory.CreateDirectory(syncRoot);

            Log("Creating synced source folder if needed: " + destination);
            Directory.CreateDirectory(destination);
            if (!Directory.Exists(destination))
            {
                throw new InvalidOperationException("Could not create synced source folder: " + destination);
            }

            if (addToSyncthing)
            {
                TryEnsureSyncthingFolder(syncRoot);
            }

            if (Directory.Exists(existingTarget))
            {
                if (DirectoryHasContent(destination))
                {
                    var mergeResult = MessageBox.Show(
                        this,
                        "The new synced source folder already has files. Continue and overwrite matching files from the existing linked save?",
                        "Synced source folder already exists",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);

                    if (mergeResult != DialogResult.Yes)
                    {
                        throw new InvalidOperationException("Canceled. Existing link was left unchanged.");
                    }
                }

                Log("Safe-copying files from existing link target into synced source folder...");
                CopyDirectoryContents(existingTarget, destination);
            }
            else
            {
                Log("Existing link target does not exist. No files were copied from it.");
            }

            Log("Removing old link at game save path:");
            Log(BuildRmdirCommand(linkLocation));
            RemoveDirectoryLink(linkLocation);

            try
            {
                Log("Creating symbolic link at the original save location...");
                Log(BuildMklinkCommand(linkLocation, destination));
                CreateDirectorySymlink(linkLocation, destination);
            }
            catch
            {
                if (!Directory.Exists(linkLocation))
                {
                    CreateDirectorySymlink(linkLocation, existingTarget);
                    Log("Link creation failed. The old link was restored.");
                }

                throw;
            }

            if (deleteBackup && Directory.Exists(existingTarget) && !PathsEqual(existingTarget, destination))
            {
                var cleanupResult = MessageBox.Show(
                    this,
                    "Delete the old linked target folder after successful migration?\n\n" + existingTarget,
                    "Delete old target?",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (cleanupResult == DialogResult.Yes)
                {
                    Directory.Delete(existingTarget, true);
                    Log("Deleted old linked target folder: " + existingTarget);
                }
            }

            Log("Done.");
        }



        private void TryEnsureSyncthingFolder(string syncRoot)
        {
            try
            {
                EnsureSyncthingFolder(syncRoot);
            }
            catch (Exception ex)
            {
                Log("Syncthing setup warning: " + ex.Message);
                Log("The save link operation will continue. You can add this folder manually in Syncthing if needed: " + syncRoot);
            }
        }
        private void EnsureSyncthingFolder(string syncRoot)
        {
            SyncthingSettings settings = SyncthingSettings.Load();
            string folderId = CreateSyncthingFolderId(syncRoot);
            string label = "Game Saves - " + new DirectoryInfo(syncRoot).Name;

            Log("Adding sync folder to Syncthing: " + syncRoot);

            try
            {
                EnsureSyncthingFolderViaApi(settings, folderId, label, syncRoot);
                Log("Syncthing folder is configured.");
                return;
            }
            catch (Exception ex)
            {
                Log("Syncthing API was not available: " + ex.Message);
            }

            if (Process.GetProcessesByName("syncthing").Length > 0)
            {
                throw new InvalidOperationException("Syncthing is running, but the API could not be reached. Open Syncthing and add this folder manually, or close Syncthing and run this tool again: " + syncRoot);
            }

            EnsureSyncthingFolderInConfigFile(settings, folderId, label, syncRoot);
            Log("Syncthing config file was updated. Start Syncthing again to load the folder.");
        }

        private void EnsureSyncthingFolderViaApi(SyncthingSettings settings, string folderId, string label, string syncRoot)
        {
            var serializer = new JavaScriptSerializer();
            string foldersJson = SyncthingRequest(settings, "GET", "/rest/config/folders", null);
            object[] folders = serializer.DeserializeObject(foldersJson) as object[];

            if (folders != null)
            {
                foreach (object item in folders)
                {
                    var folder = item as Dictionary<string, object>;
                    if (folder == null)
                    {
                        continue;
                    }

                    string existingId = GetDictionaryString(folder, "id");
                    string existingPath = GetDictionaryString(folder, "path");
                    if (String.Equals(existingId, folderId, StringComparison.OrdinalIgnoreCase) || PathsEqual(existingPath, syncRoot))
                    {
                        Log("Syncthing already has this folder configured.");
                        return;
                    }
                }
            }

            string defaultFolderJson = SyncthingRequest(settings, "GET", "/rest/config/defaults/folder", null);
            var newFolder = serializer.DeserializeObject(defaultFolderJson) as Dictionary<string, object>;
            if (newFolder == null)
            {
                throw new InvalidOperationException("Could not read Syncthing default folder settings.");
            }

            newFolder["id"] = folderId;
            newFolder["label"] = label;
            newFolder["path"] = syncRoot;
            newFolder["type"] = "sendreceive";
            newFolder["paused"] = false;
            newFolder["devices"] = CreateSyncthingDeviceObjects(settings.DeviceIds);

            SyncthingRequest(settings, "POST", "/rest/config/folders", serializer.Serialize(newFolder));
        }

        private static void EnsureSyncthingFolderInConfigFile(SyncthingSettings settings, string folderId, string label, string syncRoot)
        {
            var document = new XmlDocument();
            document.PreserveWhitespace = true;
            document.Load(settings.ConfigFile);

            XmlElement configuration = document.DocumentElement;
            if (configuration == null)
            {
                throw new InvalidOperationException("Syncthing config.xml has no root configuration element.");
            }

            foreach (XmlElement folder in configuration.SelectNodes("folder"))
            {
                string existingId = folder.GetAttribute("id");
                string existingPath = folder.GetAttribute("path");
                if (String.Equals(existingId, folderId, StringComparison.OrdinalIgnoreCase) || PathsEqual(existingPath, syncRoot))
                {
                    return;
                }
            }

            XmlElement template = null;
            XmlNodeList existingFolders = configuration.SelectNodes("folder");
            if (existingFolders != null && existingFolders.Count > 0)
            {
                template = existingFolders[0] as XmlElement;
            }

            XmlElement newFolder = template == null ? document.CreateElement("folder") : (XmlElement)template.CloneNode(true);
            newFolder.SetAttribute("id", folderId);
            newFolder.SetAttribute("label", label);
            newFolder.SetAttribute("path", syncRoot);
            newFolder.SetAttribute("type", "sendreceive");
            newFolder.SetAttribute("paused", "false");

            List<XmlNode> deviceNodes = new List<XmlNode>();
            foreach (XmlNode child in newFolder.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Element && String.Equals(child.Name, "device", StringComparison.OrdinalIgnoreCase))
                {
                    deviceNodes.Add(child);
                }
            }
            foreach (XmlNode node in deviceNodes)
            {
                newFolder.RemoveChild(node);
            }

            foreach (string deviceId in settings.DeviceIds)
            {
                XmlElement device = document.CreateElement("device");
                device.SetAttribute("id", deviceId);
                newFolder.AppendChild(device);
            }

            if (newFolder.SelectSingleNode("filesystemType") == null)
            {
                XmlElement filesystemType = document.CreateElement("filesystemType");
                filesystemType.InnerText = "basic";
                newFolder.AppendChild(filesystemType);
            }

            XmlNode insertBefore = configuration.SelectSingleNode("device");
            if (insertBefore == null)
            {
                configuration.AppendChild(newFolder);
            }
            else
            {
                configuration.InsertBefore(newFolder, insertBefore);
            }

            string backup = settings.ConfigFile + ".SaveSyncLinkerBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            File.Copy(settings.ConfigFile, backup, false);
            document.Save(settings.ConfigFile);
        }

        private static List<Dictionary<string, object>> CreateSyncthingDeviceObjects(IEnumerable<string> deviceIds)
        {
            var devices = new List<Dictionary<string, object>>();
            foreach (string deviceId in deviceIds)
            {
                if (String.IsNullOrWhiteSpace(deviceId))
                {
                    continue;
                }

                var device = new Dictionary<string, object>();
                device["deviceID"] = deviceId;
                device["introducedBy"] = "";
                device["encryptionPassword"] = "";
                devices.Add(device);
            }
            return devices;
        }

        private static string SyncthingRequest(SyncthingSettings settings, string method, string path, string body)
        {
            ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };

            var request = (HttpWebRequest)WebRequest.Create(settings.BaseUrl.TrimEnd('/') + path);
            request.Method = method;
            request.Accept = "application/json";
            request.ContentType = "application/json";
            request.Timeout = 3500;
            request.ReadWriteTimeout = 5000;
            request.Headers["X-API-Key"] = settings.ApiKey;

            if (body != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                request.ContentLength = bytes.Length;
                using (Stream stream = request.GetRequestStream())
                {
                    stream.Write(bytes, 0, bytes.Length);
                }
            }

            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var stream = response.GetResponseStream())
                using (var reader = new StreamReader(stream))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (WebException ex)
            {
                if (ex.Response != null)
                {
                    using (var stream = ex.Response.GetResponseStream())
                    using (var reader = new StreamReader(stream))
                    {
                        string details = reader.ReadToEnd();
                        throw new InvalidOperationException(details.Length == 0 ? ex.Message : details, ex);
                    }
                }
                throw;
            }
        }

        private static string GetDictionaryString(Dictionary<string, object> dictionary, string key)
        {
            object value;
            if (dictionary.TryGetValue(key, out value) && value != null)
            {
                return value.ToString();
            }
            return "";
        }

        private static string CreateSyncthingFolderId(string syncRoot)
        {
            string name = new DirectoryInfo(syncRoot).Name;
            if (String.IsNullOrWhiteSpace(name))
            {
                name = "synching";
            }

            var builder = new StringBuilder("save-sync-");
            foreach (char c in name.ToLowerInvariant())
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    builder.Append(c);
                }
                else if (builder[builder.Length - 1] != '-')
                {
                    builder.Append('-');
                }
            }

            return builder.ToString().TrimEnd('-');
        }

        private static bool PathsEqual(string first, string second)
        {
            if (String.IsNullOrWhiteSpace(first) || String.IsNullOrWhiteSpace(second))
            {
                return false;
            }

            return String.Equals(NormalizeFolderPath(first), NormalizeFolderPath(second), StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeFolderPath(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                throw new InvalidOperationException("Enter a save location first.");
            }

            string clean = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
            if (clean.StartsWith("~"))
            {
                clean = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), clean.Substring(1).TrimStart('\\'));
            }

            return Path.GetFullPath(clean).TrimEnd('\\');
        }

        private static string NormalizeFolderName(string folderName)
        {
            if (String.IsNullOrWhiteSpace(folderName))
            {
                throw new InvalidOperationException("Enter a folder name for the synced save.");
            }

            string clean = folderName.Trim();
            if (clean == "." || clean == "..")
            {
                throw new InvalidOperationException("Folder name cannot be . or ..");
            }

            foreach (char c in Path.GetInvalidFileNameChars())
            {
                if (clean.IndexOf(c) >= 0)
                {
                    throw new InvalidOperationException("Folder name contains an invalid character: " + c);
                }
            }

            return clean;
        }

        private static string CreateDefaultFolderNameFromPath(string sourcePath)
        {
            if (String.IsNullOrWhiteSpace(sourcePath))
            {
                return "";
            }

            try
            {
                string source = NormalizeFolderPath(sourcePath);
                string name = new DirectoryInfo(source).Name;
                if (String.IsNullOrWhiteSpace(name))
                {
                    return "save_folder_save";
                }

                var builder = new StringBuilder();
                bool lastWasUnderscore = false;
                foreach (char c in name.ToLowerInvariant())
                {
                    if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                    {
                        builder.Append(c);
                        lastWasUnderscore = false;
                    }
                    else if (!lastWasUnderscore)
                    {
                        builder.Append('_');
                        lastWasUnderscore = true;
                    }
                }

                string result = builder.ToString().Trim('_');
                if (String.IsNullOrWhiteSpace(result))
                {
                    result = "save_folder";
                }

                if (!result.EndsWith("_save", StringComparison.OrdinalIgnoreCase))
                {
                    result += "_save";
                }

                return result;
            }
            catch
            {
                return "";
            }
        }

        private static string GetSyncedFolderDestination(string syncRoot, string folderName)
        {
            return Path.Combine(syncRoot, NormalizeFolderName(folderName));
        }
        private static bool IsSameOrInside(string child, string parent)
        {
            string childFull = Path.GetFullPath(child).TrimEnd('\\') + "\\";
            string parentFull = Path.GetFullPath(parent).TrimEnd('\\') + "\\";
            return childFull.StartsWith(parentFull, StringComparison.OrdinalIgnoreCase);
        }

        private static bool DirectoryHasContent(string path)
        {
            return Directory.GetFileSystemEntries(path).Length > 0;
        }

        private static string GetBackupPath(string source)
        {
            string backup = source + ".SaveSyncBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if (!Directory.Exists(backup) && !File.Exists(backup))
            {
                return backup;
            }

            return backup + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        private static void CopyDirectoryContents(string source, string destination)
        {
            CopyDirectoryRecursive(new DirectoryInfo(source), new DirectoryInfo(destination));
        }

        private static void CopyDirectoryRecursive(DirectoryInfo source, DirectoryInfo destination)
        {
            if (!destination.Exists)
            {
                destination.Create();
            }

            foreach (FileInfo file in source.GetFiles())
            {
                if ((file.Attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
                {
                    continue;
                }

                file.CopyTo(Path.Combine(destination.FullName, file.Name), true);
            }

            foreach (DirectoryInfo directory in source.GetDirectories())
            {
                if ((directory.Attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
                {
                    continue;
                }

                CopyDirectoryRecursive(directory, new DirectoryInfo(Path.Combine(destination.FullName, directory.Name)));
            }
        }
        private static string GetDirectoryLinkTarget(string linkPath)
        {
            string target = GetDirectoryLinkTargetWithDir(linkPath);
            if (!String.IsNullOrWhiteSpace(target))
            {
                return target;
            }

            throw new InvalidOperationException("Could not read the existing link target for: " + linkPath);
        }

        private static string GetDirectoryLinkTargetWithDir(string linkPath)
        {
            string parent = Directory.GetParent(linkPath).FullName;
            string name = new DirectoryInfo(linkPath).Name;

            var startInfo = new ProcessStartInfo();
            startInfo.FileName = "cmd.exe";
            startInfo.Arguments = "/c dir /AL \"" + parent + "\"";
            startInfo.CreateNoWindow = true;
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            using (var process = Process.Start(startInfo))
            {
                string output = process.StandardOutput.ReadToEnd();
                process.StandardError.ReadToEnd();
                process.WaitForExit();

                using (var reader = new StringReader(output))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.IndexOf("<SYMLINKD>", StringComparison.OrdinalIgnoreCase) < 0 &&
                            line.IndexOf("<JUNCTION>", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        string marker = name + " [";
                        int markerIndex = line.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                        if (markerIndex < 0)
                        {
                            continue;
                        }

                        int targetStart = markerIndex + marker.Length;
                        int targetEnd = line.LastIndexOf(']');
                        if (targetEnd > targetStart)
                        {
                            return NormalizeFolderPath(line.Substring(targetStart, targetEnd - targetStart));
                        }
                    }
                }
            }

            return "";
        }

        private static string BuildRmdirCommand(string linkPath)
        {
            return "cmd.exe /c rmdir \"" + linkPath + "\"";
        }

        private static void RemoveDirectoryLink(string linkPath)
        {
            var startInfo = new ProcessStartInfo();
            startInfo.FileName = "cmd.exe";
            startInfo.Arguments = "/c rmdir \"" + linkPath + "\"";
            startInfo.CreateNoWindow = true;
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            using (var process = Process.Start(startInfo))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    var message = new StringBuilder();
                    message.AppendLine("Windows could not remove the existing link.");
                    if (!String.IsNullOrWhiteSpace(output))
                    {
                        message.AppendLine(output.Trim());
                    }
                    if (!String.IsNullOrWhiteSpace(error))
                    {
                        message.AppendLine(error.Trim());
                    }
                    throw new InvalidOperationException(message.ToString());
                }
            }
        }
        private static string BuildMklinkCommand(string linkPath, string targetPath)
        {
            return "cmd.exe /c mklink /D \"" + linkPath + "\" \"" + targetPath + "\"";
        }
        private static void CreateDirectorySymlink(string linkPath, string targetPath)
        {
            var startInfo = new ProcessStartInfo();
            startInfo.FileName = "cmd.exe";
            startInfo.Arguments = "/c mklink /D \"" + linkPath + "\" \"" + targetPath + "\"";
            startInfo.CreateNoWindow = true;
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            using (var process = Process.Start(startInfo))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    var message = new StringBuilder();
                    message.AppendLine("Windows could not create the symbolic link.");
                    if (!String.IsNullOrWhiteSpace(output))
                    {
                        message.AppendLine(output.Trim());
                    }
                    if (!String.IsNullOrWhiteSpace(error))
                    {
                        message.AppendLine(error.Trim());
                    }
                    message.AppendLine("Run the EXE as Administrator, or enable Windows Developer Mode.");
                    throw new InvalidOperationException(message.ToString());
                }
            }
        }

        private void UpdateTargetPreview()
        {
            try
            {
                if (String.IsNullOrWhiteSpace(syncRootBox.Text) || String.IsNullOrWhiteSpace(folderNameBox.Text))
                {
                    currentSyncedFolder = "";
                    targetBox.Text = "";
                    linkCommandBox.Text = "";
                    return;
                }

                string root = ResolveSyncRoot(syncRootBox.Text);
                string folderName = NormalizeFolderName(folderNameBox.Text);
                currentSyncedFolder = GetSyncedFolderDestination(root, folderName);
                targetBox.Text = currentSyncedFolder;

                if (String.IsNullOrWhiteSpace(saveLocationBox.Text))
                {
                    linkCommandBox.Text = "";
                }
                else
                {
                    string linkLocation = NormalizeFolderPath(saveLocationBox.Text);
                    linkCommandBox.Text = BuildMklinkCommand(linkLocation, currentSyncedFolder);
                }
            }
            catch
            {
                currentSyncedFolder = "";
                targetBox.Text = "";
                linkCommandBox.Text = "";
            }
        }
        private void Log(string message)
        {
            logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine);
        }
    }

    internal sealed class SyncedFolderEntry
    {
        public string Name;
        public string SyncedFolder;
        public string SaveLocation;
        public string Status;
        public bool IsLinked;
        public bool CanLink;

        public override string ToString()
        {
            string text = Name + "  —  " + Status;
            if (!String.IsNullOrEmpty(SaveLocation))
            {
                text += "  —  " + SaveLocation;
            }
            return text;
        }
    }

    // saving_location.json lives in the sync root and maps each synced folder name to the game's save location.
    internal static class SavingLocations
    {
        public const string FileName = "saving_location.json";

        public static Dictionary<string, string> Load(string syncRoot)
        {
            var locations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string file = Path.Combine(syncRoot, FileName);
            if (!File.Exists(file))
            {
                return locations;
            }

            var data = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(file)) as Dictionary<string, object>;
            if (data == null)
            {
                throw new InvalidOperationException(FileName + " is not a JSON object: " + file);
            }

            foreach (KeyValuePair<string, object> pair in data)
            {
                string value = pair.Value as string;
                if (value != null)
                {
                    locations[pair.Key] = value;
                }
            }

            return locations;
        }

        public static void Set(string syncRoot, string folderName, string saveLocation)
        {
            Dictionary<string, string> locations = Load(syncRoot);
            locations[folderName] = saveLocation;
            Save(syncRoot, locations);
        }

        private static void Save(string syncRoot, Dictionary<string, string> locations)
        {
            var serializer = new JavaScriptSerializer();
            var keys = new List<string>(locations.Keys);
            keys.Sort(StringComparer.OrdinalIgnoreCase);

            var builder = new StringBuilder();
            builder.Append("{\n");
            for (int i = 0; i < keys.Count; i++)
            {
                builder.Append("  ").Append(serializer.Serialize(keys[i])).Append(": ").Append(serializer.Serialize(locations[keys[i]]));
                builder.Append(i < keys.Count - 1 ? ",\n" : "\n");
            }
            builder.Append("}\n");

            File.WriteAllText(Path.Combine(syncRoot, FileName), builder.ToString(), new UTF8Encoding(false));
        }
    }

    internal sealed class SyncthingSettings
    {
        public string ConfigFile { get; private set; }
        public string BaseUrl { get; private set; }
        public string ApiKey { get; private set; }
        public List<string> DeviceIds { get; private set; }

        public static SyncthingSettings Load()
        {
            string configFile = FindConfigFile();
            var document = new XmlDocument();
            document.Load(configFile);

            XmlElement gui = document.SelectSingleNode("/configuration/gui") as XmlElement;
            if (gui == null)
            {
                throw new InvalidOperationException("Could not find Syncthing GUI settings in " + configFile);
            }

            string address = GetChildText(gui, "address");
            string apiKey = GetChildText(gui, "apikey");
            if (String.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("Syncthing config does not contain an API key.");
            }

            bool tls = String.Equals(gui.GetAttribute("tls"), "true", StringComparison.OrdinalIgnoreCase);
            string baseUrl = BuildBaseUrl(address, tls);

            var deviceIds = new List<string>();
            foreach (XmlElement device in document.SelectNodes("/configuration/device"))
            {
                string id = device.GetAttribute("id");
                if (!String.IsNullOrWhiteSpace(id))
                {
                    deviceIds.Add(id);
                }
            }

            if (deviceIds.Count == 0)
            {
                throw new InvalidOperationException("Syncthing config has no devices to share the folder with.");
            }

            return new SyncthingSettings
            {
                ConfigFile = configFile,
                BaseUrl = baseUrl,
                ApiKey = apiKey,
                DeviceIds = deviceIds
            };
        }

        private static string FindConfigFile()
        {
            string[] candidates = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Syncthing\config.xml"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Syncthing\config.xml"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Syncthing\config.xml")
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException("Could not find Syncthing config.xml. Install or start Syncthing first.");
        }

        private static string GetChildText(XmlElement parent, string childName)
        {
            XmlElement child = parent.SelectSingleNode(childName) as XmlElement;
            return child == null ? "" : child.InnerText.Trim();
        }

        private static string BuildBaseUrl(string address, bool tls)
        {
            if (String.IsNullOrWhiteSpace(address))
            {
                address = "127.0.0.1:8384";
            }

            if (address.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || address.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return address;
            }

            if (address.StartsWith("0.0.0.0:"))
            {
                address = "127.0.0.1" + address.Substring("0.0.0.0".Length);
            }

            return (tls ? "https://" : "http://") + address;
        }
    }
}






















