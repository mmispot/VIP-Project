using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using VIPProject.Puzzles;

namespace VIPProject.UI
{
    /// <summary>
    /// Minimal placeholder for the bottom-left clue box: the hint for the next item, the code characters earned so far,
    /// and a "try again" message on a wrong pick. The real HUD can replace this by listening to
    /// ItemSearchPuzzle.ProgressChanged / WrongPick and reading CurrentHint / CollectedCode / Code.
    /// </summary>
    public class PuzzleClueText : MonoBehaviour
    {
        private readonly StringBuilder _builder = new StringBuilder();
        private Coroutine _message;

        [SerializeField] private ItemSearchPuzzle puzzle;
        [SerializeField] private Text label;
        [SerializeField] private string wrongPickMessage = "Wrong item. Try again!";
        [SerializeField] private float messageSeconds = 2f;

        private void OnEnable()
        {
            if (puzzle == null || label == null)
            {
                Debug.LogError("PuzzleClueText: puzzle and label must be assigned.", this);
                enabled = false;
                return;
            }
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
            _message = null;
        }

        // Event-driven, never per frame, so building strings here is fine.
        private void Refresh()
        {
            if (_message != null || puzzle.TargetCount == 0) return;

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
            if (_message != null) StopCoroutine(_message);
            _message = StartCoroutine(ShowMessage());
        }

        private IEnumerator ShowMessage()
        {
            label.text = wrongPickMessage;
            yield return new WaitForSeconds(messageSeconds);
            _message = null;
            Refresh();
        }
    }
}
