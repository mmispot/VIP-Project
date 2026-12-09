namespace VIPProject.Puzzles
{
    /// <summary>
    /// Pure decision logic for taking the puzzle's code from the game's end-game code (no Unity types, testable).
    /// </summary>
    public static class GameCodeSource
    {
        /// <summary>
        /// Builds the first <paramref name="length"/> characters of <paramref name="source"/> as the puzzle code.
        /// Fails when the source is missing, too short, or still unset (a '\0' slot means the game never rolled a code,
        /// e.g. when Main is played directly without going through the Title screen).
        /// </summary>
        public static bool TryBuild(char[] source, int length, out string code)
        {
            code = null;
            if (source == null || length <= 0 || source.Length < length) return false;
            for (int i = 0; i < length; i++)
                if (source[i] == '\0') return false;
            code = new string(source, 0, length);
            return true;
        }
    }
}
