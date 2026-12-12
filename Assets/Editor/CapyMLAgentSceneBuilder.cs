using System.IO;
using System.Linq;
using CapyML;
using Unity.InferenceEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor builder 1-klik untuk membuat scene Unity ML-Agents (Assets/Scenes/MLAgentArena.unity)
/// dengan 9 arena paralel bertema CapyConquest (Kapi + Yuzu + Goo) serta auto-assign model .onnx.
/// </summary>
public static class CapyMLAgentSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/MLAgentArena.unity";
    public const string ModelFolder = "Assets/MLModels";
    private const int GridCount = 3; // 3x3 = 9 arena paralel
    private const float ArenaSpacing = 18f;
    private const float ArenaHalfExtent = 6.2f;

    [MenuItem("Capy Conquest/8. Build ML-Agents Scene (MLAgentArena)")]
    public static void BuildMLAgentScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lighting
        GameObject lightObj = new GameObject("Directional Light");
        Light dirLight = lightObj.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.intensity = 1.25f;
        dirLight.color = new Color(1f, 0.96f, 0.88f);
        dirLight.shadows = LightShadows.Soft;
        lightObj.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        // Main Camera + HUD
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.11f, 0.14f, 1f);
        cam.fieldOfView = 45f;
        camObj.AddComponent<AudioListener>();

        MLAgentHUD hud = camObj.AddComponent<MLAgentHUD>();

        // Shared Materials (disimpan sebagai asset .mat agar tidak hilang/magenta saat scene dibuka ulang)
        Material floorMat = CreateSavedMaterial("MLArena_Floor", new Color(0.20f, 0.25f, 0.22f, 1f));
        Material wallMat = CreateSavedMaterial("MLArena_Wall", new Color(0.14f, 0.17f, 0.21f, 1f));
        Material yuzuMat = CreateSavedMaterial("MLArena_Yuzu", new Color(1.00f, 0.82f, 0.12f, 1f));
        Material leafMat = CreateSavedMaterial("MLArena_Leaf", new Color(0.22f, 0.72f, 0.28f, 1f));
        Material capyFallbackMat = CreateSavedMaterial("MLArena_Capy", new Color(0.72f, 0.48f, 0.28f, 1f));
        Material gooFallbackMat = CreateSavedMaterial("MLArena_Goo", new Color(0.85f, 0.22f, 0.35f, 1f));

        GameObject kapiModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Kapi.fbx");
        GameObject gooModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Goo.fbx");

        GameObject arenasRoot = new GameObject("TrainingArenas");
        Transform[] centers = new Transform[GridCount * GridCount];

        float offset = (GridCount - 1) * 0.5f * ArenaSpacing;
        int idx = 0;

        for (int gz = 0; gz < GridCount; gz++)
        {
            for (int gx = 0; gx < GridCount; gx++)
            {
                Vector3 centerPos = new Vector3(gx * ArenaSpacing - offset, 0f, gz * ArenaSpacing - offset);
                GameObject arena = BuildSingleArena(
                    $"Arena_{idx + 1}",
                    centerPos,
                    arenasRoot.transform,
                    floorMat,
                    wallMat,
                    yuzuMat,
                    leafMat,
                    capyFallbackMat,
                    gooFallbackMat,
                    kapiModel,
                    gooModel
                );
                centers[idx] = arena.transform;
                idx++;
            }
        }

        hud.arenaCenters = centers;

        // Jika model CapyCollector.onnx sudah tersedia di Assets/MLModels, otomatis pasang dalam mode InferenceOnly
        ModelAsset existingModel = AssetDatabase.LoadAssetAtPath<ModelAsset>($"{ModelFolder}/CapyCollector.onnx");
        if (existingModel != null)
        {
            AssignModelToSceneAgents(existingModel, BehaviorType.InferenceOnly);
        }

        // Pastikan folder Scenes ada lalu simpan scene & daftarkan ke Build Settings
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureSceneInBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[CapyML] Scene ML-Agents berhasil dibuat di {ScenePath} ({centers.Length} arena paralel, model={(existingModel != null ? existingModel.name : "none")}).");
    }

    public static void OpenAndPlayMLArena()
    {
        if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, ScenePath)))
            BuildMLAgentScene();
        else
            EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.delayCall += () =>
        {
            EditorApplication.isPlaying = true;
        };
    }

    public static void BuildTrainingExecutable()
    {
        if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, ScenePath)))
            BuildMLAgentScene();
        string outPath = "Builds/MLAgentTrain/MLAgentTrain.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"[CapyML] BuildTrainingExecutable result={report.summary.result} size={report.summary.totalSize}");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    [MenuItem("Capy Conquest/9. Assign Latest Trained .onnx to MLAgentArena")]
    public static void AssignLatestOnnxModel()
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string resultsDir = Path.Combine(projectRoot, "results");

        string destAssetPath = $"{ModelFolder}/CapyCollector.onnx";
        string destFullPath = Path.Combine(projectRoot, destAssetPath);

        if (Directory.Exists(resultsDir))
        {
            FileInfo latestOnnx = new DirectoryInfo(resultsDir)
                .GetFiles("*.onnx", SearchOption.AllDirectories)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();

            if (latestOnnx != null)
            {
                Directory.CreateDirectory(Path.Combine(projectRoot, ModelFolder));
                File.Copy(latestOnnx.FullName, destFullPath, true);
                AssetDatabase.ImportAsset(destAssetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
        }

        if (!File.Exists(destFullPath))
        {
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Model .onnx belum ada",
                    "Belum ada file .onnx di 'results/' maupun 'Assets/MLModels/CapyCollector.onnx'.\nJalankan training dulu dengan:\n.\\Tools\\mlagents\\train.ps1 -Force", "OK");
            }
            Debug.LogError("[CapyML] Model .onnx belum ditemukan di results/ maupun Assets/MLModels/.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Buka scene TERLEBIH DAHULU sebelum LoadAssetAtPath, karena OpenScene melakukan
        // UnloadUnusedAssets yang dapat menghancurkan ModelAsset jika dimuat sebelumnya.
        if (SceneManager.GetActiveScene().path != ScenePath && File.Exists(Path.Combine(projectRoot, ScenePath)))
        {
            EditorSceneManager.OpenScene(ScenePath);
        }

        ModelAsset modelAsset = AssetDatabase.LoadAssetAtPath<ModelAsset>(destAssetPath);
        if (modelAsset == null)
        {
            Debug.LogError($"[CapyML] Gagal load ModelAsset di {destAssetPath}. Pastikan Unity Inference Engine sudah mengimpor file .onnx.");
            return;
        }

        string modelName = modelAsset.name;
        int count = AssignModelToSceneAgents(modelAsset, BehaviorType.InferenceOnly);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log($"[CapyML] Berhasil assign '{modelName}' ({destAssetPath}) ke {count} agent di {ScenePath} (mode: InferenceOnly).");
    }

    private static int AssignModelToSceneAgents(ModelAsset modelAsset, BehaviorType mode)
    {
        CapyMLAgent[] agents = Object.FindObjectsByType<CapyMLAgent>();
        int count = 0;
        foreach (CapyMLAgent agent in agents)
        {
            BehaviorParameters bp = agent.GetComponent<BehaviorParameters>();
            if (bp == null) continue;

            bp.Model = modelAsset;
            bp.BehaviorType = modelAsset != null ? mode : BehaviorType.Default;
            EditorUtility.SetDirty(bp);
            count++;
        }
        return count;
    }

    private static GameObject BuildSingleArena(
        string name,
        Vector3 position,
        Transform parent,
        Material floorMat,
        Material wallMat,
        Material yuzuMat,
        Material leafMat,
        Material capyFallbackMat,
        Material gooFallbackMat,
        GameObject kapiModel,
        GameObject gooModel)
    {
        GameObject arena = new GameObject(name);
        arena.transform.SetParent(parent, false);
        arena.transform.position = position;

        float size = ArenaHalfExtent * 2f + 0.8f;

        // Lantai
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(arena.transform, false);
        floor.transform.localPosition = new Vector3(0f, -0.25f, 0f);
        floor.transform.localScale = new Vector3(size, 0.5f, size);
        Renderer floorRenderer = floor.GetComponent<Renderer>();
        floorRenderer.sharedMaterial = floorMat;

        // 4 Dinding pembatas
        float wallOffset = ArenaHalfExtent + 0.45f;
        CreateWall("Wall_North", arena.transform, new Vector3(0f, 0.6f, wallOffset), new Vector3(size + 0.4f, 1.2f, 0.4f), wallMat);
        CreateWall("Wall_South", arena.transform, new Vector3(0f, 0.6f, -wallOffset), new Vector3(size + 0.4f, 1.2f, 0.4f), wallMat);
        CreateWall("Wall_East", arena.transform, new Vector3(wallOffset, 0.6f, 0f), new Vector3(0.4f, 1.2f, size + 0.4f), wallMat);
        CreateWall("Wall_West", arena.transform, new Vector3(-wallOffset, 0.6f, 0f), new Vector3(0.4f, 1.2f, size + 0.4f), wallMat);

        // Target Yuzu
        GameObject yuzu = new GameObject("YuzuTarget");
        yuzu.transform.SetParent(arena.transform, false);
        yuzu.transform.localPosition = new Vector3(3f, 0f, 3f);

        GameObject yuzuFruit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        yuzuFruit.name = "Fruit";
        Object.DestroyImmediate(yuzuFruit.GetComponent<Collider>());
        yuzuFruit.transform.SetParent(yuzu.transform, false);
        yuzuFruit.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        yuzuFruit.transform.localScale = new Vector3(0.85f, 0.78f, 0.85f);
        yuzuFruit.GetComponent<Renderer>().sharedMaterial = yuzuMat;

        GameObject yuzuLeaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        yuzuLeaf.name = "Leaf";
        Object.DestroyImmediate(yuzuLeaf.GetComponent<Collider>());
        yuzuLeaf.transform.SetParent(yuzu.transform, false);
        yuzuLeaf.transform.localPosition = new Vector3(0.15f, 1.0f, 0f);
        yuzuLeaf.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
        yuzuLeaf.transform.localScale = new Vector3(0.35f, 0.08f, 0.18f);
        yuzuLeaf.GetComponent<Renderer>().sharedMaterial = leafMat;

        // 2 Musuh Goo
        MLArenaHazard[] hazards = new MLArenaHazard[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject hzObj = new GameObject($"GooHazard_{i + 1}");
            hzObj.transform.SetParent(arena.transform, false);
            hzObj.transform.localPosition = new Vector3(i == 0 ? -4f : 4f, 0f, -4f);

            if (gooModel != null)
            {
                GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(gooModel);
                vis.name = "Visual";
                vis.transform.SetParent(hzObj.transform, false);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localScale = Vector3.one * 0.9f;
            }
            else
            {
                GameObject vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                vis.name = "Visual";
                Object.DestroyImmediate(vis.GetComponent<Collider>());
                vis.transform.SetParent(hzObj.transform, false);
                vis.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                vis.transform.localScale = new Vector3(1.0f, 0.85f, 1.0f);
                vis.GetComponent<Renderer>().sharedMaterial = gooFallbackMat;
            }

            hazards[i] = hzObj.AddComponent<MLArenaHazard>();
            hazards[i].HalfExtent = ArenaHalfExtent - 0.5f;
        }

        // Capybara ML-Agent
        GameObject agentObj = new GameObject("CapyMLAgent");
        agentObj.transform.SetParent(arena.transform, false);
        agentObj.transform.localPosition = Vector3.zero;

        CapsuleCollider col = agentObj.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 0.55f, 0f);
        col.radius = 0.45f;
        col.height = 1.1f;

        Rigidbody rb = agentObj.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;

        if (kapiModel != null)
        {
            GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(kapiModel);
            vis.name = "Visual";
            vis.transform.SetParent(agentObj.transform, false);
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localScale = Vector3.one * 0.95f;
        }
        else
        {
            GameObject vis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            vis.name = "Visual";
            Object.DestroyImmediate(vis.GetComponent<Collider>());
            vis.transform.SetParent(agentObj.transform, false);
            vis.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            vis.GetComponent<Renderer>().sharedMaterial = capyFallbackMat;
        }

        BehaviorParameters bp = agentObj.AddComponent<BehaviorParameters>();
        bp.BehaviorName = "CapyCollector";
        bp.BrainParameters.VectorObservationSize = 17;
        bp.BrainParameters.NumStackedVectorObservations = 1;
        bp.BrainParameters.ActionSpec = ActionSpec.MakeContinuous(2);
        bp.BehaviorType = BehaviorType.Default;

        CapyMLAgent agent = agentObj.AddComponent<CapyMLAgent>();
        agent.MaxStep = 1500;
        agent.yuzuTarget = yuzu.transform;
        agent.hazards = hazards;
        agent.floorRenderer = floorRenderer;
        agent.arenaHalfExtent = ArenaHalfExtent;

        DecisionRequester dr = agentObj.AddComponent<DecisionRequester>();
        dr.DecisionPeriod = 5;
        dr.TakeActionsBetweenDecisions = true;

        return arena;
    }

    private static void CreateWall(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void EnsureSceneInBuildSettings(string scenePath)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == scenePath)) return;
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Material CreateSavedMaterial(string name, Color color)
    {
        const string dir = "Assets/Art/Materials";
        if (!AssetDatabase.IsValidFolder(dir))
            Directory.CreateDirectory(dir);
        string path = $"{dir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
