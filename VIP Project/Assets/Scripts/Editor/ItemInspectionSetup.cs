#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using VIPProject.Player;
using VIPProject.Puzzles;
using VIPProject.UI;

namespace VIPProject.EditorTools
{
    /// <summary>
    /// Tools > VIP > Setup Item Inspection: makes the open scene ready for item inspection.
    /// Adds a global blur Volume (HDRP Depth of Field, weight 0 until an item is inspected), an ItemInspector and its
    /// hint text on the player, and wires every ItemSearchPuzzle in the scene to the inspector. Safe to re-run.
    /// </summary>
    public static class ItemInspectionSetup
    {
        private const string ProfilePath = "Assets/Settings/VIP_InspectBlur.asset";
        private const string VolumeName = "InspectBlurVolume";

        [MenuItem("Tools/VIP/Setup Item Inspection")]
        public static void SetupMenu() => Apply();

        /// <summary>Returns the inspector, or null when the scene has no player (nothing is changed then).</summary>
        internal static ItemInspector Apply()
        {
            var movement = Object.FindFirstObjectByType<PlayerMovement>();
            var look = Object.FindFirstObjectByType<PlayerLook>();
            var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
            if (movement == null || look == null || interactor == null)
            {
                Debug.LogWarning("VIP: No player (PlayerMovement + PlayerLook + PlayerInteractor) in this scene. " +
                                 "Add the player first, then run Tools > VIP > Setup Item Inspection.");
                return null;
            }

            var pivot = (Transform)new SerializedObject(interactor).FindProperty("cameraPivot").objectReferenceValue;
            var actions = (InputActionAsset)new SerializedObject(interactor).FindProperty("inputActions").objectReferenceValue;

            Volume volume = GetOrCreateBlurVolume();

            var inspector = movement.GetComponent<ItemInspector>();
            if (inspector == null) inspector = Undo.AddComponent<ItemInspector>(movement.gameObject);
            PlayerSetupTool.SetRef(inspector, "inputActions", actions);
            PlayerSetupTool.SetRef(inspector, "cameraPivot", pivot);
            PlayerSetupTool.SetRef(inspector, "playerMovement", movement);
            PlayerSetupTool.SetRef(inspector, "playerLook", look);
            PlayerSetupTool.SetRef(inspector, "playerInteractor", interactor);
            PlayerSetupTool.SetRef(inspector, "blurVolume", volume);

            var hint = movement.GetComponent<InspectHintText>();
            if (hint == null) hint = Undo.AddComponent<InspectHintText>(movement.gameObject);
            PlayerSetupTool.SetRef(hint, "inspector", inspector);

            int wired = 0;
            foreach (ItemSearchPuzzle puzzle in Object.FindObjectsByType<ItemSearchPuzzle>(FindObjectsSortMode.None))
            {
                PlayerSetupTool.SetRef(puzzle, "inspector", inspector);
                PrefabUtility.RecordPrefabInstancePropertyModifications(puzzle);
                wired++;
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"VIP: Item inspection ready. Inspector on '{movement.name}', blur volume '{VolumeName}', " +
                      $"{wired} puzzle(s) wired. Save the scene.");
            return inspector;
        }

        private static Volume GetOrCreateBlurVolume()
        {
            VolumeProfile profile = GetOrCreateProfile();

            GameObject existing = GameObject.Find(VolumeName);
            Volume volume = existing != null ? existing.GetComponent<Volume>() : null;
            if (volume == null)
            {
                var go = new GameObject(VolumeName);
                Undo.RegisterCreatedObjectUndo(go, "Create Inspect Blur Volume");
                volume = go.AddComponent<Volume>();
            }
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            volume.priority = 10f;
            volume.weight = 0f; // ItemInspector fades it in while an item is inspected
            return volume;
        }

        private static VolumeProfile GetOrCreateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                PlayerSetupTool.EnsureFolder("Assets/Settings");
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            if (!profile.TryGet(out DepthOfField dof))
                dof = profile.Add<DepthOfField>(true);

            // Manual focus: everything past 1.5 m blurs (the held item is at ItemInspector.holdDistance, 1 m by default),
            // nothing in front of it does. Keep farFocusStart a bit larger than holdDistance.
            dof.active = true;
            dof.focusMode.Override(DepthOfFieldMode.Manual);
            dof.nearFocusStart.Override(0f);
            dof.nearFocusEnd.Override(0f);
            dof.farFocusStart.Override(1.5f);
            dof.farFocusEnd.Override(5f);
            dof.nearMaxBlur = 0f; // plain floats in HDRP, not override parameters
            dof.farMaxBlur = 16f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
#endif
