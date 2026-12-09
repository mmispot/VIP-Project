using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using GM = VIPProject.Core.GameManager.GameManager;
using VIPProject.Items;
using VIPProject.Player;

namespace VIPProject.Puzzles
{
    /// <summary>
    /// Item search puzzle: 6 randomly generated items are hidden around the room. The player gets a hint
    /// for the first one; finding it reveals one character of GameManager's end-game code and the hint for the next, and so on.
    /// When all are found the full code is known and onSolved fires (the safe is built elsewhere and reads Code).
    /// Items, colors and positions are re-rolled after a wrong pick; the code stays the same.
    /// Self-contained: no scene-specific code, so the prefab can be dropped into any scene that has a player
    /// with a PlayerInteractor.
    /// </summary>
    public class ItemSearchPuzzle : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private const char NoCode = '\0';

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly List<string> _clueLines = new List<string>();
        private readonly StringBuilder _collected = new StringBuilder();
        private readonly List<int> _pointOrder = new List<int>();
        private IReadOnlyList<PuzzlePick> _targets;
        private string _code;
        private MaterialPropertyBlock _block;
        private int _progress;
        private int _attempt;
        private bool _solved;
        private bool _failed;
        private bool _restartPending;
        private int _generation;
        private Coroutine _resetRoutine;

        [Header("Content")]
        [Tooltip("The items and colors to search for. Needs at least as many of each as targets.")]
        [SerializeField] private PuzzleSet set;
        [Tooltip("Shared material for spawned items. Color is applied per item without creating new materials.")]
        [SerializeField] private Material itemMaterial;
        [Tooltip("Scale for placeholder primitives. Prefabs keep their own scale.")]
        [SerializeField] private float placeholderScale = 0.4f;

        [Header("Layout")]
        [Tooltip("How many items the player must find (and code characters they earn).")]
        [SerializeField, Min(1)] private int targetCount = 6;
        [Tooltip("Wrong-but-similar items placed among the real ones.")]
        [SerializeField, Min(0)] private int decoyCount = 4;
        [Tooltip("Needs at least targetCount + decoyCount points. Each attempt uses a random subset.")]
        [SerializeField] private Transform[] spawnPoints;
        [Tooltip("0 = different every run. Any other value gives a repeatable puzzle (useful for testing).")]
        [SerializeField] private int seed;
        [Tooltip("A wrong pick restarts the search with a fresh layout (the code stays the same).")]
        [SerializeField] private bool resetOnWrongPick = true;
        [Tooltip("Seconds the player sees the 'try again' state (items locked) before the layout re-rolls. 0 = instant.")]
        [SerializeField, Min(0f)] private float resetDelay = 2f;

        [Header("Inspection")]
        [Tooltip("Optional. When set, a correct item is held up for inspection and its code character must be found on it. " +
                 "When empty the character is revealed on pickup. Scene object: wired by Tools > VIP > Setup Item Inspection.")]
        [SerializeField] private ItemInspector inspector;

        [Header("Events")]
        [SerializeField] private UnityEvent onSolved;
        [SerializeField] private UnityEvent onWrongPick;

        public int TargetCount => _targets != null ? _targets.Count : 0;
        public UnityEvent OnSolved => onSolved;
        public int Progress => _progress;
        public bool Solved => _solved;
        /// <summary>True while the wrong-pick "try again" pause runs. Items are locked until the re-roll.</summary>
        public bool Failed => _failed;
        /// <summary>The full code (GameManager's end-game code). Same for the whole session, even after resets.</summary>
        public string Code => _code;
        /// <summary>Characters earned so far, e.g. "A7".</summary>
        public string CollectedCode => _collected.ToString();
        /// <summary>Hint for the item to find next, e.g. "Red Crate". Empty once everything is found.</summary>
        public string CurrentHint => _solved ? string.Empty : GetClueLine(_progress);

        /// <summary>Raised whenever the clue or the progress changes (new attempt, correct pick, solved).</summary>
        public event Action ProgressChanged;
        /// <summary>Raised on a wrong pick, just before the puzzle resets.</summary>
        public event Action WrongPick;

