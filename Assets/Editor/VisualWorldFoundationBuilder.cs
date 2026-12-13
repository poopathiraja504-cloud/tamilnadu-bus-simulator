using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using TamilNaduBusSimulator.Auth;
using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Domain;
using TamilNaduBusSimulator.Garage;
using TamilNaduBusSimulator.Services;
using TamilNaduBusSimulator.Traffic;
using TamilNaduBusSimulator.UI;
using TamilNaduBusSimulator.Vehicle;
using TamilNaduBusSimulator.World;
using TamilNaduBusSimulator.WorldData;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.Editor
{
    public static class VisualWorldFoundationBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string VisualCatalogFolder = "Assets/WorldData/VisualCatalogs";
        private const string VisualCatalogPath =
            VisualCatalogFolder + "/TamilNaduVisualAssetCatalog.asset";
        private const string GarageCatalogPath =
            VisualCatalogFolder + "/GarageVehicleCatalog.asset";
        private const string TrafficCatalogPath =
            VisualCatalogFolder + "/TamilNaduTrafficCatalog.asset";
        private const string UiPrefabRoot = "Assets/Prefabs/UI";
        private const string EnvironmentPrefabRoot = "Assets/Prefabs/Environment";
        private const string VehiclePrefabRoot = "Assets/Prefabs/Vehicles";
        private const string TrafficPrefabRoot = "Assets/Prefabs/Traffic";

        private static readonly string[] SceneNames =
        {
            VisualSceneRouter.LoginScene,
            VisualSceneRouter.MainMenuScene,
            VisualSceneRouter.ProfileScene,
            VisualSceneRouter.GarageScene,
            VisualSceneRouter.RouteSelectionScene,
            VisualSceneRouter.WorldScene,
            VisualSceneRouter.LoadingScene
        };

        [MenuItem("Tamil Nadu Bus Simulator/Visual World/Build Visual World Foundation")]
        public static void BuildVisualWorldFoundation()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolderTree("Assets/WorldData", "VisualCatalogs");
            EnsureFolderTree("Assets", "Prefabs");
            EnsureFolderTree("Assets/Prefabs", "UI");
            EnsureFolderTree("Assets/Prefabs", "Vehicles");
            EnsureFolderTree("Assets/Prefabs/Vehicles", "TNSTC");
            EnsureFolderTree("Assets/Prefabs/Vehicles", "SETC");
            EnsureFolderTree("Assets/Prefabs/Vehicles", "Omni");
            EnsureFolderTree("Assets/Prefabs/Vehicles", "Shared");
            foreach (string fleet in new[] { "TNSTC", "SETC", "Omni" })
            {
                string fleetRoot = "Assets/Prefabs/Vehicles/" + fleet;
                foreach (string part in new[]
                         {
                             "Exterior", "Interior", "Dashboards", "SeatLayouts",
                             "Doors", "Luggage", "Liveries", "LEDBoards", "Stickers"
                         })
                    EnsureFolderTree(fleetRoot, part);
            }
            EnsureFolderTree("Assets/Prefabs/Vehicles/Shared", "Components");
            EnsureFolderTree("Assets/Prefabs/Vehicles/Shared", "MiniBus");
            EnsureFolderTree("Assets/Prefabs/Vehicles/Shared", "Sleeper");
            EnsureFolderTree("Assets/Prefabs/Vehicles/Shared", "SemiSleeper");
            EnsureFolderTree("Assets/Prefabs", "Traffic");
            foreach (string folder in new[]
                     {
                         "Cars", "Bikes", "Autos", "Trucks", "Tractors",
                         "TNSTCBuses", "SETCBuses", "TrafficControls"
                     })
                EnsureFolderTree(TrafficPrefabRoot, folder);
            EnsureFolderTree("Assets/Prefabs", "Environment");
            foreach (string folder in new[]
                     {
                         "BusStands", "BusStops", "Villages", "Cities", "Agriculture",
                         "PetrolBunks", "TeaShops", "Hotels", "TollGates",
                         "RoadHazards", "Vegetation", "WaterBodies", "Windmills", "Routes"
                     })
                EnsureFolderTree(EnvironmentPrefabRoot, folder);
            EnsureFolderTree(EnvironmentPrefabRoot + "/Agriculture", "CoconutFarms");
            EnsureFolderTree(EnvironmentPrefabRoot + "/Agriculture", "BananaFarms");
            EnsureFolderTree(EnvironmentPrefabRoot + "/Agriculture", "PaddyFields");
            EnsureFolderTree(EnvironmentPrefabRoot + "/Agriculture", "TeaEstates");
            EnsureFolderTree("Assets/WorldData", "VisualPackages");
            foreach (string district in new[]
                     { "Coimbatore", "Tiruppur", "Erode", "Salem" })
                EnsureFolderTree("Assets/WorldData/VisualPackages", district);
            EnsureFolderTree(UiPrefabRoot, "Common");
            EnsureFolderTree(UiPrefabRoot, "Menus");

            VisualAssetCatalog catalog = EnsureVisualCatalog();
            EnsureGarageCatalog();
            EnsureTrafficCatalog();
            ConfigureAddressables(catalog);
            BuildScenes(catalog);
            EnsureSeparateBootstrapServiceRoot();
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int ready = catalog.Assets.Count(asset =>
                asset != null &&
                asset.readiness == VisualAssetReadiness.ReadyForIntegration);
            Debug.Log(
                "Visual world foundation created. Bootstrap was preserved. " +
                SceneNames.Length + " app scenes, Addressables group families, and " +
                catalog.Assets.Count + " visual catalog entries are configured; " +
                ready + " entries have approved source assets.");
        }

        [MenuItem("Tamil Nadu Bus Simulator/Visual World/Validate Licensed Visual Content")]
        public static void ValidateLicensedVisualContent()
        {
            VisualAssetCatalog catalog =
                AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(VisualCatalogPath);
            if (catalog == null)
                throw new InvalidOperationException(
                    "Build the Visual World Foundation before validating visual content.");

            AddressableAssetSettings settings =
                AddressableAssetSettingsDefaultObject.GetSettings(false);
            int readyCount = 0;
            int pendingCount = 0;
            var errors = new List<string>();
            foreach (VisualAssetRecord record in catalog.Assets)
            {
                if (record == null)
                {
                    errors.Add("Catalog contains a null visual record.");
                    continue;
                }

                if (record.readiness != VisualAssetReadiness.ReadyForIntegration)
                {
                    pendingCount++;
                    continue;
                }
                if (string.IsNullOrWhiteSpace(record.sourceAssetPath) ||
                    string.IsNullOrWhiteSpace(record.sourceProvider) ||
                    string.IsNullOrWhiteSpace(record.license))
                {
                    errors.Add(record.id +
                               ": source path, provider, and license are required.");
                    continue;
                }

                GameObject prefab =
                    AssetDatabase.LoadAssetAtPath<GameObject>(record.sourceAssetPath);
                if (prefab == null)
                {
                    errors.Add(record.id + ": source is not an imported prefab at " +
                               record.sourceAssetPath + ".");
                    continue;
                }

                if (settings == null)
                {
                    errors.Add("Addressables settings are missing.");
                    continue;
                }

                AddressableAssetGroup group = settings.FindGroup(record.addressablesGroup);
                if (group == null)
                {
                    errors.Add(record.id + ": Addressables group is missing: " +
                               record.addressablesGroup);
                    continue;
                }

                string guid = AssetDatabase.AssetPathToGUID(record.sourceAssetPath);
                if (string.IsNullOrWhiteSpace(guid))
                {
                    errors.Add(record.id + ": Unity did not resolve an asset GUID.");
                    continue;
                }

                AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group);
                entry.address = record.address;
                readyCount++;
            }

            EditorUtility.SetDirty(catalog);
            if (settings != null)
                EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            foreach (string error in errors)
                Debug.LogError(error);
            if (errors.Count > 0)
                throw new InvalidOperationException(
                    "Visual content validation found " + errors.Count +
                    " error(s). See the Console.");

            Debug.Log(
                "Visual content validation passed. Registered " + readyCount +
                " licensed prefab(s); " + pendingCount +
                " catalog entries still await source assets.");
        }

        private static VisualAssetCatalog EnsureVisualCatalog()
        {
            VisualAssetCatalog catalog =
                AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(VisualCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<VisualAssetCatalog>();
                AssetDatabase.CreateAsset(catalog, VisualCatalogPath);
            }

            foreach (VisualAssetRecord record in CreateVisualRecords())
                catalog.AddIfMissing(record);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static GarageVehicleCatalog EnsureGarageCatalog()
        {
            GarageVehicleCatalog catalog =
                AssetDatabase.LoadAssetAtPath<GarageVehicleCatalog>(GarageCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GarageVehicleCatalog>();
                AssetDatabase.CreateAsset(catalog, GarageCatalogPath);
            }

            catalog.AddIfMissing(GarageOffer(
                "starter-used", "Starter Used Bus", BusFleetClass.Tnstc,
                "bus-tnstc-mofussil"));
            catalog.AddIfMissing(GarageOffer(
                "tnstc-mofussil", "TNSTC Mofussil Bus", BusFleetClass.Tnstc,
                "bus-tnstc-mofussil"));
            catalog.AddIfMissing(GarageOffer(
                "tnstc-city", "TNSTC City Bus", BusFleetClass.Tnstc,
                "bus-tnstc-city"));
            catalog.AddIfMissing(GarageOffer(
                "setc-ultra-deluxe", "SETC Ultra Deluxe", BusFleetClass.Setc,
                "bus-setc-ultra-deluxe"));
            catalog.AddIfMissing(GarageOffer(
                "setc-sleeper", "SETC Sleeper", BusFleetClass.Sleeper,
                "bus-setc-sleeper"));
            catalog.AddIfMissing(GarageOffer(
                "omni-seater", "Private Omni Seater", BusFleetClass.PrivateOmni,
                "bus-omni-seater"));
            catalog.AddIfMissing(GarageOffer(
                "omni-sleeper", "Private Omni Sleeper", BusFleetClass.PrivateOmni,
                "bus-omni-sleeper"));
            catalog.AddIfMissing(GarageOffer(
                "mini-bus", "Mini Bus", BusFleetClass.MiniBus,
                "bus-mini"));
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static TrafficCatalog EnsureTrafficCatalog()
        {
            TrafficCatalog catalog =
                AssetDatabase.LoadAssetAtPath<TrafficCatalog>(TrafficCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TrafficCatalog>();
                AssetDatabase.CreateAsset(catalog, TrafficCatalogPath);
            }

            catalog.AddIfMissing(TrafficVehicle("car", "Car",
                TrafficVehicleKind.Car, "traffic-car", 20f, 45f, 4f));
            catalog.AddIfMissing(TrafficVehicle("bike", "Motorcycle",
                TrafficVehicleKind.Bike, "traffic-bike", 20f, 40f, 3f));
            catalog.AddIfMissing(TrafficVehicle("auto", "Auto Rickshaw",
                TrafficVehicleKind.AutoRickshaw, "traffic-auto", 10f, 30f, 2f));
            catalog.AddIfMissing(TrafficVehicle("truck", "Truck",
                TrafficVehicleKind.Truck, "traffic-truck", 15f, 35f, 1.5f));
            catalog.AddIfMissing(TrafficVehicle("tractor", "Tractor",
                TrafficVehicleKind.Tractor, "traffic-tractor", 8f, 20f, 0.5f));
            catalog.AddIfMissing(TrafficVehicle("tnstc-bus", "TNSTC Bus",
                TrafficVehicleKind.TnstcBus, "traffic-tnstc", 20f, 40f, 1f));
            catalog.AddIfMissing(TrafficVehicle("setc-bus", "SETC Bus",
                TrafficVehicleKind.SetcBus, "traffic-setc", 25f, 45f, 0.5f));
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static GarageVehicleOffer GarageOffer(
            string busId,
            string name,
            BusFleetClass fleetClass,
            string visualAssetId)
        {
            return new GarageVehicleOffer
            {
                busId = busId,
                displayName = name,
                fleetClass = fleetClass,
                visualAssetId = visualAssetId,
                purchasePriceRupees = -1,
                readiness = GarageOfferReadiness.RequiresLicensedModelAndApprovedPrice
            };
        }

        private static TrafficVehicleDefinition TrafficVehicle(
            string id,
            string displayName,
            TrafficVehicleKind kind,
            string visualAssetId,
            float minimumSpeedKph,
            float maximumSpeedKph,
            float spawnWeight)
        {
            return new TrafficVehicleDefinition
            {
                id = id,
                displayName = displayName,
                kind = kind,
                visualAssetId = visualAssetId,
                minimumSpeedKph = minimumSpeedKph,
                maximumSpeedKph = maximumSpeedKph,
                spawnWeight = spawnWeight
            };
        }

        private static IEnumerable<VisualAssetRecord> CreateVisualRecords()
        {
            WorldCatalogManifest worldCatalog =
                AssetDatabase.LoadAssetAtPath<WorldCatalogManifest>(
                    "Assets/WorldData/Catalogs/WorldCatalogManifest.asset");
            if (worldCatalog != null && worldCatalog.Districts != null)
            {
                foreach (DistrictRecord district in worldCatalog.Districts.Districts)
                {
                    if (district == null || string.IsNullOrWhiteSpace(district.id))
                        continue;
                    yield return Record(
                        "district-environment-" + district.id,
                        district.displayName + " District Environment",
                        VisualAssetKind.DistrictEnvironment,
                        "world/tn/districts/" + district.id,
                        "TN_District_Packages");
                }
            }

            yield return Record("bus-tnstc-mofussil", "TNSTC Mofussil Bus",
                VisualAssetKind.Bus, "vehicles/tnstc/mofussil", "TN_Vehicles_TNSTC");
            yield return Record("bus-tnstc-city", "TNSTC City Bus",
                VisualAssetKind.Bus, "vehicles/tnstc/city", "TN_Vehicles_TNSTC");
            yield return Record("bus-mini", "Mini Bus",
                VisualAssetKind.Bus, "vehicles/shared/mini-bus", "TN_Vehicles_TNSTC");
            yield return Record("bus-setc-ultra-deluxe", "SETC Ultra Deluxe Coach",
                VisualAssetKind.Bus, "vehicles/setc/ultra-deluxe", "TN_Vehicles_SETCOmni");
            yield return Record("bus-setc-sleeper", "SETC Sleeper Coach",
                VisualAssetKind.Bus, "vehicles/setc/sleeper", "TN_Vehicles_SETCOmni");
            yield return Record("bus-omni-seater", "Private Omni Seater",
                VisualAssetKind.Bus, "vehicles/omni/seater", "TN_Vehicles_SETCOmni");
            yield return Record("bus-omni-sleeper", "Private Omni Sleeper",
                VisualAssetKind.Bus, "vehicles/omni/sleeper", "TN_Vehicles_SETCOmni");
            yield return Record("traffic-car", "Tamil Nadu Traffic Car",
                VisualAssetKind.TrafficVehicle, "traffic/cars", "TN_Traffic_Vehicles");
            yield return Record("traffic-bike", "Tamil Nadu Traffic Bike",
                VisualAssetKind.TrafficVehicle, "traffic/bikes", "TN_Traffic_Vehicles");
            yield return Record("traffic-auto", "Tamil Nadu Auto Rickshaw",
                VisualAssetKind.TrafficVehicle, "traffic/autos", "TN_Traffic_Vehicles");
            yield return Record("traffic-truck", "Tamil Nadu Traffic Truck",
                VisualAssetKind.TrafficVehicle, "traffic/trucks", "TN_Traffic_Vehicles");
            yield return Record("traffic-tractor", "Tamil Nadu Traffic Tractor",
                VisualAssetKind.TrafficVehicle, "traffic/tractors", "TN_Traffic_Vehicles");
            yield return Record("traffic-tnstc", "TNSTC Traffic Bus",
                VisualAssetKind.TrafficVehicle, "traffic/buses/tnstc", "TN_Traffic_Vehicles");
            yield return Record("traffic-setc", "SETC Traffic Bus",
                VisualAssetKind.TrafficVehicle, "traffic/buses/setc", "TN_Traffic_Vehicles");

            yield return Record("bus-stand-city-terminal", "City Bus Terminal",
                VisualAssetKind.BusStand, "environment/bus-stands/city-terminal",
                "TN_Environment_Fixed");
            yield return Record("bus-stand-rural", "Rural Bus Stand",
                VisualAssetKind.BusStand, "environment/bus-stands/rural",
                "TN_Environment_Fixed");
            yield return Record("bus-stop-roadside", "Roadside Bus Stop",
                VisualAssetKind.BusStop, "environment/bus-stops/roadside",
                "TN_Environment_Fixed");
            yield return Record("settlement-village", "Tamil Nadu Village Block",
                VisualAssetKind.Village, "environment/settlements/village",
                "TN_Environment_Fixed");
            yield return Record("settlement-city", "Tamil Nadu City Block",
                VisualAssetKind.City, "environment/settlements/city",
                "TN_Environment_Fixed");
            yield return Record("agriculture-mixed", "Tamil Nadu Agriculture Fields",
                VisualAssetKind.Agriculture, "environment/agriculture/mixed-fields",
                "TN_Environment_Fixed");
            yield return Record("farm-coconut", "Coconut Farm",
                VisualAssetKind.CoconutFarm, "environment/agriculture/coconut-farm",
                "TN_Environment_Fixed");
            yield return Record("farm-banana", "Banana Farm",
                VisualAssetKind.BananaFarm, "environment/agriculture/banana-farm",
                "TN_Environment_Fixed");
            yield return Record("farm-paddy", "Paddy Field",
                VisualAssetKind.PaddyField, "environment/agriculture/paddy-field",
                "TN_Environment_Fixed");
            yield return Record("estate-tea", "Nilgiris Tea Estate",
                VisualAssetKind.TeaEstate, "environment/agriculture/nilgiris-tea-estate",
                "TN_Environment_Fixed");
            yield return Record("water-lake", "Tamil Nadu Lake",
                VisualAssetKind.Lake, "environment/water/lake", "TN_Environment_Fixed");
            yield return Record("water-river", "Tamil Nadu River",
                VisualAssetKind.River, "environment/water/river", "TN_Environment_Fixed");
            yield return Record("energy-windmill", "Tamil Nadu Wind Farm Turbine",
                VisualAssetKind.Windmill, "environment/landmarks/windmill",
                "TN_Environment_Fixed");
            yield return Record("service-petrol-bunk", "Tamil Nadu Petrol Bunk",
                VisualAssetKind.PetrolBunk, "environment/services/petrol-bunk",
                "TN_Environment_Fixed");
            yield return Record("service-tea-shop", "Tamil Nadu Tea Shop",
                VisualAssetKind.TeaShop, "environment/services/tea-shop",
                "TN_Environment_Fixed");
            yield return Record("service-hotel", "Tamil Nadu Roadside Hotel",
                VisualAssetKind.Hotel, "environment/services/hotel",
                "TN_Environment_Fixed");
            yield return Record("toll-gate-standard", "Tamil Nadu Toll Gate",
                VisualAssetKind.TollGate, "environment/roads/toll-gate",
                "TN_Environment_Fixed");
            yield return Record("road-speed-breaker", "Road Speed Breaker",
                VisualAssetKind.SpeedBreaker, "environment/roads/speed-breaker",
                "TN_Environment_Fixed");

            foreach (BusRoute route in TamilNaduRouteCatalog.All)
            {
                yield return Record(
                    "route-environment-" + route.Id,
                    route.Origin + " to " + route.Destination + " Environment Segment",
                    VisualAssetKind.RouteEnvironment,
                    "world/tn/routes/" + route.Id,
                    "TN_Route_Packages");
            }

            if (worldCatalog != null && worldCatalog.Routes != null)
            {
                foreach (RouteRecord route in worldCatalog.Routes.Routes)
                {
                    if (route == null || string.IsNullOrWhiteSpace(route.id))
                        continue;
                    yield return Record(
                        "route-environment-" + route.id,
                        route.displayName + " Environment Segment",
                        VisualAssetKind.RouteEnvironment,
                        "world/tn/routes/" + route.id,
                        "TN_Route_Packages");
                }
            }
        }

        private static VisualAssetRecord Record(
            string id,
            string name,
            VisualAssetKind kind,
            string address,
            string group)
        {
            return new VisualAssetRecord
            {
                id = id,
                displayName = name,
                kind = kind,
                address = address,
                addressablesGroup = group,
                readiness = VisualAssetReadiness.AwaitingLicensedSource
            };
        }

        private static void ConfigureAddressables(VisualAssetCatalog catalog)
        {
            AddressableAssetSettings settings =
                AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (settings == null)
                throw new InvalidOperationException(
                    "Addressables could not create project settings.");

            foreach (string groupName in catalog.Assets
                         .Where(record => record != null)
                         .Select(record => record.addressablesGroup)
                         .Distinct())
            {
                if (settings.FindGroup(groupName) != null)
                    continue;

                settings.CreateGroup(
                    groupName,
                    false,
                    false,
                    false,
                    null,
                    typeof(BundledAssetGroupSchema),
                    typeof(ContentUpdateGroupSchema));
            }
            EditorUtility.SetDirty(settings);
        }

        private static void BuildScenes(VisualAssetCatalog catalog)
        {
            foreach (string sceneName in SceneNames)
            {
                Scene scene = EditorSceneManager.NewScene(
                    NewSceneSetup.EmptyScene, NewSceneMode.Single);
                switch (sceneName)
                {
                    case VisualSceneRouter.LoginScene:
                        BuildLoginScene();
                        break;
                    case VisualSceneRouter.MainMenuScene:
                        BuildMainMenuScene();
                        break;
                    case VisualSceneRouter.ProfileScene:
                        BuildProfileScene();
                        break;
                    case VisualSceneRouter.GarageScene:
                        BuildGarageScene();
                        break;
                    case VisualSceneRouter.RouteSelectionScene:
                        BuildRouteSelectionScene();
                        break;
                    case VisualSceneRouter.WorldScene:
                        BuildWorldScene(catalog);
                        break;
                    case VisualSceneRouter.LoadingScene:
                        BuildLoadingScene();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(sceneName), sceneName, null);
                }

                string path = SceneFolder + "/" + sceneName + ".unity";
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new InvalidOperationException("Could not save scene " + path + ".");
            }
        }

        private static void BuildLoginScene()
        {
            GameObject serviceRoot = new GameObject("Persistent Game Systems");
            serviceRoot.AddComponent<AuthManager>();
            serviceRoot.AddComponent<GameSession>();

            Canvas canvas = CreateCanvas("Login UI");
            CreateHeader(canvas.transform, "TAMIL NADU BUS SIMULATOR",
                "Secure sign-in with AWS Cognito");
            Transform content = CreateVerticalPanel(canvas.transform, "Login Actions");
            InputField email = CreateEmailInput(content);
            Text status = CreateLabel(content, "Authentication Status",
                "Restoring sign-in...", 22, 100f);
            Button emailLogin = CreateButton(content, "Email Login", "Continue with email");
            Button signUp = CreateButton(content, "Email Sign Up", "Create email account");
            Button google = CreateButton(content, "Google Sign In", "Continue with Google");
            Button guest = CreateButton(content, "Guest Sign In", "Continue as guest");
            BindAction(emailLogin, SceneActionButton.Action.Login, email);
            BindAction(signUp, SceneActionButton.Action.EmailSignUp, email);
            BindAction(google, SceneActionButton.Action.GoogleLogin);
            BindAction(guest, SceneActionButton.Action.GuestLogin);

            GameObject authUi = new GameObject("Authentication Flow");
            authUi.AddComponent<LoginSceneFlowController>();
            LoginUIController loginUi = authUi.AddComponent<LoginUIController>();
            SetObjectReference(loginUi, "emailInput", email);
            SetObjectReference(loginUi, "statusText", status);
            CreateEventSystem();
        }

        private static void BuildMainMenuScene()
        {
            Canvas canvas = CreateCanvas("Main Menu UI");
            CreateHeader(canvas.transform, "TAMIL NADU BUS SIMULATOR",
                "Explore routes, towns, and terminals across Tamil Nadu");
            Transform content = CreateVerticalPanel(canvas.transform, "Main Menu");
            AddActionButton(content, "Profile", "Driver Profile", SceneActionButton.Action.Profile);
            AddActionButton(content, "Garage", "Garage", SceneActionButton.Action.Garage);
            AddActionButton(content, "Routes", "Select Route", SceneActionButton.Action.RouteSelection);
            AddActionButton(content, "Tamil Nadu World", "Tamil Nadu World",
                SceneActionButton.Action.World);
            AddActionButton(content, "Sign Out", "Sign Out", SceneActionButton.Action.SignOut);
            CreateEventSystem();
        }

        private static void BuildProfileScene()
        {
            Canvas canvas = CreateCanvas("Profile UI");
            CreateHeader(canvas.transform, "DRIVER PROFILE", "Account and local profile");
            Transform content = CreateVerticalPanel(canvas.transform, "Profile Content");
            Text profile = CreateLabel(content, "Profile Summary",
                "Loading authenticated profile...", 24, 180f);
            GameObject view = new GameObject("Profile Presenter");
            ProfileSceneView presenter = view.AddComponent<ProfileSceneView>();
            SetObjectReference(presenter, "profileText", profile);
            AddActionButton(content, "Back", "Main Menu", SceneActionButton.Action.MainMenu);
            AddActionButton(content, "Sign Out", "Sign Out", SceneActionButton.Action.SignOut);
            CreateEventSystem();
        }

        private static void BuildGarageScene()
        {
            Canvas canvas = CreateCanvas("Garage UI");
            CreateHeader(canvas.transform, "GARAGE", "Bus ownership and appearance");
            Transform content = CreateVerticalPanel(canvas.transform, "Garage Content");
            Text status = CreateLabel(content, "Garage Status",
                "Loading garage profile...", 22, 210f);
            GameObject garage = new GameObject("Garage Presenter");
            GarageSceneController controller = garage.AddComponent<GarageSceneController>();
            GarageSceneView presenter = garage.AddComponent<GarageSceneView>();
            GarageController garageRuntime = garage.AddComponent<GarageController>();
            SetObjectReference(
                garageRuntime, "vehicleCatalog",
                AssetDatabase.LoadAssetAtPath<GarageVehicleCatalog>(GarageCatalogPath));
            SetObjectReference(
                garageRuntime, "visualAssetCatalog",
                AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(VisualCatalogPath));
            SetObjectReference(presenter, "statusText", status);

            GameObject offersRoot = new GameObject(
                "Vehicle Offers", typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            offersRoot.transform.SetParent(content, false);
            LayoutElement offersLayout = offersRoot.GetComponent<LayoutElement>();
            offersLayout.flexibleHeight = 1f;
            offersLayout.minHeight = 380f;
            VerticalLayoutGroup offersGroup = offersRoot.GetComponent<VerticalLayoutGroup>();
            offersGroup.spacing = 10f;
            offersGroup.childControlHeight = true;
            offersGroup.childControlWidth = true;
            offersGroup.childForceExpandHeight = false;
            offersGroup.childForceExpandWidth = true;
            Button offerTemplate = CreateButton(
                offersRoot.transform, "Vehicle Offer Template", "Vehicle Offer");
            offerTemplate.gameObject.SetActive(false);
            SetObjectReference(presenter, "offerListRoot", offersRoot.GetComponent<RectTransform>());
            SetObjectReference(presenter, "offerButtonTemplate", offerTemplate);

            AddActionButton(content, "Routes", "Select Route", SceneActionButton.Action.RouteSelection);
            AddActionButton(content, "Back", "Main Menu", SceneActionButton.Action.MainMenu);
            CreateEventSystem();
        }

        private static void BuildRouteSelectionScene()
        {
            Canvas canvas = CreateCanvas("Route Selection UI");
            CreateHeader(canvas.transform, "TAMIL NADU ROUTES", "Only routes in the existing route catalog");
            Transform content = CreateVerticalPanel(canvas.transform, "Route Selection Content");
            Text status = CreateLabel(content, "Route Status", "Loading route progression...", 20, 72f);

            GameObject scrollObject = new GameObject("Route List Scroll View");
            RectTransform scrollRect = scrollObject.AddComponent<RectTransform>();
            scrollObject.transform.SetParent(content, false);
            scrollRect.sizeDelta = new Vector2(0f, 900f);
            LayoutElement scrollLayout = scrollObject.AddComponent<LayoutElement>();
            scrollLayout.flexibleHeight = 1f;
            scrollLayout.minHeight = 560f;
            Image scrollBackground = scrollObject.AddComponent<Image>();
            scrollBackground.color = new Color(0.08f, 0.12f, 0.17f, 0.85f);
            ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;

            GameObject viewportObject = new GameObject("Viewport");
            RectTransform viewport = viewportObject.AddComponent<RectTransform>();
            viewport.SetParent(scrollRect, false);
            Stretch(viewport);
            viewportObject.AddComponent<RectMask2D>();
            scroll.viewport = viewport;

            GameObject listObject = new GameObject("Route List");
            RectTransform listRect = listObject.AddComponent<RectTransform>();
            listRect.SetParent(viewport, false);
            listRect.anchorMin = new Vector2(0f, 1f);
            listRect.anchorMax = new Vector2(1f, 1f);
            listRect.pivot = new Vector2(0.5f, 1f);
            listRect.anchoredPosition = Vector2.zero;
            listRect.sizeDelta = Vector2.zero;
            VerticalLayoutGroup listLayout = listObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 12f;
            listLayout.padding = new RectOffset(14, 14, 14, 14);
            listLayout.childControlHeight = true;
            listLayout.childForceExpandHeight = false;
            listLayout.childForceExpandWidth = true;
            ContentSizeFitter fitter = listObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = listRect;

            Button routeTemplate = CreateButton(listRect, "Route Button Template", "Route");
            routeTemplate.gameObject.SetActive(false);
            GameObject routeSystem = new GameObject("Route Selection Runtime");
            RouteSelectionView routeView = routeSystem.AddComponent<RouteSelectionView>();
            SetObjectReference(routeView, "routeListRoot", listRect);
            SetObjectReference(routeView, "statusText", status);
            SetObjectReference(routeView, "routeButtonTemplate", routeTemplate);

            AddActionButton(content, "Back", "Main Menu", SceneActionButton.Action.MainMenu);
            CreateEventSystem();
        }

        private static void BuildWorldScene(VisualAssetCatalog catalog)
        {
            GameObject worldRoot = new GameObject("Tamil Nadu World Runtime");
            GameObject contentRoot = new GameObject("Addressable World Content Root");
            contentRoot.transform.SetParent(worldRoot.transform, false);
            AddressablePrefabLoader loader = worldRoot.AddComponent<AddressablePrefabLoader>();
            SetObjectReference(loader, "visualAssetCatalog", catalog);
            WorldContentPackageLoader packageLoader =
                worldRoot.AddComponent<WorldContentPackageLoader>();
            SetObjectReference(packageLoader, "visualAssetCatalog", catalog);
            TrafficWorldRuntime trafficRuntime =
                worldRoot.AddComponent<TrafficWorldRuntime>();
            SetObjectReference(
                trafficRuntime, "trafficCatalog",
                AssetDatabase.LoadAssetAtPath<TrafficCatalog>(TrafficCatalogPath));
            SetObjectReference(trafficRuntime, "prefabLoader", loader);
            CreateWorldCameraAndLighting();

            Canvas canvas = CreateCanvas("World Scene UI");
            CreateHeader(canvas.transform, "TAMIL NADU WORLD",
                "World streaming uses licensed, region-specific Addressables content");
            Transform content = CreateVerticalPanel(canvas.transform, "World Package Status");
            Text status = CreateLabel(content, "World Loading Status",
                "Checking route and content packages...", 22, 230f);
            GameObject presenterObject = new GameObject("World Scene Presenter");
            TamilNaduWorldSceneController presenter =
                presenterObject.AddComponent<TamilNaduWorldSceneController>();
            SetObjectReference(presenter, "statusText", status);
            AddActionButton(content, "Route Selection", "Select a Tamil Nadu Route",
                SceneActionButton.Action.RouteSelection);
            AddActionButton(content, "Main Menu", "Main Menu",
                SceneActionButton.Action.MainMenu);
            CreateEventSystem();
        }

        private static void BuildLoadingScene()
        {
            Canvas canvas = CreateCanvas("Loading UI");
            CreateHeader(canvas.transform, "LOADING",
                "Preparing scene services and content");
            Transform content = CreateVerticalPanel(canvas.transform, "Loading Status");
            Text status = CreateLabel(content, "Loading Status Text",
                "Starting...", 22, 100f);
            Slider progress = CreateProgressSlider(content);
            GameObject controllerObject = new GameObject("Loading Scene Controller");
            LoadingSceneController controller =
                controllerObject.AddComponent<LoadingSceneController>();
            SetObjectReference(controller, "statusText", status);
            SetObjectReference(controller, "progressSlider", progress);
        }

        private static Canvas CreateCanvas(string name)
        {
            GameObject canvasObject = new GameObject(
                name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject background = new GameObject(
                "Application Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(canvas.transform, false);
            Stretch(background.GetComponent<RectTransform>());
            background.GetComponent<Image>().color = new Color(0.035f, 0.065f, 0.09f, 1f);

            RectTransform safeArea = new GameObject(
                "Safe Area Content", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(canvas.transform, false);
            safeArea.anchorMin = new Vector2(0.06f, 0.04f);
            safeArea.anchorMax = new Vector2(0.94f, 0.96f);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
            return canvas;
        }

        private static void CreateHeader(Transform canvas, string title, string subtitle)
        {
            Transform panel = CreateVerticalPanel(canvas, "Header");
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.08f, 0.73f);
            panelRect.anchorMax = new Vector2(0.92f, 0.95f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            CreateLabel(panel, "Title", title, 46, 120f);
            CreateLabel(panel, "Subtitle", subtitle, 22, 100f);
        }

        private static Transform CreateVerticalPanel(Transform parent, string name)
        {
            GameObject panel = new GameObject(
                name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.08f, 0.13f);
            rect.anchorMax = new Vector2(0.92f, 0.72f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 20f;
            layout.padding = new RectOffset(18, 18, 18, 18);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            return panel.transform;
        }

        private static Text CreateLabel(
            Transform parent, string name, string text, int fontSize, float height)
        {
            GameObject labelObject = new GameObject(
                name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            labelObject.transform.SetParent(parent, false);
            Text label = labelObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.text = text;
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = false;
            labelObject.GetComponent<LayoutElement>().preferredHeight = height;
            return label;
        }

        private static InputField CreateEmailInput(Transform parent)
        {
            GameObject fieldObject = new GameObject(
                "Email Address", typeof(RectTransform), typeof(Image),
                typeof(InputField), typeof(LayoutElement));
            fieldObject.transform.SetParent(parent, false);
            fieldObject.GetComponent<LayoutElement>().preferredHeight = 88f;
            Image background = fieldObject.GetComponent<Image>();
            background.color = new Color(0.12f, 0.17f, 0.22f, 1f);

            Text text = CreateInputText(fieldObject.transform, "Value", Color.white);
            Text placeholder = CreateInputText(
                fieldObject.transform, "Placeholder", new Color(0.65f, 0.7f, 0.75f));
            placeholder.text = "Email address";
            InputField input = fieldObject.GetComponent<InputField>();
            input.textComponent = text;
            input.placeholder = placeholder;
            input.contentType = InputField.ContentType.EmailAddress;
            return input;
        }

        private static Text CreateInputText(Transform parent, string name, Color color)
        {
            GameObject labelObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(18f, 8f);
            rect.offsetMax = new Vector2(-18f, -8f);
            Text label = labelObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 25;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.supportRichText = false;
            return label;
        }

        private static Button CreateButton(Transform parent, string name, string labelText)
        {
            GameObject buttonObject = new GameObject(
                name, typeof(RectTransform), typeof(Image), typeof(Button),
                typeof(LayoutElement));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.GetComponent<LayoutElement>().preferredHeight = 92f;
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.12f, 0.42f, 0.55f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.42f, 0.55f, 1f);
            colors.highlightedColor = new Color(0.17f, 0.53f, 0.67f, 1f);
            colors.pressedColor = new Color(0.08f, 0.31f, 0.42f, 1f);
            colors.disabledColor = new Color(0.22f, 0.26f, 0.29f, 0.8f);
            button.colors = colors;

            Text label = CreateButtonText(buttonObject.transform, labelText);
            label.raycastTarget = false;
            return button;
        }

        private static Text CreateButtonText(Transform parent, string value)
        {
            GameObject labelObject = new GameObject(
                "Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            Stretch(labelObject.GetComponent<RectTransform>());
            Text label = labelObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 28;
            label.fontStyle = FontStyle.Bold;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = value;
            label.supportRichText = false;
            return label;
        }

        private static Slider CreateProgressSlider(Transform parent)
        {
            GameObject sliderObject = new GameObject(
                "Loading Progress", typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            sliderObject.transform.SetParent(parent, false);
            sliderObject.GetComponent<LayoutElement>().preferredHeight = 42f;
            GameObject background = new GameObject(
                "Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(sliderObject.transform, false);
            Stretch(background.GetComponent<RectTransform>());
            background.GetComponent<Image>().color = new Color(0.14f, 0.2f, 0.24f);
            GameObject fillArea = new GameObject(
                "Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderObject.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>());
            RectTransform fillRect = fillArea.GetComponent<RectTransform>();
            fillRect.offsetMin = new Vector2(5f, 5f);
            fillRect.offsetMax = new Vector2(-5f, -5f);
            GameObject fill = new GameObject(
                "Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill.GetComponent<RectTransform>());
            Image fillImage = fill.GetComponent<Image>();
            fillImage.color = new Color(0.19f, 0.68f, 0.53f);
            Slider slider = sliderObject.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.targetGraphic = fillImage;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.interactable = false;
            return slider;
        }

        private static void CreateWorldCameraAndLighting()
        {
            GameObject cameraObject = new GameObject("World Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.065f, 0.09f, 1f);
            camera.fieldOfView = 60f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = new Vector3(0f, 20f, -35f);
            cameraObject.transform.rotation = Quaternion.Euler(12f, 0f, 0f);

            GameObject lightObject = new GameObject("World Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            lightObject.transform.rotation = Quaternion.Euler(45f, 25f, 0f);
            RenderSettings.sun = light;
        }

        private static void AddActionButton(
            Transform parent,
            string objectName,
            string label,
            SceneActionButton.Action action)
        {
            BindAction(CreateButton(parent, objectName, label), action);
        }

        private static void BindAction(
            Button button,
            SceneActionButton.Action action,
            InputField emailInput = null)
        {
            SceneActionButton handler = button.gameObject.AddComponent<SceneActionButton>();
            handler.Configure(action, emailInput);
        }

        private static void CreateEventSystem()
        {
            GameObject eventSystem = new GameObject(
                "EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetAsLastSibling();
        }

        private static void SetObjectReference(
            UnityEngine.Object target, string propertyName, UnityEngine.Object reference)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException(
                    "Serialized reference field not found: " + propertyName);
            property.objectReferenceValue = reference;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (existing.path != SceneFolder + "/" + VisualSceneRouter.LoginScene + ".unity" &&
                    !SceneNames.Any(name =>
                        existing.path == SceneFolder + "/" + name + ".unity"))
                    scenes.Add(existing);
            }

            scenes.Insert(0, new EditorBuildSettingsScene(
                SceneFolder + "/" + VisualSceneRouter.LoginScene + ".unity", true));
            foreach (string sceneName in SceneNames.Where(name =>
                         name != VisualSceneRouter.LoginScene))
                scenes.Add(new EditorBuildSettingsScene(
                    SceneFolder + "/" + sceneName + ".unity", true));

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureSeparateBootstrapServiceRoot()
        {
            const string bootstrapPath = "Assets/Scenes/Bootstrap.unity";
            if (!System.IO.File.Exists(bootstrapPath))
                throw new InvalidOperationException(
                    "Bootstrap scene is missing; the visual builder will not recreate it.");

            Scene scene = EditorSceneManager.OpenScene(
                bootstrapPath, OpenSceneMode.Additive);
            GameObject systems = scene.GetRootGameObjects()
                .FirstOrDefault(root => root.name == "Game Systems");
            if (systems == null)
                throw new InvalidOperationException(
                    "Bootstrap has no Game Systems root; no scene objects were rebuilt.");

            AuthManager existingAuth = systems.GetComponent<AuthManager>();
            GameSession existingSession = systems.GetComponent<GameSession>();
            GameObject serviceRoot = scene.GetRootGameObjects()
                .FirstOrDefault(root => root.name == "Persistent Game Services");

            if (existingAuth == null && existingSession == null)
            {
                if (serviceRoot == null)
                    throw new InvalidOperationException(
                        "Bootstrap has neither co-located services nor the expected " +
                        "Persistent Game Services root.");
                return;
            }

            if (serviceRoot == null)
            {
                serviceRoot = new GameObject("Persistent Game Services");
                SceneManager.MoveGameObjectToScene(serviceRoot, scene);
            }

            if (existingAuth != null)
            {
                AuthManager movedAuth = serviceRoot.GetComponent<AuthManager>();
                if (movedAuth == null)
                    movedAuth = serviceRoot.AddComponent<AuthManager>();
                EditorUtility.CopySerialized(existingAuth, movedAuth);
                Undo.DestroyObjectImmediate(existingAuth);
            }

            if (existingSession != null)
            {
                GameSession movedSession = serviceRoot.GetComponent<GameSession>();
                if (movedSession == null)
                    movedSession = serviceRoot.AddComponent<GameSession>();
                EditorUtility.CopySerialized(existingSession, movedSession);
                Undo.DestroyObjectImmediate(existingSession);

                SessionHud hud = systems.GetComponent<SessionHud>();
                if (hud != null)
                    SetObjectReference(hud, "session", movedSession);
                ConductorRuntime conductor = systems.GetComponent<ConductorRuntime>();
                if (conductor != null)
                    SetObjectReference(conductor, "gameSession", movedSession);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, bootstrapPath))
                throw new InvalidOperationException(
                    "Unity could not save the preserved Bootstrap scene services.");
            EditorSceneManager.CloseScene(scene, false);
        }

        private static void EnsureFolderTree(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent))
                throw new DirectoryNotFoundException("Unity asset folder does not exist: " + parent);
            string target = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(target))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
