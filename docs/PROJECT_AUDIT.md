# Project Audit

Date: 2026-12-13

## Environment

- Unity: `6000.7.0f1` (`6000.7.0f1 (ea2b73bb28cf)`)
- Render pipeline: URP
- URP package: `com.unity.render-pipelines.universal` `17.3.2`
- Addressables: `com.unity.addressables` `5.0.0`
- UGUI: `com.unity.ugui` `2.7.0`
- Android target settings: ARM64, Android min SDK 26 currently recorded in `ProjectSettings.asset`
- Existing generated Unity scene: `Assets/Scenes/Bootstrap.unity`

## Implemented

- AWS Cognito authentication and Google login foundations
- Cloud save and local player save foundations
- District, settlement, village, bus stop, route, and navigation catalogs
- Passenger queues, ticketing, boarding, drop-off, and conductor runtime
- Garage vehicle catalog and purchase/selection foundation
- Traffic lane path, signal, overtaking, spawner, toll, and railway foundations
- Weather/day-cycle and mobile performance foundations
- Photo mode, driver walk, bus contract, and vehicle controller foundations
- Addressables runtime loader and Visual Asset catalog
- Editor menu builders for visual worlds, assets, Android settings, and release reports
- 92 C# source files across runtime and editor folders

## Missing or Unverified

| Area | Status | Notes |
|---|---|---|
| Real bus art | Needs me | No licensed models; only contracts/catalogs |
| Passenger art | Needs me | Runtime pool exists conceptually, no humanoid assets or animator controller |
| Environment art | Needs me | No authored modular kit or district scenes |
| Scene generation | Placeholder/partial | Bootstrap only; editor builder exists but latest full Unity reload did not complete |
| Addressables groups/content | Partial | Package resolved; generated settings/groups are not present |
| Lane graph authoring | Placeholder | Catalog/runtime foundations exist; no validated authored graph |
| Audio | Needs me | Catalog/runtime foundation exists; no CC0 clips |
| Tamil font | Missing | No Noto Sans Tamil TMP font asset |
| Build pipeline | Partial | Editor methods exist; AAB/APK not verified |
| Signing | Needs me | No keystore or secret configuration |
| Store assets | Missing | No icon, feature graphic, screenshots, or store listing |
| Privacy policy | Missing | Draft and public hosting not present |
| Android device tests | Missing | No real device evidence |

## Release Checklist Mapping

- Bus models: placeholder pipeline only
- Passenger characters: foundation only
- Environment: data/folder foundation only
- Audio: foundation only
- Scenes: Bootstrap plus editor generator
- Addressables: package/config pipeline partial
- Traffic graph: runtime/catalog foundation only
- Build pipeline: editor scripts partial
- Signing: no secrets or keystore
- Device tests: not run
- Store assets: not generated
- Privacy: not drafted

## Immediate First-Phase Scope

Phase 1 will add:

- `BusDefinition` data
- livery configuration
- procedural low-poly placeholder bus generation
- modular bus prefab contract validation
- bus poly budget and asset/license documentation

The result will be swap-ready and will not claim to be TNSTC/SETC official branding.
