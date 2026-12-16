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
      and the longest supported tether.

### Updating

- [ ] Writing a newer firmware version succeeds, and after the restart the
      dialog reports the new version and normal (not backup) mode.
- [ ] Writing the version that is already installed succeeds.
- [ ] After power-cycling the headstage, it runs the new firmware (for example,
      check the version with `oni-repl` or acquire data in Bonsai).

### Refusing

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
