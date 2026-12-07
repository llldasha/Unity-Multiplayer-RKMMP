
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OnlinePlayerRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nicknameText;
    [SerializeField] private Button inviteButton;

    private string targetNickname;
    private Action<string> onInvite;

    // Настраиваем строку для конкретного игрока
    public void Setup(string nickname, Action<string> inviteCallback)
    {
        targetNickname = nickname;
        onInvite = inviteCallback;

        nicknameText.text = nickname;

        inviteButton.onClick.RemoveListener(OnInviteClicked);
        inviteButton.onClick.AddListener(OnInviteClicked);
    }

    // Отправляем запрос на приглашение
    private void OnInviteClicked()
    {
        onInvite?.Invoke(targetNickname);
    }

    private void OnDestroy()
    {
        if (inviteButton != null)
            inviteButton.onClick.RemoveListener(OnInviteClicked);
    }
}
