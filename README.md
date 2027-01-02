# DIYLevelFastInit

[中文说明](README_CN.md) · [Developer guide](docs/development.md) · [Release history](docs/releases/)

FastInit 1.11.4 requires *Overcooked! 2*, BepInEx 5 and [OC2DIYLevel](https://github.com/gua248/Overcooked2-LevelEditor) **0.12.0 or later**. The integration targets the 0.12.0 API. Use a matching older release for earlier DIYLevel versions.

## Loading and compatibility

- Install only `DIYLevelFastInit.dll`. Conversion normally runs in a separate 64-bit process. Windows uses the installed .NET Framework. Native Linux and macOS use the game’s Mono through bundled x86_64 launchers. The Mac launcher has been cross-compiled and inspected, but has not been run on macOS. Apple silicon requires Rosetta for this path.
- If the converter cannot start or exits before reporting all results, background threads in the game handle only the unreported files, with a scheduling budget of up to 800 MiB. FastInit waits for the converter to exit before retrying. Cancelling stops the batch.
- Profile loading can continue while FastInit prepares DIY sets. The corner indicator shows progress. DIYLevel owns metadata, catalog generation, version checks and save selection.
- Additional shared bundles load asynchronously, with optional WLoader integration and duplicate detection.
- FastInit converts eligible LZMA bundles to independent LZ4HC blocks in place. **Back up original files first.** Successful verification and replacement discard the originals. Removing the plugin leaves converted files in place. Existing raw and LZ4 variants keep their format.
- Failed sets and identifiable dependents are excluded from the catalog. Shared bundles can fall back to the original file. The core `common` bundle is required for all DIY play.
- A five-second directory poll schedules a refresh at the frontend outside active sessions and selection checks. DIY entry is unavailable during preparation.
- Optional LevelBrowser direct launches build the selected kitchen configuration. The native world map keeps full-set configuration. Map runtimes manage their own special assets.
- Cross-set CAB dependencies load with the selected set. Gameplay fixes cover client washing counts above 15 plates and the destruction of large dirty plate stacks.

## Installation and recovery

Close the game. Back up the previous DLL outside `BepInEx/plugins/`. Install one copy at `BepInEx/plugins/DIYLevelFastInit.dll`. To roll back, close the game and restore the compatible backup.

For missing sets, select **Open log folder** in the FastInit warning and search `BepInEx/LogOutput.log` for `Excluded`. Repair the named files and wait for a refresh or restart. See [diagnostics](docs/diagnostics.md).

## Configuration

The `Loading` section of `BepInEx/config/oc2.diylevel.fastinit.cfg` supports these options.

| Option | Default | Purpose |
| --- | --- | --- |
| `AutoConversionMemoryBudget` | true | Resample 90% of available memory in the child process. Existing custom budgets default to fixed mode on first upgrade. |
| `ConversionMemoryBudgetMiB` | 800 | Fixed budget in MiB when automatic mode is off, from 16 to 16384 |
| `OptimizeSharedCommonBundlesOnStartup` | true | Convert additional shared bundles, excluding the core `common` |
| `TakeOverWLoaderSharedBundles` | true | Schedule compatible WLoader shared bundles |
