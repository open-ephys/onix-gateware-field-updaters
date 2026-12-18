# ONIX gateware field updaters

Tools for updating the firmware of ONIX hardware.

- [hub-tools](hub-tools/README.md): tools for ONIX headstages. The hub updater
  (`OnixHubUpdater`), which writes a firmware update to a headstage, is
  available from the
  [releases page](https://github.com/open-ephys/onix-gateware-field-updaters/releases).
- `pcie-host-flash-tools`: command-line tools for the ONIX PCIe host board,
  which read and change its mode and write its flash image. They are not
  released.
- `liboni`: a submodule with [liboni](https://github.com/open-ephys/liboni) and
  its drivers, which the tools use to talk to the hardware.

To build the tools, clone with the submodule:

```
git clone --recurse-submodules https://github.com/open-ephys/onix-gateware-field-updaters.git
```

## License

[MIT](LICENSE). The liboni submodule has its own licenses.
