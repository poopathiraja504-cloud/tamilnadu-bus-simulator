# Tamil Nadu Bus Simulator Readiness Report

Generated: 2026-12-13

| Item | Status | Evidence | What I must do |
|---|---|---|---|
| Unity compile | Done | Unity 6000.7.0f1 completed package restore/domain reload; final project diagnostics found no C# compile errors. The old `GarageSceneController`, Audio module, and `VisualWorldFoundationBuilder` compile errors were fixed | Re-run after future source changes |
| Markdownlint MD060 | Done | `.markdownlint.json` disables MD060 | None |
| Debug APK build script | Done | `Assets/Editor/BuildScript.cs` defines `BuildDebugApk()` with Android, IL2CPP, ARM64, and Build Settings scenes | Install Android Build Support |
| Debug APK | Needs me | First build stopped before the build script ran because Android Build Support is not installed; no APK was produced | Install Android SDK/NDK/OpenJDK module set |
| AAB build | Needs me | Android target support is unavailable | Install Android support, then build through the existing AAB script |
| ARM64 verification | Placeholder | Build script requests ARM64; APK not produced or inspected | Validate with APK tooling after build |
| Scenes | Placeholder | Only `Bootstrap.unity` exists; editor scene generator exists but generated menu scenes are not persisted | Run scene generation and verify Build Settings |
| Missing references | Needs me | Bootstrap cannot be inspected for pink materials/missing scripts in this environment | Open Unity, run the scene, and inspect Console/Hierarchy |
| 3D bus models | Placeholder | Bus contracts/catalogs exist; no production or procedural model prefabs exist | Supply original licensed models or approved CC0 models |
| Passenger models | Placeholder | Passenger runtime foundation exists; no humanoid prefabs or Animator controller | Supply CC0 characters and animations |
| Environment assets | Placeholder | Data/kit architecture exists; no authored production districts | Supply/import CC0 or original assets |
| Audio assets | Placeholder | Audio catalog/runtime exists; no CC0 clips or mixer groups | Supply licensed CC0 clips |
| Addressables | Placeholder | Addressables 5.0.0 is installed; no groups/settings/assets confirmed generated | Run content generation/build and validation |
| Traffic lane graphs | Placeholder | Lane runtime/catalog exists; no authored validated graph | Author/snap nodes and run validator |
| Authentication | Placeholder | Cognito/Google source exists; no runtime credentials/device test completed | Configure real providers and test |
| Cloud save | Placeholder | Local/AWS source exists; no account/device end-to-end test | Test credentials and network |
| EditMode tests | Needs me | No test files found | Add and run Unity Test Framework tests |
| PlayMode tests | Needs me | No test files found | Add and run PlayMode smoke tests |
| Signing keystore | Needs me | No keystore or secret configuration found | Create locally and back it up in two places |
| Privacy policy | Needs me | No matching draft or public URL found | Audit SDKs/data and publish/review policy |
| Play Store assets | Needs me | No icon, feature graphic, or screenshots found | Create/store listing assets |
| Branding | Done | No real TNSTC/SETC logos are recreated; fictional branding note exists | Obtain written permission if official branding is desired |
| Third-party licenses | Needs me | Asset license CSV has only a missing-assets marker | Register every imported third-party asset |
