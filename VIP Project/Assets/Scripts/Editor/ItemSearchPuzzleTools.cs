#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VIPProject.Cutscenes;
using VIPProject.Puzzles;
using VIPProject.UI;

namespace VIPProject.EditorTools
{
    /// <summary>
    /// Tools > VIP > Build Item Search Puzzle Scene: a new scene with a room, a door cutscene and the puzzle.
    /// Tools > VIP > Add Item Search Puzzle To Scene: drops the same puzzle prefab into any open scene and
    /// wires it to that scene's DoorCutscene. Never builds a player.
    /// </summary>
    public static class ItemSearchPuzzleTools
    {
        private const string ScenePath = "Assets/Scenes/ItemSearchPuzzle.unity";
        private const string PrefabPath = "Assets/Prefabs/ItemSearchPuzzle.prefab";
        private const string DataFolder = "Assets/Data/Puzzle";

        // Spawn points for the room built by the door cutscene scene (front room: x -10..10, z -10..10, door at z = 10).
        private static readonly Vector3[] RoomSpawnPoints =
        {
            new Vector3(-7.5f, 0.9f, -7f), new Vector3(-2.5f, 0.9f, -7.5f),
            new Vector3(2.5f, 0.9f, -7.5f), new Vector3(7.5f, 0.9f, -7f),
            new Vector3(-7.5f, 0.9f, 0f), new Vector3(7.5f, 0.9f, 0f),
            new Vector3(-6f, 0.9f, 6f), new Vector3(6f, 0.9f, 6f),
            new Vector3(0f, 0.9f, -9f), new Vector3(-4f, 0.9f, 3f),
            new Vector3(4f, 0.9f, 3f), new Vector3(0f, 0.9f, 8f),
        };

        // Item spots in the blockout room: on top of tables, shelves and the crate stack (see BuildBlockoutRoom).
        private static readonly Vector3[] BlockoutSpawnPoints =
        {
            new Vector3(-5.5f, 1.1f, -6f), new Vector3(5.5f, 1.1f, -6f),
            new Vector3(-7.5f, 1.5f, -1.5f), new Vector3(7.5f, 1.5f, -1.5f),
            new Vector3(0f, 1.3f, -3f), new Vector3(-7.5f, 1.5f, 5f),
            new Vector3(7.5f, 1.5f, 5f), new Vector3(-4.5f, 1.1f, 8f),
            new Vector3(4.5f, 1.1f, 8f), new Vector3(0f, 1.5f, -9.4f),
            new Vector3(-4f, 1.1f, 2f), new Vector3(4f, 1.1f, 2f),
        };

        [MenuItem("Tools/VIP/Build Item Search Puzzle Scene")]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Item Search Puzzle", $"{ScenePath} already exists. Replace it?", "Replace", "Cancel"))
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(PrefabPath); // rebuilt below so it always has the current defaults

            Transform door = BuildBlockoutRoom();
            Physics.SyncTransforms(); // so the player spawn raycast sees the new floor

            // Player, cutscene camera and DoorCutscene come from the existing door cutscene setup.
            DoorCutscene cutscene = PlayerSetupTool.SetupDoorCutscene(door);
            if (cutscene == null)
            {
                Debug.LogError("VIP: Door cutscene setup failed, puzzle scene not built.");
                return;
            }
            PlayerSetupTool.BuildPromptUI(Object.FindFirstObjectByType<VIPProject.Player.PlayerInteractor>());

            ItemSearchPuzzle puzzle = AddPuzzleToScene(cutscene, Vector3.zero, BlockoutSpawnPoints);
            ItemInspectionSetup.Apply();
            Selection.activeGameObject = puzzle.gameObject;

