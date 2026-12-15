using System;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
namespace VIPProject.Core.GameManager
{
    public enum GameState
    {
        None = 0,
        Title,
        Game,
        End,
    }
    public enum PlayerState
    {
        None = 0,
        Active,
        Inactive,
        Inspecting
    }
    public enum Experience
    {
        None = 0,
        CentralVisionLoss = 1,
        TunnelVision = 2,
        Floaters = 3,
        ColorBlindTritan = 4,
        ColorBlindDeuton = 5,
        ColorBlindProtan = 6,
        ColorBlindMono = 7,
        PeripheralVision = 8,
    }
    public class GameManager : MonoBehaviour
    {
        public static GameManager instance;
        [Header("State Checking")]
        public GameState gameState = GameState.None;
        public PlayerState playerState = PlayerState.None;
        public Experience experience = Experience.None;
        [Header("End Game Code")]
        public char[] endGameCode = new char[6];
        public char[] playerCode = new char[6];
        [Header("Debugging")]
        [SerializeField] private bool debugEnabled = false;
        [SerializeField] private Experience debugExperience = Experience.None;
        [SerializeField] private char debugChar = '0';
        [SerializeField] private int debugInt = 1;
        private void Start()
        {
            if (debugEnabled)
            {
                StartGameDebug();
                return;
            }
            gameState = GameState.Title;
        }
        private void Awake()
        {

            if (instance == null)
            {
                instance = this;
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
        }

        public Material GetMaterialForExperience()
        {
            
            return fullscreenMaterials[(int)experience - 1];
        }
        public void ChoiceMenu()
        {
            GameSceneManager.Instance.SpawnDisabilityScreen();
        }


        //Nodig voor custom vfx for experience
        public Material[] fullscreenMaterials;

        /// <summary>
        /// Function that starts the game. Called with a canvas UI button.
        /// </summary>
        /// <param name="i">Experience in form of int. int is used because it works with canvas UI</param>
        public void StartGame(int i)
        {
            Experience _experience = (Experience)i;
            if (!debugEnabled)
            {
                GameSceneManager.Instance.LoadGame();
            }
            experience = _experience;
            gameState = GameState.Game;
            playerState = PlayerState.Active;
            playerCode = new char[6];
            endGameCode = RandomizeCode();
            Debug.Log($"Starting Game with {_experience}({i})");

            PlayerPrefs.SetInt("Experience", i);
            PlayerPrefs.SetInt("SetExperience", 1);
        }

        public void DecideExperience(int i)
        {
            //Sets the custom pass for the experience
            Camera main = Camera.main;
            Debug.Log(main.name);

            FullScreenCustomPass fsp = FullScreenCustomPass.CreateFullScreenPass(fullscreenMaterials[i - 1]);
            fsp.fullscreenPassMaterial = GetMaterialForExperience();
            main.GetComponent<CustomPassVolume>().customPasses[0] = fsp;
            Debug.Log("Index =" + i);
        }

        public void EndGame()
        {
            GameSceneManager.Instance.LoadEnd();
            gameState = GameState.End;
            playerState = PlayerState.None;
        }
        public void LoadTitle()
        {
            GameSceneManager.Instance.LoadStart();
            gameState = GameState.Title;
        }
        /// <summary>
        /// Very bandaid solution to the fact that the start screen reads from that scenes GameManager 
        /// </summary>
        public static void DestroyInstanceLoadIntoTitle()
        {
            Destroy(instance);
            instance = null;
            GameSceneManager.Instance.LoadStart();
            Destroy(GameSceneManager.Instance);
            GameSceneManager.Instance = null;
        }
        /// <summary>
        /// Makes a random char array of size 6. It makes a random code from 1-9 and A-I.
        /// </summary>
        /// <returns>Random char array</returns>
        private char[] RandomizeCode()
        {
            char[] _digits = new char[18] { 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', '1', '2', '3', '4', '5', '6', '7', '8', '9' }; //A char array to store digits
            char[] _code = new char[6]; //the main char array that gets returned, set to size 6.
            for (int i = 0; i < _code.Length; i++)
            {
                char _c = _digits[UnityEngine.Random.Range(0, _digits.Length)];
                _code[i] = _c;
                Debug.Log($"Set \'{i}\' of the code to \'{_c}\'");
            }
            Debug.Log($"Set game code to {CharArrayToString(_code)}");
            return _code;
        }

        private string CharArrayToString(char[] _code)
        {
            StringBuilder _sb = new StringBuilder();
            foreach (char c in _code)
            {
                _sb.Append($"\'{c}\', ");
            }
            return _sb.ToString();
        }
        /// <summary>
        /// Gets a character from the code at the appointed point in the endGameCode array.
        /// </summary>
        /// <param name="i">The position in the array you want to get. (starting at 1)</param>
        /// <returns></returns>
        public char GetCodeAtPoint(int i)
        {
            i = Mathf.Clamp(i, 1, endGameCode.Length);
            char _c = endGameCode[i - 1];
            return _c;
        }
        /// <summary>
        /// Sets the next empty digit in the player code
        /// </summary>
        /// <param name="c"></param>
        public void SetPlayerCodeDigit(char c)
        {
            int i = 0;
            bool _foundEmpty = false;
            foreach (char _c in playerCode)
            {
                if (_c == new char()) { _foundEmpty = true; break; }
                i++;
            }
            if (!_foundEmpty) { Debug.LogWarning("Couldn't find an empty spot in playerCode. playerCode is probably fully filled."); return; }
            playerCode[i] = c;
            Debug.Log($"Set {c} at {i + 1}");
        }
        /// <summary>
        /// Sets a digit in the player code at position
        /// </summary>
        /// <param name="c"></param>
        /// <param name="i"></param>
        public void SetPlayerCodeDigit(char c, int i)
        {
            i = Mathf.Clamp(i, 1, playerCode.Length);
            playerCode[i - 1] = c;
            Debug.Log($"Set {c} at {i}");
        }
        [ContextMenu("Start Game Debug")]
        public void StartGameDebug()
        {
            debugEnabled = true;
            StartGame((int)debugExperience);
        }
        [ContextMenu("SetPlayerCode01Debug")]
        public void SetPlayerCode01Debug()
        {
            SetPlayerCodeDigit(debugChar);
        }
        [ContextMenu("SetPlayerCode02Debug")]
        public void SetPlayerCode02Debug()
        {
            SetPlayerCodeDigit(debugChar, debugInt);
        }
        [ContextMenu("MatchCharDebug")]
        public void MatchCharDebug()
        {
            bool b = endGameCode[debugInt] == playerCode[debugInt];
            Debug.Log(b);
        }
    }
}
