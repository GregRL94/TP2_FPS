using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class MainDisplay : MonoBehaviour
{
    public TextMeshProUGUI HPValue;
    public GameObject GameOverMenu;
    public TextMeshProUGUI GameOverText;
    public TextMeshProUGUI AmmoValue;
    public TextMeshProUGUI ReloadingMessage;
    public static MainDisplay Instance { get; private set; }
    private GameManager _gameManager;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _gameManager = GameManager.Instance;
        HPValue.text = "100";
    }

    public void UpdateHealthDisplay(int currentHealth)
    {
        HPValue.text = currentHealth.ToString();
    }

    public void UpdateAmmoDisplay(int currentAmmo, int maxAmmo, int nbMagazines)
    {
        AmmoValue.text = $"{currentAmmo}/{maxAmmo} | {nbMagazines}";
    }

    public void UpdateReloadingMessage(bool reloading)
    {
        if (reloading)
        {
            ReloadingMessage.text = "Reloading...";
        }
        else
        {
            ReloadingMessage.text = "";
        }
    }

    private void DisplayWin()
    {
        GameOverText.text = "You Win!";
        ShowGameOverMenu();
    }

    private void DisplayGameOver()
    {
        GameOverText.text = "Game Over";
        ShowGameOverMenu();
    }

    private void ShowGameOverMenu()
    {
        GameOverMenu.SetActive(true);
    }

    private void HideGameOverMenu()
    {
        GameOverMenu.SetActive(false);
    }

    public void OnRestartClicked()
    {
        HideGameOverMenu();
        _gameManager.RestartGame();
    }

    public void OnQuitClicked()
    {
        HideGameOverMenu();
        _gameManager.QuitGame();
    }

    private void OnEnable()
    {
        GameManager.OnGameWin += DisplayWin;
        GameManager.OnGameOver += DisplayGameOver;
    }

    private void OnDisable()
    {
        GameManager.OnGameWin -= DisplayWin;
        GameManager.OnGameOver -= DisplayGameOver;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        GameManager.OnGameOver -= ShowGameOverMenu;
    }
}