            PlayerSetupTool.EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"VIP: Item search puzzle scene saved to {ScenePath}. Press Play: pick the clued items in order.");
        }

        /// <summary>
        /// Greybox room: 16 x 20 m, furniture to hide items on, and an exit door in the back wall
        /// leading to a small goal corridor that is revealed when the cutscene opens the door.
        /// Returns the door (it slides up into the lintel).
        /// </summary>
        private static Transform BuildBlockoutRoom()
        {
            Material wall = PlayerSetupTool.GetOrCreateMaterial("VIP_Wall", new Color(0.62f, 0.62f, 0.66f));
            Material floor = PlayerSetupTool.GetOrCreateMaterial("VIP_Floor", new Color(0.28f, 0.3f, 0.34f));
            Material doorMat = PlayerSetupTool.GetOrCreateMaterial("VIP_Door", new Color(0.45f, 0.27f, 0.12f));
            Material wood = PlayerSetupTool.GetOrCreateMaterial("VIP_Furniture", new Color(0.4f, 0.3f, 0.2f));
            Material exit = PlayerSetupTool.GetOrCreateMaterial("VIP_Exit", new Color(0.2f, 0.8f, 0.3f));

            var room = new GameObject("PuzzleRoom");
            Transform t = room.transform;

            // Main room: x -8..8, z -10..10.
            PlayerSetupTool.Box(t, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(16f, 1f, 20f), floor);
            PlayerSetupTool.Box(t, "WallFront", new Vector3(0f, 2f, -10f), new Vector3(16f, 4f, 0.4f), wall);
            PlayerSetupTool.Box(t, "WallLeft", new Vector3(-8f, 2f, 0f), new Vector3(0.4f, 4f, 20f), wall);
            PlayerSetupTool.Box(t, "WallRight", new Vector3(8f, 2f, 0f), new Vector3(0.4f, 4f, 20f), wall);
            // Back wall with a 2.4 m doorway centered at x = 0.
            PlayerSetupTool.Box(t, "WallBackLeft", new Vector3(-4.6f, 2f, 10f), new Vector3(6.8f, 4f, 0.4f), wall);
            PlayerSetupTool.Box(t, "WallBackRight", new Vector3(4.6f, 2f, 10f), new Vector3(6.8f, 4f, 0.4f), wall);
            PlayerSetupTool.Box(t, "DoorLintel", new Vector3(0f, 3.5f, 10f), new Vector3(2.4f, 1f, 0.4f), wall);

            // Exit door: slides up into the lintel. Must not be static (it moves).
            GameObject door = PlayerSetupTool.Box(t, "Door", new Vector3(0f, 1.5f, 10f), new Vector3(2.4f, 3f, 0.3f), doorMat);
            GameObjectUtility.SetStaticEditorFlags(door, 0);

            // Goal corridor behind the door: x -3..3, z 10..16.
            PlayerSetupTool.Box(t, "CorridorFloor", new Vector3(0f, -0.5f, 13f), new Vector3(6f, 1f, 6f), floor);
            PlayerSetupTool.Box(t, "CorridorLeft", new Vector3(-3f, 2f, 13f), new Vector3(0.4f, 4f, 6f), wall);
            PlayerSetupTool.Box(t, "CorridorRight", new Vector3(3f, 2f, 13f), new Vector3(0.4f, 4f, 6f), wall);
            PlayerSetupTool.Box(t, "CorridorEnd", new Vector3(0f, 2f, 16f), new Vector3(6.4f, 4f, 0.4f), wall);
            PlayerSetupTool.Box(t, "ExitMarker", new Vector3(0f, 0.5f, 14f), new Vector3(0.8f, 1f, 0.8f), exit);

            // Furniture that carries the items (tops match BlockoutSpawnPoints).
            PlayerSetupTool.Box(t, "TableFrontLeft", new Vector3(-5.5f, 0.4f, -6f), new Vector3(2f, 0.8f, 1f), wood);
            PlayerSetupTool.Box(t, "TableFrontRight", new Vector3(5.5f, 0.4f, -6f), new Vector3(2f, 0.8f, 1f), wood);
            PlayerSetupTool.Box(t, "ShelfLeftA", new Vector3(-7.5f, 0.6f, -1.5f), new Vector3(0.8f, 1.2f, 2f), wood);
            PlayerSetupTool.Box(t, "ShelfRightA", new Vector3(7.5f, 0.6f, -1.5f), new Vector3(0.8f, 1.2f, 2f), wood);
            PlayerSetupTool.Box(t, "CrateStack", new Vector3(0f, 0.5f, -3f), new Vector3(1.2f, 1f, 1.2f), wood);
            PlayerSetupTool.Box(t, "ShelfLeftB", new Vector3(-7.5f, 0.6f, 5f), new Vector3(0.8f, 1.2f, 2f), wood);
            PlayerSetupTool.Box(t, "ShelfRightB", new Vector3(7.5f, 0.6f, 5f), new Vector3(0.8f, 1.2f, 2f), wood);
            PlayerSetupTool.Box(t, "TableBack", new Vector3(-4.5f, 0.4f, 8f), new Vector3(2f, 0.8f, 1f), wood);
            PlayerSetupTool.Box(t, "TableBackRight", new Vector3(4.5f, 0.4f, 8f), new Vector3(2f, 0.8f, 1f), wood);
            PlayerSetupTool.Box(t, "ShelfFrontWall", new Vector3(0f, 0.6f, -9.4f), new Vector3(3f, 1.2f, 0.8f), wood);
            PlayerSetupTool.Box(t, "TableMidLeft", new Vector3(-4f, 0.4f, 2f), new Vector3(2f, 0.8f, 1f), wood);
            PlayerSetupTool.Box(t, "TableMidRight", new Vector3(4f, 0.4f, 2f), new Vector3(2f, 0.8f, 1f), wood);

            Undo.RegisterCreatedObjectUndo(room, "Create Puzzle Room");
            return door.transform;
        }

        [MenuItem("Tools/VIP/Add Item Search Puzzle To Scene")]
        public static void AddToOpenScene()
        {
            var cutscene = Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponentInParent<DoorCutscene>()
                : null;
            if (cutscene == null) cutscene = Object.FindFirstObjectByType<DoorCutscene>();
            if (cutscene == null)
                Debug.LogWarning("VIP: No DoorCutscene in this scene (run Tools > VIP > Door Cutscene Wizard first). " +
                                 "The puzzle is added anyway: wire its 'On Solved' event yourself.");

            Vector3 origin = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            ItemSearchPuzzle puzzle = AddPuzzleToScene(cutscene, origin, null);
            Selection.activeGameObject = puzzle.gameObject;
            Debug.Log("VIP: Puzzle added. Move the SpawnPoints children to where items may appear (needs 10+), " +
                      "and make sure the player has a PlayerInteractor.");
        }

        internal static ItemSearchPuzzle AddPuzzleToScene(DoorCutscene cutscene, Vector3 position, Vector3[] spawnPointsOverride)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = CreatePrefab();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
            Undo.RegisterCreatedObjectUndo(instance, "Add Item Search Puzzle");
            instance.transform.position = position;

            if (spawnPointsOverride != null)
            {
                Transform points = instance.transform.Find("SpawnPoints");
                for (int i = 0; i < points.childCount && i < spawnPointsOverride.Length; i++)
                    points.GetChild(i).position = spawnPointsOverride[i];
            }

            var puzzle = instance.GetComponent<ItemSearchPuzzle>();
            if (cutscene != null)
            {
                // Scene reference, so it lives on the instance, not in the prefab asset.
                UnityEventTools.AddPersistentListener(puzzle.OnSolved, cutscene.Play);
                PrefabUtility.RecordPrefabInstancePropertyModifications(puzzle);
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return puzzle;
        }

        private static GameObject CreatePrefab()
        {
            PlayerSetupTool.EnsureFolder("Assets/Prefabs");

            var root = new GameObject("ItemSearchPuzzle");
            var puzzle = root.AddComponent<ItemSearchPuzzle>();

            var pointsRoot = new GameObject("SpawnPoints");
            pointsRoot.transform.SetParent(root.transform, false);
            var points = new Transform[RoomSpawnPoints.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject($"SpawnPoint{i + 1}");
                p.transform.SetParent(pointsRoot.transform, false);
                p.transform.localPosition = RoomSpawnPoints[i];
                points[i] = p.transform;
            }

            BuildClueCanvas(root.transform, puzzle);

            var so = new SerializedObject(puzzle);
            SetObjectArray(so.FindProperty("spawnPoints"), points);
            so.FindProperty("set").objectReferenceValue = GetOrCreateDefaultSet();
            so.FindProperty("itemMaterial").objectReferenceValue =
                PlayerSetupTool.GetOrCreateMaterial("VIP_PuzzleItem", Color.white);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        private static void BuildClueCanvas(Transform parent, ItemSearchPuzzle puzzle)
        {
            var canvasGo = new GameObject("PuzzleClue", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(parent, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)labelGo.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero; // bottom-left
            rect.anchoredPosition = new Vector2(30f, 30f);
            rect.sizeDelta = new Vector2(700f, 110f);
            var label = labelGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 30;
            label.alignment = TextAnchor.LowerLeft;
            label.supportRichText = true;
            label.color = Color.white;
            label.raycastTarget = false;
            labelGo.AddComponent<Shadow>();

            var clue = canvasGo.AddComponent<PuzzleClueText>();
            var so = new SerializedObject(clue);
            so.FindProperty("puzzle").objectReferenceValue = puzzle;
            so.FindProperty("label").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static PuzzleSet GetOrCreateDefaultSet()
        {
            const string path = DataFolder + "/DefaultPuzzleSet.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PuzzleSet>(path);
            if (existing != null) return existing;

            var set = ScriptableObject.CreateInstance<PuzzleSet>();
            var so = new SerializedObject(set);
            SetObjectArray(so.FindProperty("items"), new Object[]
            {
                GetOrCreateItem("Crate", PrimitiveType.Cube),
                GetOrCreateItem("Ball", PrimitiveType.Sphere),
                GetOrCreateItem("Pill", PrimitiveType.Capsule),
                GetOrCreateItem("Barrel", PrimitiveType.Cylinder),
            });
            SetObjectArray(so.FindProperty("colors"), new Object[]
            {
                GetOrCreateColor("Red", new Color(0.85f, 0.1f, 0.1f)),
                GetOrCreateColor("Blue", new Color(0.1f, 0.3f, 0.9f)),
                GetOrCreateColor("Green", new Color(0.1f, 0.7f, 0.2f)),
                GetOrCreateColor("Yellow", new Color(0.95f, 0.85f, 0.1f)),
                GetOrCreateColor("Purple", new Color(0.6f, 0.2f, 0.8f)),
            });
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(set, path);
            return set;
        }

        private static PuzzleColorData GetOrCreateColor(string displayName, Color color)
        {
            string path = $"{DataFolder}/{displayName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PuzzleColorData>(path);
            if (existing != null) return existing;

            PlayerSetupTool.EnsureFolder("Assets/Data");
            PlayerSetupTool.EnsureFolder(DataFolder);
            var data = ScriptableObject.CreateInstance<PuzzleColorData>();
            var so = new SerializedObject(data);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("color").colorValue = color;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        private static PuzzleItemData GetOrCreateItem(string displayName, PrimitiveType shape)
        {
            string path = $"{DataFolder}/{displayName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PuzzleItemData>(path);
            if (existing != null) return existing;

            PlayerSetupTool.EnsureFolder("Assets/Data");
            PlayerSetupTool.EnsureFolder(DataFolder);
            var item = ScriptableObject.CreateInstance<PuzzleItemData>();
            var so = new SerializedObject(item);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("placeholderShape").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(PrimitiveType)), shape);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        private static void SetObjectArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
#endif
