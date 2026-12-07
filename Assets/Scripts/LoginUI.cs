
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoginUI : MonoBehaviour
{
    public static LoginUI Instance;

    [SerializeField] private TMP_InputField nicknameInput;
    [SerializeField] private Button loginButton;
    [SerializeField] private TMP_Text statusText;

    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject mainMenuPanel;

    [SerializeField] private Button findGameButton;
    [SerializeField] private Button invitationsButton;
    [SerializeField] private Button logoutButton;

    private bool requestPending;
    private bool authenticated;
    private bool showingInvitations;

    // Токен для повторного подключения.
    private const string TokenKey = "ReconnectToken";

    private void Awake()
    {
        Instance = this; // Ссылка на текущий экземпляр 

        loginButton.onClick.AddListener(TryLogin);
        findGameButton.onClick.AddListener(TryFindGame);
        logoutButton.onClick.AddListener(Logout);
        invitationsButton.onClick.AddListener(OpenInvitations);

        statusText.text = "";
    }

    private void OnDestroy()
    {
        loginButton.onClick.RemoveListener(TryLogin);
        findGameButton.onClick.RemoveListener(TryFindGame);
        logoutButton.onClick.RemoveListener(Logout);
        invitationsButton.onClick.RemoveListener(OpenInvitations);

        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        bool connected = NetworkClient.active && NetworkClient.isConnected;
        bool hasPlayer = NetworkClient.localPlayer != null;

        if (!connected)
        {
            authenticated = false;
            showingInvitations = false;
        }

        bool showLogin = connected && !authenticated && !hasPlayer;
        bool showMainMenu =
            connected && authenticated && !hasPlayer && !showingInvitations;

        if (loginPanel.activeSelf != showLogin)
            loginPanel.SetActive(showLogin);

        if (mainMenuPanel.activeSelf != showMainMenu)
            mainMenuPanel.SetActive(showMainMenu);
    }

    private void TryLogin()
    {
        string nickname = nicknameInput.text.Trim();

        if (nickname.Length < 3 || nickname.Length > 16)
        {
            ShowResponse("Введите ник длиной от 3 до 16 символов.");
            return;
        }

        requestPending = true; // ожидаем ответ
        loginButton.interactable = false;
        statusText.text = "Проверка ника...";

        // Получаем сохранённый токен.
        string savedToken = PlayerPrefs.GetString(TokenKey, "");

        NetworkClient.Send(new LoginRequest
        {
            Nickname = nickname, //отправка сообщение серверу 
            Token = savedToken
        });
    }

    public void ShowResponse(string message)
    {
        statusText.text = message;
        requestPending = false;

        if (loginButton != null)
            loginButton.interactable = true;
    }

    public void ShowLoginResult(bool success, string message)
    {
        ShowResponse(message);

        if (success)
            authenticated = true;
    }

    private void TryFindGame()
    {
        if (!authenticated || !NetworkClient.isConnected)
            return;

        findGameButton.interactable = false;
        NetworkClient.Send(new FindGameRequest());
    }

    public void ShowFindGameResult(bool success, string message)
    {
        statusText.text = message;

        if (findGameButton != null)
            findGameButton.interactable = !success;
    }

    private void OpenInvitations()
    {
        showingInvitations = true;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (InvitationUI.Instance != null)
            InvitationUI.Instance.OpenInvitationsPanel();
    }

    // Возвращаемся в главное меню после закрытия приглашений
    public void CloseInvitations()
    {
        showingInvitations = false;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);
    }

    private void Logout()
    {
        PlayerPrefs.DeleteKey(TokenKey);
        PlayerPrefs.Save();

        authenticated = false;
        showingInvitations = false;

        if (NetworkManager.singleton != null)
            NetworkManager.singleton.StopClient();
    }

    // Сохраняем токен, полученный от сервера.
    public void SaveReconnectToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            return;

        PlayerPrefs.SetString(TokenKey, token);
        PlayerPrefs.Save();

        Debug.Log("Токен повторного подключения сохранён.");
    }
}
