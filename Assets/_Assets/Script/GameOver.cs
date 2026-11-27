using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public class GameOver : MonoBehaviour
{
    public GameObject gameOverPanel;
    public GameObject gameDrawPanel;
    public TextMeshProUGUI winnerText;

    public void SetName(string s)
    {
        winnerText.text = s + " winner!";
    }
    public void ShowDraw()
    {
        gameDrawPanel.SetActive(true);
    }
    public void ShowGameOver(string s)
    {
        gameOverPanel.SetActive(true);
        SetName(s);
    }
    public void LoadScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void QuitGame()
    {
        UnityEditor.EditorApplication.isPlaying = false;
    }
}
