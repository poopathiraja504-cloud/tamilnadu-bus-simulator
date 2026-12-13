# Tamil Nadu Bus Simulator

Unity 6 LTS / URP starter codebase for an Android and iOS bus-simulation prototype, scoped to Tamil Nadu. The repository contains a small driving/economy loop, a Tamil Nadu-only route catalog, local save persistence, Cognito Hosted UI authentication with native secure refresh-token storage, and Firebase read-only catalog rules.

This is a **prototype foundation**, not a finished AAA or production-ready commercial game. It does not include licensed bus/people/environment models, real geographic map data, cloud profile persistence, downloadable map packages, or store-ready builds. Do not present the prototype economy or client-side route completion as cheat-resistant; production progression must be server-authoritative.

## Open and run

1. Install Unity **6000.7.0f1 LTS** with Android and iOS Build Support modules.
2. Open this folder in Unity Hub and allow Package Manager to resolve `Packages/manifest.json`, including Addressables.
3. In Unity, run **Tamil Nadu Bus Simulator → Visual World → Build Visual World Foundation** to generate the app scenes and asset/address architecture without replacing Bootstrap.
4. Press Play from `Assets/Scenes/Login.unity`; use the existing Cognito flow or guest sign-in. `Assets/Scenes/Bootstrap.unity` remains directly runnable for the current prototype.
5. Use the on-screen steering, accelerate, and brake controls. Choose an unlocked route and use **Complete demo route** to exercise the sample wallet/progression loop.

The scene uses placeholder geometry and a debug HUD. Unity must generate its local `Library/` cache when first opened. The iOS player build must be produced on macOS with the corresponding Unity iOS module and Apple signing setup.

## Included systems

- **Tamil Nadu scope:** the route enum and sample corridor catalog contain only the 15 requested Tamil Nadu areas. There are no foreign-country or other-state destinations. Distances are prototype estimates and need route-data verification.
- **Starter economy:** first save starts at Rs 5,000, owns one starter bus, and unlocks Chennai–Coimbatore. Sample route fare, route bonus, toll debit, XP, and sequential route unlocking persist locally.
- **Vehicle prototype:** Rigidbody-based acceleration, braking, steering, speed cap, and lateral grip. This is not a validated production vehicle or tire/suspension model.
- **World prototype:** day-cycle labels and selectable weather/fog states. Rain particles, wet-road materials, and audio are not included.
- **Save:** versioned JSON in `Application.persistentDataPath`, written through a temporary file. Corrupt/unsupported saves surface an error rather than silently resetting.
- **Editor setup:** the menu command creates a placeholder road, bus, camera, lighting, HUD, and build-scene entry.
- **Backend boundary:** Cognito handles authentication; optional Firebase rules expose only a public read-only catalog and deny client writes. Private player data and authoritative economy still need a Cognito-authorized backend.

## Project layout

```text
Assets/
  Editor/                         Starter scene, world catalog, conductor, and visual-world builders
  Prefabs/
    Vehicles/{TNSTC,SETC,Omni,Shared}/
    Environment/{BusStands,BusStops,Villages,Cities,Agriculture,...}/
    UI/{Common,Menus}/
  Scenes/                         Bootstrap plus generated Login/Menu/Profile/Garage/Routes/World/Loading
  Scripts/
    Auth/                       Cognito OAuth, AuthManager, PlayerProfile
    CloudSave/                  Cognito-authorized AWS cloud-save client
    Core/GameSession.cs
    Domain/TamilNaduRouteCatalog.cs
    Infrastructure/              Local saves, profile store, secure-token bridge
    Services/                    IAuthenticationService + Cognito adapter
    UI/                          Auth, app scene flow, menus, route selection and conductor HUD
    Vehicle/                     Bus and camera controllers
    World/                       Day/weather prototype and Addressables streaming services
    WorldData/                   ScriptableObject schemas/catalogs for districts/routes/visual assets
    Passengers/                  Passenger, ticketing, conductor runtime, and stop services
  WorldData/
    Catalogs/                    Generated district and world catalog assets
    VisualCatalogs/               Licensed visual asset address/readiness catalog
  Plugins/Android/               Deep-link manifest and Android Keystore bridge
  Plugins/iOS/                   Keychain bridge
Packages/manifest.json
ProjectSettings/ProjectVersion.txt
backend/firebase/database.rules.json
backend/firebase/schema.json
docs/DEPLOYMENT.md
```

## Architecture and production boundaries

`GameSession` coordinates the prototype route/wallet loop. `IAuthenticationService` is implemented by `CognitoAuthenticationService`; `AuthManager` restores the Cognito session, publishes authenticated identity, and creates a per-Cognito-user local `PlayerProfile` on first sign-in. Email login/registration and Google sign-in use Cognito's system-browser Hosted UI with OAuth authorization code + PKCE. Forgot-password requests use Cognito's public user-pool API. Google must be configured as a Cognito identity provider; there is no direct Google SDK or Firebase Auth dependency.

Only Cognito refresh tokens and a short-lived pending PKCE transaction are persisted: Android encrypts them with an AES-GCM key held by Android Keystore; iOS stores them in Keychain with device-only accessibility. This lets a sign-in finish after the OS recreates the app from its callback deep link. The Unity Editor uses memory-only tokens for development. Access and ID tokens are kept in memory, and the ID-token signature, issuer, audience, expiry, token use, and OAuth nonce are validated against Cognito JWKS.

