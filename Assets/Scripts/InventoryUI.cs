
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [Header("Окно инвентаря")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private TMP_Text[] slotTexts;
    [SerializeField] private TMP_Text messageText;
    

    private RoomPlayer localPlayer;
    private bool isOpen;

    private void Start()
    {
        inventoryPanel.SetActive(false);
        isOpen = false;

        if (messageText != null)
            messageText.text = "";
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            if (isOpen)
                CloseInventory();
            else
                OpenInventory();
        }

        if (localPlayer == null)
            FindLocalPlayer();
    }

    private void FindLocalPlayer()
    {
        foreach (RoomPlayer player in FindObjectsOfType<RoomPlayer>())
        {
            if (player.isLocalPlayer)
            {
                localPlayer = player;
                localPlayer.Inventory.Callback += OnInventoryChanged;
                RefreshInventory();
                break;
            }
        }
    }

    private void OnDestroy()
    {
        if (localPlayer != null)
            localPlayer.Inventory.Callback -= OnInventoryChanged;
    }

    private void OnInventoryChanged(
        SyncList<InventoryItem>.Operation operation,
        int index,
        InventoryItem oldItem,
        InventoryItem newItem)
    {
        RefreshInventory();
    }

    private void RefreshInventory()
    {
        if (localPlayer == null)
            return;

        for (int i = 0; i < slotTexts.Length; i++)
        {
            if (i < localPlayer.Inventory.Count)
            {
                InventoryItem item = localPlayer.Inventory[i];
                slotTexts[i].text = item.itemName + " × " + item.amount;
            }
            else
            {
                slotTexts[i].text = "—";
            }
        }
    }

    public void OpenInventory()
    {
        isOpen = true;
        inventoryPanel.SetActive(true);
        RefreshInventory();
    }

    public void CloseInventory()
    {
        isOpen = false;
        inventoryPanel.SetActive(false);
    }

    public void ShowMessage(string message)
    {
        if (messageText == null)
            return;

        messageText.text = message;
        CancelInvoke(nameof(ClearMessage));
        Invoke(nameof(ClearMessage), 2f);
    }

    public void ClearMessage()
    {
        if (messageText != null)
            messageText.text = "";
    }
}
