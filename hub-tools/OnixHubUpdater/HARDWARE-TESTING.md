# Hub updater hardware test checklist

The automated tests (`OnixHubUpdater.Tests`) check the updater against a
simulated hub and liboni's test driver. They cannot check the power-up
algorithms or the programmer against real headstages. Run this checklist on
hardware before each release, using the exes from CI's `hub-tools-x64`
artifact for the commit to release (built as a release is, but with version
0.0.0-dev), and
record the results in the release's pull request.

> [!WARNING]
> Do not interrupt a firmware write, by unplugging the headstage, killing the
> updater or any other means, on a headstage without a fallback image. Recovering
> it needs JTAG access to the FPGA.

## Record

- Updater version and commit
- clroni version
- ONIX controller firmware version
- Headstages tested: type, hardware revision, serial number
- Tethers used: type and length

## Portable build

Once, on a Windows PC that has never had .NET or Visual Studio installed:

- [ ] `OnixHubUpdater.exe` starts, and its title bar shows the version.
- [ ] Connecting to a headstage works, which shows that liboni and the riffa
      driver load from inside the exe.
- [ ] `bf_prep.exe` runs and prepares a firmware file that the updater
      accepts.

## For each supported headstage, on each port (A and B)

Supported headstages: Headstage 64 (hub ID 2), Headstage Rhs2116 (hub ID 4).

### Window

- [ ] Before a file is chosen, Connect and Update firmware are disabled, and
      the status line says to choose a file.
- [ ] The controller driver is riffa and the host index is 0 when the updater
      starts.
- [ ] The window can be resized and maximized. The file name box and the
      status lines widen with it, and it cannot be made smaller than its
      contents.
- [ ] At 100%, 150% and 200% display scaling, no text is cut off.

### Connecting

- [ ] Selecting a firmware file shows the headstage it is for by name, and its
      hardware revision and firmware version as major.minor (for example,
      3.0 and 0.5, not 768 and 5).
- [ ] Pressing Connect powers the headstage, shows the wait cursor until it is
      connected, and then shows the headstage's name and port, hardware
      revision, firmware version, backup firmware version, running image and
      port voltage. The wait cursor clears without moving the mouse.
- [ ] Record the port voltage the power-up algorithm chose, with the shortest
      and the longest supported tether. If you can, also measure the voltage
      at the headstage: the Headstage 64 algorithm aims for 5.0 V to 5.3 V.
- [ ] The chosen port voltage matches the one Bonsai (bonsai-onix1) chooses
      for the same headstage and tether. Both now decide that the link is up
      from the lock bit of LINKSTATE.
- [ ] While connected, the port cannot be changed. Disconnect powers the
      headstage down, clears its details, and enables the port again.
- [ ] Closing the updater while connected powers the headstage down.

### Updating

- [ ] Writing a newer firmware version succeeds, and after the restart the
      window reports the new version and the main image running. The window
      stays open and connected, and Update firmware is disabled because the
      headstage already has that version.
- [ ] Started with `--allow-any-version`, the title bar says any firmware
      version is allowed, and writing the version that is already installed
      succeeds.
- [ ] Started with an unknown switch, the updater reports it and does not
      start.
- [ ] On a computer with two ONIX controllers, host index 1 uses the second.
      The driver and host index cannot be changed while connected.
- [ ] After power-cycling the headstage, it runs the new firmware (for example,
      check the version with `oni-repl` or acquire data in Bonsai).
- [ ] During a write and the restart after it, the window warns not to turn
      off or unplug the headstage, every control is disabled, and closing the
      window (including Alt+F4) does nothing. On Headstage 64, the warning
      adds that it has no backup image.
- [ ] Pressing Update firmware first tests the link, counting down the time
      left: 5 s on Headstage Rhs2116, 10 s on Headstage 64. The "Update
      complete" message reports the test's duration and register operations.
- [ ] Disturb the link during the test (touch the RF path with a cable, or
      unplug the tether). The test fails with a message that names the error,
      nothing is erased, and pressing Update firmware tests again.
- [ ] A write takes no longer than with the previous version of the updater.
      Record the time from pressing Update firmware to "Update complete".

### Failed writes

Only on a headstage with a backup image, which it starts from when its flash
holds an incomplete image.

- [ ] Unplug the tether during a write. The updater reports that the link is
      down and keeps the headstage connected. Plug the tether back in and
      press Update firmware: the write succeeds.
- [ ] After a failed write, the window warns that the last write did not
      finish. Disconnect or closing the window warns that the headstage may
      not start again, and choosing No keeps it connected and powered.
- [ ] Disturb a write until retries report that the programmer stayed busy
      (for example, by touching the RF path with a cable). The failure dialog
      offers "Restart into backup firmware and write again" as the default.
      Choosing it restarts the headstage, Running shows Backup image, and the
      write succeeds. (Headstage Rhs2116 only: it is the only hub type marked
      as having a backup image.)

### Refusing

Each of these leaves Update firmware disabled, with the reason in the status
line, before anything is written.

- [ ] A file with the version that is already installed, or an older one.
- [ ] A file for a different hardware revision, including a later one.
- [ ] A file for a different headstage, chosen after connecting.
- [ ] Connecting with a file for a different headstage reports which headstage
      is connected, and the port is powered down afterwards.
- [ ] A corrupted file (for example, one byte changed) is refused when it is
      selected.
- [ ] With no headstage connected, Connect reports that the hub could not be
      opened, and the port is powered down afterwards.
- [ ] With the ONIX controller open in another program (Bonsai or `oni-repl`),
      Connect reports that the hardware is in use, and the updater keeps
      working once the other program closes it.
