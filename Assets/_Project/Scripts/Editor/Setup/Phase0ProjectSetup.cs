using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ thiết lập Phase 0 (CLAUDE.md – Roadmap 0.2 & 0.4):
    ///  - 0.2: Dựng cấu trúc thư mục Assets/_Project/ và gỡ template mẫu của Unity.
    ///  - 0.4: Tạo URP 2D Renderer + Pipeline Asset cho pixel art, gán cho mọi Quality level,
    ///         tạo scene Sandbox có Pixel Perfect Camera (PPU 16, 480x270).
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Run Phase 0 (0.2 + 0.4).
    /// Idempotent: chạy lại nhiều lần không tạo trùng asset.
    /// </summary>
    public static class Phase0ProjectSetup
    {
        private const string MenuRoot = "SecretMission/Setup/";

        private const string ProjectRoot = "Assets/_Project";
        private const string SettingsFolder = ProjectRoot + "/Settings";
        private const string InputFolder = ProjectRoot + "/Input";
        private const string RendererDataPath = SettingsFolder + "/Renderer2D_PixelArt.asset";
        private const string PipelineAssetPath = SettingsFolder + "/URP_2D_PixelArt.asset";
        private const string SandboxScenePath = ProjectRoot + "/Scenes/_Sandbox/Sandbox_Main.unity";

        private const string LegacySettingsFolder = "Assets/Settings";
        private const string LegacyRendererPath = LegacySettingsFolder + "/PC_Renderer.asset";

        // Tiêu chuẩn pixel art – CLAUDE.md mục 5.4
        private const int AssetsPixelsPerUnit = 16;
        private const int ReferenceResolutionX = 480;
        private const int ReferenceResolutionY = 270;

        private const string GitKeepFileName = ".gitkeep";

        /// <summary>Cây thư mục theo CLAUDE.md mục 5.1 (chỉ cần liệt kê thư mục lá).</summary>
        private static readonly string[] ProjectFolders =
        {
            "Art/Characters/Player",
            "Art/Characters/Enemies",
            "Art/Environment/Tilesets",
            "Art/Environment/Props",
            "Art/Environment/Backgrounds",
            "Art/VFX",
            "Art/UI",
            "Animations/Player",
            "Animations/Enemies",
            "Audio/BGM",
            "Audio/SFX",
            "Audio/Ambience",
            "Audio/Mixers",
            "Data/Player",
            "Data/Enemies",
            "Data/Items",
            "Data/Levels",
            "Data/Events",
            "Input",
            "Materials",
            "Prefabs/Player",
            "Prefabs/Enemies",
            "Prefabs/Environment",
            "Prefabs/Traps",
            "Prefabs/Items",
            "Prefabs/VFX",
            "Prefabs/UI",
            "Prefabs/Systems",
            "Scenes/Stages",
            "Scenes/_Sandbox",
            "Scripts/Core",
            "Scripts/Gameplay/Player/States",
            "Scripts/Gameplay/Enemies/States",
            "Scripts/Gameplay/Combat",
            "Scripts/Gameplay/Items",
            "Scripts/Gameplay/Traps",
            "Scripts/Gameplay/Level",
            "Scripts/UI",
            "Scripts/Data",
            "Scripts/Editor",
            "Settings",
            "Tests/EditMode",
            "Tests/PlayMode",
        };

        private static readonly string[] RootFolders = { "Assets/Plugins", "Assets/ThirdParty" };

        /// <summary>Asset mẫu của template URP 3D – sẽ bị xóa.</summary>
        private static readonly string[] TemplateAssetsToDelete =
        {
            "Assets/TutorialInfo",
            "Assets/Readme.asset",
            "Assets/Scenes",
            LegacySettingsFolder + "/PC_RPAsset.asset",
            LegacySettingsFolder + "/PC_Renderer.asset",
            LegacySettingsFolder + "/Mobile_RPAsset.asset",
            LegacySettingsFolder + "/Mobile_Renderer.asset",
            LegacySettingsFolder + "/SampleSceneProfile.asset",
        };

        /// <summary>Asset còn dùng được – di chuyển (giữ GUID) vào _Project.</summary>
        private static readonly (string From, string To)[] AssetsToMove =
        {
            (LegacySettingsFolder + "/DefaultVolumeProfile.asset", SettingsFolder + "/DefaultVolumeProfile.asset"),
            (LegacySettingsFolder + "/UniversalRenderPipelineGlobalSettings.asset", SettingsFolder + "/UniversalRenderPipelineGlobalSettings.asset"),
            ("Assets/InputSystem_Actions.inputactions", InputFolder + "/InputSystem_Actions.inputactions"),
        };

        // ───────────────────────────── Menu ─────────────────────────────

        [MenuItem(MenuRoot + "Run Phase 0 (0.2 + 0.4)", priority = 0)]
        private static void RunAll()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "SecretMission – Phase 0 Setup",
                "Thao tác này sẽ:\n\n" +
                "• Tạo cấu trúc Assets/_Project/\n" +
                "• Tạo URP 2D Renderer (pixel art) và gán cho mọi Quality level\n" +
                "• Tạo scene Sandbox_Main với Pixel Perfect Camera\n" +
                "• XÓA template mẫu: TutorialInfo, Readme, SampleScene, PC/Mobile RP assets\n\n" +
                "Hãy commit/backup trước khi chạy. Tiếp tục?",
                "Chạy", "Hủy");

            if (!confirmed || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            CreateFolderStructure();
            SetupUrp2DRenderer();
            CreateSandboxScene();
            RemoveUnityTemplates();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SecretMission] Phase 0 (0.2 + 0.4) hoàn tất. Kiểm tra Console để xem chi tiết.");
        }

        [MenuItem(MenuRoot + "Steps/1. Create Folder Structure", priority = 20)]
        private static void CreateFolderStructure()
        {
            foreach (string relative in ProjectFolders)
            {
                string path = $"{ProjectRoot}/{relative}";
                EnsureFolder(path);
                EnsureGitKeep(path);
            }

            foreach (string path in RootFolders)
            {
                EnsureFolder(path);
                EnsureGitKeep(path);
            }

            AssetDatabase.Refresh();
            Debug.Log("[SecretMission] ✔ Đã tạo cấu trúc thư mục Assets/_Project/.");
        }

        [MenuItem(MenuRoot + "Steps/2. Setup URP 2D Renderer", priority = 21)]
        private static void SetupUrp2DRenderer()
        {
            EnsureFolder(SettingsFolder);

            Renderer2DData rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererDataPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(rendererData, RendererDataPath);
                AssignPostProcessData(rendererData);
                Debug.Log($"[SecretMission] ✔ Tạo 2D Renderer: {RendererDataPath}");
            }

            UniversalRenderPipelineAsset pipelineAsset =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipelineAsset == null)
            {
                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                // Pixel art: tắt MSAA (gây viền mờ), render scale 1:1.
                pipelineAsset.msaaSampleCount = 1;
                pipelineAsset.renderScale = 1f;
                AssetDatabase.CreateAsset(pipelineAsset, PipelineAssetPath);
                Debug.Log($"[SecretMission] ✔ Tạo URP Pipeline Asset: {PipelineAssetPath}");
            }

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;

            int originalLevel = QualitySettings.GetQualityLevel();
            string[] levelNames = QualitySettings.names;
            for (int i = 0; i < levelNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipelineAsset;
            }
            QualitySettings.SetQualityLevel(originalLevel, false);

            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(pipelineAsset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SecretMission] ✔ Gán URP 2D cho Graphics Settings và {levelNames.Length} Quality level ({string.Join(", ", levelNames)}).");
        }

        [MenuItem(MenuRoot + "Steps/3. Create Sandbox Scene", priority = 22)]
        private static void CreateSandboxScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SandboxScenePath) != null)
            {
                EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
                SetBuildScenes();
                Debug.Log($"[SecretMission] Scene đã tồn tại, chỉ mở lại: {SandboxScenePath}");
                return;
            }

            EnsureFolder(Path.GetDirectoryName(SandboxScenePath)?.Replace('\\', '/'));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Hierarchy chuẩn – CLAUDE.md mục 5.2
            Transform systems = CreateSeparator("--- SYSTEMS ---");
            Transform environment = CreateSeparator("--- ENVIRONMENT ---");
            Transform entities = CreateSeparator("--- ENTITIES ---");
            CreateSeparator("--- UI ---");
            CreateSeparator("--- AUDIO ---");

            Transform cameraRig = CreateChild("CameraRig", systems);
            CreateMainCamera(cameraRig);
            CreateGlobalLight(systems);
            CreateTilemapGrid(environment);
            CreateChild("PlayerSpawn", entities);

            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            SetBuildScenes();
            Debug.Log($"[SecretMission] ✔ Tạo scene: {SandboxScenePath}");
        }

        [MenuItem(MenuRoot + "Steps/4. Remove Unity Templates", priority = 23)]
        private static void RemoveUnityTemplates()
        {
            // Bảo đảm không còn tham chiếu tới RP asset cũ trước khi xóa.
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset current)
                || AssetDatabase.GetAssetPath(current) != PipelineAssetPath)
            {
                Debug.LogError("[SecretMission] Hãy chạy bước 2 (Setup URP 2D Renderer) trước khi xóa template.");
                return;
            }

            if (SceneManager.GetActiveScene().path.StartsWith("Assets/Scenes/"))
            {
                Debug.LogError("[SecretMission] SampleScene đang mở. Hãy chạy bước 3 (Create Sandbox Scene) trước.");
                return;
            }

            foreach ((string from, string to) in AssetsToMove)
            {
                if (!AssetExists(from) || AssetExists(to))
                {
                    continue;
                }

                EnsureFolder(Path.GetDirectoryName(to)?.Replace('\\', '/'));
                string error = AssetDatabase.MoveAsset(from, to);
                if (string.IsNullOrEmpty(error))
                {
                    Debug.Log($"[SecretMission] ✔ Di chuyển {from} → {to}");
                }
                else
                {
                    Debug.LogWarning($"[SecretMission] Không thể di chuyển {from}: {error}");
                }
            }

            foreach (string path in TemplateAssetsToDelete)
            {
                if (AssetExists(path) && AssetDatabase.DeleteAsset(path))
                {
                    Debug.Log($"[SecretMission] ✔ Xóa template: {path}");
                }
            }

            if (AssetDatabase.IsValidFolder(LegacySettingsFolder)
                && AssetDatabase.FindAssets(string.Empty, new[] { LegacySettingsFolder }).Length == 0)
            {
                AssetDatabase.DeleteAsset(LegacySettingsFolder);
            }

            AssetDatabase.SaveAssets();
        }

        // ───────────────────────────── Scene helpers ─────────────────────────────

        private static Transform CreateSeparator(string name) => new GameObject(name).transform;

        private static Transform CreateChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static void CreateMainCamera(Transform parent)
        {
            Transform cameraTransform = CreateChild("Main Camera", parent);
            cameraTransform.localPosition = new Vector3(0f, 0f, -10f);

            GameObject cameraObject = cameraTransform.gameObject;
            cameraObject.tag = "MainCamera";

            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = ReferenceResolutionY / (2f * AssetsPixelsPerUnit);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.06f, 0.11f); // Màu đêm Edo – chàm đậm

            cameraObject.AddComponent<AudioListener>();

            var pixelPerfect = cameraObject.AddComponent<PixelPerfectCamera>();
            pixelPerfect.assetsPPU = AssetsPixelsPerUnit;
            pixelPerfect.refResolutionX = ReferenceResolutionX;
            pixelPerfect.refResolutionY = ReferenceResolutionY;
        }

        private static void CreateGlobalLight(Transform parent)
        {
            Transform lightTransform = CreateChild("GlobalLight2D", parent);
            var light = lightTransform.gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        private static void CreateTilemapGrid(Transform parent)
        {
            Transform grid = CreateChild("Grid", parent);
            grid.gameObject.AddComponent<Grid>();

            CreateTilemap("Tilemap_Background", grid);

            GameObject ground = CreateTilemap("Tilemap_Ground", grid);
            var body = ground.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var composite = ground.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            var tilemapCollider = ground.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            CreateTilemap("Tilemap_Foreground", grid);
        }

        private static GameObject CreateTilemap(string name, Transform grid)
        {
            GameObject tilemapObject = CreateChild(name, grid).gameObject;
            tilemapObject.AddComponent<Tilemap>();
            tilemapObject.AddComponent<TilemapRenderer>();
            return tilemapObject;
        }

        private static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SandboxScenePath, true) };
        }

        // ───────────────────────────── Asset helpers ─────────────────────────────

        /// <summary>
        /// Renderer2DData tạo bằng CreateInstance chưa có PostProcessData.
        /// Ưu tiên lấy từ renderer cũ của template, nếu không có thì tìm asset mặc định của URP.
        /// </summary>
        private static void AssignPostProcessData(Renderer2DData rendererData)
        {
            var target = new SerializedObject(rendererData);
            SerializedProperty targetProperty = FindObjectReferenceOfType(target, "PostProcessData");
            if (targetProperty == null || targetProperty.objectReferenceValue != null)
            {
                return;
            }

            Object postProcessData = null;

            var legacyRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(LegacyRendererPath);
            if (legacyRenderer != null)
            {
                SerializedProperty legacyProperty =
                    FindObjectReferenceOfType(new SerializedObject(legacyRenderer), "PostProcessData");
                postProcessData = legacyProperty?.objectReferenceValue;
            }

            if (postProcessData == null)
            {
                string[] guids = AssetDatabase.FindAssets(
                    "t:PostProcessData",
                    new[] { "Packages/com.unity.render-pipelines.universal" });
                if (guids.Length > 0)
                {
                    postProcessData = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }

            if (postProcessData == null)
            {
                Debug.LogWarning("[SecretMission] Không tìm thấy PostProcessData – hãy gán thủ công trong Renderer2D_PixelArt.");
                return;
            }

            targetProperty.objectReferenceValue = postProcessData;
            target.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty FindObjectReferenceOfType(SerializedObject serializedObject, string typeName)
        {
            SerializedProperty iterator = serializedObject.GetIterator();
            while (iterator.Next(true))
            {
                if (iterator.propertyType == SerializedPropertyType.ObjectReference
                    && iterator.type.Contains(typeName))
                {
                    return iterator.Copy();
                }
            }
            return null;
        }

        private static bool AssetExists(string path) =>
            AssetDatabase.IsValidFolder(path)
            || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets));

        private static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Git không lưu thư mục rỗng – .gitkeep (Unity bỏ qua file bắt đầu bằng dấu chấm).</summary>
        private static void EnsureGitKeep(string assetFolderPath)
        {
            string fullPath = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, assetFolderPath, GitKeepFileName);
            if (!File.Exists(fullPath))
            {
                File.WriteAllText(fullPath, string.Empty);
            }
        }
    }
}
