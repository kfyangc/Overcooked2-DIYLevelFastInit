# DIYLevelFastInit

Startup, memory, and stability optimization patch for [OC2DIYLevel](https://github.com/gua248/Overcooked2-LevelEditor) in *Overcooked! 2*.

[中文说明](README_CN.md) · [Release Notes](docs/releases/) · [Developer Docs](docs/development.md)

## Requirements

- *Overcooked! 2* with **BepInEx 5**
- **OC2DIYLevel** `0.10.0`, `0.11.0`, or `0.11.1` (one DLL supports all three)
- Optional integrations supported automatically when installed: `OC2DIYLevelRuntimeWLoader` (Web-exported levels), `OC2StageThumbnailPreview` (cover previews), Qichi runtime (`info_qichi` / `qichi_assets`), and `DIYLevelSorting`

## Features

- **Fast startup & unified catalog index**: Maintains a lightweight level catalog cached in a single `BepInEx/cache/DIYLevelFastInit/catalog.index` file. New sets are scanned in the background and appear in *More Levels* in directory order as soon as ready, without freezing the main menu.
- **In-place LZ4HC bundle optimization**: Detects LZMA-compressed UnityFS bundles in custom level sets (`info*`, `s_*`, `custom_recipes`, etc.) and shared dependency packs (DIYLevel `common0*` and taken-over WLoader `commonW*`, excluding `common`), verifies content equivalence, and replaces them in place with 128 KiB independent-block LZ4HC bundles. Fast raw/LZ4/LZ4HC files are skipped and recorded in `catalog.index`.
- **On-demand loading & memory cleanup**: Loads info bundles, transitive cross-set dependencies, and player-count configurations only for the selected level (for single-player, host, and remote clients), then releases unused info bundles and scene runtime objects after leaving a level to reduce 32-bit memory usage.
- **Fast cover previews**: Reads level cover textures directly from independent LZ4/raw `info*` bundles on demand with a 24 MiB / 64-entry in-memory LRU cache (falling back to native async loading when needed), without writing persistent `.thumb` disk caches or prewarming on startup.
- **Automatic hot reload**: Watches level directories every 5 seconds in the background and applies added, removed, or updated sets safely in the frontend while deferring changes during gameplay, transitions, or save selection.
- **Multiplayer, save-dialog & gameplay fixes**: Hardens DIY save selection and host/client entry handshakes; fixes clients stopping dishwashing early when a sink holds more than 15 dirty plates (host-only update required) and prevents recursive destruction limits on large dirty-plate stacks.
- **Built-in resource failure handling & conflict checks**: Integrates `ResourceReadFailureBlocker` (by Github@CH3NGY2) to stop broken level entries cleanly with a localized native error dialog instead of hanging on an empty save screen, and warns on duplicate `common*` packs or conflicting legacy/standalone DLLs.
- **Full 12-language UI localization**: All dialogs, frontend menu labels, and corner progress indicators follow the game's language across all 12 supported languages (`en`, `zh-CN`, `zh-TW`, `ja`, `ko`, `fr`, `it`, `de`, `es`, `ru`, `pl`, `pt-BR`).

## Installation, Upgrade & Rollback

### Install or upgrade

1. Close *Overcooked! 2*.
2. Back up any existing `BepInEx/plugins/DIYLevelFastInit.dll` **outside** `BepInEx/plugins/`.
3. Copy the new `DIYLevelFastInit.dll` into `BepInEx/plugins/` and launch the game.

### Remove conflicting plugins

- **Legacy FastInit (`yang.oc2.diylevel.fastinit`)**: Do not keep old 1.3-era FastInit DLLs alongside this plugin. If detected, FastInit stays inactive and shows a native dialog with the old DLL path—exit the game, remove the old DLL, and restart.
- **Standalone `ResourceReadFailureBlocker`**: Already integrated into FastInit. Remove any standalone DLL (such as `OC2DIYLevel-ResourceReadFailureBlocker-选档空白修复.dll`) from `BepInEx/plugins/`. If left installed, FastInit disables its built-in failure handler for that session and prompts you to uninstall the standalone DLL.
- **Duplicate `common*` packs**: If duplicate `common*` / `commonW*` bundles are detected across directories, FastInit displays a native warning listing their paths so redundant files can be cleaned up.

### Rollback

Close the game and restore your backed-up DLL (or delete `DIYLevelFastInit.dll`). Converted LZ4HC bundles remain fully compatible with vanilla OC2DIYLevel. You may safely delete `BepInEx/cache/DIYLevelFastInit/` while the game is closed to force a clean catalog rebuild.

## Configuration

Settings live under `[Loading]` in `BepInEx/config/oc2.diylevel.fastinit.cfg`. Restart the game after changing any option.

| Option | Default | Description |
| --- | --- | --- |
| `EnableIndividualLevelAssets` | `true` | Load only the selected `LevelInfoSO` asset when its bundle address is unambiguous; fall back to full `LevelSetInfo` otherwise. |
| `EnableDirectCatalogReader` | `true` | Read missing catalog metadata directly from serialized bundle bytes on background workers without native Unity loads; unsupported layouts fall back automatically. |
| `OptimizeInfoBundlesOnStartup` | `true` | Convert LZMA-compressed UnityFS bundles inside level-set directories (`info*`, `s_*`, `custom_recipes`, etc.) to 128 KiB LZ4HC in place on startup. Verified replacements keep no original backup. |
| `OptimizeSharedCommonBundlesOnStartup` | `true` | Convert LZMA-compressed shared dependency bundles (`common0*` and taken-over `commonW*`, excluding `common`) to 128 KiB LZ4HC in place on startup to cut load time and resident memory. Verified replacements keep no original backup. |
| `RestoreOriginalInfoBundlesOnStartup` | `false` | Restore surviving legacy backups created before 1.9.0 instead of optimizing. Takes precedence on startup; new conversions retain no backups. Disable again after restoring. |
| `ConversionMemoryBudgetMiB` | `800` | Estimated admission budget (`16`–`2048` MiB) for concurrent bundle conversions. Controls worker scheduling, not a hard process memory cap. |
| `TakeOverWLoaderSharedBundles` | `true` | Schedule WLoader `commonW*` shared bundles alongside DIYLevel `common0*` in parallel and gate level entry until shared packs are ready. Set to `false` to restore native WLoader scheduling. |
| `WLoaderSharedBundleWaitTimeoutSeconds` | `60` | Maximum seconds level entry waits for shared dependency bundles (automatically extended to `300` s while actively converting; also ends after 20 s without progress). |

## Known Limits & Troubleshooting

- **First-run conversion wait**: Converting LZMA level sets or shared `common*` bundles adds one-time wait on the first launch (shown in the top-right corner as `DIY common` or `DIY info checking ...`). Subsequent launches skip verified files. Verified replacements do not retain original LZMA backups.
- **Loading & memory boundaries**: Entering a level still opens its bundle container and transitive info dependencies; `common*` bundles and assets held by other mods remain outside FastInit's cleanup scope. Generating a complex level configuration or activating a Unity scene can still cause brief frame hitches. Wait for initial catalog discovery to finish before relying on the full level list or hosting/joining multiplayer.
- **Reporting issues**: Include `BepInEx/LogOutput.log`. If a resource-failure dialog appeared, also attach the latest file under `BepInEx/logs/oc2.diylevel.fastinit.resource-failures/`.

## Documentation & Disclaimer

- [Release Notes](docs/releases/) — Multi-language per-version release notes
- [Third-Party Notices](THIRD_PARTY_NOTICES.md) — Attribution for integrated `ResourceReadFailureBlocker` and LZMA SDK decoder
- Developer documentation (Chinese): [Development](docs/development.md) · [Architecture](docs/architecture.md) · [Diagnostics](docs/diagnostics.md)

Unofficial community patch, not affiliated with Team17 or gua248. Developed through interoperability analysis of OC2DIYLevel and contains none of its original source code.
