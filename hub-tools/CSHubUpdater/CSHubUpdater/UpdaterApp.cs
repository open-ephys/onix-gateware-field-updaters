using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CSHubUpdater
{
    public partial class UpdaterApp : Form
    {

        IHubBitFile bitFile;
        CancellationTokenSource loadCancellationToken;
        readonly SemaphoreSlim loadSemaphore = new(1, 1);
        bool enterAction = false;
        // NB: The file last loaded successfully, so that leaving the file name
        // box reloads only if the path or the file has changed
        LoadedFile? loaded;

        record LoadedFile(string Path, DateTime LastWriteTimeUtc, long Length)
        {
            public static LoadedFile Of(string path)
            {
                var info = new FileInfo(path);
                return new(path, info.LastWriteTimeUtc, info.Length);
            }

            public bool IsCurrent(string path)
            {
                try
                {
                    return Of(path) == this;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        readonly UpdaterOptions options;

        internal UpdaterApp(UpdaterOptions? options = null)
        {
            InitializeComponent();
            this.options = options ?? new();
            Text += this.options.TitleSuffix;
        }

        void UpdaterApp_Load(object sender, EventArgs e)
        {
            portComboBox.SelectedIndex = 0;
        }

        void searchFileButton_Click(object sender, EventArgs e)
        {
            string initialPath = string.Empty;
            try
            {
                if (!string.IsNullOrEmpty(fileNameTextBox.Text))
                {
                    if (Directory.Exists(fileNameTextBox.Text))
                    {
                        initialPath = fileNameTextBox.Text;
                    }
                    else
                    {
                        initialPath = Path.GetDirectoryName(fileNameTextBox.Text);
                    }
                }
            }

            catch (ArgumentException)
            {
     
            }

            using OpenFileDialog dialog = new();


            dialog.InitialDirectory = initialPath;
            dialog.Filter = "All Files (*.*)|*.*|ONIX hub firmware files (*.onix)|*.onix";
            dialog.FilterIndex = 2;
            dialog.RestoreDirectory = true;
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                fileNameTextBox.Text = dialog.FileName;
                _ = LoadBitFile(force: true);
            }

        }

        /// <summary>
        /// Loads the firmware file named in the file name box.
        /// </summary>
        /// <param name="force">Load even if this file was loaded already and
        /// has not changed since.</param>
        async Task LoadBitFile(bool force = false)
        {
            string path = fileNameTextBox.Text;
            if (!force && loaded is not null && loaded.Path == path && loaded.IsCurrent(path)) return;
            loaded = null;
            bitFile = null;
            programButton.Enabled = false;
            if (string.IsNullOrWhiteSpace(path))
            {
                ClearFileInfo();
                return;
            }
            try
            {
                var file = new FileInfo(path);
                // NB: Taken before reading, so a change made during the read
                // causes a reload next time
                var stamp = LoadedFile.Of(path);

                Task<IHubBitFile> localTask;
                //Protected zone
                await loadSemaphore.WaitAsync();
                try
                {
                    loadCancellationToken?.Cancel();
                    loadCancellationToken?.Dispose();
                    loadCancellationToken = new CancellationTokenSource();

                    localTask = HubBitFile.CreateAsync(file, loadCancellationToken.Token);
                }
                finally
                {
                    loadSemaphore.Release();
                }
                bitFile = await localTask;
                loaded = stamp;
                hubNameTextBox.Text = bitFile.HubId.ToString();
                hwRevTextBox.Text = bitFile.HwRevision.ToString();
                fwVerTextBox.Text = bitFile.FwVer.ToString();
                programButton.Enabled = true;

            }
            catch (TaskCanceledException)
            { }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Failure to open firmware file", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ClearFileInfo();
            }


        }

        void ClearFileInfo()
        {
            hubNameTextBox.Text = string.Empty;
            hwRevTextBox.Text = string.Empty;
            fwVerTextBox.Text = string.Empty;
        }

        private async void programButton_Click(object sender, EventArgs e)
        {
            // NB: Reload, so that what is written is the file as it is now,
            // even if it changed on disk since it was selected
            await LoadBitFile(force: true);
            if (bitFile == null) return;

            Enabled = false;

            using (UpdateHub updater = new(bitFile, portComboBox.SelectedIndex, options))
            {
                updater.ShowDialog();
            }


            Enabled = true;

        }

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                loadCancellationToken?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void fileNameTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                enterAction = true;
                e.SuppressKeyPress = true;
                SelectNextControl((Control)sender, true, true, true, true);
                _ = LoadBitFile(force: true);
                enterAction = false;
            }
        }

        private void fileNameTextBox_Validating(object sender, CancelEventArgs e)
        {
            if (!enterAction)
            {
                _ = LoadBitFile();
            }
        }
    }
}
