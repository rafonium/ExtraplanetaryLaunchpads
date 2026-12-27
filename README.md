# Extraplanetary Launchpads (KSP 1.12.5 Realism Fork)

This repository is a Kerbal Space Program 1.12.5 fork of Extraplanetary Launchpads (`v6.99.4`) by Bill Currie (`taniwha`). It preserves core off-world vessel construction while adding physical build envelopes, procedural steel construction skeletons, drydock refit delta calculations, native Stock Alarm Clock integration, and a zero-dependency SystemHeat thermal bridge.

Upstream attribution: Original Extraplanetary Launchpads code and assets are copyright Bill Currie (`taniwha`) and contributors under the GNU General Public License v3.0. See [LICENSE](LICENSE) and [GameData/ExtraplanetaryLaunchpads/README.txt](GameData/ExtraplanetaryLaunchpads/README.txt).

## Additions in `src/Realism/`

- **`BuildEnvelope.cs`.** Compares a selected craft's bounding dimensions (circumscribed XZ diameter, axial `+Y` length, and dry mass) against an `ELLaunchpad`'s structural clearance limits before and during construction.
- **`ProceduralShipSkeleton.cs`.** Renders an open steel construction frame matched to the planned craft envelope using four reusable mesh batches, one shared mipmapped trim sheet, and zero physics colliders. Exports live weld coordinates for ArmSync drydocks such as [Keelworks](https://github.com/rafonium/Keelworks).
- **`RefitCalculator.cs`.** Computes net delta build cost and `ScrapMetal` recovery for Drydock Refit and Overhaul mode by diffing a currently docked vessel against a revised craft blueprint.
- **`StockAlarmBridge.cs`.** Integrates build completion timers directly with KSP 1.12.5's built-in `AlarmClockScenario` (`AlarmTypeRaw`) without requiring legacy Kerbal Alarm Clock.
- **`SystemHeatBridge.cs`.** Uses compiled reflection delegates cached at startup to connect EL converters and workshops to `ModuleSystemHeat` with zero hard dependency and graceful fallback to stock heat flux when SystemHeat is absent.

## Requirements and installation

Required:

- Kerbal Space Program 1.12.5
- ModuleManager (recommended)

Optional integrations:

- [Keelworks](https://github.com/rafonium/Keelworks) orbital assemblers
- SystemHeat
- CommunityCategoryKit

Installation:

1. Remove any existing `ExtraplanetaryLaunchpads` folder so only one `Launchpad.dll` exists in `GameData/`.
2. Download `ExtraplanetaryLaunchpads.zip` from [GitHub Releases](https://github.com/rafonium/ExtraplanetaryLaunchpads/releases) and extract `GameData/ExtraplanetaryLaunchpads/` into `<KSP>/GameData/`.

## Building from source

Compile `src/ExtraplanetaryLaunchpads.csproj` targeting `.NET Framework 4.7.2` against KSP 1.12.5 managed assemblies with `<Private>false</Private>` on all references.

## License

GNU General Public License v3.0. See [LICENSE](LICENSE) and [GameData/ExtraplanetaryLaunchpads/License.txt](GameData/ExtraplanetaryLaunchpads/License.txt).