        private void Start()
        {
            if (!Validate())
            {
                enabled = false;
                return;
            }
            _block = new MaterialPropertyBlock();
            if (TryResolveCode(out _code, false))
            {
                Begin();
                return;
            }
            // GameManager's debug start runs in its own Start(), which may come after ours. Give it one frame.
            StartCoroutine(ResolveCodeNextFrame());
        }

        private IEnumerator ResolveCodeNextFrame()
        {
            yield return null;
            if (!TryResolveCode(out _code, true))
            {
                enabled = false;
                yield break;
            }
            Begin();
        }

        private void OnEnable()
        {
            // Disabled during the try-again pause: the routine is gone, so re-roll now (Start has run by then).
            if (_restartPending && _targets != null)
            {
                _restartPending = false;
                Begin();
            }
        }

        private void OnDisable()
        {
            _resetRoutine = null; // Unity stops the coroutine itself on disable.
            if (_failed)
            {
                _failed = false;
                _restartPending = true;
            }
        }

        /// <summary>Clue text for target i, e.g. "Red Crate".</summary>
        public string GetClueLine(int index) => index >= 0 && index < _clueLines.Count ? _clueLines[index] : string.Empty;

        [ContextMenu("Restart Puzzle")]
        public void Restart()
        {
            if (!isActiveAndEnabled) return;
            if (_resetRoutine != null) StopCoroutine(_resetRoutine);
            _resetRoutine = null;
            _failed = false;
            _solved = false;
            Begin();
        }

        // The code always comes from GameManager (the keypad someone else owns checks that same code). No fallback:
        // a puzzle that handed out a different code would be unsolvable, so we fail loudly instead.
        private bool TryResolveCode(out string code, bool logErrors)
        {
            code = null;
            GM gm = GM.instance;
            if (gm == null)
            {
                if (logErrors) Debug.LogError("ItemSearchPuzzle: no GameManager in the scene. Start from the Title screen, " +
                               "or add the GameManager prefab and enable its debug start.", this);
                return false;
            }
            if (!GameCodeSource.TryBuild(gm.endGameCode, targetCount, out code))
            {
                if (logErrors) Debug.LogError($"ItemSearchPuzzle: GameManager has no usable code for {targetCount} characters " +
                               "(endGameCode is empty or too short). StartGame() must run before this scene loads.", this);
                return false;
            }
            return true;
        }

        private bool Validate()
        {
            if (set == null)
            {
                Debug.LogError("ItemSearchPuzzle: assign a PuzzleSet.", this);
                return false;
            }
            if (!set.IsValid(1, out string problem))
            {
                Debug.LogError($"ItemSearchPuzzle: {problem}", this);
                return false;
            }
            if (spawnPoints == null || spawnPoints.Length < targetCount)
            {
                Debug.LogError($"ItemSearchPuzzle: need at least {targetCount} spawn points.", this);
                return false;
            }
            if (spawnPoints.Length < targetCount + decoyCount)
            {
                decoyCount = spawnPoints.Length - targetCount;
                Debug.LogWarning($"ItemSearchPuzzle: only {spawnPoints.Length} spawn points, using {decoyCount} decoys.", this);
            }
            return true;
        }

        private void Begin()
        {
            _generation++;
            ClearSpawned();
            _progress = 0;
            _collected.Clear();

            var rng = seed != 0 ? new System.Random(seed + _attempt) : new System.Random();
            PuzzleLayout layout = PuzzleSequenceGenerator.Generate(set.Items.Count, set.Colors.Count, targetCount, decoyCount, rng);
            _targets = layout.Targets;

            _clueLines.Clear();
            foreach (PuzzlePick target in _targets)
                _clueLines.Add(Describe(target));

            _pointOrder.Clear();
            for (int i = 0; i < spawnPoints.Length; i++) _pointOrder.Add(i);
            PuzzleSequenceGenerator.Shuffle(_pointOrder, rng);

            int point = 0;
            for (int i = 0; i < _targets.Count; i++)
                Spawn(_targets[i], spawnPoints[_pointOrder[point++]], _code[i]);
            foreach (PuzzlePick decoy in layout.Decoys)
                Spawn(decoy, spawnPoints[_pointOrder[point++]], NoCode);

            ProgressChanged?.Invoke();
        }

