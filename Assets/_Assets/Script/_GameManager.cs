using UnityEngine;

public class GameManager : MonoBehaviour
{
    public GameObject startPanel;
    public GameObject gamePanel;
    public bool isPlayingWithAI;

    private MachinePlay machinePlay;

    private void Start()
    {
        machinePlay = FindFirstObjectByType<MachinePlay>();

        if (startPanel != null)
            startPanel.SetActive(true);

        if (gamePanel != null)
            gamePanel.SetActive(false);
    }

    public void PlayWithAI()
    {
        SelectMode(true);
    }

    public void PlayWithPlayer()
    {
        SelectMode(false);
    }

    private void SelectMode(bool playWithAI)
    {
        isPlayingWithAI = playWithAI;

        if (machinePlay == null)
            machinePlay = FindFirstObjectByType<MachinePlay>();

        if (machinePlay != null)
        {
            if (machinePlay.startPanel == null)
                machinePlay.startPanel = startPanel;

            if (machinePlay.gamePanel == null)
                machinePlay.gamePanel = gamePanel;

            if (playWithAI)
                machinePlay.PlayWithAI();
            else
                machinePlay.PlayWithPlayer();

            return;
        }

        StartGame();
    }

    private void StartGame()
    {
        if (startPanel != null)
            startPanel.SetActive(false);

        if (gamePanel != null)
            gamePanel.SetActive(true);
    }
}