
using Mirror;
using UnityEngine;

public class RoomPlayer : NetworkBehaviour
{
    [SyncVar] // синхронизирует значение с клиентами
    public string Nickname;

    [SyncVar]
    public string ReconnectToken;

    // ID комнаты, в которой находится игрок
    [SyncVar]
    public int RoomId;

    [SyncVar]
    public int Gold = 0;

    [SyncVar]
    public int Wood = 0;

    [SyncVar]
    public int Stone = 0;

    // Скорость движения, синхронизируемая между сервером и клиентами
    [SyncVar(hook = nameof(OnSpeedChanged))]
    private float syncedSpeed;

    public class SyncListInventoryItem : SyncList<InventoryItem> { } // Создаем собственный тип сетевого списка для предметов инвентаря

    public SyncListInventoryItem Inventory = new SyncListInventoryItem();   // Список предметов игрока

    private const int MaxInventoryItems = 10;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 360f;

    // Ограничиваем частоту отправки команд серверу.
    private const float MoveCommandInterval = 0.05f;

    private float nextMoveCommandTime;
    private Vector3 lastSentMoveDirection;

    [Header("Camera")]
    [SerializeField] private float cameraDistance = 6f;
    [SerializeField] private float cameraHeight = 2f;
    [SerializeField] private float mouseSensitivity = 3f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    private Vector3 serverMoveDirection;
    private Camera playerCamera;

    private float cameraYaw;
    private float cameraPitch = 15f;


    [Server]
    public void AddResource(string resourceType, int amount)
    {
        if (amount <= 0)
            return;

        switch (resourceType)
        {
            case "Gold":
                Gold += amount;
                break;

            case "Wood":
                Wood += amount;
                break;

            case "Stone":
                Stone += amount;
                break;

            default:
                Debug.LogWarning("Неизвестный ресурс: " + resourceType);
                break;
        }

        Debug.Log(
            Nickname + " получил ресурс " +
            resourceType + ". Золото: " + Gold +
            ", дерево: " + Wood +
            ", камень: " + Stone
        );
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        playerCamera = Camera.main;

        if (playerCamera == null)
        {
            Debug.LogError(
                "RoomPlayer: Не найдена камера с тегом MainCamera!");
            return;
        }

        cameraYaw = playerCamera.transform.eulerAngles.y;

        //Cursor.lockState = CursorLockMode.Locked;
        //Cursor.visible = false;
    }

    private void Update()
    {
        // Ввод обрабатывает только локальный игрок
        if (isLocalPlayer)
        {
            HandleCameraInput();
            HandleMovementInput();
        }

        // Движение и расчет скорости выполняются на сервере.
        if (isServer)
        {
            MoveOnServer();
        }
    }

    private void HandleCameraInput() // Управление камерой
    {
        if (playerCamera == null)
            return;

        cameraYaw +=
            Input.GetAxis("Mouse X") * mouseSensitivity;

        cameraPitch -=
            Input.GetAxis("Mouse Y") * mouseSensitivity;

        cameraPitch = Mathf.Clamp(cameraPitch, -20f, 60f);
    }

    private void HandleMovementInput() // Управление движением
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 input = new Vector3(horizontal, 0f, vertical);
        input = Vector3.ClampMagnitude(input, 1f);

        Quaternion cameraRotation =
            Quaternion.Euler(0f, cameraYaw, 0f);

        Vector3 direction = cameraRotation * input;

        // Проверяем, изменилось ли направление движения.
        bool directionChanged =
            (direction - lastSentMoveDirection).sqrMagnitude > 0.0001f;

        if (!directionChanged)
            return;

        // Если игрок остановился, отправляем команду немедленно.
        bool stopping =
            direction.sqrMagnitude < 0.001f &&
            lastSentMoveDirection.sqrMagnitude >= 0.001f;

        // Во время движения отправляем команды не чаще 20 раз в секунду.
        if (!stopping && Time.time < nextMoveCommandTime)
            return;

        CmdSetMoveDirection(direction);

        lastSentMoveDirection = direction;
        nextMoveCommandTime = Time.time + MoveCommandInterval;
    }

    [Command] // Command вызывается с клиента и выполняется на сервере
    private void CmdSetMoveDirection(Vector3 direction)
    {
        direction.y = 0f;

        serverMoveDirection =
            Vector3.ClampMagnitude(direction, 1f);
    }

    [Server]  // Сервер изменяет положение и поворот персонажа
    private void MoveOnServer()
    {
        // Передаём клиентам состояние движения.
        syncedSpeed = serverMoveDirection.magnitude;

        if (serverMoveDirection.sqrMagnitude < 0.001f)
            return;

        // Плавно поворачиваем персонажа в сторону движения.
        Quaternion targetRotation =
            Quaternion.LookRotation(serverMoveDirection);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );

        // Перемещаем персонажа.
        transform.position +=
            serverMoveDirection * moveSpeed * Time.deltaTime;
    }

    private void OnSpeedChanged(float oldSpeed, float newSpeed)
    {
        // Хук вызывается на клиентах при изменении SyncVar.
        UpdateAnimator(newSpeed);
    }

    private void UpdateAnimator(float speed)
    {
        if (animator == null)
        {
            Debug.LogWarning(
                "RoomPlayer: Animator не назначен для " + Nickname);
            return;
        }

        animator.SetFloat("Speed", speed);
    }

    private void LateUpdate() // Камера обновляется после основного игрового движения
    {
        if (!isLocalPlayer || playerCamera == null)
            return;

        Vector3 target =
            transform.position + Vector3.up * cameraHeight;

        Quaternion cameraRotation =
            Quaternion.Euler(cameraPitch, cameraYaw, 0f);

        playerCamera.transform.position =
            target + cameraRotation *
            new Vector3(0f, 0f, -cameraDistance);

        playerCamera.transform.rotation = cameraRotation;
    }

    public override void OnStopLocalPlayer()
    {
        base.OnStopLocalPlayer();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    [Server]
    public bool TryAddInventoryItem(string itemName, int amount)
    {
        if (amount <= 0)
            return false;

        // Если предмет уже есть, увеличиваем его количество.
        for (int i = 0; i < Inventory.Count; i++)
        {
            if (Inventory[i].itemName == itemName)
            {
                InventoryItem item = Inventory[i];
                item.amount += amount;
                Inventory[i] = item;
                return true;
            }
        }

        // Не добавляем новый предмет, если достигнут лимит.
        if (Inventory.Count >= MaxInventoryItems)
            return false;

        Inventory.Add(new InventoryItem(itemName, amount));
        return true;
    }

    [TargetRpc]  // TargetRpc отправляет вызов конкретному клиенту
    public void TargetInventoryFull(NetworkConnectionToClient target)
    {
        Debug.Log("TargetInventoryFull вызван на клиенте");

        InventoryUI inventoryUI = FindFirstObjectByType<InventoryUI>();

        if (inventoryUI != null)
        {
            Debug.Log("InventoryUI найден");
            inventoryUI.ShowMessage("Инвентарь заполнен!");
        }
        else
        {
            Debug.LogError("InventoryUI не найден на клиенте!");
        }
    }
}
