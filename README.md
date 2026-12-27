<div align="center">

<h1>Extraplanetary Launchpads, KSP 1.12.5 Realism Fork</h1>

<p>KSP 1.12.5 fork of Bill Currie's Extraplanetary Launchpads 6.99.4 adding physical build envelopes, procedural steel construction skeletons with ArmSync, drydock refit delta costing, native Stock Alarm Clock alerts, multi-tier manufacturing, and a SystemHeat thermal bridge.</p>

<p>
  <img src="https://img.shields.io/badge/KSP-1.12.5-0f172a?style=flat-square" alt="KSP 1.12.5">
  <img src="https://img.shields.io/badge/version-6.99.4--Realism-0284c7?style=flat-square" alt="Version 6.99.4 Realism">
  <img src="https://img.shields.io/badge/.NET-4.7.2-1e293b?style=flat-square" alt=".NET 4.7.2">
  <img src="https://img.shields.io/badge/ModuleManager-required-334155?style=flat-square" alt="ModuleManager required">
  <img src="https://img.shields.io/badge/license-GPL--3.0-15803d?style=flat-square" alt="License GPL-3.0">
</p>

<p>
  <a href="#overview">Overview</a> |
  <a href="#realism-modules">Realism modules</a> |
  <a href="#physics-and-resource-gates">Build gates</a> |
  <a href="#multi-tier-supply-chain-and-sspx">Supply chain</a> |
  <a href="#configuration">Configuration</a> |
  <a href="#installation">Installation</a> |
  <a href="#building-from-source">Build</a>
</p>

</div>

## Overview

This repository is a Kerbal Space Program 1.12.5 fork of Extraplanetary Launchpads `6.99.4` originally created by Bill Currie, `taniwha`, and contributors. It preserves core off-world vessel construction while replacing instant, unconstrained pad spawning with physical shipyard engineering, including finite pad build envelopes, progressive open-steel construction frames, live orbital attitude, power, gravity, and thermal gates, real-time umbilical propellant pumping, 90%-reuse docked vessel refits, and native KSP 1.12.5 Stock Alarm Clock integration.

