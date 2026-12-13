# Visual World Foundation

## Status and scope

The visual-world foundation adds app scene flow, visual-content metadata, Addressables groups, and explicit load/release services. It does not invent or ship bus, station, vegetation, or environment models. The catalog entries start as `AwaitingLicensedSource`; a scene cannot load one as production content until a real prefab, provider, license, address, and group have been registered.

The existing `Bootstrap.unity`, route catalogs, navigation graph, Cognito authentication, cloud-save code, passenger services, and conductor services remain in place. The Bootstrap scene builder now preserves other build scenes when the prototype scene is rebuilt.

## Scene architecture

`Tamil Nadu Bus Simulator/Visual World/Build Visual World Foundation` creates:

- `Login.unity`: owns the persistent `AuthManager` and `GameSession` root and uses the existing Cognito configuration.
- `MainMenu.unity`: links to Profile, Garage, Route Selection, Tamil Nadu World, and Sign Out.
- `Profile.unity`: displays the authenticated local profile and subscribes/unsubscribes to auth changes.
- `Garage.unity`: displays owned-bus and balance data; it does not offer unconfigured purchases or pretend model assets exist.
- `RouteSelection.unity`: renders routes from the existing route catalog, respects local unlocks, and starts the chosen route through `GameSession`.
- `TamilNaduWorld.unity`: world-content entry point and Addressables host; it reports clearly when a selected route has no licensed environment package yet.
- `Loading.unity`: loads requested build scenes asynchronously and reports progress/failures.
- `Bootstrap.unity`: preserved as the existing playable prototype scene.

App scene changes go through `VisualSceneRouter` and `Loading.unity`. The Login scene creates one persistent services root; duplicate Bootstrap services continue to use their existing singleton behavior.

The editor builder moves only the existing `AuthManager` and `GameSession` components out of Bootstrap's co-located `Game Systems` object into a dedicated `Persistent Game Services` root, preserving their serialized settings and rewiring the existing HUD/conductor references. This isolates duplicate singleton destruction from scene-local gameplay components; the authentication and session implementations are not replaced.

## Prefab contracts

The folder layout separates bus fleets, modular vehicle parts, environments, traffic types, interaction props, and UI. Authored bus prefabs receive `BusPrefabContract`, which validates stable bus identity, capacity, exterior/interior roots, cockpit, steering wheel, doors, luggage compartment, LED board mount, and one seat anchor per passenger. Traffic prefabs receive `TrafficVehicleController` and are spawned only through an authored `TrafficLanePath`; `TrafficOvertakeZone` requires a configured same-direction passing path. Environment prefabs are selected by stable visual-catalog IDs rather than scene object names.

The builder creates and populates `TamilNaduTrafficCatalog` for cars, bikes, autos, trucks, tractors, TNSTC and SETC traffic, plus `GarageVehicleCatalog` for the starter bus and fleet offers. Traffic speed/weight values are initial tuning values, not verified Tamil Nadu traffic measurements. Garage purchase/selection calls the existing `GameSession` APIs and checks source readiness; offer prices remain unset until approved prices are supplied, so purchasing is disabled rather than guessed. `DriverWalkModeController` owns the explicit driving/walking transition and range-checks bus entry, exit, fuel, tea-shop, hotel, and toll-office interactions. Mobile input calls `DriverWalkCharacterController.Move`; no background polling is required.

Runtime hierarchy expected for authored content:

```text
Bus prefab
  ExteriorRoot
  InteriorRoot
    DriverCockpit
    SeatAnchors (one per configured seat)
    FrontDoor / RearDoor
    LuggageCompartment
    LEDBoardMount
  Rigidbody + BusVehicleController + BusPrefabContract

World scene
  Tamil Nadu World Runtime
    Addressable World Content Root
    Traffic Spawner Runtime (created after lane paths are loaded)
    District/route package loader
  World Camera
  World Directional Light
  World Scene UI
```

Districts and four prioritized asset-package folders (Coimbatore, Tiruppur, Erode, Salem) are separated from common fixed props and traffic. No fake lane graph or traffic spawn points are generated: author those from the verified navigation content before calling `TrafficWorldRuntime.StartTraffic`.

## Visual prefab and Addressables layout

```text
Assets/Prefabs/
  UI/Common/
  UI/Menus/
  Vehicles/
    TNSTC/
    SETC/
    Omni/
    Shared/
  Environment/
    BusStands/
    BusStops/
    Settlements/
    Agriculture/
    Vegetation/
    PetrolBunks/
    TeaShops/
    Hotels/
    TollGates/
    RoadHazards/
    Routes/
Assets/WorldData/VisualCatalogs/
  TamilNaduVisualAssetCatalog.asset
```

The Addressables groups created by the editor command are `TN_Vehicles_TNSTC`, `TN_Vehicles_SETCOmni`, `TN_Environment_Fixed`, `TN_District_Packages`, and `TN_Route_Packages`. Groups use bundled-asset schemas. A future remote content build/profile and CDN endpoint must be configured by the release pipeline; this change does not invent a server URL or cloud storage configuration.

`VisualAssetCatalog` defines stable IDs and addresses for TNSTC, SETC, private Omni, bus stand/stop, settlement, agriculture, coconut, banana, paddy, Nilgiris tea, service, toll, speed-breaker, district, and route environment content. District IDs come from the existing 38-district catalog; route environment IDs include the existing domain and WorldData route catalogs.

## Asset registration and loading

1. Import an original or appropriately licensed prefab under its matching `Assets/Prefabs` category.
2. Set its catalog record's source asset path, provider, license, attribution, and `ReadyForIntegration` status. Keep it pending if any rights or source details are unknown.
3. Use **Tamil Nadu Bus Simulator → Visual World → Validate Licensed Visual Content**. Validation rejects missing prefabs, licenses, providers, addresses, or groups and registers valid prefabs with Addressables.
4. `WorldContentPackageLoader.DownloadDependenciesAsync` downloads the dependencies for an approved district/route address and retains the operation until released.
5. `AddressablePrefabLoader.InstantiateAsync` creates an approved visual instance; `Release` or owner destruction releases it through Addressables.
6. Build Addressables content and verify local/remote profiles, cache, failure handling, memory budgets, and Android device behavior before release.

No sample primitive mesh or generic placeholder is registered as production content. The UI scene scaffolds are navigable but still need final art, typography, accessibility/localization review, device QA, and original Tamil-language audio.

## Next production gates

- Supply approved 3D bus/station/roadside/environment content and source/license records.
- Produce a geographically validated, licensed route-world environment and connect it to the navigation graph and runtime driving scene.
- Add district/route package manifests, dependencies, hashes, version compatibility, remote build profiles, and offline download/resume UX.
- Validate optimized mesh/texture/LOD/lightmap budgets, collision and bus interaction points, mobile frame rate, memory, and thermal behavior.
- Replace prototype UI styling with approved responsive UI art while retaining the current navigation and auth services.
- Exercise Cognito restore/sign-in, route unlocks, scene transitions, Addressables failure/release, and Android/iOS builds in Unity Play Mode and device builds.
