using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        if (FindAnyObjectByType<GameManager>() != null) return;
        var go = new GameObject("GameManager");
        go.AddComponent<GameManager>();
        go.AddComponent<PlayerController>();
    }

    private struct MoveState
    {
        public Vector2Int PlayerPos;
        public List<Vector2Int> BoxPositions;
    }

    private readonly string[][] _levels = new string[][]
    {
        // Level 1: Simple 1-box intro
        new string[]
        {
            "#######",
            "#.....#",
            "#.P.B.#",
            "#..S..#",
            "#....D#",
            "#######"
        },
        // Level 2: 2 boxes
        new string[]
        {
            "########",
            "#......#",
            "#.P.BB.#",
            "#..##..#",
            "#.S..S.#",
            "#.....D#",
            "########"
        },
        // Level 3: 3 boxes
        new string[]
        {
            "#########",
            "#...#...#",
            "#.P.B...#",
            "#..##B#.#",
            "#.S.B.S.#",
            "#..S...D#",
            "#########"
        }
    };

    private int _currentLevel;
    private int _width;
    private int _height;

    private readonly HashSet<Vector2Int> _walls = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> _switches = new HashSet<Vector2Int>();
    private readonly List<Vector2Int> _boxes = new List<Vector2Int>();
    private readonly List<SpriteRenderer> _boxRenderers = new List<SpriteRenderer>();
    private readonly Stack<MoveState> _history = new Stack<MoveState>();

    private Vector2Int _playerPos;
    private Vector2Int _doorPos;
    private bool _doorOpen;

    private GameObject _levelRoot;
    private SpriteRenderer _playerRenderer;
    private SpriteRenderer _doorRenderer;

    private Sprite _wallSprite;
    private Sprite _floorSprite;
    private Sprite _boxSprite;
    private Sprite _switchSprite;
    private Sprite _doorClosedSprite;
    private Sprite _doorOpenSprite;
    private Sprite _playerSprite;

    private void Start()
    {
        GenerateSprites();
        LoadLevel(_currentLevel);
    }

    private void GenerateSprites()
    {
        _wallSprite = CreateWallSprite();
        _floorSprite = CreateFloorSprite();
        _boxSprite = CreateBoxSprite();
        _switchSprite = CreateSwitchSprite();
        _doorClosedSprite = CreateDoorSprite(new Color32(190, 45, 45, 255), new Color32(110, 20, 20, 255));
        _doorOpenSprite = CreateDoorSprite(new Color32(55, 195, 75, 255), new Color32(25, 110, 35, 255));
        _playerSprite = CreatePlayerSprite();
    }

    private Sprite CreateSpriteFromPixels(Color32[] pixels)
    {
        var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite CreateWallSprite()
    {
        var px = new Color32[256];
        var baseCol = new Color32(120, 125, 135, 255);
        var darkCol = new Color32(65, 70, 80, 255);
        var lightCol = new Color32(150, 155, 165, 255);

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool border = x == 0 || x == 15 || y == 0 || y == 15;
                bool mortar = y == 7 || (y > 7 && x == 8) || (y < 7 && x == 4);
                if (border || mortar) px[y * 16 + x] = darkCol;
                else if (y == 14 || y == 6) px[y * 16 + x] = lightCol;
                else px[y * 16 + x] = baseCol;
            }
        }
        return CreateSpriteFromPixels(px);
    }

    private Sprite CreateFloorSprite()
    {
        var px = new Color32[256];
        var baseCol = new Color32(215, 210, 195, 255);
        var edgeCol = new Color32(195, 190, 175, 255);

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool border = x == 0 || x == 15 || y == 0 || y == 15;
                px[y * 16 + x] = border ? edgeCol : baseCol;
            }
        }
        return CreateSpriteFromPixels(px);
    }

    private Sprite CreateBoxSprite()
    {
        var px = new Color32[256];
        var woodCol = new Color32(175, 115, 55, 255);
        var darkCol = new Color32(95, 55, 20, 255);
        var lightCol = new Color32(205, 145, 80, 255);

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool border = x <= 1 || x >= 14 || y <= 1 || y >= 14;
                bool cross = (x == y || x + y == 15) && x > 2 && x < 13;
                if (border) px[y * 16 + x] = darkCol;
                else if (cross) px[y * 16 + x] = lightCol;
                else px[y * 16 + x] = woodCol;
            }
        }
        return CreateSpriteFromPixels(px);
    }

    private Sprite CreateSwitchSprite()
    {
        var px = new Color32[256];
        var clear = new Color32(0, 0, 0, 0);
        var yellow = new Color32(245, 205, 45, 255);
        var darkYellow = new Color32(165, 130, 20, 255);

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool inside = x >= 4 && x <= 11 && y >= 4 && y <= 11;
                bool border = inside && (x == 4 || x == 11 || y == 4 || y == 11);
                if (!inside) px[y * 16 + x] = clear;
                else if (border) px[y * 16 + x] = darkYellow;
                else px[y * 16 + x] = yellow;
            }
        }
        return CreateSpriteFromPixels(px);
    }

    private Sprite CreateDoorSprite(Color32 mainCol, Color32 darkCol)
    {
        var px = new Color32[256];
        var knobCol = new Color32(240, 220, 120, 255);

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool border = x <= 1 || x >= 14 || y <= 1 || y >= 14;
                bool knob = x >= 11 && x <= 12 && y >= 7 && y <= 8;
                if (border) px[y * 16 + x] = darkCol;
                else if (knob) px[y * 16 + x] = knobCol;
                else px[y * 16 + x] = mainCol;
            }
        }
        return CreateSpriteFromPixels(px);
    }

    private Sprite CreatePlayerSprite()
    {
        var px = new Color32[256];
        var clear = new Color32(0, 0, 0, 0);
        var blue = new Color32(55, 135, 235, 255);
        var darkBlue = new Color32(25, 65, 140, 255);
        var eye = new Color32(255, 255, 255, 255);

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool body = x >= 2 && x <= 13 && y >= 2 && y <= 13;
                bool border = body && (x == 2 || x == 13 || y == 2 || y == 13);
                bool eyes = (y == 10 || y == 11) && (x == 5 || x == 6 || x == 9 || x == 10);

                if (!body) px[y * 16 + x] = clear;
                else if (border) px[y * 16 + x] = darkBlue;
                else if (eyes) px[y * 16 + x] = eye;
                else px[y * 16 + x] = blue;
            }
        }
        return CreateSpriteFromPixels(px);
    }

    public void LoadLevel(int index)
    {
        _currentLevel = index % _levels.Length;
        if (_levelRoot != null) Destroy(_levelRoot);
        _levelRoot = new GameObject($"Level_{_currentLevel + 1}");

        _walls.Clear();
        _switches.Clear();
        _boxes.Clear();
        _boxRenderers.Clear();
        _history.Clear();
        _doorOpen = false;

        string[] map = _levels[_currentLevel];
        _height = map.Length;
        _width = map[0].Length;

        for (int row = 0; row < _height; row++)
        {
            string line = map[row];
            int y = _height - 1 - row;
            for (int x = 0; x < line.Length; x++)
            {
                var pos = new Vector2Int(x, y);
                char c = line[x];

                if (c == '#')
                {
                    _walls.Add(pos);
                    SpawnTile("Wall", pos, _wallSprite, 1);
                }
                else
                {
                    SpawnTile("Floor", pos, _floorSprite, 0);
                    if (c == 'S')
                    {
                        _switches.Add(pos);
                        SpawnTile("Switch", pos, _switchSprite, 1);
                    }
                    else if (c == 'D')
                    {
                        _doorPos = pos;
                        _doorRenderer = SpawnTile("Door", pos, _doorClosedSprite, 1);
                    }
                    else if (c == 'B')
                    {
                        _boxes.Add(pos);
                        _boxRenderers.Add(SpawnTile("Box", pos, _boxSprite, 2));
                    }
                    else if (c == 'P')
                    {
                        _playerPos = pos;
                    }
                }
            }
        }

        _playerRenderer = SpawnTile("Player", _playerPos, _playerSprite, 3);
        CenterCamera();
        UpdateDoorState();
    }

    private SpriteRenderer SpawnTile(string tileName, Vector2Int pos, Sprite sprite, int sortingOrder)
    {
        var go = new GameObject(tileName);
        go.transform.SetParent(_levelRoot.transform);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private void CenterCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        cam.orthographic = true;
        cam.backgroundColor = new Color32(0x1E, 0x1E, 0x1E, 0xFF);
        cam.transform.position = new Vector3((_width - 1) * 0.5f, (_height - 1) * 0.5f, -10f);
        cam.orthographicSize = Mathf.Max(_height, _width) * 0.6f;
    }

    public void TryMove(Vector2Int dir)
    {
        Vector2Int nextPos = _playerPos + dir;
        if (_walls.Contains(nextPos)) return;

        int boxIndex = _boxes.IndexOf(nextPos);
        if (boxIndex != -1)
        {
            Vector2Int boxNext = nextPos + dir;
            if (_walls.Contains(boxNext) || _boxes.Contains(boxNext)) return;

            SaveHistory();
            _boxes[boxIndex] = boxNext;
            _boxRenderers[boxIndex].transform.position = new Vector3(boxNext.x, boxNext.y, 0f);
        }
        else
        {
            SaveHistory();
        }

        _playerPos = nextPos;
        _playerRenderer.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);

        UpdateDoorState();

        if (_doorOpen && _playerPos == _doorPos)
        {
            LoadLevel(_currentLevel + 1);
        }
    }

    public void ResetLevel()
    {
        LoadLevel(_currentLevel);
    }

    public void Undo()
    {
        if (_history.Count == 0) return;
        MoveState state = _history.Pop();
        _playerPos = state.PlayerPos;
        _playerRenderer.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);

        for (int i = 0; i < _boxes.Count; i++)
        {
            _boxes[i] = state.BoxPositions[i];
            _boxRenderers[i].transform.position = new Vector3(_boxes[i].x, _boxes[i].y, 0f);
        }

        UpdateDoorState();
    }

    private void SaveHistory()
    {
        _history.Push(new MoveState
        {
            PlayerPos = _playerPos,
            BoxPositions = new List<Vector2Int>(_boxes)
        });
    }

    private void UpdateDoorState()
    {
        bool allCovered = _switches.Count > 0;
        foreach (Vector2Int sw in _switches)
        {
            if (!_boxes.Contains(sw))
            {
                allCovered = false;
                break;
            }
        }

        _doorOpen = allCovered;
        if (_doorRenderer != null)
        {
            _doorRenderer.sprite = _doorOpen ? _doorOpenSprite : _doorClosedSprite;
        }
    }
}
