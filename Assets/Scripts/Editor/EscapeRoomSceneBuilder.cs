using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;

public static class EscapeRoomSceneBuilder
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string XrOriginPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string DeviceSimulatorPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/XR Device Simulator/XR Device Simulator.prefab";
    const string CoinModelPath = "Assets/Models/erme.fbx";
    const string CoinAnimatorPath = "Assets/Models/erme.controller";
    const string KeyModelPath = "Assets/Models/kulcs.fbx";

    [MenuItem("VR Escape Room/Setup Sample Scene")]
    public static void SetupSampleScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        CleanupLegacyCamerasAndOrigins();
        EnsureXrOrigin();
        EnsureDeviceSimulator();
        EnsureInteractionManager();

        var managers = EnsureManagers();
        if (managers.coins.GetComponent<RoomSeal>() == null)
            managers.coins.gameObject.AddComponent<RoomSeal>();
        var box = EnsureTreasureBox();
        var door = EnsureDoor(managers.win);
        EnsureCoins();
        EnsureUi(managers.coinUiRoot);
        EnsureOutdoorEnvironment();

        // Wire coin completion -> open box
        while (managers.coins.onAllCoinsCollected.GetPersistentEventCount() > 0)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(managers.coins.onAllCoinsCollected, 0);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(managers.coins.onAllCoinsCollected, box.Open);

        var doorSo = new SerializedObject(door);
        doorSo.FindProperty("winManager").objectReferenceValue = managers.win;
        doorSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("VR Escape Room: SampleScene setup kész. Play módban Device Simulatorral tesztelhetsz (Game ablak fókusz, jobb egér = nézelődés, WASD = mozgás).");
    }

    static void CleanupLegacyCamerasAndOrigins()
    {
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (cam.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() != null)
                continue;

            // Old leftover Main Camera at scene root
            Object.DestroyImmediate(cam.gameObject);
        }

        foreach (var origin in Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsSortMode.None))
        {
            // Replace incomplete custom origin (no controllers) later; remove all then spawn prefab
            Object.DestroyImmediate(origin.gameObject);
        }
    }

    static void EnsureXrOrigin()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath);
        if (prefab == null)
        {
            Debug.LogError("Nem található az XR Origin prefab: " + XrOriginPrefabPath);
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "XR Origin (XR Rig)";
        instance.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(instance, "Create XR Origin");
    }

    static void EnsureDeviceSimulator()
    {
        if (Object.FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>() != null)
            return;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DeviceSimulatorPrefabPath);
        if (prefab == null)
            return;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "XR Device Simulator";
        Undo.RegisterCreatedObjectUndo(instance, "Create Device Simulator");
    }

    static void EnsureInteractionManager()
    {
        if (Object.FindFirstObjectByType<XRInteractionManager>() != null)
            return;

        var go = new GameObject("XR Interaction Manager");
        go.AddComponent<XRInteractionManager>();
        Undo.RegisterCreatedObjectUndo(go, "Create Interaction Manager");
    }

    struct Managers
    {
        public CoinManager coins;
        public WinManager win;
        public Transform coinUiRoot;
    }

    static Managers EnsureManagers()
    {
        var existing = GameObject.Find("GameManagers");
        if (existing != null)
            Object.DestroyImmediate(existing);

        var root = new GameObject("GameManagers");
        var coins = root.AddComponent<CoinManager>();
        var win = root.AddComponent<WinManager>();
        Undo.RegisterCreatedObjectUndo(root, "Create GameManagers");
        return new Managers { coins = coins, win = win, coinUiRoot = root.transform };
    }

    static TreasureBox EnsureTreasureBox()
    {
        var old = GameObject.Find("TreasureBox");
        if (old != null)
            Object.DestroyImmediate(old);

        // Place beside the front doorway
        var boxRoot = new GameObject("TreasureBox");
        boxRoot.transform.position = new Vector3(0.4f, 0f, -6.3f);
        Undo.RegisterCreatedObjectUndo(boxRoot, "Create TreasureBox");

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "BoxBody";
        body.transform.SetParent(boxRoot.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        body.transform.localScale = new Vector3(0.7f, 0.5f, 0.5f);
        SetColor(body, new Color(0.45f, 0.28f, 0.12f));

        var lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lid.name = "BoxLid";
        lid.transform.SetParent(boxRoot.transform, false);
        lid.transform.localPosition = new Vector3(0f, 0.62f, -0.2f);
        lid.transform.localScale = new Vector3(0.72f, 0.08f, 0.52f);
        SetColor(lid, new Color(0.55f, 0.35f, 0.15f));

        // Key from Blender model, hidden until open
        var keyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyModelPath);
        GameObject key;
        if (keyPrefab != null)
            key = (GameObject)PrefabUtility.InstantiatePrefab(keyPrefab);
        else
            key = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        key.name = "kulcs";
        key.transform.SetParent(boxRoot.transform, false);
        key.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        key.transform.localScale = new Vector3(18f, 18f, 18f);
        key.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        EnsureGrab(key, kinematic: true);
        if (key.GetComponent<KeyItem>() == null)
            key.AddComponent<KeyItem>();
        if (key.GetComponent<KeyPickup>() == null)
            key.AddComponent<KeyPickup>();

        var box = boxRoot.AddComponent<TreasureBox>();
        var so = new SerializedObject(box);
        so.FindProperty("lid").objectReferenceValue = lid.transform;
        so.FindProperty("keyObject").objectReferenceValue = key;
        so.FindProperty("openAngle").floatValue = -110f;
        so.ApplyModifiedPropertiesWithoutUndo();

        key.SetActive(false);
        return box;
    }

    static DoorController EnsureDoor(WinManager win)
    {
        var old = GameObject.Find("EscapeDoor");
        if (old != null)
            Object.DestroyImmediate(old);

        // Replace solid front wall with two segments + doorway gap
        var frontWall = GameObject.Find("Elulso_fal");
        if (frontWall != null)
            Object.DestroyImmediate(frontWall);

        // ~1m clear doorway centered at x = -1.5, walls overlap the frame slightly.
        CreateWallSegment("Elulso_fal_bal", new Vector3(-4.98f, 1.5f, -7.5f), new Vector3(6.04f, 3f, 0.5f));
        CreateWallSegment("Elulso_fal_jobb", new Vector3(3.48f, 1.5f, -7.5f), new Vector3(8.04f, 3f, 0.5f));
        CreateWallSegment("Elulso_fal_felso", new Vector3(-1.5f, 2.72f, -7.5f), new Vector3(1.12f, 0.65f, 0.5f));

        var doorRoot = new GameObject("EscapeDoor");
        doorRoot.transform.position = new Vector3(RoomSeal.DoorCenterX, 0f, -7.25f);
        Undo.RegisterCreatedObjectUndo(doorRoot, "Create EscapeDoor");

        var pivot = new GameObject("DoorPivot");
        pivot.transform.SetParent(doorRoot.transform, false);
        pivot.transform.localPosition = new Vector3(-RoomSeal.DoorClearWidth * 0.5f, 0f, 0f);

        var doorLeaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        doorLeaf.name = "DoorLeaf";
        doorLeaf.transform.SetParent(pivot.transform, false);
        doorLeaf.transform.localPosition = new Vector3(RoomSeal.DoorClearWidth * 0.5f, 1.2f, 0.04f);
        doorLeaf.transform.localScale = new Vector3(RoomSeal.DoorClearWidth + 0.06f, 2.45f, 0.45f);
        SetColor(doorLeaf, new Color(0.35f, 0.22f, 0.1f));

        var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blocker.name = "DoorwayBlocker";
        Object.DestroyImmediate(blocker.GetComponent<MeshRenderer>());
        blocker.transform.SetParent(doorRoot.transform, false);
        blocker.transform.localPosition = new Vector3(0f, 1.2f, 0.04f);
        blocker.transform.localScale = new Vector3(RoomSeal.DoorClearWidth + 0.08f, 2.55f, 0.5f);

        var door = doorLeaf.AddComponent<DoorController>();
        var so = new SerializedObject(door);
        so.FindProperty("doorPivot").objectReferenceValue = pivot.transform;
        so.FindProperty("doorCollider").objectReferenceValue = doorLeaf.GetComponent<Collider>();
        so.FindProperty("openAngle").floatValue = 95f;
        so.FindProperty("winManager").objectReferenceValue = win;
        so.ApplyModifiedPropertiesWithoutUndo();

        var exitZoneGo = new GameObject("ExitZone");
        exitZoneGo.transform.SetParent(doorRoot.transform, false);
        exitZoneGo.transform.localPosition = new Vector3(0f, 1.15f, -1.9f);
        var exitCol = exitZoneGo.AddComponent<BoxCollider>();
        exitCol.isTrigger = true;
        exitCol.size = new Vector3(2.4f, 2.6f, 2f);
        var exitZone = exitZoneGo.AddComponent<ExitZone>();
        exitZone.SetWinManager(win);

        return door;
    }

    static void EnsureOutdoorEnvironment()
    {
        var old = GameObject.Find("OutdoorEnvironment");
        if (old != null)
            Object.DestroyImmediate(old);

        var root = new GameObject("OutdoorEnvironment");
        Undo.RegisterCreatedObjectUndo(root, "Create OutdoorEnvironment");

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "OutdoorGround";
        ground.transform.SetParent(root.transform, false);
        ground.transform.position = new Vector3(0f, -0.02f, -15f);
        ground.transform.localScale = new Vector3(25f, 1f, 25f);
        SetColor(ground, new Color(0.22f, 0.38f, 0.2f));

        var random = new System.Random(12345);
        for (int i = 0; i < 80; i++)
        {
            Vector3 position;
            do
            {
                position = new Vector3(
                    RandomRange(random, -45f, 45f),
                    0f,
                    RandomRange(random, -55f, 35f));
            } while (position.x > -8f && position.x < 8f && position.z > -10f && position.z < 8f);

            CreateSimpleTree(root.transform, position, RandomRange(random, 0.85f, 1.45f), i);
        }
    }

    static void CreateSimpleTree(Transform parent, Vector3 position, float scale, int index)
    {
        var tree = new GameObject($"OutdoorTree_{index + 1}");
        tree.transform.SetParent(parent, false);
        tree.transform.position = position;

        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(tree.transform, false);
        trunk.transform.localPosition = new Vector3(0f, 1.2f * scale, 0f);
        trunk.transform.localScale = new Vector3(0.22f, 1.2f * scale, 0.22f);
        SetColor(trunk, new Color(0.35f, 0.24f, 0.14f));

        var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaves.name = "Leaves";
        leaves.transform.SetParent(tree.transform, false);
        leaves.transform.localPosition = new Vector3(0f, 3.1f * scale, 0f);
        leaves.transform.localScale = Vector3.one * (1.9f * scale);
        SetColor(leaves, new Color(0.18f, 0.46f, 0.2f));
    }

    static void CreateWallSegment(string name, Vector3 position, Vector3 scale)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.position = position;
        wall.transform.localScale = scale;

        // Match existing wall material if possible
        var sample = GameObject.Find("Hatso_fal");
        var sampleRenderer = sample != null ? sample.GetComponent<Renderer>() : null;
        if (sampleRenderer != null && sampleRenderer.sharedMaterial != null)
            wall.GetComponent<Renderer>().sharedMaterial = sampleRenderer.sharedMaterial;
        else
            SetColor(wall, new Color(0.55f, 0.7f, 0.45f));
    }

    static void EnsureCoins()
    {
        var oldRoot = GameObject.Find("Coins");
        if (oldRoot != null)
            Object.DestroyImmediate(oldRoot);

        // Remove leftover single coin/key instances at scene root
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.parent != null)
                continue;
            if (t.name == "erme" || t.name == "kulcs" || t.name.StartsWith("erme_"))
                Object.DestroyImmediate(t.gameObject);
        }

        var root = new GameObject("Coins");
        Undo.RegisterCreatedObjectUndo(root, "Create Coins");

        var coinModel = AssetDatabase.LoadAssetAtPath<GameObject>(CoinModelPath);
        var animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CoinAnimatorPath);

        Vector3[] positions =
        {
            new Vector3(-3.5f, 1.1f, -3.0f),
            new Vector3(3.2f, 1.1f, -2.5f),
            new Vector3(-2.0f, 1.1f, 2.8f),
            new Vector3(3.5f, 1.1f, 3.0f),
            new Vector3(0.0f, 1.2f, 0.0f),
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject coin;
            if (coinModel != null)
                coin = (GameObject)PrefabUtility.InstantiatePrefab(coinModel);
            else
                coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            coin.name = $"erme_{i + 1}";
            coin.transform.SetParent(root.transform, false);
            coin.transform.position = positions[i];
            coin.transform.localScale = new Vector3(18f, 18f, 4f);

            var animator = coin.GetComponent<Animator>();
            if (animator == null)
                animator = coin.AddComponent<Animator>();
            if (animatorController != null)
                animator.runtimeAnimatorController = animatorController;

            EnsureGrab(coin, kinematic: true);
            if (coin.GetComponent<CoinPickup>() == null)
                coin.AddComponent<CoinPickup>();
        }
    }

    static void EnsureUi(Transform _)
    {
        var old = GameObject.Find("CoinWorldUI");
        if (old != null)
            Object.DestroyImmediate(old);

        var oldKey = GameObject.Find("KeyWorldUI");
        if (oldKey != null)
            Object.DestroyImmediate(oldKey);

        var oldWin = GameObject.Find("WinWorldUI");
        if (oldWin != null)
            Object.DestroyImmediate(oldWin);

        // Coin HUD - bottom right
        var canvasGo = new GameObject("CoinWorldUI");
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create Coin UI");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();

        var textGo = new GameObject("CoinLabel");
        textGo.transform.SetParent(canvasGo.transform, false);
        var label = textGo.AddComponent<TextMeshProUGUI>();
        label.text = "Coins: 0/5";
        label.fontSize = 42;
        label.alignment = TextAlignmentOptions.BottomRight;
        label.color = new Color(1f, 0.96f, 0.75f);
        var labelRt = textGo.GetComponent<RectTransform>();
        labelRt.anchorMin = new Vector2(1f, 0f);
        labelRt.anchorMax = new Vector2(1f, 0f);
        labelRt.pivot = new Vector2(1f, 0f);
        labelRt.sizeDelta = new Vector2(420f, 90f);
        labelRt.anchoredPosition = new Vector2(-36f, 28f);

        var coinUi = canvasGo.AddComponent<CoinUI>();
        var coinUiSo = new SerializedObject(coinUi);
        coinUiSo.FindProperty("label").objectReferenceValue = label;
        coinUiSo.ApplyModifiedPropertiesWithoutUndo();

        // Key HUD - bottom left
        var keyCanvasGo = new GameObject("KeyWorldUI");
        Undo.RegisterCreatedObjectUndo(keyCanvasGo, "Create Key UI");
        var keyCanvas = keyCanvasGo.AddComponent<Canvas>();
        keyCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        keyCanvasGo.AddComponent<CanvasScaler>();

        var keyTextGo = new GameObject("KeyLabel");
        keyTextGo.transform.SetParent(keyCanvasGo.transform, false);
        var keyLabel = keyTextGo.AddComponent<TextMeshProUGUI>();
        keyLabel.text = "Key: 0/1";
        keyLabel.fontSize = 42;
        keyLabel.alignment = TextAlignmentOptions.BottomLeft;
        keyLabel.color = new Color(0.85f, 0.95f, 1f);
        var keyLabelRt = keyTextGo.GetComponent<RectTransform>();
        keyLabelRt.anchorMin = new Vector2(0f, 0f);
        keyLabelRt.anchorMax = new Vector2(0f, 0f);
        keyLabelRt.pivot = new Vector2(0f, 0f);
        keyLabelRt.sizeDelta = new Vector2(420f, 90f);
        keyLabelRt.anchoredPosition = new Vector2(36f, 28f);

        var keyUi = keyCanvasGo.AddComponent<KeyUI>();
        var keyUiSo = new SerializedObject(keyUi);
        keyUiSo.FindProperty("label").objectReferenceValue = keyLabel;
        keyUiSo.ApplyModifiedPropertiesWithoutUndo();

        // Win panel (hidden overlay)
        var winGo = new GameObject("WinWorldUI");
        Undo.RegisterCreatedObjectUndo(winGo, "Create Win UI");
        var winCanvas = winGo.AddComponent<Canvas>();
        winCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        winCanvas.sortingOrder = 100;
        winGo.AddComponent<CanvasScaler>();
        var winRt = winGo.GetComponent<RectTransform>();
        winRt.anchorMin = Vector2.zero;
        winRt.anchorMax = Vector2.one;
        winRt.offsetMin = Vector2.zero;
        winRt.offsetMax = Vector2.zero;

        var winTextGo = new GameObject("WinLabel");
        winTextGo.transform.SetParent(winGo.transform, false);
        var winLabel = winTextGo.AddComponent<TextMeshProUGUI>();
        winLabel.text = "Kijutottál!";
        winLabel.fontSize = 96;
        winLabel.alignment = TextAlignmentOptions.Center;
        winLabel.color = new Color(0.7f, 1f, 0.7f);
        var winLabelRt = winTextGo.GetComponent<RectTransform>();
        winLabelRt.anchorMin = Vector2.zero;
        winLabelRt.anchorMax = Vector2.one;
        winLabelRt.offsetMin = Vector2.zero;
        winLabelRt.offsetMax = Vector2.zero;

        winGo.SetActive(false);

        var winManager = Object.FindFirstObjectByType<WinManager>();
        if (winManager != null)
        {
            var so = new SerializedObject(winManager);
            so.FindProperty("winPanel").objectReferenceValue = winGo;
            so.FindProperty("winText").objectReferenceValue = winLabel;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // EventSystem for UI if missing
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }
    }

    static void EnsureGrab(GameObject go, bool kinematic)
    {
        var col = go.GetComponentInChildren<Collider>();
        if (col == null)
        {
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.radius = 0.05f;
            capsule.height = 0.12f;
        }

        var rb = go.GetComponent<Rigidbody>();
        if (rb == null)
            rb = go.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.isKinematic = kinematic;

        var grab = go.GetComponent<XRGrabInteractable>();
        if (grab == null)
            grab = go.AddComponent<XRGrabInteractable>();
        grab.movementType = XRGrabInteractable.MovementType.Instantaneous;
    }

    static void SetColor(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if (renderer == null)
            return;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader);
        mat.color = color;
        renderer.sharedMaterial = mat;
    }

    static float RandomRange(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }
}
