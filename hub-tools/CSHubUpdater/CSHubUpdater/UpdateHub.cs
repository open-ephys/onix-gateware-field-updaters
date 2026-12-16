using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CSHubUpdater
{
    public partial class UpdateHub : Form
    {
         IHubConnection hub;
        readonly IHubBitFile bitfile;
        bool isUpdating = false;
        // NB: Set when a write fails and cleared when one succeeds. Until then
        // the flash holds an incomplete image, which the headstage may not
        // start from once it is powered down.
        bool flashIncomplete = false;
        // NB: The link test before the write that succeeded, if one did
        LinkTestResult? lastLinkTest;
        int portIndex;

        readonly UpdaterOptions options;

        internal UpdateHub(IHubBitFile file, int portIndex, UpdaterOptions? options = null)
        {
            InitializeComponent();
            bitfile = file;

            fHubNameTextBox.Text = file.HubId.ToString();
            fFwVerTextBox.Text = file.FwVer.ToString();
            fHwRevTextBox.Text = file.HwRevision.ToString();
            this.portIndex = portIndex;
            this.options = options ?? new();
            Text += this.options.TitleSuffix;
        }

        void SetUpdating(bool updating)
        {
            isUpdating = updating;
            cancelButton.Enabled = !updating;
            programButton.Enabled = !updating;
            UseWaitCursor = updating;
            UpdateWriteWarning();
        }

        void UpdateWriteWarning()
        {
            if (isUpdating)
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
            writeWarningLabel.Visible = isUpdating || flashIncomplete;
        }

        private async void programButton_Click(object sender, EventArgs e)
        {
            SetUpdating(true);
            // NB: Last 10% will be resetting the headstage
            int maxValue = (int)((bitfile.Data.Length / 4) / 0.9);
            progressUpdate.Maximum = maxValue;
            int words = bitfile.Data.Length / 4;
            Progress<int> progress = new(value =>
            {
                progressUpdate.Value = value;
                statusLabel.Text = value == 0
                    ? "Erasing the headstage's flash..."
                    : $"Writing firmware version {bitfile.FwVer}: {100L * value / words}%";
            });

            if (!await WriteFirmwareAsync(progress))
            {
                // NB: Keep the dialog open and the headstage powered, so the
                // write can be retried while the headstage runs its current
                // image
                SetUpdating(false);
                programButton.Text = "Retry";
                return;
            }

            if (hub.PoweredExternally)
            {
                // NB: The port cannot power-cycle a headstage with its own
                // supply, so the new firmware cannot be checked here
                SetUpdating(false);
                progressUpdate.Value = maxValue;
                statusLabel.Text = "Firmware written. Power-cycle the headstage's supply to start the new firmware.";
                MessageBox.Show("The firmware was written. The headstage is powered externally, so the updater " +
                    "cannot restart it to check the new firmware.\n\n" +
                    "Power-cycle the headstage's supply to start the new firmware, then open the update dialog " +
                    "again to check its version.",
                    "Firmware written", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            statusLabel.Text = "Firmware written. Restarting the headstage to check that it starts the new firmware...";
            try
            {
                await hub.RestartHeadstage();
                progressUpdate.Value = maxValue;
                if (hub.HubId != bitfile.HubId || hub.HwRevision != bitfile.HwRevision)
                {
                    // NB: This should never happen, it it happens, something VERY wrong has happened
                    throw new IOException($"Programmed IDs do not match. Reported hub id: {hub.HubId} hw rev: {hub.HwRevision}. " +
                        $"Expected hub id {bitfile.HubId} hw rev: {bitfile.HwRevision}");
                }
            }
            catch (Exception ex)
            {
                // NB: The write itself succeeded, so powering down is safe
                SetUpdating(false);
                statusLabel.Text = "Firmware written, but the headstage could not be checked after restarting it.";
                MessageBox.Show($"The firmware was written, but checking the headstage after restarting it failed: {ex.Message}\n\n" +
                    "Open the update dialog again to check the headstage's firmware version.",
                    "Restart failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }
            SetUpdating(false);
            if (hub.SafeFirmware)
            {
                statusLabel.Text = "The headstage started its backup firmware, so the update failed.";
                MessageBox.Show("Hub booted into backup firmware. This implies a failed update. " +
                    "Please try again or contact support", "Update failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else if (hub.FwVersion != bitfile.FwVer)
            {
                statusLabel.Text = $"The headstage reports firmware version {hub.FwVersion}, not {bitfile.FwVer}, so the update failed.";
                MessageBox.Show("Incorrect firmware version detected in hub. This implies a failed update. " +
                    "Please try again or contact support", "Update failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                statusLabel.Text = $"Update complete. The headstage is running firmware version {hub.FwVersion}.";
                string linkTest = lastLinkTest is LinkTestResult test
                    ? $"\n\nBefore the write, the link passed a {test.Duration.TotalSeconds:0} s test of " +
                      $"{test.Operations:N0} register operations."
                    : "";
                MessageBox.Show("The firmware was written, and after restarting, the headstage is running " +
                    $"firmware version {hub.FwVersion} in normal mode.{linkTest}", "Update complete",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
        }

        /// <summary>
        /// Erases and writes the flash, offering to retry after each failure.
        /// </summary>
        /// <returns>Whether a write succeeded.</returns>
        async Task<bool> WriteFirmwareAsync(IProgress<int> progress)
        {
            const string WriteFailed = "Writing the firmware failed. The headstage is still powered: press Retry to write it again.";
            while (true)
            {
                progressUpdate.Value = 0;
                if (await TestLinkAsync() is not LinkTestResult linkTest)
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
                        await hub.UpdateFirmware(bitfile, progress);
                    }
                    flashIncomplete = false;
                    programButton.Text = "Program";
                    return true;
                }
                catch (Exception ex)
                {
                    flashIncomplete = true;
                    switch (AskToRetry(ex))
                    {
                        case RetryChoice.Retry:
                            break;
                        case RetryChoice.RestartIntoBackup:
                            if (!await RestartIntoBackupAsync())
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
        async Task<LinkTestResult?> TestLinkAsync()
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
                statusLabel.Text = "The link test failed, so nothing was written. Check the tether, then press Retry.";
                MessageBox.Show($"{ex.Message}\n\nNothing was written. {flash} " +
                    "Check the tether and its connections, then press Retry.",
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

        RetryChoice AskToRetry(Exception error)
        {
            bool linkUp;
            try
            {
                linkUp = hub.CheckLinkState();
                // NB: Updates the device fields, so they show whether the
                // headstage restarted, for example into its backup firmware
                if (linkUp) hub.ReadInfo();
            }
            catch (Exception)
            {
                linkUp = false;
            }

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
                : "\n\nDo not close this window until a write succeeds: the headstage may not start again " +
                  "once it is powered down.";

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
        async Task<bool> RestartIntoBackupAsync()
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
                    "Check the tether and its connections, then press Retry.",
                    "Restart failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            statusLabel.Text = hub.SafeFirmware
                ? "The headstage restarted into its backup firmware."
                : "The headstage restarted into its main firmware.";
            return true;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // NB: The control box is hidden, but Alt+F4 and similar still try
            // to close the dialog
            if (isUpdating)
            {
                e.Cancel = true;
            }
            else if (flashIncomplete)
            {
                string consequence = hub.HasBackupImage
                    ? "Closing powers the headstage down. It has a backup image, so it should start from that " +
                      "next time, and the update can then be done again."
                    : "Closing powers the headstage down, and it may not start again. " +
                      "If it does not, it needs to be returned for repair.";
                var answer = MessageBox.Show("The last firmware write did not finish, so the headstage's flash " +
                    $"holds an incomplete image. {consequence}\n\n" +
                    "Power down the headstage and close anyway?",
                    "Firmware write incomplete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                e.Cancel = answer != DialogResult.Yes;
            }
            base.OnFormClosing(e);
        }

        private void cancelButton_Click(object sender, EventArgs e)
        {
            Close();
        }

        private async void UpdateHub_Load(object sender, EventArgs e)
        {
            UseWaitCursor = true;
            try
            {
                hub = await OnixHub.CreateFromHubInfoAsync("riffa", 0, portIndex, bitfile.HubId, options.PoweredExternally);
                //hub = await VirtualHubTest.CreateFromHubInfoAsync("riffa", 0, portIndex, bitfile.HubId);
                if (hub.HwRevision != bitfile.HwRevision)
                {
                    throw new UpdateRefusedException($"Hardware revision mismatch. File expected {bitfile.HwRevision} Hardware reported {hub.HwRevision}");
                }
                // NB: A headstage running its backup image needs its main
                // image rewritten, whatever version that image reports
                if (!options.AllowAnyFirmwareVersion && !hub.SafeFirmware && bitfile.FwVer <= hub.FwVersion)
                {
                    throw new UpdateRefusedException($"The headstage already has firmware version {hub.FwVersion}. " +
                        $"This file has version {bitfile.FwVer}, which is not newer, so it will not be written.");
                }

                hHubNameTextBox.DataBindings.Add("Text", hub, nameof(IHubConnection.HubId));
                hHwRevTextBox.DataBindings.Add("Text", hub, nameof(IHubConnection.HwRevision));
                hFwVerTextBox.DataBindings.Add("Text", hub, nameof(IHubConnection.FwVersion));
                hSafeFwVer.DataBindings.Add("Text", hub, nameof(IHubConnection.SafeFwVersion));
                Binding modeBinding = new("Text", hub, nameof(IHubConnection.SafeFirmware));
                modeBinding.Format += (sender, e) =>
                {
                    if (e.DesiredType != typeof(string)) return;
                    e.Value = ((bool)e.Value) ? "Backup" : "Normal";
                };
                hMode.DataBindings.Add(modeBinding);
                statusLabel.Text = $"Ready to write firmware version {bitfile.FwVer} to the headstage.";
            }
            catch (Exception ex)
            {
                // NB: Close connection quickly here to avoid potential hs damage
                hub?.Dispose();
                hub = null;
                MessageBox.Show(ex.Message, ex is UpdateRefusedException ? "Update refused" : "Failure to open hardware",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
            programButton.Enabled = true;
            cancelButton.Enabled = true;
            UseWaitCursor = false;
        }
    }

    /// <summary>
    /// The connected headstage is not one this firmware file may be written to.
    /// </summary>
    internal sealed class UpdateRefusedException(string message) : Exception(message)
    {
    }
}
