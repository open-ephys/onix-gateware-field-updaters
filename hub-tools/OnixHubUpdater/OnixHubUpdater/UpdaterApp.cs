using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;

namespace OnixHubUpdater
{
    /// <summary>
    /// The updater's window. Updating takes three steps, in this order: choose a
    /// firmware file, connect to the headstage, and write the firmware. The file
    /// comes first because it says which headstage it is for, and each type of
    /// headstage needs its own power-up sequence to connect.
    /// </summary>
    public partial class UpdaterApp : Form
    {
        // NB: The driver for the PCIe ONIX controller
        const string DefaultDriver = "riffa";

        readonly UpdaterOptions options;

        IHubBitFile? bitFile;
        CancellationTokenSource? loadCancellationToken;
        readonly SemaphoreSlim loadSemaphore = new(1, 1);
        bool enterAction = false;
        // NB: The file last loaded successfully, so that leaving the file name
        // box reloads only if the path or the file has changed
        LoadedFile? loaded;

        IHubConnection? hub;
        int connectedPort;
        // NB: Connecting, writing or restarting, during which the window takes
        // no other action
        bool busy;
        // NB: Writing or restarting after a write, during which the headstage
        // must not be unplugged
        bool isUpdating;
        // NB: Set when a write fails and cleared when one succeeds. Until then
        // the flash holds an incomplete image, which the headstage may not
        // start from once it is powered down.
        bool flashIncomplete;
        // NB: The link test before the write that succeeded, if one did
        LinkTestResult? lastLinkTest;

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

        /// <summary>
        /// The updater's version: a release's tag, or 0.0.0-dev for a local build.
        /// </summary>
        internal static string Version { get; } = typeof(UpdaterApp).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

        internal UpdaterApp(UpdaterOptions? options = null)
        {
            InitializeComponent();
            this.options = options ?? new();
            Text += $" {Version}{this.options.TitleSuffix}";
        }

        void UpdaterApp_Load(object? sender, EventArgs e)
        {
            portComboBox.SelectedIndex = 0;
            ShowFile();
            ShowHeadstage();
            ShowReadiness();
            UpdateControls();

            // NB: Fit the window to its contents at the current DPI, and keep
            // it from being made smaller than that
            var preferred = rootLayout.GetPreferredSize(new Size(rootLayout.Width, 0));
            ClientSize = new Size(ClientSize.Width, preferred.Height);
            MinimumSize = Size;
        }

        string PortName(int port) => portComboBox.Items[port]?.ToString() ?? port.ToString();

        UpdateCheck? Check() => bitFile is null || hub is null
            ? null
            : UpdateCheck.Evaluate(bitFile, hub, options.AllowAnyFirmwareVersion, flashIncomplete);

        /// <summary>
        /// Enables the controls that make sense in the window's current state.
        /// </summary>
        void UpdateControls()
        {
            bool idle = !busy;
            fileNameTextBox.Enabled = idle;
            browseButton.Enabled = idle;
            // NB: The controller and port are fixed while connected
            driverComboBox.Enabled = idle && hub is null;
            hostIndexUpDown.Enabled = idle && hub is null;
            portComboBox.Enabled = idle && hub is null;
            connectButton.Text = hub is null ? "Connect" : "Disconnect";
            connectButton.Enabled = idle && (hub is not null || (bitFile is not null && HubTypes.IsSupported(bitFile.HubId)));
            updateButton.Enabled = idle && Check()?.CanWrite == true;
            UpdateWriteWarning();
            SetWaitCursor(busy);
        }

        void UpdateWriteWarning()
        {
            if (isUpdating && hub is not null)
            {
                writeWarningLabel.Text = hub.HasBackupImage
                    ? "Updating. Do not turn off or unplug the headstage until the update finishes."
                    : "Updating. Do not turn off or unplug the headstage until the update finishes: it has no " +
                      "backup image, so if it is powered down during the write, it may need to be returned for repair.";
            }
            else if (flashIncomplete)
            {
                writeWarningLabel.Text = "The last write did not finish. Do not turn off or unplug the headstage " +
                    "until a write succeeds.";
            }
            else if (hub is not null && !hub.HasBackupImage)
            {
                writeWarningLabel.Text = "This headstage has no backup image. If a firmware update fails and " +
                    "cannot be completed, it may need to be returned for repair.";
            }
            writeWarningLabel.Visible = isUpdating || flashIncomplete || hub?.HasBackupImage == false;
        }

        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        const int WM_SETCURSOR = 0x0020;
        const int HTCLIENT = 1;

