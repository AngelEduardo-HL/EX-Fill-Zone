using ExFillZone.Gameplay.GameFlow;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ExFillZone.Gameplay.UI
{
    public sealed class PlaytestMenuUI : MonoBehaviour
    {
        [Header("Registration")]
        [SerializeField] private GameObject usernamePanel;
        [SerializeField] private TMP_InputField usernameInput;
        [SerializeField] private TMP_Text errorText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private string gameplayScene = "Prototype_01";

        [Header("Leaderboard")]
        [SerializeField] private Transform content;
        [SerializeField] private LeaderboardRow rowPrefab;
        [SerializeField, Min(1)] private int visibleEntries = 20;
        private bool starting;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (usernamePanel != null) usernamePanel.SetActive(false);
            if (usernameInput != null) usernameInput.characterLimit = 24;
            if (playButton != null) playButton.onClick.AddListener(OpenUsername);
            if (startButton != null) startButton.onClick.AddListener(StartRaid);
            if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);
            RefreshLeaderboard();
        }

        public void OpenUsername()
        {
            if (usernamePanel == null || usernameInput == null) { Debug.LogError("[PlaytestMenu] Missing username panel or input.", this); return; }
            usernamePanel.SetActive(true);
            usernameInput.text = "";
            if (errorText != null) errorText.text = "";
            usernameInput.Select();
            usernameInput.ActivateInputField();
        }

        public void Cancel() { if (usernamePanel != null) usernamePanel.SetActive(false); }

        public void StartRaid()
        {
            if (starting || usernameInput == null) return;
            string name = usernameInput.text.Trim();
            if (name.Length < 1 || name.Length > 24 || System.Array.Exists(name.ToCharArray(), char.IsControl))
            {
                if (errorText != null) errorText.text = "Enter a valid username (1-24 characters).";
                return;
            }
            starting = true;
            PlaytestLeaderboard.Begin(name);
            SceneManager.LoadScene(gameplayScene);
        }

        public void RefreshLeaderboard()
        {
            if (content == null || rowPrefab == null) return;
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                if (child.GetComponent<LeaderboardRow>() == null) continue;
                child.SetActive(false);
                Destroy(child);
            }
            var entries = PlaytestLeaderboard.Read();
            for (int i = 0; i < Mathf.Min(entries.Count, visibleEntries); i++)
                Instantiate(rowPrefab, content, false).Bind(i + 1, entries[i].username, entries[i].money);
        }

        private void OnDestroy()
        {
            if (playButton != null) playButton.onClick.RemoveListener(OpenUsername);
            if (startButton != null) startButton.onClick.RemoveListener(StartRaid);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);
        }
    }
}