        private string Describe(PuzzlePick pick) => $"{set.Colors[pick.Color].DisplayName} {set.Items[pick.Item].DisplayName}";

        // codeChar is printed on the item for inspection; NoCode (decoys) means no label.
        private void Spawn(PuzzlePick pick, Transform point, char codeChar)
        {
            PuzzleItemData data = set.Items[pick.Item];
            GameObject go;
            if (data.Prefab != null)
            {
                go = Instantiate(data.Prefab, point.position, point.rotation, transform);
            }
            else
            {
                go = GameObject.CreatePrimitive(data.PlaceholderShape);
                go.transform.SetParent(transform, false);
                go.transform.SetPositionAndRotation(point.position, point.rotation);
                go.transform.localScale = Vector3.one * placeholderScale;
            }
            go.name = Describe(pick);

            var rend = go.GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                if (itemMaterial != null) rend.sharedMaterial = itemMaterial;
                _block.SetColor(BaseColorId, set.Colors[pick.Color].Color); // HDRP / URP Lit
                _block.SetColor(ColorId, set.Colors[pick.Color].Color);     // Built-in / Unlit
                rend.SetPropertyBlock(_block);
            }

            // ItemPickup caches its start position in Awake, so it is added after positioning.
            if (!go.TryGetComponent(out ItemPickup pickup)) pickup = go.AddComponent<ItemPickup>();
            pickup.SetLabel(go.name);
            pickup.SetBurstColor(set.Colors[pick.Color].Color);
            CodeLabel label = inspector != null && codeChar != NoCode ? CodeLabel.Attach(go, codeChar) : null;
            pickup.PickedUp += _ => OnPicked(pick, go, pickup, label);

            _spawned.Add(go);
        }

        private void OnPicked(PuzzlePick pick, GameObject item, ItemPickup pickup, CodeLabel label)
        {
            if (_solved || _failed) return;

            if (pick.Equals(_targets[_progress]))
            {
                if (inspector == null || label == null)
                {
                    CompleteStep();
                    return;
                }

                // The item stays in the world while the inspector holds it; the code slot is earned when the view closes.
                pickup.KeepVisible();
                int generation = _generation;
                inspector.Inspect(item.transform, label, () =>
                {
                    if (item != null) item.SetActive(false);
                    if (generation == _generation) CompleteStep(); // ignore a view that outlived a re-roll
                });
                return;
            }

            // Wrong pick.
            bool pause = resetOnWrongPick && resetDelay > 0f;
            if (resetOnWrongPick) _attempt++;
            // The routine runs synchronously up to its first yield, so Failed is already true for listeners below.
            if (pause) _resetRoutine = StartCoroutine(ResetAfterDelay());

            WrongPick?.Invoke();
            onWrongPick.Invoke();

            if (resetOnWrongPick && !pause) Begin();
        }

        // Earns the next code character and moves on (or solves the puzzle).
        private void CompleteStep()
        {
            _collected.Append(_code[_progress]);
            _progress++;
            if (_progress >= _targets.Count)
            {
                _solved = true;
                ClearSpawned();
                ProgressChanged?.Invoke();
                onSolved.Invoke();
                return;
            }
            ProgressChanged?.Invoke();
        }

        private IEnumerator ResetAfterDelay()
        {
            _failed = true;
            LockSpawned();
            yield return new WaitForSeconds(resetDelay);
            _failed = false;
            _resetRoutine = null;
            Begin();
        }

        // Disabling the colliders makes the remaining items un-interactable without hiding them,
        // so the player can see what they missed during the pause.
        private void LockSpawned()
        {
            foreach (GameObject go in _spawned)
            {
                if (go == null) continue;
                foreach (Collider col in go.GetComponentsInChildren<Collider>())
                    col.enabled = false;
            }
        }

        private void ClearSpawned()
        {
            foreach (GameObject go in _spawned)
                if (go != null) Destroy(go);
            _spawned.Clear();
        }
    }
}
