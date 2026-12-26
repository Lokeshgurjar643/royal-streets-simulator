using BharatDrive.AI;
using BharatDrive.Audio;
using BharatDrive.CameraRig;
using BharatDrive.Gameplay;
using BharatDrive.UI;
using BharatDrive.Vehicle;
using BharatDrive.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BharatDrive.Core
{
    /// <summary>
    /// Root scene bootstrapper wiring the 4 km × 4 km 8-district Jaipur world,
    /// chunk streamer, traffic signals, LHD traffic AI, pedestrians, missions,
    /// world interactions, rain VFX, procedural audio, localization, camera, and uGUI HUD.
    /// </summary>
    public class BharatDriveBootstrap : MonoBehaviour
    {
        [Tooltip("Referenced URP Lit material asset so Unity never strips the shader in WebGL builds.")]
        public Material baseLitMaterial;

        [Tooltip("Referenced URP Cutout Lit material asset so Unity never strips _ALPHATEST_ON in WebGL builds.")]
        public Material baseCutoutLitMaterial;

        [Tooltip("Referenced animated Water material so Unity never strips BharatDrive/JaipurWater in WebGL builds.")]
        public Material baseWaterMaterial;

        [Tooltip("Referenced Volumetric Beam material so Unity never strips BharatDrive/VolumetricLightBeam in WebGL builds.")]
        public Material baseVolumetricBeamMaterial;

        [Tooltip("Registry of imported GLB vehicle & character prefabs.")]
        public VehicleAssetRegistry vehicleRegistry;

        private void Start()
        {
            Application.targetFrameRate = -1;
            Physics.defaultSolverIterations = 4;
            Physics.defaultSolverVelocityIterations = 1;
            Time.fixedDeltaTime = 0.02f;

            ProceduralTextureLibrary.ClearCache();
            if (baseLitMaterial != null) ProceduralTextureLibrary.SetBaseLitTemplate(baseLitMaterial);
            if (baseCutoutLitMaterial != null) ProceduralTextureLibrary.SetBaseCutoutTemplate(baseCutoutLitMaterial);
            if (baseWaterMaterial != null) ProceduralTextureLibrary.SetBaseWaterTemplate(baseWaterMaterial);
            if (baseVolumetricBeamMaterial != null) ProceduralTextureLibrary.SetBaseBeamTemplate(baseVolumetricBeamMaterial);
            if (vehicleRegistry != null) VehicleFactory.Registry = vehicleRegistry;

            var gm = GetComponent<GameManager>() ?? gameObject.AddComponent<GameManager>();
            if (LocalizationManager.Instance == null) gameObject.AddComponent<LocalizationManager>();

            var chunks = gameObject.AddComponent<WorldChunkManager>();
            var world = gameObject.AddComponent<JaipurWorldBuilder>();
            world.BuildCity();

            var signals = gameObject.AddComponent<TrafficSignalController>();
            signals.Initialize(world.SignalPositions);

            // Spawn hero Thar SUV FIRST on Indian left-hand lane (+Z when heading East +X) toward Ram Niwas & Albert Hall
            string initialVehicle = (gm.SaveData != null && !string.IsNullOrEmpty(gm.SaveData.selectedVehicleId)) ? gm.SaveData.selectedVehicleId : "suv";
            if (initialVehicle == "hatchback") initialVehicle = "suv";
            var player = VehicleFactory.CreatePlayerVehicle(initialVehicle, new Vector3(195f, 0.25f, 4.5f), 90f);
            gm.ActiveVehicle = player;

            var traffic = gameObject.AddComponent<TrafficManager>();
            traffic.SpawnTraffic();

            var peds = gameObject.AddComponent<PedestrianManager>();
            peds.SpawnCrowd();

            gameObject.AddComponent<MissionManager>();
            var interactor = gameObject.AddComponent<WorldInteractor>();
            interactor.Coins = world.CollectibleCoins;

            var env = gameObject.AddComponent<EnvironmentController>();
            env.roadMaterial = world.RoadMat;
            env.skyboxMaterial = RenderSettings.skybox;
            env.reflectionProbe = FindAnyObjectByType<ReflectionProbe>();
            env.streetLights = world.StreetLights.ToArray();
            env.sunLight = FindAnyObjectByType<Light>();
            env.CreateRainSystem();

            var audio = gameObject.AddComponent<GameAudioManager>();
            audio.vehicle = player;

            var mainCam = Camera.main;
            VehicleCameraRig rig = null;
            if (mainCam != null)
            {
                rig = mainCam.GetComponent<VehicleCameraRig>() ?? mainCam.gameObject.AddComponent<VehicleCameraRig>();
                rig.target = player;
                mainCam.farClipPlane = 2600f;
                if (Application.platform == RuntimePlatform.WebGLPlayer)
                {
                    bool isMobile = Application.isMobilePlatform || Screen.width <= 1024;
                    var uac = mainCam.GetComponent<UniversalAdditionalCameraData>();
                    if (uac != null)
                    {
                        // Desktop WebGL enjoys Color Grading + Motion Blur; mobile phones prioritize smooth high FPS
                        uac.renderPostProcessing = !isMobile;
                        uac.antialiasing = AntialiasingMode.None;
                    }
                    var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                    if (urp != null && isMobile)
                        urp.renderScale = 0.85f;
                }
            }

            var hud = gameObject.AddComponent<DrivingHudUI>();
            hud.envController = env;
            hud.cameraRig = rig;
            hud.interactor = interactor;
            hud.chunkManager = chunks;
            hud.BuildUI();
        }
    }
}