Legacy upstream EL parts are stripped from `GameData/ExtraplanetaryLaunchpads/` in favor of Station Parts Expansion Redux workshops and dedicated orbital drydocks such as [Keelworks](https://github.com/rafonium/Keelworks). Two ModuleManager-cloned utility parts remain in `EL_MM.cfg`, namely `ELSurveyStation` cloned from stock `crewCabin` and hidden `ELExtendingLaunchClamp`.

| Property | Value |
|---|---|
| Upstream base | Extraplanetary Launchpads `6.99.4` by Bill Currie (`taniwha`) |
| Informational assembly version | `6.99.4-RealismUpgrade-ArmSync-Foundry` |
| Target game and runtime | Kerbal Space Program 1.12.5, `.NET Framework 4.7.2` |
| Required dependency | `ModuleManager` |
| Soft-optional integrations | `Keelworks`, `SystemHeat`, `StationPartsExpansionRedux`, `B9PartSwitch`, `CommunityResourcePack`, `ReStock`, `KIS`, `KAS`, `FAR` |
| License | GNU General Public License v3.0, plus GNU LGPL v3.0 for KerbalStats integration |

## Realism modules

Five new subsystems live in `src/Realism/` alongside upgrades across `ELBuildControl`, `ELLaunchpad`, `ELWorkshop`, `ELConverter`, `RecipeDatabase`, and the build UI windows.

```mermaid
flowchart TB
    Select[Craft selection with live search] --> Env[BuildEnvelopeReport\nDiameter, length, and dry mass check]
    Env --> Refit[Optional RefitCalculator\n90 percent reuse of docked vessel]
    Env --> Build[ELBuildControl DoWork_Build\nAttitude, gravity, EC, and SystemHeat gates]
    Refit --> Build
    Build --> Skel[ELProceduralShipSkeleton\n4 dynamic steel mesh batches plus ArmSync sparks]
    Build --> Alarm[StockAlarmBridge\nNative KSP 1.12.5 AlarmClockScenario]
    Build --> Transfer[Real-time Umbilical Pump\nat UmbilicalTransferRate t/s]
    Transfer --> Release[ReseatCraft collider alignment\nplus SoftReleaseImpulse]
```

### Physical build envelopes and 3D guide (`BuildEnvelope.cs`)

`BuildEnvelopeReport.Evaluate` computes craft diameter as `max(max(sx, sz), hypot(sx, sz) * 0.88)`, length `sy`, and dry mass, then checks them against each pad's `MaxBuildDiameter`, `MaxBuildLength`, and `MaxBuildMass`. A limit of `0` disables that axis, and checks allow `0.02 m` and `0.01 t` tolerances. Violations persist in save data and block `BuildCraft` and `StartRefitCraft` while `EnforceBuildEnvelope` is active.

`ELBuildHologram` renders a `LineRenderer` bounding wireframe in green when valid or red when oversized, three 48-segment cylindrical pad-limit rings, a rising cyan scan ring, and an orbiting amber weld crosshair. Toggle visibility per pad in flight with the `Build Guide` PAW button.

### Procedural steel construction skeleton and ArmSync (`ProceduralShipSkeleton.cs`)

During construction, `ELProceduralShipSkeleton` generates a zero-collider open-steel assembly frame fitted to the planned craft's bounds across 1 to 8 vertical bays using four `MarkDynamic()` mesh batches named `EL_Skel_Ribs`, `EL_Skel_Truss`, `EL_Skel_Webs`, and `EL_Skel_Panels` plus a procedural `256 x 256` mipmapped trim sheet. The frame rebuilds every `2%` progress across four named phases, progressing from `Fixture alignment`, through `Frame and floor joists` from `0%` to `56%`, `Shear plates and splice welds` from `56%` to `100%`, and `Structure complete`. On `KWBuildOrigin` Keelworks pads, it adds a `0.28 m` recessed sole plate with four boxed clevis struts.

The skeleton exposes `CurrentWeldWorldPos`, `LocalWeldPosition`, `SetManipulatorContact(bool)`, and `SetSecondaryWeld(Vector3, bool)` so external drydock arms such as Keelworks can drive dual zero-gravity arc and spark emitters with `16` primary and `14` secondary particles, camera-culled at `160 m`, only when manipulator torches make physical contact.

### Docked drydock refits (`RefitCalculator.cs`)

`RefitCalculator.FindDockedVessels` detects sub-vessels docked to the station outside the drydock's own subtree. Clicking `Refit: <Vessel>` in `ELBuildCraftView` compares the existing vessel's `BuildCost` against the target craft's `CostReport` at `90%` component reuse efficiency. Matching resources incur a minimum `10%` fit-out labor cost, excess removed mass recycles into `ScrapMetal` at `90%` recovery, and the refit requires all crew to evacuate the docked vessel before dismantling begins.

### Native KSP 1.12.5 Stock Alarm Clock (`StockAlarmBridge.cs`)

Schedules a native `AlarmClockScenario` `AlarmTypeRaw` alarm with `KillWarp` automatically whenever a build or refit starts with an ETA over `5 s` and `UseStockAlarm` is enabled. Deletes the alarm on cancel or completion, and exposes a manual `Set Alarm` button in `ELBuildView`.

### Zero-dependency SystemHeat thermal bridge (`SystemHeatBridge.cs`)

Binds `SystemHeat.ModuleSystemHeat` through compiled expression-tree getters and cached `AddFlux` delegates without referencing `SystemHeat.dll`. Both `ELBuildControl` at `550 K` source temperature and `ELConverter` at `850 K` source temperature inject waste heat into attached loops. Thermal efficiency stays at `100%` up to `+50 K` over nominal loop temperature, ramps linearly down to `15%` at `+300 K`, and triggers thermal shutdown at `+300 K` or above. Without SystemHeat installed, the bridge falls back to `part.AddThermalFlux` and ramps efficiency down between `72%` and `92%` of `part.maxTemp`.

## Physics and resource gates

During `DoWork_Build`, active builds evaluate four physical constraints, each toggleable in EL Settings:

- **Orbital attitude stability.** Pauses construction on unpacked orbiting stations if `angularVelocity.magnitude` exceeds `MaxBuildAngularVelocity` at `0.08 rad/s`, or `4.6 deg/s`.
- **Gravity productivity modifier.** Microgravity below `0.05 g` grants a `1.15x` speed multiplier on `OrbitalDrydock` pads and `1.10x` on standard orbital pads. High gravity above `0.40 g` scales speed down to a `0.55x` floor via `1 / (1 + 0.25 * (g - 0.40))`.
- **ElectricCharge draw.** Consumes `effectiveProductivity * BuildECPerProductivity`, defaulting to `8.0 EC/s`. Brownouts scale construction speed proportionally and halt progress below `2%` available power.
- **SystemHeat load.** Injects `effectiveProductivity * BuildHeatKWPerProductivity * powerRatio`, defaulting to `45.0 kW`, at `4 Hz` and throttles or pauses construction on loop overheat.

### Crew synergy, umbilical fueling, and precision release

- **Multi-role workshop synergy.** Inside `ELWorkshop`, Scientists at `0.25` base weight and Pilots at `0.15` base weight, scaled by `0.65 + 0.12 * min(5, stars)`, boost active Engineer or `UnmannedProductivity` output by up to `+35%`.
- **Real-time umbilical fueling.** When `RealtimeUmbilicalTransfer` is active, optional propellant fills pump gradually during `State.Transfer` at the pad's `UmbilicalTransferRate`, defaulting to `2.5 t/s`, via `Pump Umbilicals` and `Stop Pump` controls rather than teleporting on release.
- **Post-variant collider reseating and soft release.** `ELLaunchpad.ReseatCraft` measures final active non-trigger colliders one frame after `OnStartFinished` so B9PartSwitch and TweakScale parts seat flush with `25 mm` clearance above Keelworks platen rims. Releasing applies the PAW `Release Impulse` slider from `0.0` to `1.5 m/s`, defaulting to `0.20 m/s`, along `launchTransform.up` with reciprocal momentum reaction on the orbiting station.

## Multi-tier supply chain and SSPX

`Resources/RealismRecipes.cfg` and `Resources/Recipes.cfg` replace legacy `RocketParts` with a three-tier supply chain centered on `MaterialKits` at `5 Kh/t`, `SpecializedParts` at `7.5 Kh/t` with `80%` ScrapMetal recycle, and `Electronics` at `10 Kh/t` with `60%` ScrapMetal recycle and `35 funds/u`.

Twelve `EL_ModuleRecipe` definitions split complex parts across tiers when `EnableMultiTierRecipes` is enabled. Engines, RCS, converters, and harvesters require `MaterialKits` plus `SpecializedParts`, while command pods, reaction wheels, science labs, solar panels, antennas, and generators require all three tiers. Three converter recipes named `PrecisionMachining`, `ElectronicsFabrication`, and Community Resource Pack `AdvancedElectronicsFabrication` manufacture upper-tier materials on orbit.

`Patches/SSPX_EL_Support.cfg` equips Station Parts Expansion Redux cargo containers and logistics modules with B9 tank types `SSPXMaterialKits`, `SSPXSpecializedParts`, `SSPXElectronics`, and `SSPXShipyardMix` at a `70/20/10` ratio. The patch configures `ELWorkshop` across cores at `0.75` plus `ELSurveyStation`, utilities at `1.0`, rigid habitats at `0.6`, cupolas at `0.4`, labs from `1.1` to `1.4`, and 5 m logistics at `0.5` with `0.35` unmanned productivity, adds multi-tier converters, and attaches `1.5 m^3` `ModuleSystemHeat` loops when SystemHeat is present. `Patches/Drydock_MaterialKits_Compat.cfg` also updates legacy drydocks for `MaterialKits` and SystemHeat compatibility.

## Configuration

All realism toggles and constants are persisted in `Settings.cfg` and exposed in the in-game EL Settings window.

| Setting | Default | Purpose |
|---|---|---|
| `ShowProceduralShip` | `true` | Renders the progressive steel construction skeleton instead of the static cyan hull preview. |
| `EnforceBuildEnvelope` | `true` | Blocks starting builds or refits that exceed pad diameter, length, or dry mass limits. |
| `EnableMultiTierRecipes` | `true` | Enables `MaterialKits`, `SpecializedParts`, and `Electronics` module recipe splits. |
| `RequireBuildPower` | `true` | Enforces active ElectricCharge draw during construction. |
| `EnableSystemHeat` | `true` | Routes construction and converter heat flux through SystemHeat or stock thermal fallback. |
| `EnforceAttitudeStability` | `true` | Pauses orbital builds if station angular rate exceeds `MaxBuildAngularVelocity`. |
| `EnableGravityModifier` | `true` | Applies microgravity speedup and high-gravity build penalties. |
| `RealtimeUmbilicalTransfer` | `true` | Pumps optional craft resources gradually during `State.Transfer`. |
| `UseStockAlarm` | `true` | Schedules native KSP 1.12.5 Stock Alarm Clock completion alerts automatically. |
| `BuildECPerProductivity` | `8.0` | ElectricCharge draw in EC/s per unit of effective productivity. |
| `BuildHeatKWPerProductivity` | `45.0` | Thermal flux in kW per unit of effective productivity. |
| `MaxBuildAngularVelocity` | `0.08` | Maximum orbital station rotation rate in rad/s during construction. |

## Installation

1. Remove any standard upstream `GameData/ExtraplanetaryLaunchpads` installation to avoid duplicate DLLs.
2. Install `ModuleManager`.
3. Install companion drydock and workshop packs such as [Keelworks](https://github.com/rafonium/Keelworks) or Station Parts Expansion Redux.
4. Download the latest release archive from [GitHub Releases](https://github.com/rafonium/ExtraplanetaryLaunchpads/releases) and extract `ExtraplanetaryLaunchpads` into `GameData/`.

## Building from source

Targets `.NET Framework 4.7.2` against KSP 1.12.5 core, Unity extras, and `UnityEngine.Physics2DModule`.

From the `ksp-mod-dev` workspace root:

```powershell
.\ksp-dev.cmd build ExtraplanetaryLaunchpads -Configuration Release
```

## License and upstream attribution

Original Extraplanetary Launchpads source code and assets are Copyright 2013 to 2026 Bill Currie (`taniwha`), Skyler Lehmkuhl, and contributors, licensed under the **GNU General Public License v3.0**. KerbalStats integration files are licensed under the **GNU Lesser General Public License v3.0**. Local Realism Fork additions are distributed under the same GNU GPL v3.0 terms. See [LICENSE](LICENSE), [GameData/ExtraplanetaryLaunchpads/License.txt](GameData/ExtraplanetaryLaunchpads/License.txt), [GameData/ExtraplanetaryLaunchpads/License-KS.txt](GameData/ExtraplanetaryLaunchpads/License-KS.txt), and [GameData/ExtraplanetaryLaunchpads/README.txt](GameData/ExtraplanetaryLaunchpads/README.txt).
