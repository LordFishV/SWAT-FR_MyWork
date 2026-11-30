
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class MenuController : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string _mainMenuScene = "MainMenu";
    [SerializeField] private string _gameplayScene = "Shipyard";

    [Header("UI")]
    [SerializeField] private UIDocument _uiDocument;

    private VisualElement _root;

    private VisualElement _startMenu;
    private VisualElement _pauseMenu;
    private VisualElement _endMenu;

    private bool _isPaused;
    private bool _missionEnded;

    private void Awake()
    {
        if (_uiDocument == null)
            _uiDocument = GetComponent<UIDocument>();

        _root = _uiDocument.rootVisualElement;

        // Get menu elements.
        _startMenu = _root.Q<VisualElement>("start-menu");
        _pauseMenu = _root.Q<VisualElement>("pause-menu");
        _endMenu = _root.Q<VisualElement>("end-menu");

        // Register button callbacks.
        RegisterButtons();

        // Initialise menu state.
        if (SceneManager.GetActiveScene().name == _mainMenuScene) {
            ShowStartMenu();
        } else {
            HideAllMenus();
        }
    }

    private void Update() {
        // Only allow pausing during gameplay.
        if (SceneManager.GetActiveScene().name != _gameplayScene)
            return;

        if (Input.GetKeyDown(KeyCode.Escape)) {
            if (!_missionEnded)
                TogglePause();
        }
    }

    // Button Registration
    private void RegisterButtons()
    {
        // Start Menu
        _root.Q<Button>("new-game-button").clicked += StartGame;
        _root.Q<Button>("continue-button").clicked += StartGame;
        _root.Q<Button>("quit-button").clicked += QuitGame;

        // Pause Menu
        _root.Q<Button>("resume-button").clicked += ResumeGame;
        _root.Q<Button>("restart-button").clicked += RestartMission;
        _root.Q<Button>("main-menu-button").clicked += ReturnToMainMenu;
        _root.Q<Button>("pause-quit-button").clicked += QuitGame;

        // End Screen
        _root.Q<Button>("retry-button").clicked += RestartMission;
        _root.Q<Button>("end-main-menu-button").clicked += ReturnToMainMenu;
        _root.Q<Button>("end-quit-button").clicked += QuitGame;
    }


    // Menu Visability
    private void HideAllMenus() {
        _startMenu.AddToClassList("hidden");
        _pauseMenu.AddToClassList("hidden");
        _endMenu.AddToClassList("hidden");

        _root.style.display = DisplayStyle.None;
    }

    private void ShowStartMenu() {
        HideAllMenus();

        _root.style.display = DisplayStyle.Flex;
        _startMenu.RemoveFromClassList("hidden");

        Time.timeScale = 1f;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
    }

    private void ShowPauseMenu()
    {
        HideAllMenus();
        _root.style.display = DisplayStyle.Flex;

        _pauseMenu.RemoveFromClassList("hidden");

        Time.timeScale = 0f;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        _isPaused = true;
    }

    private void ShowEndMenu()
    {
        HideAllMenus();
        _root.style.display = DisplayStyle.Flex;

        _endMenu.RemoveFromClassList("hidden");

        Time.timeScale = 0f;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        _missionEnded = true;
    }


    // Pause / Resume
    private void TogglePause()
    {
        if (_isPaused)
            ResumeGame();
        else
            ShowPauseMenu();
    }

    private void ResumeGame() {
        HideAllMenus();

        Time.timeScale = 1f;

        UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;

        _isPaused = false;
    }


    // Scene Management
    private void StartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(_gameplayScene);
    }

    private void RestartMission()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(_mainMenuScene);
    }

    private void QuitGame()
    {
        Time.timeScale = 1f;

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }


    // Mission Results
    public void CompleteMission(
        int objectivesCompleted,
        int totalObjectives,
        int arrests,
        int neutralisations)
    {
        ShowMissionResults(
            true,
            objectivesCompleted,
            totalObjectives,
            arrests,
            neutralisations
        );
    }

    public void FailMission(
        int objectivesCompleted,
        int totalObjectives,
        int arrests,
        int neutralisations)
    {
        ShowMissionResults(
            false,
            objectivesCompleted,
            totalObjectives,
            arrests,
            neutralisations
        );
    }

    private void ShowMissionResults(
        bool success,
        int objectivesCompleted,
        int totalObjectives,
        int arrests,
        int neutralisations)
    {
        _root.Q<Label>("mission-result").text =
            success ? "MISSION COMPLETED" : "MISSION FAILED";

        _root.Q<Label>("objectives-result").text =
            $"Objectives completed: {objectivesCompleted} / {totalObjectives}";

        _root.Q<Label>("arrests-result").text =
            $"Arrests: {arrests}";

        _root.Q<Label>("neutralisations-result").text =
            $"Hostiles neutralised: {neutralisations}";

        _isPaused = false;

        ShowEndMenu();
    }
}