        // NB: Windows changes the cursor only when the mouse moves, so a wait
        // cursor that is turned off stays until then. Ask for the cursor now.
        void SetWaitCursor(bool wait)
        {
            if (UseWaitCursor == wait) return;
            UseWaitCursor = wait;
            if (IsHandleCreated && Bounds.Contains(Cursor.Position))
            {
                SendMessage(Handle, WM_SETCURSOR, Handle, HTCLIENT);
            }
        }

        void ShowFile()
        {
            if (bitFile is null)
            {
                fileHubLabel.Text = fileHwRevLabel.Text = fileFwVerLabel.Text = string.Empty;
                return;
            }
            fileHubLabel.Text = HubTypes.IsSupported(bitFile.HubId)
                ? HubTypes.Name(bitFile.HubId)
                : $"{HubTypes.Name(bitFile.HubId)} (not supported by this updater)";
            fileHwRevLabel.Text = HubTypes.FormatVersion(bitFile.HwRevision);
            fileFwVerLabel.Text = HubTypes.FormatVersion(bitFile.FwVer);
        }

        void ShowHeadstage()
        {
            if (hub is null)
            {
                hubLabel.Text = "Not connected";
                hubHwRevLabel.Text = hubFwVerLabel.Text = hubSafeFwVerLabel.Text = string.Empty;
                hubModeLabel.Text = hubVoltageLabel.Text = string.Empty;
                return;
            }
            hubLabel.Text = $"{HubTypes.Name(hub.HubId)} on port {PortName(connectedPort)}";
            hubHwRevLabel.Text = HubTypes.FormatVersion(hub.HwRevision);
            hubFwVerLabel.Text = HubTypes.FormatVersion(hub.FwVersion);
            // NB: The ONI spec has hubs without a backup image report all ones
            hubSafeFwVerLabel.Text = hub.SafeFwVersion == ushort.MaxValue ? "None" : HubTypes.FormatVersion(hub.SafeFwVersion);
            hubModeLabel.Text = hub.SafeFirmware ? "Backup image" : "Main image";
            hubVoltageLabel.Text = hub.PoweredExternally ? "Off (the headstage has its own supply)" : $"{hub.Voltage:0.0} V";
        }

        /// <summary>
        /// Says what to do next, or why the firmware cannot be written.
        /// </summary>
        void ShowReadiness()
        {
            if (bitFile is null)
            {
                statusLabel.Text = hub is null
                    ? "Choose a firmware file, then connect to the headstage."
                    : "Choose a firmware file for the connected headstage.";
            }
            else if (!HubTypes.IsSupported(bitFile.HubId))
            {
                statusLabel.Text = $"This updater does not support {HubTypes.Name(bitFile.HubId)}. Choose another file.";
            }
            else if (hub is null)
            {
                statusLabel.Text = $"Plug in the {HubTypes.Name(bitFile.HubId)}, choose its port, and press Connect.";
            }
            else
            {
                statusLabel.Text = Check()!.Message;
            }
        }

        void browseButton_Click(object? sender, EventArgs e)
        {
            string? initialPath = null;
            try
            {
                if (!string.IsNullOrEmpty(fileNameTextBox.Text))
                {
                    initialPath = Directory.Exists(fileNameTextBox.Text)
                        ? fileNameTextBox.Text
                        : Path.GetDirectoryName(fileNameTextBox.Text);
                }
            }
            catch (ArgumentException)
            {
            }

            using OpenFileDialog dialog = new()
            {
                InitialDirectory = initialPath ?? string.Empty,
                Filter = "All Files (*.*)|*.*|ONIX hub firmware files (*.onix)|*.onix",
                FilterIndex = 2,
                RestoreDirectory = true,
            };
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
            UpdateControls();
            if (string.IsNullOrWhiteSpace(path))
            {
                ShowFile();
                ShowReadiness();
                return;
            }
            try
            {
                var file = new FileInfo(path);
                // NB: Taken before reading, so a change made during the read
                // causes a reload next time
                var stamp = LoadedFile.Of(path);

                Task<IHubBitFile> localTask;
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
            }
            catch (TaskCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Failure to open firmware file", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            ShowFile();
            if (!busy) ShowReadiness();
            UpdateControls();
        }

        void fileNameTextBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                enterAction = true;
                e.SuppressKeyPress = true;
                SelectNextControl((Control)sender!, true, true, true, true);
                _ = LoadBitFile(force: true);
                enterAction = false;
            }
        }

        void fileNameTextBox_Validating(object? sender, CancelEventArgs e)
        {
            if (!enterAction)
            {
                _ = LoadBitFile();
            }
        }

