using System.Text;
using UnityEngine;
using UnityEngine.UI;
using VIPProject.Puzzles;

namespace VIPProject.UI
{
    /// <summary>
    /// Minimal placeholder for the bottom-left clue box: the hint for the next item, the code characters earned so far,
    /// and a centered "try again" message while the puzzle is paused after a wrong pick. The real HUD can replace this
    /// by listening to ItemSearchPuzzle.ProgressChanged / WrongPick and reading CurrentHint / CollectedCode / Code / Failed.
    /// </summary>
    public class PuzzleClueText : MonoBehaviour
    {
        private readonly StringBuilder _builder = new StringBuilder();
        private Text _tryAgain;

        [SerializeField] private ItemSearchPuzzle puzzle;
        [SerializeField] private Text label;
        [Tooltip("Shown in the middle of the screen while the puzzle waits to re-roll. Optional: built automatically if empty.")]
        [SerializeField] private GameObject tryAgainOverlay;
        [SerializeField] private string wrongPickMessage = "Wrong item!\nTry again";

        private void OnEnable()
        {
            if (puzzle == null || label == null)
            {
                Debug.LogError("PuzzleClueText: puzzle and label must be assigned.", this);
                enabled = false;
                return;
            }
            EnsureOverlay();
            puzzle.ProgressChanged += Refresh;
            puzzle.WrongPick += OnWrongPick;
            Refresh();
        }

        private void OnDisable()
        {
            if (puzzle != null)
            {
                puzzle.ProgressChanged -= Refresh;
                puzzle.WrongPick -= OnWrongPick;
            }
            if (tryAgainOverlay != null) tryAgainOverlay.SetActive(false);
        }

        // Event-driven, never per frame, so building strings here is fine.
        private void Refresh()
        {
            // The puzzle re-rolls (ProgressChanged) when the try-again pause ends, so that hides the overlay.
            if (tryAgainOverlay != null) tryAgainOverlay.SetActive(puzzle.Failed);
            if (puzzle.TargetCount == 0) return;

            _builder.Clear();
            if (puzzle.Solved)
                _builder.Append("All items found!\n");
            else
                _builder.Append("Find: ").Append(puzzle.CurrentHint).Append('\n');

            _builder.Append("Code: ");
            string collected = puzzle.CollectedCode;
            for (int i = 0; i < puzzle.TargetCount; i++)
                _builder.Append(i < collected.Length ? collected[i] : '_').Append(' ');
            label.text = _builder.ToString();
        }

        private void OnWrongPick()
        {
            // Failed is only true when the puzzle actually pauses before a re-roll.
            if (tryAgainOverlay != null) tryAgainOverlay.SetActive(puzzle.Failed);
        }

        private void EnsureOverlay()
        {
            if (tryAgainOverlay == null)
            {
                var go = new GameObject("TryAgain", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(label.transform.parent, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(900f, 240f);

                _tryAgain = go.GetComponent<Text>();
                _tryAgain.font = label.font;
                _tryAgain.fontSize = 72;
                _tryAgain.fontStyle = FontStyle.Bold;
                _tryAgain.alignment = TextAnchor.MiddleCenter;
                _tryAgain.color = new Color(1f, 0.35f, 0.3f);
                _tryAgain.raycastTarget = false;
                go.AddComponent<Shadow>();
                tryAgainOverlay = go;
            }
            else
            {
                _tryAgain = tryAgainOverlay.GetComponentInChildren<Text>();
            }

            if (_tryAgain != null) _tryAgain.text = wrongPickMessage;
            tryAgainOverlay.SetActive(false);
        }
    }
}
