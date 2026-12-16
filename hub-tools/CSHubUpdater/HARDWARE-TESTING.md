# Hub updater hardware test checklist

The automated tests (`CSHubUpdater.Tests`) check the updater against a
simulated hub and liboni's test driver. They cannot check the power-up
algorithms or the programmer against real headstages. Run this checklist on
hardware before each release, and record the results in the release's pull
request.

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

## For each supported headstage, on each port (A and B)

Supported headstages: Headstage 64 (hub ID 2), Headstage Rhs2116 (hub ID 4).

### Connecting

- [ ] Selecting a firmware file shows its hub ID, hardware revision and
      firmware version.
- [ ] Opening the update dialog powers the headstage, and the dialog shows the
      headstage's hub ID, hardware revision, firmware version, safe firmware
      version and mode.
- [ ] Record the port voltage the power-up algorithm chose, with the shortest
      and the longest supported tether. If you can, also measure the voltage
      at the headstage: the Headstage 64 algorithm aims for 5.0 V to 5.3 V.
- [ ] The chosen port voltage matches the one Bonsai (bonsai-onix1) chooses
      for the same headstage and tether. Both now decide that the link is up
      from the lock bit of LINKSTATE.

### Updating

- [ ] Writing a newer firmware version succeeds, and after the restart the
      dialog reports the new version and normal (not backup) mode.
- [ ] Started with `--allow-any-version`, the title bars say any firmware
      version is allowed, and writing the version that is already installed
      succeeds.
- [ ] Started with an unknown switch, the updater reports it and does not
      start.
- [ ] After power-cycling the headstage, it runs the new firmware (for example,
      check the version with `oni-repl` or acquire data in Bonsai).
- [ ] During a write and the restart after it, the dialog warns not to turn
      off or unplug the headstage, and Alt+F4 does not close it. On Headstage
      64, the warning adds that it has no backup image.
- [ ] Pressing Program first tests the link, counting down the time left: 5 s
      on Headstage Rhs2116, 10 s on Headstage 64. The "Update complete"
      message reports the test's duration and register operations.
- [ ] Disturb the link during the test (touch the RF path with a cable, or
      unplug the tether). The test fails with a message that names the error,
      nothing is erased, and Retry tests again.

### Failed writes

Only on a headstage with a backup image, which it starts from when its flash
holds an incomplete image.

- [ ] Unplug the tether during a write. The updater reports that the link is
      down, and the dialog stays open with a Retry button. Plug the tether
      back in and press Retry: the write succeeds.
- [ ] After a failed write, the dialog warns that the last write did not
      finish. Cancel warns that the headstage may not start again, and
      choosing No keeps the dialog open and the headstage powered.
- [ ] Disturb a write until retries report that the programmer stayed busy
      (for example, by touching the RF path with a cable). The failure dialog
      offers "Restart into backup firmware and write again" as the default.
      Choosing it restarts the headstage, Mode shows Backup, and the write
      succeeds. (Headstage Rhs2116 only: it is the only hub type marked as
      having a backup image.)

### Refusing

- [ ] A file with the version that is already installed, or an older one, is
      refused before anything is written.
- [ ] A file for a different headstage is refused before anything is written.
- [ ] A file for a different hardware revision is refused before anything is
      written.
- [ ] A corrupted file (for example, one byte changed) is refused when it is
      selected.
- [ ] With no headstage connected, opening the update dialog reports that the
      hub could not be opened, and the port is powered down afterwards.
- [ ] With the ONIX controller open in another program (Bonsai or `oni-repl`),
      opening the update dialog reports that the hardware is in use, and the
      updater keeps working once the other program closes it.
