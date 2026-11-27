using UnityEngine;
using UnityEngine.UI;

public class Board : MonoBehaviour
{
    public GameObject cellPrefab;
    public Transform board;
    public GridLayoutGroup gridLayoutGroup;
    public int boardSize;
    public string currentTurn = "x";
    private string[,] matrix;

    void Start()
    {
        matrix = new string[boardSize+1, boardSize+1];
        gridLayoutGroup.constraintCount = boardSize;
        CreateBoard();
    }
    private void CreateBoard()
    {
        for(int i = 1; i <= boardSize; i++)
        {
            for(int j = 1; j <= boardSize; j++)
            {
                Cell cell = Instantiate(cellPrefab, board).GetComponent<Cell>();
                cell.row = i;
                cell.col = j;
                matrix[i,j] = "";
                cell.name = "Cell" + i + "," + j;
            }
        }
    }
    public bool CheckDraw()
    {
        for (int i = 1; i <= boardSize; i++)
        {
            for (int j = 1; j <= boardSize; j++)
            {
                if (matrix[i, j] == "")
                {
                    return false;
                }
            }
        }
        return true;
    }
    public bool CheckWin(int row, int col)
    {
        matrix[row, col] = currentTurn;
        int winLength = boardSize >= 5 ? 5 : 3;

        int[,] directions =
        {
            { 1, 0 },
            { 0, 1 },
            { 1, 1 },
            { 1, -1 }
        };

        for (int d = 0; d < 4; d++)
        {
            int dRow = directions[d, 0];
            int dCol = directions[d, 1];
            int count = 1
                + CountInDirection(row, col, dRow, dCol)
                + CountInDirection(row, col, -dRow, -dCol);

            if (count >= winLength)
                return true;
        }

        return false;
    }

    private int CountInDirection(int row, int col, int dRow, int dCol)
    {
        int count = 0;
        int r = row + dRow;
        int c = col + dCol;

        while (r >= 1 && r <= boardSize && c >= 1 && c <= boardSize)
        {
            if (matrix[r, c] != currentTurn)
                break;

            count++;
            r += dRow;
            c += dCol;
        }

        return count;
    }
}
