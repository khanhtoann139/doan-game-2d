using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private GameManager _gameManager;

    private void Awake()
    {
        _gameManager = GetComponent<GameManager>();
    }

    private void Update()
    {
        if (_gameManager == null) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            _gameManager.TryMove(Vector2Int.up);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            _gameManager.TryMove(Vector2Int.down);
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            _gameManager.TryMove(Vector2Int.left);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            _gameManager.TryMove(Vector2Int.right);
        else if (Input.GetKeyDown(KeyCode.R))
            _gameManager.ResetLevel();
        else if (Input.GetKeyDown(KeyCode.Z))
            _gameManager.Undo();
    }
}