        async void connectButton_Click(object? sender, EventArgs e)
        {
            if (hub is not null)
            {
                Disconnect();
                return;
            }
            if (bitFile is null) return;

            string driver = driverComboBox.Text.Trim();
            if (driver.Length == 0)
            {
                driverComboBox.Text = DefaultDriver;
                driver = DefaultDriver;
            }
            int hostIndex = (int)hostIndexUpDown.Value;
            int port = portComboBox.SelectedIndex;
            busy = true;
            UpdateControls();
            statusLabel.Text = options.PoweredExternally
                ? $"Connecting to the headstage on port {PortName(port)}..."
                : $"Powering the headstage on port {PortName(port)} and connecting...";
            try
            {
                hub = await ConnectAsync(bitFile, driver, hostIndex, port);
                connectedPort = port;
                ShowReadiness();
            }
            catch (Exception ex)
            {
                statusLabel.Text = $"Could not connect to the headstage on port {PortName(port)}.";
                MessageBox.Show(ex.Message, "Could not connect", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            busy = false;
            ShowHeadstage();
            UpdateControls();
        }

        async Task<IHubConnection> ConnectAsync(IHubBitFile file, string driver, int hostIndex, int port)
        {
#if DEBUG
            if (options.VirtualHub)
            {
                return await VirtualHub.ConnectAsync(file);
            }
#endif
            return await OnixHub.CreateFromHubInfoAsync(driver, hostIndex, port, file.HubId,
                options.PoweredExternally);
        }

        /// <summary>
        /// Powers the headstage down and releases the controller, after asking
        /// if the last write did not finish.
        /// </summary>
        /// <returns>Whether the headstage was disconnected.</returns>
        bool Disconnect()
        {
            if (hub is null) return true;
            if (flashIncomplete && !hub.PoweredExternally && !ConfirmPowerDown(hub)) return false;

            bool external = hub.PoweredExternally;
            hub.Dispose();
            hub = null;
            flashIncomplete = false;
            lastLinkTest = null;
            ShowHeadstage();
            statusLabel.Text = external
                ? "Disconnected. The headstage is still on its own supply."
                : "Disconnected. The headstage is powered down.";
            UpdateControls();
            return true;
        }

        bool ConfirmPowerDown(IHubConnection hub)
        {
            string consequence = hub.HasBackupImage
                ? "Disconnecting powers the headstage down. It has a backup image, so it should start from that " +
                  "next time, and the update can then be done again."
                : "Disconnecting powers the headstage down, and it may not start again. " +
                  "If it does not, it needs to be returned for repair.";
            var answer = MessageBox.Show("The last firmware write did not finish, so the headstage's flash " +
                $"holds an incomplete image. {consequence}\n\n" +
                "Power down the headstage anyway?",
                "Firmware write incomplete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            return answer == DialogResult.Yes;
        }

        async void updateButton_Click(object? sender, EventArgs e)
        {
            // NB: Reload, so that what is written is the file as it is now,
            // even if it changed on disk since it was selected
            await LoadBitFile(force: true);
            if (hub is null || bitFile is null || Check()?.CanWrite != true) return;

            var file = bitFile;
            busy = true;
            isUpdating = true;
            UpdateControls();
            try
            {
                await UpdateAsync(hub, file);
            }
            finally
            {
                busy = false;
                isUpdating = false;
                ShowHeadstage();
                UpdateControls();
            }
        }

        /// <summary>
        /// Writes the firmware, restarts the headstage and checks that it
        /// started the new firmware.
        /// </summary>
        async Task UpdateAsync(IHubConnection hub, IHubBitFile file)
        {
            string version = HubTypes.FormatVersion(file.FwVer);
            int words = file.Data.Length / 4;
            // NB: The last 10% is restarting the headstage
            int maxValue = (int)(words / 0.9);
            progressBar.Maximum = maxValue;
            Progress<int> progress = new(value =>
            {
                progressBar.Value = Math.Min(value, maxValue);
                statusLabel.Text = value == 0
                    ? "Erasing the headstage's flash..."
                    : $"Writing firmware {version}: {100L * value / words}%";
            });

            // NB: After a failure, keep the headstage powered, so the write can
            // be retried while the headstage runs its current image
            if (!await WriteFirmwareAsync(hub, file, progress)) return;

            if (hub.PoweredExternally)
            {
                // NB: The port cannot power-cycle a headstage with its own
                // supply, so the new firmware cannot be checked here
                progressBar.Value = maxValue;
                statusLabel.Text = "Firmware written. Disconnect, power-cycle the headstage's supply, then connect " +
                    "again to check its firmware version.";
                MessageBox.Show($"Firmware {version} was written. The headstage is powered externally, so the " +
                    "updater cannot restart it to check the new firmware.\n\n" +
                    "Disconnect, power-cycle the headstage's supply to start the new firmware, then connect again " +
                    "to check its version.",
                    "Firmware written", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            statusLabel.Text = "Firmware written. Restarting the headstage to check that it starts the new firmware...";
            try
            {
                await hub.RestartHeadstage();
                progressBar.Value = maxValue;
                if (hub.HubId != file.HubId || hub.HwRevision != file.HwRevision)
                {
                    // NB: This should never happen: the headstage reported a
                    // different identity before the write
                    throw new IOException($"After restarting, the headstage reports {HubTypes.Name(hub.HubId)} " +
                        $"hardware revision {HubTypes.FormatVersion(hub.HwRevision)}, not {HubTypes.Name(file.HubId)} " +
                        $"revision {HubTypes.FormatVersion(file.HwRevision)}.");
                }
            }
            catch (Exception ex)
            {
                // NB: The write itself succeeded, so powering down is safe
                this.hub = null;
                hub.Dispose();
                statusLabel.Text = "Firmware written, but the headstage could not be checked after restarting it. " +
                    "Connect again to check its firmware version.";
                MessageBox.Show($"The firmware was written, but checking the headstage after restarting it failed: " +
                    $"{ex.Message}\n\nThe headstage is powered down. Connect again to check its firmware version.",
                    "Restart failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (hub.SafeFirmware)
            {
                statusLabel.Text = "After restarting, the headstage started its backup image, so the update failed.";
                MessageBox.Show("The firmware was written, but after restarting, the headstage started its backup " +
                    "image instead of the new firmware.\n\nWrite the firmware again, or contact support if this " +
                    "keeps happening.", "Update failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else if (hub.FwVersion != file.FwVer)
            {
                statusLabel.Text = $"After restarting, the headstage reports firmware {HubTypes.FormatVersion(hub.FwVersion)}, " +
                    $"not {version}, so the update failed.";
                MessageBox.Show($"The firmware was written, but after restarting, the headstage reports firmware " +
                    $"{HubTypes.FormatVersion(hub.FwVersion)}, not {version}.\n\nWrite the firmware again, or contact " +
                    "support if this keeps happening.", "Update failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                statusLabel.Text = $"Update complete. The headstage is running firmware {version}. " +
                    "You can now disconnect it or close the updater.";
                string linkTest = lastLinkTest is LinkTestResult test
                    ? $"\n\nBefore the write, the link passed a {test.Duration.TotalSeconds:0} s test of " +
                      $"{test.Operations:N0} register operations."
                    : "";
                MessageBox.Show("The firmware was written, and after restarting, the headstage is running " +
                    $"firmware {version} from its main image.{linkTest}", "Update complete",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// Erases and writes the flash, offering to retry after each failure.
        /// </summary>
        /// <returns>Whether a write succeeded.</returns>
        async Task<bool> WriteFirmwareAsync(IHubConnection hub, IHubBitFile file, IProgress<int> progress)
        {
            const string WriteFailed = "Writing the firmware failed. The headstage is still powered: " +
                "press Update firmware to write it again.";
            while (true)
            {
                progressBar.Value = 0;
                if (await TestLinkAsync(hub) is not LinkTestResult linkTest)
                {
                    return false;
                }
                lastLinkTest = linkTest;

                statusLabel.Text = "Waiting for the headstage's programmer to be ready...";
                try
                {
                    // NB: Created and disposed on the UI thread, which the
                    // await returns to
                    using (new SleepBlock())
                    {
                        await hub.UpdateFirmware(file, progress);
                    }
                    flashIncomplete = false;
                    return true;
                }
                catch (Exception ex)
                {
                    flashIncomplete = true;
                    UpdateWriteWarning();
                    switch (AskToRetry(hub, ex))
                    {
                        case RetryChoice.Retry:
                            break;
                        case RetryChoice.RestartIntoBackup:
                            if (!await RestartIntoBackupAsync(hub))
                            {
                                statusLabel.Text = WriteFailed;
                                return false;
                            }
                            break;
                        default:
                            statusLabel.Text = WriteFailed;
                            return false;
                    }
                }
            }
        }

        /// <summary>
        /// Tests the link before a write, and explains a failure.
        /// </summary>
        /// <returns>The result, or null if the link failed.</returns>
        async Task<LinkTestResult?> TestLinkAsync(IHubConnection hub)
        {
            const string Testing = "Testing the link to the headstage";
            statusLabel.Text = $"{Testing}...";
            // NB: Progress posts reports to the UI thread, so one can arrive
            // after the test ends. Ignore those.
            bool testing = true;
            var remaining = new Progress<TimeSpan>(left =>
            {
                if (testing)
                {
                    statusLabel.Text = $"{Testing}: {Math.Ceiling(left.TotalSeconds):0} s left...";
                }
            });
            try
            {
                return await hub.TestLink(remaining);
            }
            catch (LinkTestException ex)
            {
                string flash = flashIncomplete
                    ? "The headstage's flash still holds the incomplete image from the last write."
                    : "The headstage's firmware is unchanged.";
                statusLabel.Text = "The link test failed, so nothing was written. Check the tether, then press " +
                    "Update firmware to try again.";
                MessageBox.Show($"{ex.Message}\n\nNothing was written. {flash} " +
                    "Check the tether and its connections, then press Update firmware to try again.",
                    "Link test failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            finally
            {
                testing = false;
            }
        }

        enum RetryChoice
        {
            Stop,
            Retry,
            RestartIntoBackup,
        }

        RetryChoice AskToRetry(IHubConnection hub, Exception error)
        {
            bool linkUp;
            try
            {
                linkUp = hub.CheckLinkState();
                // NB: Updates the headstage fields, so they show whether it
                // restarted, for example into its backup firmware
                if (linkUp) hub.ReadInfo();
            }
            catch (Exception)
            {
                linkUp = false;
            }
            ShowHeadstage();

            // NB: Power-cycling is safe only on a hub that starts from its
            // backup image when the main image is incomplete
            bool canRestart = hub.HasBackupImage && !hub.PoweredExternally;

            string text;
            if (linkUp)
            {
                text = (hub.SafeFirmware ? "The headstage restarted into its backup firmware. " : "") +
                    "The headstage is still powered and connected, and keeps running its current firmware " +
                    "until it is powered down, so the firmware can be written again.";
            }
            else
            {
                text = "The link to the headstage is down, so the firmware cannot be written now. " +
                    "The headstage is still powered. Check the tether and its connections.";
            }
            text += canRestart
                ? "\n\nThis headstage has a backup image. If writing again fails, for example because the " +
                  "programmer stays busy, restart it: it starts from its backup image, with a fresh programmer, " +
                  "and the firmware is then written again."
                : "\n\nDo not disconnect or close the updater until a write succeeds: the headstage may not start " +
                  "again once it is powered down.";

            var retry = new TaskDialogButton("Erase and write again");
            var restart = new TaskDialogButton("Restart into backup firmware and write again");
            var page = new TaskDialogPage
            {
                Caption = "Update failed",
                Heading = "Writing the firmware failed",
                Text = $"{error.Message}\n\n{text}",
                Icon = TaskDialogIcon.Error,
                AllowCancel = true,
            };
            if (linkUp) page.Buttons.Add(retry);
            if (canRestart) page.Buttons.Add(restart);
            page.Buttons.Add(TaskDialogButton.Cancel);
            // NB: Writing again keeps the current image running, so prefer it,
            // unless the programmer is stuck, which writing again cannot fix
            bool stuck = error is ProgrammerBusyException;
            page.DefaultButton = canRestart && (stuck || !linkUp) ? restart
                : linkUp ? retry
                : TaskDialogButton.Cancel;

            var answer = TaskDialog.ShowDialog(this, page);
            if (answer == retry) return RetryChoice.Retry;
            if (answer == restart) return RetryChoice.RestartIntoBackup;
            return RetryChoice.Stop;
        }

        /// <summary>
        /// Power-cycles a headstage that has a backup image, so that it starts
        /// from it with a fresh programmer.
        /// </summary>
        /// <returns>Whether the headstage came back.</returns>
        async Task<bool> RestartIntoBackupAsync(IHubConnection hub)
        {
            statusLabel.Text = "Restarting the headstage...";
            try
            {
                await hub.RestartHeadstage();
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Restarting the headstage failed.";
                MessageBox.Show($"Restarting the headstage failed: {ex.Message}\n\n" +
                    "Check the tether and its connections, then press Update firmware to try again.",
                    "Restart failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                ShowHeadstage();
            }
            statusLabel.Text = hub.SafeFirmware
                ? "The headstage restarted into its backup firmware."
                : "The headstage restarted into its main firmware.";
            return true;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // NB: Closing powers the headstage down, which must not happen
            // while connecting or writing
            if (busy || !Disconnect())
            {
                e.Cancel = true;
            }
            base.OnFormClosing(e);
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
                loadSemaphore.Dispose();
                hub?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
