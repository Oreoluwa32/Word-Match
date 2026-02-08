using System.Collections.Generic;
using UnityEngine;

namespace WordMatch.Data
{
    [System.Serializable]
    public class WordPosition
    {
        public string word;
        public Vector2Int startPos;
        public bool isVertical;
    }

    public enum GameDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    [CreateAssetMenu(fileName = "New Level", menuName = "WordMatch/Level Data")]
    public class LevelData : ScriptableObject
    {
        public int levelID;
        public GameDifficulty difficulty;
        public string letters; // The letters available to select from
        public List<WordPosition> words;
        public int gridWidth = 10;
        public int gridHeight = 10;
    }
}
