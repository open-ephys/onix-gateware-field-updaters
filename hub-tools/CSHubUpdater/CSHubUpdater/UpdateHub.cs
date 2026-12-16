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
        int portIndex;

        public UpdateHub(IHubBitFile file, int portIndex)
        {
            InitializeComponent();
            bitfile = file;

            fHubNameTextBox.Text = file.HubId.ToString();
            fFwVerTextBox.Text = file.FwVer.ToString();
            fHwRevTextBox.Text = file.HwRevision.ToString();
            this.portIndex = portIndex;
#if ALLOW_ANY_FIRMWARE_VERSION
            Text += " (any firmware version allowed)";
#endif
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
                writeWarningLabel.Text = "Updating. Do not turn off or unplug the headstage until the update finishes.";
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
                statusLabel.Text = "Writing the firmware failed. The headstage is still powered: press Retry to write it again.";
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
                MessageBox.Show("The firmware was written, and after restarting, the headstage is running " +
                    $"firmware version {hub.FwVersion} in normal mode.", "Update complete",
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
            while (true)
            {
                progressUpdate.Value = 0;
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
                    if (!AskToRetry(ex))
                    {
                        return false;
                    }
                }
            }
        }

        bool AskToRetry(Exception error)
        {
            bool linkUp;
            try
            {
                linkUp = hub.CheckLinkState();
            }
            catch (Exception)
            {
                linkUp = false;
            }

            if (!linkUp)
            {
                MessageBox.Show($"Writing the firmware failed: {error.Message}\n\n" +
                    "The link to the headstage is down, so the firmware cannot be written now. " +
                    "The headstage is still powered. Check the tether and its connections, then press Retry.\n\n" +
                    "Do not close this window until a write succeeds: the headstage may not start again " +
                    "once it is powered down.",
                    "Update failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            var answer = MessageBox.Show($"Writing the firmware failed: {error.Message}\n\n" +
                "The headstage is still powered and connected, and keeps running its current firmware " +
                "until it is powered down, so the firmware can be written again.\n\n" +
                "Do not close this window until a write succeeds: the headstage may not start again " +
                "once it is powered down.\n\n" +
                "Erase and write the firmware again now?",
                "Update failed", MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
            return answer == DialogResult.Retry;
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
                var answer = MessageBox.Show("The last firmware write did not finish, so the headstage's flash " +
                    "holds an incomplete image. Closing powers the headstage down, and it may not start again. " +
                    "If it does not, it needs to be returned for repair.\n\n" +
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
                hub = await OnixHub.CreateFromHubInfoAsync("riffa", 0, portIndex, bitfile.HubId);
                //hub = await VirtualHubTest.CreateFromHubInfoAsync("riffa", 0, portIndex, bitfile.HubId);
                if (hub.HwRevision != bitfile.HwRevision)
                {
                    throw new UpdateRefusedException($"Hardware revision mismatch. File expected {bitfile.HwRevision} Hardware reported {hub.HwRevision}");
                }
#if !ALLOW_ANY_FIRMWARE_VERSION
                // NB: A headstage running its backup image needs its main
                // image rewritten, whatever version that image reports
                if (!hub.SafeFirmware && bitfile.FwVer <= hub.FwVersion)
                {
                    throw new UpdateRefusedException($"The headstage already has firmware version {hub.FwVersion}. " +
                        $"This file has version {bitfile.FwVer}, which is not newer, so it will not be written.");
                }
#endif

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
