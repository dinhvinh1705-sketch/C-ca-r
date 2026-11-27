using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MachinePlay : MonoBehaviour
{
    public Board board;

    public GameObject startPanel;
    public GameObject gamePanel;
    public TMP_Dropdown boardSizeDropdown;

    public bool isPlayingWithAI = false;

    [Header("Minimax Settings")]
    [Tooltip("Độ sâu tìm kiếm cho bàn cờ >= 5x5 (bàn 3x3 tự động duyệt toàn bộ nhánh).")]
    public int largeBoardSearchDepth = 3;

    [Tooltip("Số nước đi ứng viên tốt nhất được xét ở mỗi tầng cho bàn cờ lớn.")]
    public int maxCandidateMoves = 10;

    private const int EMPTY = 0;
    private const int PLAYER_X = 1;
    private const int AI_O = 2;
    private const int DRAW = -1;
    private const int WIN_SCORE = 1000000;

    private static readonly int[] DirRow = { 0, 1, 1, 1 };
    private static readonly int[] DirCol = { 1, 0, 1, -1 };
    private static readonly int[] BoardSizeOptions = { 3, 5, 10 };
    private static readonly string[] BoardSizeLabels = { "3x3", "5x5", "10x10" };

    private bool isMachineThinking = false;
    private GameOver cachedGameOver;

    private struct MoveScore
    {
        public int row;
        public int col;
        public int score;

        public MoveScore(int row, int col, int score)
        {
            this.row = row;
            this.col = col;
            this.score = score;
        }
    }

    private void Start()
    {
        // Khi mới vào game, hiển thị Start Panel
        if (startPanel != null)
            startPanel.SetActive(true);

        if (gamePanel != null)
            gamePanel.SetActive(false);

        cachedGameOver = FindFirstObjectByType<GameOver>();
        if (board == null)
            board = FindFirstObjectByType<Board>(FindObjectsInactive.Include);

        InitializeBoardSizeDropdown();
    }

    private void InitializeBoardSizeDropdown()
    {
        if (boardSizeDropdown == null && startPanel != null)
            boardSizeDropdown = startPanel.GetComponentInChildren<TMP_Dropdown>(true);

        if (boardSizeDropdown == null)
            return;

        if (!HasMatchingBoardSizeOptions())
        {
            boardSizeDropdown.ClearOptions();
            boardSizeDropdown.AddOptions(new List<string>(BoardSizeLabels));
        }

        int defaultIndex = GetDefaultBoardSizeIndex();
        boardSizeDropdown.SetValueWithoutNotify(defaultIndex);
        boardSizeDropdown.RefreshShownValue();
        ApplyBoardSize(defaultIndex);
    }

    private bool HasMatchingBoardSizeOptions()
    {
        if (boardSizeDropdown.options.Count != BoardSizeLabels.Length)
            return false;

        for (int i = 0; i < BoardSizeLabels.Length; i++)
        {
            if (boardSizeDropdown.options[i].text != BoardSizeLabels[i])
                return false;
        }

        return true;
    }

    private int GetDefaultBoardSizeIndex()
    {
        if (board == null)
            return 1;

        if (board.boardSize <= 4)
            return 0;

        if (board.boardSize >= 10)
            return 2;

        return 1;
    }

    public void OnBoardSizeChanged(int index)
    {
        ApplyBoardSize(index);
    }

    private void ApplyBoardSize(int index)
    {
        if (board == null)
            board = FindFirstObjectByType<Board>(FindObjectsInactive.Include);

        if (board != null)
        {
            int clampedIndex = Mathf.Clamp(index, 0, BoardSizeOptions.Length - 1);
            board.boardSize = BoardSizeOptions[clampedIndex];
        }
    }

    // Chọn chế độ chơi với máy
    public void PlayWithAI()
    {
        isPlayingWithAI = true;
        SyncGameManagerMode();
        StartGame();
    }

    // Chọn chế độ chơi với người
    public void PlayWithPlayer()
    {
        isPlayingWithAI = false;
        SyncGameManagerMode();
        StartGame();
    }

    private void SyncGameManagerMode()
    {
        GameManager gameManager = FindFirstObjectByType<GameManager>();
        if (gameManager != null)
            gameManager.isPlayingWithAI = isPlayingWithAI;
    }

    // Bắt đầu game
    private void StartGame()
    {
        StopAllCoroutines();
        isMachineThinking = false;

        if (boardSizeDropdown != null)
            ApplyBoardSize(boardSizeDropdown.value);

        if (startPanel != null)
            startPanel.SetActive(false);

        if (gamePanel != null)
            gamePanel.SetActive(true);

        if (board == null)
            board = FindFirstObjectByType<Board>(FindObjectsInactive.Include);
    }

    // Máy thực hiện lượt đánh
    public void MakeMachineMove()
    {
        if (!isPlayingWithAI || isMachineThinking)
            return;

        if (IsGameOver())
            return;

        StartCoroutine(MachineMove());
    }

    private IEnumerator MachineMove()
    {
        isMachineThinking = true;

        // Chờ một chút trước khi máy đánh
        yield return new WaitForSeconds(0.5f);

        try
        {
            if (!IsGameOver())
            {
                OpponentPlayMiniMax();
            }
        }
        finally
        {
            isMachineThinking = false;
        }
    }

    // Tìm và thực hiện nước đi tối ưu cho máy bằng Minimax
    private void OpponentPlayMiniMax()
    {
        int[,] boardMatrix = GetCurrentBoard(out Cell[,] cellGrid, out int size, out int totalEmpty);
        if (size <= 0 || totalEmpty <= 0)
            return;

        // Nếu bàn cờ đang trống hoàn toàn, đánh vào ô trung tâm
        if (totalEmpty == size * size)
        {
            Cell centerCell = cellGrid[size / 2, size / 2];
            if (centerCell != null && !centerCell.isOccupied)
            {
                centerCell.PlayMark("o");
            }
            return;
        }

        int winLength = GetWinLength(size);
        int maxDepth = GetMaxDepth(size);
        List<Vector2Int> candidates = GetCandidateMoves(boardMatrix, size, winLength, AI_O);

        int bestScore = int.MinValue;
        int bestRow = -1;
        int bestCol = -1;

        foreach (Vector2Int move in candidates)
        {
            int currentScore = CalculateMoveValue(
                boardMatrix,
                size,
                winLength,
                move.x,
                move.y,
                AI_O,
                0,
                maxDepth,
                totalEmpty,
                bestScore,
                int.MaxValue);

            if (currentScore > bestScore)
            {
                bestScore = currentScore;
                bestRow = move.x;
                bestCol = move.y;
            }
        }

        if (bestRow != -1 && bestCol != -1)
        {
            Cell selectedCell = cellGrid[bestRow, bestCol];
            if (selectedCell != null && !selectedCell.isOccupied)
            {
                selectedCell.PlayMark("o");
            }
        }
    }

    // Chuyển trạng thái các Cell trên UI thành ma trận 2 chiều (0: trống, 1: X, 2: O)
    private int[,] GetCurrentBoard(out Cell[,] cellGrid, out int size, out int totalEmpty)
    {
        totalEmpty = 0;

        if (board == null || board.board == null || board.boardSize <= 0)
        {
            size = 0;
            cellGrid = new Cell[0, 0];
            return new int[0, 0];
        }

        size = board.boardSize;
        int[,] boardMatrix = new int[size, size];
        cellGrid = new Cell[size, size];

        Cell[] cells = board.board.GetComponentsInChildren<Cell>();

        foreach (Cell cell in cells)
        {
            int r = cell.row - 1;
            int c = cell.col - 1;

            if (r < 0 || r >= size || c < 0 || c >= size)
                continue;

            cellGrid[r, c] = cell;

            if (!cell.isOccupied)
            {
                boardMatrix[r, c] = EMPTY;
                totalEmpty++;
            }
            else
            {
                boardMatrix[r, c] = GetCellValue(cell);
            }
        }

        return boardMatrix;
    }

    private int GetCellValue(Cell cell)
    {
        Image cellImage = cell.GetComponent<Image>();
        if (cellImage != null)
        {
            if (cell.oSprite != null && cellImage.sprite == cell.oSprite)
                return AI_O;

            if (cell.xSprite != null && cellImage.sprite == cell.xSprite)
                return PLAYER_X;
        }

        return PLAYER_X;
    }

    // Phản ánh quy tắc thắng của Board.cs: >= 5x5 cần 5 quân, <= 4x4 cần 3 quân
    private int GetWinLength(int size)
    {
        return size >= 5 ? 5 : 3;
    }

    private int GetMaxDepth(int size)
    {
        if (size <= 3)
            return 9;

        if (size == 4)
            return 4;

        return Mathf.Max(1, largeBoardSearchDepth);
    }

    // Đệ quy Minimax kết hợp cắt tỉa Alpha-Beta và hoàn tác nước đi
    private int CalculateMoveValue(
        int[,] currentBoard,
        int size,
        int winLength,
        int posRow,
        int posCol,
        int player,
        int depth,
        int maxDepth,
        int emptyCountBeforeMove,
        int alpha,
        int beta)
    {
        currentBoard[posRow, posCol] = player;
        int remainingEmpty = emptyCountBeforeMove - 1;

        try
        {
            if (CheckWinAt(currentBoard, size, winLength, posRow, posCol, player))
                return GetBoardScore(currentBoard, size, winLength, player, depth);

            if (remainingEmpty <= 0)
                return GetBoardScore(currentBoard, size, winLength, DRAW, depth);

            if (depth >= maxDepth)
                return GetBoardScore(currentBoard, size, winLength, EMPTY, depth);

            int nextPlayer = 3 - player;
            List<Vector2Int> candidates = GetCandidateMoves(currentBoard, size, winLength, nextPlayer);

            if (nextPlayer == PLAYER_X)
            {
                // Người chơi (X): tìm điểm nhỏ nhất (Minimizer)
                int bestScore = int.MaxValue;

                foreach (Vector2Int move in candidates)
                {
                    int childScore = CalculateMoveValue(
                        currentBoard,
                        size,
                        winLength,
                        move.x,
                        move.y,
                        nextPlayer,
                        depth + 1,
                        maxDepth,
                        remainingEmpty,
                        alpha,
                        beta);

                    if (childScore < bestScore)
                        bestScore = childScore;

                    if (bestScore < beta)
                        beta = bestScore;

                    if (beta <= alpha)
                        break;
                }

                return bestScore;
            }
            else
            {
                // Máy (O): tìm điểm lớn nhất (Maximizer)
                int bestScore = int.MinValue;

                foreach (Vector2Int move in candidates)
                {
                    int childScore = CalculateMoveValue(
                        currentBoard,
                        size,
                        winLength,
                        move.x,
                        move.y,
                        nextPlayer,
                        depth + 1,
                        maxDepth,
                        remainingEmpty,
                        alpha,
                        beta);

                    if (childScore > bestScore)
                        bestScore = childScore;

                    if (bestScore > alpha)
                        alpha = bestScore;

                    if (beta <= alpha)
                        break;
                }

                return bestScore;
            }
        }
        finally
        {
            currentBoard[posRow, posCol] = EMPTY;
        }
    }

    private int GetBoardScore(int[,] boardMatrix, int size, int winLength, int winner, int depth)
    {
        switch (winner)
        {
            case DRAW:
                return 0;
            case PLAYER_X:
                return -WIN_SCORE + depth;
            case AI_O:
                return WIN_SCORE - depth;
            case EMPTY:
                return EvaluateBoard(boardMatrix, size, winLength);
            default:
                return 0;
        }
    }

    // Kiểm tra thắng tại nước vừa đánh theo 4 hướng
    private bool CheckWinAt(int[,] boardMatrix, int size, int winLength, int row, int col, int player)
    {
        for (int d = 0; d < 4; d++)
        {
            int count = 1;

            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int step = 1; step < winLength; step++)
                {
                    int r = row + sign * step * DirRow[d];
                    int c = col + sign * step * DirCol[d];
                    if (r < 0 || r >= size || c < 0 || c >= size || boardMatrix[r, c] != player)
                        break;
                    count++;
                }
            }

            if (count >= winLength)
                return true;
        }

        return false;
    }

    // Chấm điểm thế cờ khi chạm giới hạn độ sâu ở bàn cờ lớn
    private int EvaluateBoard(int[,] boardMatrix, int size, int winLength)
    {
        int totalScore = 0;

        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                for (int d = 0; d < 4; d++)
                {
                    int endR = r + (winLength - 1) * DirRow[d];
                    int endC = c + (winLength - 1) * DirCol[d];

                    if (endR < 0 || endR >= size || endC < 0 || endC >= size)
                        continue;

                    int aiCount = 0;
                    int playerCount = 0;

                    for (int step = 0; step < winLength; step++)
                    {
                        int cell = boardMatrix[r + step * DirRow[d], c + step * DirCol[d]];
                        if (cell == AI_O)
                            aiCount++;
                        else if (cell == PLAYER_X)
                            playerCount++;

                        if (aiCount > 0 && playerCount > 0)
                            break;
                    }

                    if (aiCount > 0 && playerCount == 0)
                        totalScore += GetWindowScore(aiCount, winLength);
                    else if (playerCount > 0 && aiCount == 0)
                        totalScore -= GetWindowScore(playerCount, winLength);
                }
            }
        }

        return totalScore;
    }

    private int GetWindowScore(int stoneCount, int winLength)
    {
        int missing = winLength - stoneCount;
        switch (missing)
        {
            case 0:
                return WIN_SCORE;
            case 1:
                return 5000;
            case 2:
                return 400;
            case 3:
                return 30;
            case 4:
                return 3;
            default:
                return 1;
        }
    }

    // Lọc và sắp xếp các nước đi tiềm năng để tăng hiệu quả cắt tỉa Alpha-Beta
    private List<Vector2Int> GetCandidateMoves(int[,] boardMatrix, int size, int winLength, int currentPlayer)
    {
        List<MoveScore> scoredMoves = new List<MoveScore>();
        bool filterByNeighbors = size > 3;

        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                if (boardMatrix[r, c] != EMPTY)
                    continue;

                if (filterByNeighbors && !HasOccupiedNeighbor(boardMatrix, size, r, c, 2))
                    continue;

                int priority = ScoreMoveHeuristic(boardMatrix, size, winLength, r, c, currentPlayer);
                scoredMoves.Add(new MoveScore(r, c, priority));
            }
        }

        // Fallback nếu không có ô lân cận nào thỏa mãn
        if (scoredMoves.Count == 0)
        {
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    if (boardMatrix[r, c] == EMPTY)
                    {
                        int priority = ScoreMoveHeuristic(boardMatrix, size, winLength, r, c, currentPlayer);
                        scoredMoves.Add(new MoveScore(r, c, priority));
                    }
                }
            }
        }

        scoredMoves.Sort((a, b) => b.score.CompareTo(a.score));

        int limit = filterByNeighbors
            ? Mathf.Min(Mathf.Max(1, maxCandidateMoves), scoredMoves.Count)
            : scoredMoves.Count;

        List<Vector2Int> candidates = new List<Vector2Int>(limit);
        for (int i = 0; i < limit; i++)
        {
            candidates.Add(new Vector2Int(scoredMoves[i].row, scoredMoves[i].col));
        }

        return candidates;
    }

    private bool HasOccupiedNeighbor(int[,] boardMatrix, int size, int row, int col, int radius)
    {
        int minR = Mathf.Max(0, row - radius);
        int maxR = Mathf.Min(size - 1, row + radius);
        int minC = Mathf.Max(0, col - radius);
        int maxC = Mathf.Min(size - 1, col + radius);

        for (int r = minR; r <= maxR; r++)
        {
            for (int c = minC; c <= maxC; c++)
            {
                if (r == row && c == col)
                    continue;

                if (boardMatrix[r, c] != EMPTY)
                    return true;
            }
        }

        return false;
    }

    private int ScoreMoveHeuristic(int[,] boardMatrix, int size, int winLength, int row, int col, int currentPlayer)
    {
        int opponent = 3 - currentPlayer;
        int attackScore = EvaluateSingleCell(boardMatrix, size, winLength, row, col, currentPlayer);
        int defenseScore = EvaluateSingleCell(boardMatrix, size, winLength, row, col, opponent);

        if (attackScore >= WIN_SCORE)
            return WIN_SCORE * 2;

        if (defenseScore >= WIN_SCORE)
            return WIN_SCORE;

        int centerBonus = size - (Mathf.Abs(row - size / 2) + Mathf.Abs(col - size / 2));
        return attackScore + defenseScore + centerBonus;
    }

    private int EvaluateSingleCell(int[,] boardMatrix, int size, int winLength, int row, int col, int player)
    {
        boardMatrix[row, col] = player;

        try
        {
            int score = 0;

            for (int d = 0; d < 4; d++)
            {
                int count = 1;
                int openEnds = 0;

                for (int sign = -1; sign <= 1; sign += 2)
                {
                    for (int step = 1; step < winLength; step++)
                    {
                        int r = row + sign * step * DirRow[d];
                        int c = col + sign * step * DirCol[d];
                        if (r < 0 || r >= size || c < 0 || c >= size)
                            break;

                        if (boardMatrix[r, c] == player)
                        {
                            count++;
                        }
                        else
                        {
                            if (boardMatrix[r, c] == EMPTY)
                                openEnds++;
                            break;
                        }
                    }
                }

                if (count >= winLength)
                    return WIN_SCORE;

                int missing = winLength - count;
                if (openEnds == 0)
                    continue;

                if (missing == 1)
                    score += openEnds == 2 ? 10000 : 1000;
                else if (missing == 2)
                    score += openEnds == 2 ? 500 : 50;
                else if (missing == 3)
                    score += openEnds == 2 ? 30 : 5;
                else
                    score += openEnds == 2 ? 3 : 1;
            }

            return score;
        }
        finally
        {
            boardMatrix[row, col] = EMPTY;
        }
    }

    // Kiểm tra ván đấu đã kết thúc chưa
    private bool IsGameOver()
    {
        if (board == null)
            return true;

        if (cachedGameOver == null)
            cachedGameOver = FindFirstObjectByType<GameOver>();

        if (cachedGameOver == null)
            return false;

        if (cachedGameOver.gameOverPanel != null &&
            cachedGameOver.gameOverPanel.activeSelf)
            return true;

        if (cachedGameOver.gameDrawPanel != null &&
            cachedGameOver.gameDrawPanel.activeSelf)
            return true;

        return false;
    }
}
