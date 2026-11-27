
using UnityEngine;
using UnityEngine.UI;

public class Cell : MonoBehaviour
{
    public Sprite xSprite, oSprite;

    private Image cellImage;
    private Button button;

    public Board board;
    public GameOver gameOver;
    public MachinePlay machinePlay;

    public int row, col;

    // Kiểm tra ô đã được đánh chưa
    public bool isOccupied = false;

    private void Awake()
    {
        cellImage = GetComponent<Image>();

        button = GetComponent<Button>();

        button.onClick.AddListener(OnClick);
    }

    private void Start()
    {
        EnsureReferences();
    }

    private void EnsureReferences()
    {
        if (board == null)
            board = FindFirstObjectByType<Board>();

        if (gameOver == null)
            gameOver = FindFirstObjectByType<GameOver>();

        if (machinePlay == null)
            machinePlay = FindFirstObjectByType<MachinePlay>();
    }

    // Khi người chơi nhấn vào ô cờ
    private void OnClick()
    {
        EnsureReferences();

        if (isOccupied || board == null)
            return;

        // Nếu đang chơi với máy thì không cho người chơi
        // đánh trong lượt của máy
        if (machinePlay != null &&
            machinePlay.isPlayingWithAI &&
            board.currentTurn == "o")
            return;

        string player = board.currentTurn;

        PlayMark(player);

        // Nếu đang chơi với máy và chưa kết thúc ván
        // thì gọi máy thực hiện lượt đánh
        if (machinePlay != null &&
            machinePlay.isPlayingWithAI &&
            board.currentTurn == "o")
        {
            machinePlay.MakeMachineMove();
        }
    }

    // Đánh dấu X hoặc O
    public void PlayMark(string player)
    {
        EnsureReferences();

        if (isOccupied || board == null)
            return;

        isOccupied = true;

        // Đặt lượt hiện tại bằng người đang đánh
        board.currentTurn = player;

        ChangeImage(player);

        // Kiểm tra chiến thắng
        if (board.CheckWin(row, col))
        {
            if (gameOver != null)
                gameOver.ShowGameOver(player);
            return;
        }

        // Kiểm tra hòa
        if (board.CheckDraw())
        {
            if (gameOver != null)
                gameOver.ShowDraw();
            return;
        }

        // Chuyển lượt
        if (player == "x")
            board.currentTurn = "o";
        else
            board.currentTurn = "x";
    }

    public void ChangeImage(string s)
    {
        if (s == "x")
            cellImage.sprite = xSprite;
        else if (s == "o")
            cellImage.sprite = oSprite;
    }
}
