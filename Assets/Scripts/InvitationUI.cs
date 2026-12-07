
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InvitationUI : MonoBehaviour
{
    public static InvitationUI Instance;

    [SerializeField] private GameObject invitationPanel;
    [SerializeField] private TMP_Text invitationText;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button rejectButton;

    private string inviterNickname;
    private int roomId;

    private bool hasInvitation;

    private void Awake()
    {
        Instance = this;

        invitationPanel.SetActive(false);

        acceptButton.onClick.AddListener(AcceptInvitation);
        rejectButton.onClick.AddListener(RejectInvitation);
    }

    private void OnDestroy()
    {
        acceptButton.onClick.RemoveListener(AcceptInvitation);
        rejectButton.onClick.RemoveListener(RejectInvitation);

        if (Instance == this)
            Instance = null;
    }

    // Сохраняем полученное приглашение, но не открываем панель
    public void ShowInvitation(InviteNotification notification)
    {
        inviterNickname = notification.InviterNickname;
        roomId = notification.RoomId;

        hasInvitation = true;

        invitationText.text =
            inviterNickname + " приглашает вас в комнату №" + roomId;

        Debug.Log("Получено приглашение от: " + inviterNickname);
    }

    // Открываем панель приглашений по нажатию кнопки
    [SerializeField] private GameObject mainMenuPanel;

    // Открываем панель приглашений
    public void OpenInvitationsPanel()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (!hasInvitation)
        {
            invitationText.text = "У вас пока нет приглашений";
            acceptButton.interactable = false;
            rejectButton.interactable = false;
        }
        else
        {
            acceptButton.interactable = true;
            rejectButton.interactable = true;
        }

        invitationPanel.SetActive(true);
    }

    // Возвращаемся в главное меню
    public void CloseInvitationsPanel()
    {
        invitationPanel.SetActive(false);

        if (LoginUI.Instance != null)
            LoginUI.Instance.CloseInvitations();
    }

    // Игрок принимает полученное приглашение
    private void AcceptInvitation()
    {
        if (!hasInvitation)
            return;

        NetworkClient.Send(new InviteDecisionRequest
        {
            Accept = true,
            InviterNickname = inviterNickname
        });

        hasInvitation = false;
        invitationPanel.SetActive(false);
    }

    // Игрок отклоняет полученное приглашение
    private void RejectInvitation()
    {
        if (!hasInvitation)
            return;

        NetworkClient.Send(new InviteDecisionRequest
        {
            Accept = false,
            InviterNickname = inviterNickname
        });

        hasInvitation = false;
        invitationPanel.SetActive(false);
    }

    public void ShowDecisionResponse(InviteDecisionResponse response)
    {
        Debug.Log(response.Message);
    }
}