The project includes an AWS cloud-save client foundation (`CognitoAccessTokenProvider`, `AwsCloudSaveService`, and `CloudSyncCoordinator`), but no AWS backend or deployed API is included. Configure an HTTPS API Gateway base URL through a `CloudSaveConfiguration` asset and assign it to a `CloudSyncCoordinator` in the active scene; see [docs/DEPLOYMENT.md](./docs/DEPLOYMENT.md). The client expects Cognito-authorized `/v1/player/initialize`, `/v1/player/profile`, `/v1/player/settings`, and `/v1/player/save` endpoints. The server must derive `PlayerId` from the validated JWT `sub`, conditionally initialize the Rs 5,000/starter-bus reward once, enforce revisions, and keep wallet/progression writes server-authoritative. Settings are the only client-writable cloud fields in this phase.

The separate pre-existing `PlayerSaveData` route-economy system remains unchanged and is exposed by the client as loaded cloud data only; it is not applied to `GameSession` or uploaded as trusted progression. Profile money is not yet synchronized to route-economy money. Firebase Authentication is not used. Firebase is optional for public read-only catalog data/content storage; the supplied rules deny client writes.

The route catalog contains Tamil Nadu destinations only. A production navigation map needs independently licensed, geographically accurate Tamil Nadu road/station/POI data; validate all attribution, routing, privacy, and offline-storage terms before shipping. The named bus makes are trademarks; obtain vehicle/model/brand approvals and licensed assets before advertising those vehicles.

The world-data foundation defines ScriptableObject catalogs and typed records for all 38 Tamil Nadu districts, settlements/villages, bus stands/stops, toll gates, road hazards, service POIs, routes, navigation graphs, junctions, road classes, and map-package metadata. Use **Tamil Nadu Bus Simulator → World Data → Build Catalog Foundation** to create/populate those catalogs without overwriting existing records. Route distances, toll references, graph topology, planning speeds, and travel times are estimates and need verification against licensed data.

The visual-world foundation adds Addressables 5, generated Login/Main Menu/Profile/Garage/Route Selection/Tamil Nadu World/Loading scenes, prefab source folders, visual-content IDs/addresses, Addressables group families, package dependency downloads, and managed prefab instance release. It also adds bus prefab contracts, traffic vehicle/lane/signal/overtake runtime foundations, data-driven traffic and garage catalogs, and driver walk/interaction transitions. Run **Tamil Nadu Bus Simulator → Visual World → Build Visual World Foundation** to generate the scenes, catalogs, prefab folders, and Addressables settings; it preserves Bootstrap objects and build-scene entries. To register content, import licensed prefab sources, complete their source/license/address fields in `TamilNaduVisualAssetCatalog`, mark approved records ready, and run **Tamil Nadu Bus Simulator → Visual World → Validate Licensed Visual Content**. Entries are deliberately left awaiting licensed assets and approved garage prices: this repository does not contain production bus or world models, and no placeholder geometry is promoted as finished content. See [docs/VISUAL_WORLD_PIPELINE.md](./docs/VISUAL_WORLD_PIPELINE.md).

The conductor foundation composes the passenger catalogs, wait queues, boarding/drop services, ticketing, and stop state machine in `ConductorRuntime`; `ConductorController` handles route-bound stop events, boarding validation, bilingual announcements, passenger counts, cash ticket transactions, per-stop/per-trip revenue, and event history. `ConductorDashboard` uses the project's existing immediate-mode HUD pattern. In Unity, run **Tamil Nadu Bus Simulator → Install Conductor Runtime in Bootstrap** to idempotently reuse/create the world catalogs and add the runtime/dashboard to the existing `Game Systems` object in `Bootstrap.unity`.

Important integration boundaries: `GameSession` remains the active-route source and only emits additive route-start/route-complete notifications; it has no stop progression today. Do not invent a stop order: connect the real route system's reached-stop callback to `ConductorRuntime.NotifyStopReached(stopId)`. Similarly, route/stop data contains no verified passenger origin-to-destination distance. Connect a navigation-backed `Func<PassengerRecord, float>` using `SetFareDistanceResolver` before ticketing; until then the dashboard disables fare confirmation rather than inventing a fare distance. Fare rate comes from `GameSession.FareRupeesPerKm`. Only cash payment exists; revenue and ticket history are session-only telemetry and are not credited to the wallet or saved. The spawned passengers use catalog-assigned destinations; the conductor does not replace them with a separate simulation.

## Known gaps before a commercial release

The requested passenger character simulation, station recreations, production-calibrated traffic rules, toll operators/gates, petrol/rest stops, garage upgrade/livery purchase persistence, bus showroom/loans, Tamil voice assets, downloadable district content, cloud profile persistence, accessibility, analytics/admin dashboard, and HDR/mobile optimization still require additional implementation and original/licensed content. The new foundations do not imply those features are complete.

## Cognito setup

See [docs/DEPLOYMENT.md](./docs/DEPLOYMENT.md) for user-pool, Google provider, OAuth callback, Android/iOS deep-link, password reset, and secure-storage setup. The included callback is `tamilbus://auth/callback`; register it exactly in Cognito before testing. The Cognito app client must be a **public client with no client secret**.
