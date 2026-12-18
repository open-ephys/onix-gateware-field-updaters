# Hub tools

Tools for updating the firmware of ONIX headstages:

- `OnixHubUpdater`: the hub updater, a Windows app that writes a firmware
  update to a headstage connected to an ONIX controller. It is the only one of
  these tools that is released.
- `bf_prep`: prepares an `.onix` firmware update file from a headstage
  bitfile. Internal to Open Ephys.
- `programmer` (`hub-programmer`): writes an `.onix` file from the command line.
  Internal to Open Ephys.

The comment at the top of `bf_prep.c` and `hub-programmer.c` explains their
usage. Build them with Visual Studio from `bf_prep/bf_prep.sln` and
`programmer/hub-programmer.sln` (Release, x64).

## OnixHubUpdater usage

Download `OnixHubUpdater.exe` from the
[latest release](https://github.com/open-ephys/onix-gateware-field-updaters/releases/latest),
and get the `.onix` file for your headstage from Open Ephys. Each `.onix` file
is for one type of headstage and one hardware revision.

The updater runs on 64-bit Windows without installing anything. It has .NET and
liboni built in, so it is large (about 70 MB) and takes a moment to start the
first time. Everything happens in one window, in three steps:

1. **Choose the firmware file.** The window shows which headstage the file is
   for, and its hardware revision and firmware version.

   <img src="images/hub-updater-file-chosen.png" width="50%" alt="The updater with a firmware file for Headstage Rhs2116 chosen, before connecting">

2. **Connect.** Plug in the headstage, choose its port and press Connect. The
   controller driver (`riffa`) and host index (0) suit a computer with one
   ONIX controller; choose another host index to use a second controller. The
   updater powers the port with the power-up sequence for that type of
   headstage, then shows the connected headstage's details. Disconnect powers
   it down again.

   <img src="images/hub-updater-connected.png" width="50%" alt="The updater connected to a Headstage Rhs2116 on port B, ready to write">

3. **Update firmware.** The button is enabled only if the file may be written
   to the connected headstage, and the status line says why not otherwise.
   The updater tests the link, writes the firmware, then restarts the headstage
   and checks that it runs the new firmware.

   <img src="images/hub-updater-link-test.png" width="32%" alt="Testing the link before the write"> <img src="images/hub-updater-writing.png" width="32%" alt="Writing the firmware"> <img src="images/hub-updater-update-complete.png" width="32%" alt="The update is complete and the headstage runs the new firmware">

The updater refuses a file for a different headstage or hardware revision. It
also refuses a file whose firmware version is not newer than the headstage's,
unless the headstage is running its backup firmware.

Before each write, including a retry, the updater tests the link to the
headstage for 5 s, or 10 s for a headstage without a backup image. The test
repeatedly checks that the link is locked and reads hub registers whose values
are fixed. It stops at the first register error, changed value or loss of lock,
and then nothing is written.

If a write fails, the updater keeps the headstage powered and offers to write
it again. The headstage keeps running its current firmware until it is powered
down, so writing again usually succeeds.

Some headstages (currently Headstage Rhs2116) have a backup image, which they
start from when the main image is incomplete. For these, the updater also
offers to restart the headstage into its backup image and write again. This
clears a programmer that stays busy after an interrupted write, which writing
again cannot.

For a headstage without a backup image, writing firmware carries some risk: if
a write fails and cannot be completed, the headstage may need to be returned for
repair. The window shows a warning when the connected headstage has no backup
image.

> [!WARNING]
> Do not unplug the headstage, end the updater or put the computer to sleep
> during a write. The updater keeps Windows from going to sleep when idle while
> it writes, but it cannot prevent a manual sleep, a shutdown or the updater
> being ended.

### Command-line switches

These are for development, not normal updates. The window title lists the
switches in effect, and an unknown switch stops the updater from starting.

| Switch | Effect |
|--------|--------|
| `--allow-any-version` | Write firmware even if it is not newer than the headstage's. |
| `--external-power` | The headstage has its own supply: the updater keeps the port at 0 V, and does not restart the headstage after a write. |
| `--virtual-hub` | Debug builds only: simulate a headstage, to try the window without hardware. |

## Hub updater development

The hub updater (`OnixHubUpdater`) is a .NET 8 Windows Forms app. It builds for
x64 only.

```
dotnet build OnixHubUpdater/OnixHubUpdater.sln -c Release
dotnet test OnixHubUpdater/OnixHubUpdater.sln -c Release
```

The tests run without hardware: they use a simulated hub and liboni's test
driver. The `bf_prep` round-trip tests need a Release x64 build of `bf_prep`;
they are skipped without one.

The released updater is a single self-contained exe. To build it locally:

```
dotnet publish OnixHubUpdater/OnixHubUpdater/OnixHubUpdater.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist
```

The exe extracts its contents, liboni and its drivers included, to a temporary
folder when it starts, and adds that folder to the DLL search path so that
liboni can load its drivers.

### Making a release

1. Run the CI workflow (Build) manually, from the Actions tab, on the commit to
   release. Its `OnixHubUpdater-signed` artifact (kept for 7 days) is the exe
   built and signed as a release's is, with version 0.0.0-dev.
2. Test that exe on hardware, with each supported headstage.
3. Tag the commit with the version, prefixed with `onix-hub-updater-v`, and push
   the tag, for example `git tag onix-hub-updater-v1.2.3` and
   `git push origin onix-hub-updater-v1.2.3`. The commit must be on `main`.
4. CI builds and tests the updater, sets its version from the tag (it shows in
   the title bar), signs it, and attaches `OnixHubUpdater.exe` to a draft
   release for the tag.
5. Check the draft release and its notes on GitHub, then publish it.
