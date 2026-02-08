using System.Collections.Generic;
using UnityEngine;
using WordMatch.Data;
using WordMatch.Managers;

namespace WordMatch.Gameplay
{
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private Transform gridParent;
        [SerializeField] private float cellSize = 100f;
        [SerializeField] private float spacing = 10f;

        private Dictionary<Vector2Int, GridTile> spawnedTiles = new Dictionary<Vector2Int, GridTile>();
        private List<WordPosition> currentWords;
        private HashSet<string> foundWords = new HashSet<string>();

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            // Start is no longer needed for subscription
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelLoaded += HandleLevelLoaded;
                
                // If the game is already playing, spawn the grid immediately
                if (GameManager.Instance.CurrentState == GameState.Playing)
                {
                    HandleLevelLoaded(GameManager.Instance.CurrentLevel);
                }
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelLoaded -= HandleLevelLoaded;
            }
        }

        private void HandleLevelLoaded(LevelData levelData)
        {
            Debug.Log($"GridManager: Level Loaded - {levelData.name}. Words: {levelData.words.Count}");
            ClearGrid();
            SpawnGrid(levelData);
        }

        private void ClearGrid()
        {
            foreach (var tile in spawnedTiles.Values)
            {
                Destroy(tile.gameObject);
            }
            spawnedTiles.Clear();
            foundWords.Clear();
        }

        private void SpawnGrid(LevelData levelData)
        {
            if (tilePrefab == null) { Debug.LogError("GridManager: Tile Prefab is not assigned!"); return; }
            if (gridParent == null) { Debug.LogError("GridManager: Grid Parent is not assigned!"); return; }

            currentWords = levelData.words;
            float step = cellSize + spacing;

            // 1. Calculate the bounding box of the actual words to center them perfectly
            int minX = int.MaxValue, maxX = int.MinValue;
            int minY = int.MaxValue, maxY = int.MinValue;

            foreach (var wordPos in levelData.words)
            {
                for (int i = 0; i < wordPos.word.Length; i++)
                {
                    int x = wordPos.startPos.x + (wordPos.isVertical ? 0 : i);
                    int y = wordPos.startPos.y + (wordPos.isVertical ? i : 0);
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            // Calculate start positions to center the content bounding box at (0,0)
            float startX = -((minX + maxX) / 2f) * step;
            float startY = ((minY + maxY) / 2f) * step;

            int tilesSpawned = 0;
            foreach (var wordPos in levelData.words)
            {
                for (int i = 0; i < wordPos.word.Length; i++)
                {
                    int x = wordPos.startPos.x + (wordPos.isVertical ? 0 : i);
                    int y = wordPos.startPos.y + (wordPos.isVertical ? i : 0);
                    Vector2Int pos = new Vector2Int(x, y);

                    if (!spawnedTiles.ContainsKey(pos))
                    {
                        GameObject go = Instantiate(tilePrefab, gridParent);
                        RectTransform rt = go.GetComponent<RectTransform>();
                        
                        rt.localScale = Vector3.one;
                        rt.anchoredPosition = new Vector2(startX + x * step, startY - y * step);
                        
                        GridTile tile = go.GetComponent<GridTile>();
                        tile.Setup(wordPos.word[i]);
                        spawnedTiles.Add(pos, tile);
                        tilesSpawned++;
                    }
                    else
                    {
                        // Validation: Check if the overlapping letter matches
                        GridTile existingTile = spawnedTiles[pos];
                        if (existingTile.Letter != char.ToUpper(wordPos.word[i]))
                        {
                            Debug.LogWarning($"GridManager: Letter mismatch at {pos}! Existing: {existingTile.Letter}, New: {wordPos.word[i]}. Check your LevelData positions.");
                        }
                    }
                }
            }
            Debug.Log($"GridManager: Spawned {tilesSpawned} tiles centered at bounding box middle.");
        }

        public bool CheckWord(string word)
        {
            if (currentWords == null) return false;
            if (foundWords.Contains(word.ToUpper())) return false;

            bool found = false;
            foreach (var wordPos in currentWords)
            {
                if (wordPos.word.Equals(word, System.StringComparison.OrdinalIgnoreCase))
                {
                    RevealWord(wordPos);
                    foundWords.Add(wordPos.word.ToUpper());
                    found = true;
                }
            }
            return found;
        }

        private void RevealWord(WordPosition wordPos)
        {
            for (int i = 0; i < wordPos.word.Length; i++)
            {
                int x = wordPos.startPos.x + (wordPos.isVertical ? 0 : i);
                int y = wordPos.startPos.y + (wordPos.isVertical ? i : 0);
                Vector2Int pos = new Vector2Int(x, y);

                if (spawnedTiles.TryGetValue(pos, out GridTile tile))
                {
                    tile.Reveal();
                }
            }
            
            CheckAllWordsRevealed();
        }

        private void CheckAllWordsRevealed()
        {
            foreach (var tile in spawnedTiles.Values)
            {
                if (!tile.IsRevealed) return;
            }
            
            if (GameManager.Instance != null)
                GameManager.Instance.WinGame();
        }

        public void RevealRandomLetter()
        {
            List<GridTile> hiddenTiles = new List<GridTile>();
            foreach (var tile in spawnedTiles.Values)
            {
                if (!tile.IsRevealed) hiddenTiles.Add(tile);
            }

            if (hiddenTiles.Count > 0)
            {
                hiddenTiles[Random.Range(0, hiddenTiles.Count)].Reveal();
                CheckAllWordsRevealed();
            }
        }
    }
}
