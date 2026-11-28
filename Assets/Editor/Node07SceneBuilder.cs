namespace Game.EditorTools
{
using Game.World;
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

public static class Node07SceneBuilder
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string NpcPrefabPath = "Assets/Prefabs/NPC/BattleNpc.prefab";
    private const string MaterialRoot = "Assets/Art/Node07/Materials/";
    private const string ReconstructionRootName = "Node07_Reconstruction";
    private static readonly Vector3 EastBastionCenter = new Vector3(22.5f, 0f, 8.5f);
    private static readonly Vector3 DeepArchiveCenter = new Vector3(-22f, 0f, 21f);
    private static readonly Vector3 ObservatoryCenter = new Vector3(0f, 0f, 27f);

    private static Material archiveStone;
    private static Material pathStone;
    private static Material darkMetal;
    private static Material gateWood;
    private static Material neonCyan;
    private static Material neonAmber;
    private static Material neonLine;
    private static Material navigationDeckMaterial;
    private static int groundLayer;

    [MenuItem("2047/Rebuild Node07 Environment")]
    public static void Build()
    {
        UpdateNpcPrefab();

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        LoadMaterials();
        TuneMaterials();
        groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0) groundLayer = 3;

        GameObject oldPlane = GameObject.Find("Plane");
        if (oldPlane != null)
            Object.DestroyImmediate(oldPlane);

        GameObject oldReconstruction = GameObject.Find(ReconstructionRootName);
        if (oldReconstruction != null)
            Object.DestroyImmediate(oldReconstruction);

        GameObject environment = GameObject.Find("Node07_Environment");
        if (environment != null)
            UpgradeExistingEnvironment(environment);

        GameObject root = new GameObject(ReconstructionRootName);
        BuildVoidFoundation(root.transform);
        BuildThreshold(root.transform);
        BuildRoutePylons(root.transform);
        BuildGateCourt(root.transform);
        BuildArchiveFacade(root.transform);
        BuildSpireCourt(root.transform);
        BuildExpandedWorld(root.transform);
        BuildNavigationDeck(root.transform);
        AddNavigationObstacles();
        BuildBoundaryDetails(root.transform);
        BuildFloatingMemory(root.transform);
        BuildAtmosphere(root.transform);

        root.AddComponent<Node07Atmosphere>();
        PlaceExpandedActors();
        ConfigureCharacters();
        ConfigureCameraAndLighting();
        RebuildNavigation();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[Node07SceneBuilder] Environment rebuilt, colliders updated, and NavMesh baked.");
    }

    private static void UpdateNpcPrefab()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(NpcPrefabPath);
        try
        {
            NormalizeCharacterCollider(prefabRoot, removeAllExisting: true);
            NavMeshAgent agent = prefabRoot.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.radius = 0.38f;
                agent.height = 1.7f;
                agent.baseOffset = 0.5f;
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, NpcPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static void LoadMaterials()
    {
        archiveStone = LoadMaterial("ArchiveStone");
        pathStone = LoadMaterial("PathStone");
        darkMetal = LoadMaterial("DarkMetal");
        gateWood = LoadMaterial("GateWood");
        neonCyan = LoadMaterial("NeonCyan");
        neonAmber = LoadMaterial("NeonAmber");
        neonLine = LoadMaterial("NeonLine");
        navigationDeckMaterial = LoadOrCreateNavigationDeckMaterial();
    }

    private static Material LoadMaterial(string name)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + name + ".mat");
        if (material == null)
            throw new InvalidOperationException($"Missing Node07 material: {name}");
        return material;
    }

    private static Material LoadOrCreateNavigationDeckMaterial()
    {
        const string path = MaterialRoot + "InvisibleNavigation.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Standard");
        if (shader == null)
            throw new InvalidOperationException("Standard shader is unavailable.");

        material = new Material(shader)
        {
            name = "InvisibleNavigation",
            color = new Color(0f, 0f, 0f, 0f),
            renderQueue = 3000
        };
        material.SetFloat("_Mode", 3f);
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void TuneMaterials()
    {
        archiveStone.color = new Color(0.17f, 0.23f, 0.26f);
        pathStone.color = new Color(0.115f, 0.19f, 0.21f);
        darkMetal.color = new Color(0.055f, 0.085f, 0.1f);
        gateWood.color = new Color(0.24f, 0.145f, 0.075f);

        EditorUtility.SetDirty(archiveStone);
        EditorUtility.SetDirty(pathStone);
        EditorUtility.SetDirty(darkMetal);
        EditorUtility.SetDirty(gateWood);
    }

    private static void UpgradeExistingEnvironment(GameObject environment)
    {
        foreach (Transform item in environment.GetComponentsInChildren<Transform>(true))
        {
            string name = item.name;
            if (name.StartsWith("PathTile", StringComparison.Ordinal) ||
                name == "SpawnPlatform" ||
                name == "ArchivePlatform")
            {
                MakeWalkable(item.gameObject);
                continue;
            }

            if (name.StartsWith("GatePost", StringComparison.Ordinal) ||
                name == "GateBeam" ||
                name.StartsWith("ArchivePillar_", StringComparison.Ordinal) ||
                name == "DataSpireBase" ||
                name == "SpawnBeaconBase" ||
                name == "ArchiveLantern")
            {
                EnsureBoxCollider(item.gameObject);
                MarkStatic(item.gameObject);
                continue;
            }

            if (name == "DataSpireShaft")
            {
                RemoveColliders(item.gameObject);
                CapsuleCollider capsule = item.gameObject.AddComponent<CapsuleCollider>();
                capsule.radius = 0.42f;
                capsule.height = 3.3f;
                capsule.center = new Vector3(0f, 1.65f, 0f);
                MarkStatic(item.gameObject);
                continue;
            }

            if (name.StartsWith("PathLantern", StringComparison.Ordinal) &&
                !name.EndsWith("Light", StringComparison.Ordinal))
            {
                AddCapsuleCollider(item.gameObject, 0.18f, 1.8f, 0.9f);
                MarkStatic(item.gameObject);
            }
        }

        ThinWilds(environment.transform);
    }

    private static void ThinWilds(Transform environment)
    {
        Transform wilds = environment.Find("Wilds");
        if (wilds == null) return;

        int treeIndex = 0;
        int bushIndex = 0;
        int rockIndex = 0;
        int detailIndex = 0;
        foreach (Transform child in wilds)
        {
            if (child.name.StartsWith("Tree_", StringComparison.Ordinal))
                child.gameObject.SetActive(treeIndex++ % 3 == 0);
            else if (child.name.StartsWith("Bush_", StringComparison.Ordinal))
                child.gameObject.SetActive(bushIndex++ % 4 == 0);
            else if (child.name.StartsWith("Rock_", StringComparison.Ordinal))
                child.gameObject.SetActive(rockIndex++ % 2 == 0);
            else if (child.name.StartsWith("GroundDetail_", StringComparison.Ordinal))
                child.gameObject.SetActive(detailIndex++ % 3 == 0);
        }
    }

    private static void BuildVoidFoundation(Transform root)
    {
        Transform group = CreateGroup("VoidFoundation", root);
        CreateCylinder("SpawnVoidIsland", group, new Vector3(0f, -0.9f, 0f),
            new Vector3(9f, 1.2f, 9f), archiveStone, collider: true);
        CreateCylinder("SpireVoidIsland", group, new Vector3(0f, -0.85f, 9f),
            new Vector3(8f, 1.35f, 8f), darkMetal, collider: true);
        CreateCylinder("ArchiveVoidIsland", group, new Vector3(-9.89f, -0.75f, 11.83f),
            new Vector3(11f, 1.45f, 11f), archiveStone, collider: true);
        CreateCylinder("GateVoidIsland", group, new Vector3(8.56f, -0.8f, 4f),
            new Vector3(6.8f, 1.2f, 6.8f), darkMetal, collider: true);

        CreateBox("MainCausewayUnderside", group, new Vector3(0f, -0.35f, 5.8f),
            new Vector3(3.9f, 0.7f, 9.5f), darkMetal, collider: true);
        CreateBox("EastCausewayUnderside", group, new Vector3(4.3f, -0.35f, 4.5f),
            new Vector3(9.3f, 0.7f, 3.8f), darkMetal, collider: true,
            rotation: Quaternion.Euler(0f, -5f, 0f));
        CreateBox("ArchiveCausewayUnderside", group, new Vector3(-4.5f, -0.35f, 9.35f),
            new Vector3(12f, 0.7f, 4.5f), darkMetal, collider: true,
            rotation: Quaternion.Euler(0f, -24f, 0f));
    }

    private static void BuildThreshold(Transform root)
    {
        Transform group = CreateGroup("Threshold", root);
        CreateBox("ThresholdPost_Left", group, new Vector3(-2.45f, 1.45f, 2.15f),
            new Vector3(0.42f, 2.9f, 0.52f), darkMetal);
        CreateBox("ThresholdPost_Right", group, new Vector3(2.45f, 1.45f, 2.15f),
            new Vector3(0.42f, 2.9f, 0.52f), darkMetal);
        CreateBox("ThresholdBeam", group, new Vector3(0f, 2.95f, 2.15f),
            new Vector3(5.35f, 0.34f, 0.54f), darkMetal);
        CreateBox("ThresholdNeon_Left", group, new Vector3(-2.44f, 1.55f, 1.88f),
            new Vector3(0.08f, 2.2f, 0.05f), neonCyan, collider: false);
        CreateBox("ThresholdNeon_Right", group, new Vector3(2.44f, 1.55f, 1.88f),
            new Vector3(0.08f, 2.2f, 0.05f), neonCyan, collider: false);
        CreateBox("ThresholdHeaderNeon", group, new Vector3(0f, 2.93f, 1.86f),
            new Vector3(4.3f, 0.07f, 0.06f), neonAmber, collider: false);
        CreatePointLight("ThresholdGlow", group, new Vector3(0f, 2.55f, 2.4f),
            new Color(0.12f, 0.82f, 1f), 2.8f, 8f);
    }

    private static void BuildRoutePylons(Transform root)
    {
        Transform group = CreateGroup("RoutePylons", root);
        Vector3[] positions =
        {
            new Vector3(-2.85f, 0f, 5.25f),
            new Vector3(2.95f, 0f, 8.15f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 position = positions[i];
            CreateBox($"RoutePylon_{i + 1:00}_Base", group,
                position + new Vector3(0f, 0.18f, 0f),
                new Vector3(0.9f, 0.36f, 0.9f), darkMetal);
            CreateCylinder($"RoutePylon_{i + 1:00}_Column", group,
                position + new Vector3(0f, 1.12f, 0f),
                new Vector3(0.24f, 1.45f, 0.24f), darkMetal, collider: true);
            CreateCylinder($"RoutePylon_{i + 1:00}_Cap", group,
                position + new Vector3(0f, 2.38f, 0f),
                new Vector3(0.34f, 0.12f, 0.34f),
                i % 2 == 0 ? neonCyan : neonAmber, collider: false);
            CreatePointLight($"RoutePylon_{i + 1:00}_Light", group,
                position + new Vector3(0f, 2.48f, 0f),
                i % 2 == 0 ? new Color(0.1f, 0.78f, 1f) : new Color(1f, 0.55f, 0.16f),
                1.15f, 4.5f);
        }
    }

    private static void BuildGateCourt(Transform root)
    {
        Transform group = CreateGroup("GateCourt", root);
        Vector3 center = EastBastionCenter;
        CreateBox("GateBackWall", group, center + new Vector3(5.2f, 2.2f, 0f),
            new Vector3(0.7f, 4.4f, 5.5f), archiveStone);
        CreateBox("GateBackWallNeon", group, center + new Vector3(4.82f, 2.3f, 0f),
            new Vector3(0.05f, 3.4f, 0.1f), neonAmber, collider: false);
        CreateBox("GateCrate_01", group, center + new Vector3(4.1f, 0.45f, -2.5f),
            new Vector3(1.2f, 0.9f, 1.1f), gateWood);
        CreateBox("GateSignalPillar_Left", group, center + new Vector3(2.7f, 1.55f, 2.6f),
            new Vector3(0.28f, 3.1f, 0.28f), darkMetal);
        CreateBox("GateSignalPillar_Right", group, center + new Vector3(2.7f, 1.55f, -2.6f),
            new Vector3(0.28f, 3.1f, 0.28f), darkMetal);
        CreateBox("GateSignalLine", group, center + new Vector3(4.8f, 2.5f, 1.6f),
            new Vector3(0.06f, 2.6f, 0.07f), neonAmber, collider: false);
        CreatePointLight("GateCourtGlow", group, center + new Vector3(2.5f, 3.1f, 0f),
            new Color(1f, 0.48f, 0.13f), 2.2f, 12f);
    }

    private static void BuildArchiveFacade(Transform root)
    {
        Transform group = CreateGroup("ArchiveFacade", root);
        Vector3 center = DeepArchiveCenter;
        CreateBox("ArchiveBackWall", group, center + new Vector3(0f, 2.3f, 5.1f),
            new Vector3(13.5f, 4.6f, 0.8f), archiveStone);
        CreateBox("ArchiveWingWall_Left", group, center + new Vector3(-6.2f, 1.65f, 2f),
            new Vector3(0.8f, 3.3f, 7f), archiveStone);
        CreateBox("ArchiveWingWall_Right", group, center + new Vector3(6.2f, 1.65f, 2f),
            new Vector3(0.8f, 3.3f, 7f), archiveStone);

        for (int i = 0; i < 3; i++)
        {
            float x = center.x - 4.2f + i * 4.2f;
            CreateBox($"ArchiveFacadePillar_{i + 1}", group,
                new Vector3(x, 2.55f, center.z + 4.55f),
                new Vector3(0.42f, 5.1f, 0.62f), darkMetal);
            CreateBox($"ArchiveFacadeNeon_{i + 1}", group,
                new Vector3(x, 2.4f, center.z + 4.1f),
                new Vector3(0.08f, 3.8f, 0.05f),
                i % 2 == 0 ? neonCyan : neonAmber, collider: false);
        }

        CreateBox("ArchiveConsole_01", group, center + new Vector3(-4.1f, 0.72f, 3.2f),
            new Vector3(1.6f, 1.45f, 0.82f), darkMetal);
        CreateBox("ArchiveConsoleScreen_01", group, center + new Vector3(-4.08f, 1.2f, 2.75f),
            new Vector3(1.1f, 0.45f, 0.04f), neonCyan, collider: false);

        CreatePointLight("ArchiveFacadeGlow_A", group, center + new Vector3(-4.1f, 2.2f, 3.3f),
            new Color(0.12f, 0.75f, 1f), 2.4f, 12f);
    }

    private static void BuildSpireCourt(Transform root)
    {
        Transform group = CreateGroup("SpireCourt", root);
        for (int i = 0; i < 3; i++)
        {
            float angle = i * 120f;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 position = new Vector3(0f, 0f, 9f) + direction * 4.25f;
            CreateBox($"SpireGuard_{i + 1}_Base", group,
                new Vector3(position.x, 0.18f, position.z),
                new Vector3(0.85f, 0.36f, 0.85f), darkMetal);
            CreateCylinder($"SpireGuard_{i + 1}_Column", group,
                new Vector3(position.x, 1.15f, position.z),
                new Vector3(0.22f, 1.6f, 0.22f), darkMetal, collider: true);
            CreateCylinder($"SpireGuard_{i + 1}_Glow", group,
                new Vector3(position.x, 2.45f, position.z),
                new Vector3(0.32f, 0.1f, 0.32f), neonCyan, collider: false);
        }

        CreateRing("DataRing_ReconstructionOuter", group, new Vector3(0f, 2.7f, 9f),
            4.1f, 52, new Color(0.1f, 0.8f, 1f, 0.5f), 0.045f);
        CreateRing("DataRing_ReconstructionInner", group, new Vector3(0f, 4.05f, 9f),
            2.85f, 42, new Color(1f, 0.55f, 0.16f, 0.42f), 0.032f);
        CreateCylinder("SpireCrown", group, new Vector3(0f, 5.15f, 9f),
            new Vector3(0.65f, 0.12f, 0.65f), neonAmber, collider: false);
        CreatePointLight("SpireCourtGlow", group, new Vector3(0f, 4.4f, 9f),
            new Color(0.12f, 0.72f, 1f), 3.2f, 11f);
    }

    private static void BuildExpandedWorld(Transform root)
    {
        Transform group = CreateGroup("ExpandedWorld", root);
        Transform paths = CreateGroup("OuterPaths", group);

        CreateBridgeRoute("EastApproach", paths, new[]
        {
            new Vector3(8.56f, 0f, 4f),
            EastBastionCenter
        }, 4.2f);
        CreateBridgeRoute("DeepArchiveApproach", paths, new[]
        {
            new Vector3(-9.89f, 0f, 11.83f),
            new Vector3(-16.2f, 0f, 16.8f),
            DeepArchiveCenter
        }, 4.2f);
        CreateBridgeRoute("ObservatoryApproach", paths, new[]
        {
            new Vector3(0f, 0f, 9.5f),
            ObservatoryCenter
        }, 4.5f);

        CreateBridgeRoute("EastToObservatory", paths, new[]
        {
            EastBastionCenter,
            new Vector3(20f, 0f, 16f),
            new Vector3(15f, 0f, 23f),
            new Vector3(7f, 0f, 27f),
            ObservatoryCenter
        }, 3.8f);
        CreateBridgeRoute("ArchiveToObservatory", paths, new[]
        {
            DeepArchiveCenter,
            new Vector3(-18f, 0f, 25f),
            new Vector3(-13f, 0f, 27f),
            new Vector3(-6f, 0f, 27f),
            ObservatoryCenter
        }, 3.8f);

        CreateWalkablePlaza("EastBastionPlaza", group, EastBastionCenter, 12f);
        CreateWalkablePlaza("DeepArchivePlaza", group, DeepArchiveCenter, 13f);
        CreateWalkablePlaza("ObservatoryPlaza", group, ObservatoryCenter, 15f);

        CreateRing("EastBastionRing", group, EastBastionCenter + new Vector3(0f, 0.1f, 0f),
            5.3f, 56, new Color(1f, 0.48f, 0.15f, 0.5f), 0.035f);
        CreateRing("DeepArchiveRing", group, DeepArchiveCenter + new Vector3(0f, 0.1f, 0f),
            5.8f, 60, new Color(0.12f, 0.72f, 1f, 0.48f), 0.035f);
        CreateRing("ObservatoryRing", group, ObservatoryCenter + new Vector3(0f, 0.1f, 0f),
            6.8f, 64, new Color(0.12f, 0.82f, 1f, 0.52f), 0.04f);

        CreateOutpostBeacon("EastBastionBeacon", group,
            EastBastionCenter + new Vector3(0f, 0f, 4.8f), neonAmber);
        CreateOutpostBeacon("DeepArchiveBeacon", group,
            DeepArchiveCenter + new Vector3(-5.1f, 0f, -1.5f), neonCyan);
        CreateOutpostBeacon("ObservatoryBeacon", group,
            ObservatoryCenter + new Vector3(0f, 0f, 5.9f), neonCyan);

        CreatePointLight("EastBastionAmbient", group,
            EastBastionCenter + new Vector3(0f, 4f, 0f),
            new Color(1f, 0.52f, 0.18f), 2.4f, 18f);
        CreatePointLight("DeepArchiveAmbient", group,
            DeepArchiveCenter + new Vector3(0f, 4f, 0f),
            new Color(0.14f, 0.7f, 1f), 2.6f, 20f);
        CreatePointLight("ObservatoryAmbient", group,
            ObservatoryCenter + new Vector3(0f, 6f, 0f),
            new Color(0.18f, 0.78f, 1f), 3.2f, 24f);
    }

    private static void CreateBridgeRoute(
        string name,
        Transform parent,
        Vector3[] points,
        float width)
    {
        Transform group = CreateGroup(name, parent);
        int segmentIndex = 0;
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 start = points[i];
            Vector3 end = points[i + 1];
            float distance = Vector3.Distance(start, end);
            int subdivisions = Mathf.Max(1, Mathf.CeilToInt(distance / 4f));
            for (int step = 0; step < subdivisions; step++)
            {
                float from = step / (float)subdivisions;
                float to = (step + 1) / (float)subdivisions;
                Vector3 center = Vector3.Lerp(start, end, (from + to) * 0.5f);
                Vector3 direction = (end - start).normalized;
                float length = distance / subdivisions + 0.25f;
                GameObject segment = CreateBox(
                    $"Bridge_{segmentIndex++:00}",
                    group,
                    new Vector3(center.x, 0.02f, center.z),
                    new Vector3(width, 0.08f, length),
                    pathStone,
                    rotation: Quaternion.LookRotation(direction, Vector3.up));
                segment.layer = groundLayer;
            }
        }
    }

    private static void CreateWalkablePlaza(
        string name,
        Transform parent,
        Vector3 center,
        float diameter)
    {
        GameObject plaza = CreateCylinder(
            name,
            parent,
            new Vector3(center.x, 0.02f, center.z),
            new Vector3(diameter, 0.04f, diameter),
            archiveStone,
            collider: true);
        plaza.layer = groundLayer;
    }

    private static void CreateOutpostBeacon(
        string name,
        Transform parent,
        Vector3 position,
        Material glowMaterial)
    {
        Transform group = CreateGroup(name, parent);
        CreateBox($"{name}_Base", group, position + new Vector3(0f, 0.16f, 0f),
            new Vector3(0.7f, 0.32f, 0.7f), darkMetal);
        CreateCylinder($"{name}_Column", group, position + new Vector3(0f, 1.25f, 0f),
            new Vector3(0.2f, 1.65f, 0.2f), darkMetal, collider: true);
        CreateCylinder($"{name}_Glow", group, position + new Vector3(0f, 2.85f, 0f),
            new Vector3(0.34f, 0.1f, 0.34f), glowMaterial, collider: false);
        CreatePointLight($"{name}_Light", group, position + new Vector3(0f, 2.95f, 0f),
            glowMaterial == neonAmber
                ? new Color(1f, 0.5f, 0.14f)
                : new Color(0.12f, 0.76f, 1f),
            1.8f, 10f);
    }

    private static void BuildNavigationDeck(Transform root)
    {
        Collider[] sourceColliders = Object.FindObjectsOfType<Collider>(true)
            .Where(collider => collider.gameObject.layer == groundLayer)
            .ToArray();

        Transform group = CreateGroup("NavigationDeck", root);
        int deckIndex = 0;
        foreach (Collider source in sourceColliders)
        {
            Vector3 position;
            Quaternion rotation;
            Vector3 size;
            if (source is BoxCollider box)
            {
                Vector3 scale = box.transform.lossyScale;
                position = box.transform.TransformPoint(box.center);
                rotation = box.transform.rotation;
                size = new Vector3(
                    Mathf.Abs(box.size.x * scale.x),
                    Mathf.Abs(box.size.y * scale.y),
                    Mathf.Abs(box.size.z * scale.z));
            }
            else
            {
                Bounds bounds = source.bounds;
                position = bounds.center;
                rotation = Quaternion.Euler(0f, source.transform.eulerAngles.y, 0f);
                size = bounds.size;
            }

            GameObject deck = CreateBox(
                $"Deck_{deckIndex++:000}",
                group,
                new Vector3(position.x, 0.02f, position.z),
                new Vector3(size.x + 0.45f, 0.06f, size.z + 0.45f),
                navigationDeckMaterial,
                rotation: rotation);
            deck.layer = groundLayer;
            Renderer renderer = deck.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }

    private static void AddNavigationObstacles()
    {
        System.Collections.Generic.HashSet<GameObject> processed =
            new System.Collections.Generic.HashSet<GameObject>();

        foreach (Collider collider in Object.FindObjectsOfType<Collider>(true))
        {
            GameObject item = collider.gameObject;
            if (!item.activeInHierarchy ||
                item.layer == groundLayer ||
                item.GetComponentInParent<Canvas>() != null ||
                item.GetComponentInParent<NavMeshAgent>() != null ||
                !ShouldCarveNavigation(item.name) ||
                !processed.Add(item))
                continue;

            BoxCollider box = item.GetComponent<BoxCollider>();
            CapsuleCollider capsule = item.GetComponent<CapsuleCollider>();
            MeshCollider mesh = item.GetComponent<MeshCollider>();
            NavMeshObstacle obstacle = item.GetComponent<NavMeshObstacle>();
            if (obstacle == null)
                obstacle = item.AddComponent<NavMeshObstacle>();

            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            if (box != null)
            {
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = box.center;
                obstacle.size = box.size;
            }
            else if (capsule != null)
            {
                obstacle.shape = NavMeshObstacleShape.Capsule;
                obstacle.center = capsule.center;
                obstacle.radius = capsule.radius;
                obstacle.height = capsule.height;
            }
            else if (mesh != null)
            {
                Bounds bounds = collider.bounds;
                if (Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) > 7f)
                {
                    Object.DestroyImmediate(obstacle);
                    continue;
                }

                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = item.transform.InverseTransformPoint(bounds.center);
                Vector3 localSize = item.transform.InverseTransformVector(bounds.size);
                obstacle.size = new Vector3(
                    Mathf.Abs(localSize.x),
                    Mathf.Abs(localSize.y),
                    Mathf.Abs(localSize.z));
            }
            else
            {
                Object.DestroyImmediate(obstacle);
            }
        }
    }

    private static bool ShouldCarveNavigation(string name)
    {
        return name.StartsWith("Tree_", StringComparison.Ordinal) ||
               name.StartsWith("Bush_", StringComparison.Ordinal) ||
               name.StartsWith("Rock_", StringComparison.Ordinal) ||
               name.StartsWith("GatePost", StringComparison.Ordinal) ||
               name.StartsWith("GateBackWall", StringComparison.Ordinal) ||
               name.StartsWith("GateCrate", StringComparison.Ordinal) ||
               name.StartsWith("GateSignalPillar", StringComparison.Ordinal) ||
               name.StartsWith("ArchivePillar", StringComparison.Ordinal) ||
               name.StartsWith("ArchiveBackWall", StringComparison.Ordinal) ||
               name.StartsWith("ArchiveWingWall", StringComparison.Ordinal) ||
               name.StartsWith("ArchiveFacadePillar", StringComparison.Ordinal) ||
               name.StartsWith("ArchiveConsole", StringComparison.Ordinal) ||
               name.StartsWith("ArchiveBookStand", StringComparison.Ordinal) ||
               name.StartsWith("ArchiveLantern", StringComparison.Ordinal) ||
               name.StartsWith("PathLantern", StringComparison.Ordinal) ||
               name.StartsWith("DataSpireBase", StringComparison.Ordinal) ||
               name.StartsWith("DataSpireShaft", StringComparison.Ordinal) ||
               name.StartsWith("SpawnBeaconBase", StringComparison.Ordinal) ||
               name.StartsWith("Threshold", StringComparison.Ordinal) ||
               name.StartsWith("RoutePylon", StringComparison.Ordinal) ||
               name.StartsWith("SpireGuard", StringComparison.Ordinal) ||
               name.StartsWith("SpawnEdgeRail", StringComparison.Ordinal) ||
               name.StartsWith("RouteCrate", StringComparison.Ordinal) ||
               name.StartsWith("EastBastionBeacon", StringComparison.Ordinal) ||
               name.StartsWith("DeepArchiveBeacon", StringComparison.Ordinal) ||
               name.StartsWith("ObservatoryBeacon", StringComparison.Ordinal);
    }

    private static void BuildBoundaryDetails(Transform root)
    {
        Transform group = CreateGroup("BoundaryDetails", root);
        CreateBox("SpawnEdgeRail_A", group, new Vector3(-3.4f, 0.55f, 1.3f),
            new Vector3(0.3f, 1.1f, 2.5f), darkMetal,
            rotation: Quaternion.Euler(0f, -16f, 0f));
        CreateBox("SpawnEdgeRail_B", group, new Vector3(3.4f, 0.55f, -1.1f),
            new Vector3(0.3f, 1.1f, 2.4f), darkMetal,
            rotation: Quaternion.Euler(0f, -16f, 0f));
        CreateBox("SpawnRailNeon_A", group, new Vector3(-3.4f, 1.08f, 1.3f),
            new Vector3(0.32f, 0.06f, 2.5f), neonCyan, collider: false,
            rotation: Quaternion.Euler(0f, -16f, 0f));
        CreateBox("SpawnRailNeon_B", group, new Vector3(3.4f, 1.08f, -1.1f),
            new Vector3(0.32f, 0.06f, 2.4f), neonCyan, collider: false,
            rotation: Quaternion.Euler(0f, -16f, 0f));
        CreateBox("RouteCrate_01", group, new Vector3(-5.9f, 0.38f, 5.8f),
            new Vector3(0.95f, 0.76f, 0.85f), gateWood,
            rotation: Quaternion.Euler(0f, -12f, 0f));
    }

    private static void BuildFloatingMemory(Transform root)
    {
        Transform group = CreateGroup("FloatingMemory", root);
        Random random = new Random(2047);
        for (int i = 0; i < 8; i++)
        {
            float angle = (float)(random.NextDouble() * Math.PI * 2.0);
            float radius = 22f + (float)random.NextDouble() * 14f;
            float height = 3.8f + (float)random.NextDouble() * 5.5f;
            Vector3 position = new Vector3(
                Mathf.Cos(angle) * radius,
                height,
                7f + Mathf.Sin(angle) * radius);
            Vector3 scale = new Vector3(
                0.25f + (float)random.NextDouble() * 0.8f,
                0.18f + (float)random.NextDouble() * 0.45f,
                0.35f + (float)random.NextDouble() * 1.6f);
            CreateBox(
                $"MemoryFragment_{i + 1:00}",
                group,
                position,
                scale,
                i % 3 == 0 ? archiveStone : darkMetal,
                collider: false,
                rotation: Quaternion.Euler(
                    (float)random.NextDouble() * 28f,
                    (float)random.NextDouble() * 360f,
                    (float)random.NextDouble() * 24f),
                markStatic: false);

            if (i % 3 == 0)
            {
                CreateBox(
                    $"MemoryFragmentGlow_{i + 1:00}",
                    group,
                    position + new Vector3(0f, 0.04f, -scale.z * 0.52f),
                    new Vector3(scale.x * 0.75f, 0.025f, 0.035f),
                    neonCyan,
                    collider: false,
                    rotation: Quaternion.Euler(0f, 0f, 0f),
                    markStatic: false);
            }
        }
    }

    private static void BuildAtmosphere(Transform root)
    {
        Transform group = CreateGroup("Atmosphere", root);
        CreateBeam("ArchiveSearchBeam", group,
            new Vector3(-9.89f, 0.6f, 11.83f),
            new Vector3(-9.89f, 10.5f, 11.83f),
            new Color(0.1f, 0.75f, 1f, 0.22f), 0.065f);
        CreateBeam("SpireBeacon", group,
            new Vector3(0f, 5.3f, 9f),
            new Vector3(0f, 13f, 9f),
            new Color(0.12f, 0.85f, 1f, 0.24f), 0.055f);
        CreatePointLight("ArchiveHighLight", group, new Vector3(-9.89f, 7f, 11.83f),
            new Color(0.12f, 0.68f, 1f), 2.1f, 18f);
    }

    private static void ConfigureCharacters()
    {
        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            NormalizeCharacterCollider(player, removeAllExisting: true);
            NavMeshAgent agent = player.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.radius = 0.38f;
                agent.height = 1.7f;
                agent.baseOffset = 0.5f;
                agent.avoidancePriority = 45;
            }
        }

        GameObject npc = GameObject.Find("NPC1");
        if (npc != null)
        {
            NormalizeCharacterCollider(npc, removeAllExisting: true);
            NavMeshAgent agent = npc.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.radius = 0.38f;
                agent.height = 1.7f;
                agent.baseOffset = 0.5f;
                agent.avoidancePriority = 55;
            }
        }

        GameObject rewardNpc = GameObject.Find("RewardNPC");
        if (rewardNpc != null)
            NormalizeCharacterCollider(rewardNpc, removeAllExisting: true);
    }

    private static void PlaceExpandedActors()
    {
        GameObject npc = GameObject.Find("NPC1");
        if (npc != null)
            npc.transform.position = EastBastionCenter + new Vector3(0f, 0.5f, 0f);

        GameObject rewardNpc = GameObject.Find("RewardNPC");
        if (rewardNpc != null)
            rewardNpc.transform.position = DeepArchiveCenter + new Vector3(0f, 0.5f, 0f);
    }

    private static void NormalizeCharacterCollider(GameObject character, bool removeAllExisting)
    {
        if (removeAllExisting)
            RemoveColliders(character);

        CapsuleCollider capsule = character.GetComponent<CapsuleCollider>();
        if (capsule == null)
            capsule = character.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.radius = 0.36f;
        capsule.height = 1.7f;
        capsule.center = new Vector3(0f, 0.38f, 0f);
        capsule.isTrigger = false;
    }

    private static void ConfigureCameraAndLighting()
    {
        Camera camera = Camera.main;
        if (camera != null)
        {
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow != null)
            {
                follow.offset = new Vector3(0f, 7f, -12.5f);
                follow.smoothSpeed = 5.5f;
            }

            camera.backgroundColor = new Color(0.045f, 0.085f, 0.11f);
            camera.farClipPlane = 180f;
        }

        Light directional = Object.FindObjectsOfType<Light>()
            .FirstOrDefault(light => light.type == LightType.Directional);
        if (directional != null)
        {
            directional.intensity = 1.4f;
            directional.color = new Color(0.76f, 0.87f, 0.98f);
            directional.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.22f, 0.3f, 0.36f);
        RenderSettings.ambientEquatorColor = new Color(0.1f, 0.16f, 0.19f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.05f, 0.065f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0035f;
        RenderSettings.fogColor = new Color(0.045f, 0.09f, 0.11f);
    }

    private static void RebuildNavigation()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        GameObject deck = GameObject.Find("NavigationDeck");
        if (deck == null)
            throw new InvalidOperationException("NavigationDeck is missing.");

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                ClearNavigationStatic(item.gameObject);
        }

        foreach (Transform item in deck.GetComponentsInChildren<Transform>(true))
            MarkNavigationStatic(item.gameObject);

        const string obsoleteDeckAsset = "Assets/Scenes/SampleScene/NavigationDeck.asset";
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(obsoleteDeckAsset) != null)
            AssetDatabase.DeleteAsset(obsoleteDeckAsset);

        UnityEditor.AI.NavMeshBuilder.ClearAllNavMeshes();
        UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
        AssetDatabase.SaveAssets();

        Vector3[] waypoints =
        {
            new Vector3(0f, 0.1f, 0f),
            EastBastionCenter + new Vector3(0f, 0.1f, 0f),
            DeepArchiveCenter + new Vector3(0f, 0.1f, 0f),
            ObservatoryCenter + new Vector3(0f, 0.1f, 0f)
        };

        foreach (Vector3 point in waypoints)
        {
            bool sampled = NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas);
            Debug.Log($"[Node07SceneBuilder] NavMesh sample {point}: {sampled} at {hit.position}");
        }

        NavMeshPath path = new NavMeshPath();
        bool spawnToGate = NavMesh.CalculatePath(
            waypoints[0], waypoints[1], NavMesh.AllAreas, path);
        bool spawnToArchive = NavMesh.CalculatePath(
            waypoints[0], waypoints[2], NavMesh.AllAreas, path);
        bool observatoryLoop = NavMesh.CalculatePath(
            waypoints[1], waypoints[3], NavMesh.AllAreas, path);
        Debug.Log($"[Node07SceneBuilder] NavMesh routes: spawnToGate={spawnToGate}, " +
            $"spawnToArchive={spawnToArchive}, observatoryLoop={observatoryLoop}");
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static GameObject CreateBox(
        string name,
        Transform parent,
        Vector3 position,
        Vector3 scale,
        Material material,
        bool collider = true,
        Quaternion? rotation = null,
        bool markStatic = true)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localRotation = rotation ?? Quaternion.identity;
        item.transform.localScale = scale;
        SetMaterial(item, material);

        if (!collider)
            Object.DestroyImmediate(item.GetComponent<Collider>());

        if (markStatic)
            MarkStatic(item);
        return item;
    }

    private static GameObject CreateCylinder(
        string name,
        Transform parent,
        Vector3 position,
        Vector3 scale,
        Material material,
        bool collider)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        SetMaterial(item, material);

        Object.DestroyImmediate(item.GetComponent<Collider>());
        if (collider)
            item.AddComponent<MeshCollider>();
        MarkStatic(item);
        return item;
    }

    private static void CreateRing(
        string name,
        Transform parent,
        Vector3 position,
        float radius,
        int segments,
        Color color,
        float width)
    {
        GameObject item = new GameObject(name);
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        LineRenderer line = item.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = segments;
        line.sharedMaterial = neonLine;
        line.startWidth = width;
        line.endWidth = width;
        line.startColor = color;
        line.endColor = color;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;

        for (int i = 0; i < segments; i++)
        {
            float angle = i / (float)segments * Mathf.PI * 2f;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
    }

    private static void CreateBeam(
        string name,
        Transform parent,
        Vector3 from,
        Vector3 to,
        Color color,
        float width)
    {
        GameObject item = new GameObject(name);
        item.transform.SetParent(parent, false);
        LineRenderer line = item.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.sharedMaterial = neonLine;
        line.startWidth = width;
        line.endWidth = width * 0.18f;
        line.startColor = color;
        line.endColor = new Color(color.r, color.g, color.b, 0f);
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    private static void CreatePointLight(
        string name,
        Transform parent,
        Vector3 position,
        Color color,
        float intensity,
        float range)
    {
        GameObject item = new GameObject(name);
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        Light light = item.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        light.renderMode = LightRenderMode.ForcePixel;
    }

    private static void SetMaterial(GameObject item, Material material)
    {
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;
    }

    private static void MakeWalkable(GameObject item)
    {
        item.layer = groundLayer;
        EnsureBoxCollider(item);
        MarkStatic(item);
    }

    private static void EnsureBoxCollider(GameObject item)
    {
        if (item.GetComponent<Collider>() == null)
            item.AddComponent<BoxCollider>();
    }

    private static void AddCapsuleCollider(
        GameObject item,
        float radius,
        float height,
        float centerY)
    {
        RemoveColliders(item);
        CapsuleCollider capsule = item.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.radius = radius;
        capsule.height = height;
        capsule.center = new Vector3(0f, centerY, 0f);
    }

    private static void RemoveColliders(GameObject item)
    {
        foreach (Collider collider in item.GetComponents<Collider>())
            Object.DestroyImmediate(collider);
    }

    private static void MarkStatic(GameObject item)
    {
        GameObjectUtility.SetStaticEditorFlags(
            item,
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic);
    }

    private static void MarkNavigationStatic(GameObject item)
    {
#pragma warning disable 0618
        StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(item);
        GameObjectUtility.SetStaticEditorFlags(
            item,
            flags | StaticEditorFlags.NavigationStatic);
#pragma warning restore 0618
    }

    private static void ClearNavigationStatic(GameObject item)
    {
#pragma warning disable 0618
        StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(item);
        if ((flags & StaticEditorFlags.NavigationStatic) != 0)
        {
            GameObjectUtility.SetStaticEditorFlags(
                item,
                flags & ~StaticEditorFlags.NavigationStatic);
        }
#pragma warning restore 0618
    }
}
}
