using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Auth;
using TamilNaduBusSimulator.UI;
using TamilNaduBusSimulator.Vehicle;
using TamilNaduBusSimulator.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TamilNaduBusSimulator.Editor
{
    public static class StarterSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        [MenuItem("Tamil Nadu Bus Simulator/Create Starter Scene")]
        public static void CreateStarterScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder("Assets/Scenes");
            ConfigureUrp();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateRoad();
            GameObject busObject = CreateBus();
            CreateCamera(busObject.transform);
            Light sun = CreateSun();

            GameObject persistentServices = new GameObject("Persistent Game Services");
            persistentServices.AddComponent<AuthManager>();
            GameSession session = persistentServices.AddComponent<GameSession>();

            GameObject gameSystems = new GameObject("Game Systems");
            WorldConditionsController world = gameSystems.AddComponent<WorldConditionsController>();
            SerializedObject worldSerialized = new SerializedObject(world);
            worldSerialized.FindProperty("sun").objectReferenceValue = sun;
            worldSerialized.ApplyModifiedPropertiesWithoutUndo();

            SessionHud hud = gameSystems.AddComponent<SessionHud>();
            SerializedObject hudSerialized = new SerializedObject(hud);
            hudSerialized.FindProperty("session").objectReferenceValue = session;
            hudSerialized.FindProperty("bus").objectReferenceValue = busObject.GetComponent<BusVehicleController>();
            hudSerialized.FindProperty("world").objectReferenceValue = world;
            hudSerialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            List<EditorBuildSettingsScene> buildScenes =
                EditorBuildSettings.scenes.ToList();
            int bootstrapIndex = buildScenes.FindIndex(scene => scene.path == ScenePath);
            if (bootstrapIndex >= 0)
                buildScenes[bootstrapIndex] = new EditorBuildSettingsScene(ScenePath, true);
            else
                buildScenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Created " + ScenePath + ". Open this scene and press Play to run the prototype.");
        }

        private static void CreateRoad()
        {
            GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Prototype Road";
            road.transform.position = new Vector3(0f, -0.15f, 18f);
            road.transform.localScale = new Vector3(12f, 0.3f, 1000f);
            road.GetComponent<Renderer>().sharedMaterial = CreateMaterial("PrototypeRoad", new Color(0.19f, 0.2f, 0.2f));

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Prototype Ground";
            ground.transform.position = new Vector3(0f, -0.45f, 18f);
            ground.transform.localScale = new Vector3(200f, 0.3f, 1100f);
            ground.GetComponent<Renderer>().sharedMaterial = CreateMaterial("PrototypeGround", new Color(0.28f, 0.38f, 0.23f));
        }

        private static GameObject CreateBus()
        {
            GameObject bus = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bus.name = "Prototype Bus";
            bus.transform.position = new Vector3(0f, 1.15f, 0f);
            bus.transform.localScale = new Vector3(2.5f, 2.5f, 7f);
            bus.GetComponent<Renderer>().sharedMaterial = CreateMaterial("PrototypeBus", new Color(0.78f, 0.24f, 0.12f));

            Rigidbody body = bus.AddComponent<Rigidbody>();
            body.mass = 7000f;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            bus.AddComponent<BusVehicleController>();
            return bus;
        }

        private static void CreateCamera(Transform bus)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 65f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = bus.position + new Vector3(0f, 4f, -9f);
            cameraObject.transform.LookAt(bus.position + new Vector3(0f, 1f, 7f));
            cameraObject.AddComponent<CameraFollow>().SetTarget(bus);
        }

        private static Light CreateSun()
        {
            GameObject sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sunObject.transform.rotation = Quaternion.Euler(50f, 155f, 0f);
            RenderSettings.sun = sun;
            return sun;
        }

        private static Material CreateMaterial(string materialName, Color color)
        {
            EnsureFolder("Assets/Materials");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                throw new InvalidOperationException("No compatible material shader is available.");

            Material material = new Material(shader);
            material.name = materialName;
            material.color = color;
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Materials/" + materialName + ".mat");
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void ConfigureUrp()
        {
            UniversalRenderPipelineAsset existingPipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                    "Assets/Settings/TamilNaduUniversalRenderPipeline.asset");
            if (existingPipeline != null)
            {
                GraphicsSettings.defaultRenderPipeline = existingPipeline;
                QualitySettings.renderPipeline = existingPipeline;
                return;
            }

            if (GraphicsSettings.defaultRenderPipeline != null)
                throw new InvalidOperationException("A different render pipeline is already configured.");

            EnsureFolder("Assets/Settings");
            const string rendererPath = "Assets/Settings/TamilNaduRenderer.asset";
            ScriptableRendererData rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath);
            if (rendererData == null)
            {
                UniversalRenderPipelineAsset defaultPipeline = UniversalRenderPipelineAsset.Create();
                try
                {
                    ScriptableRendererData builtinRendererData =
                        defaultPipeline.LoadBuiltinRendererData();
                    if (builtinRendererData == null)
                        throw new InvalidOperationException(
                            "URP could not create its default renderer data.");

                    rendererData = UnityEngine.Object.Instantiate(builtinRendererData);
                    rendererData.name = "TamilNaduRenderer";
                    AssetDatabase.CreateAsset(rendererData, rendererPath);
                }
                catch
                {
                    if (rendererData != null && !AssetDatabase.Contains(rendererData))
                        UnityEngine.Object.DestroyImmediate(rendererData);
                    throw;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(defaultPipeline);
                }
            }

            UniversalRenderPipelineAsset pipeline =
                UniversalRenderPipelineAsset.Create(rendererData);
            pipeline.name = "TamilNaduUniversalRenderPipeline";
            AssetDatabase.CreateAsset(pipeline, "Assets/Settings/TamilNaduUniversalRenderPipeline.asset");
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string folder = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
