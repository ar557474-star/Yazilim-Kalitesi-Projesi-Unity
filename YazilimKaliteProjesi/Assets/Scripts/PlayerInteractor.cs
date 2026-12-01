using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Player'a eklenir. Kameranın ortasından (crosshair) ray atar.
/// E tuşu: kutu al / rafa koy / masaya teslim et / yere bırak.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Referanslar")]
    [Tooltip("Kutunun elde durduğu nokta (Player'ın çocuğu).")]
    [SerializeField] private Transform holdPoint;

    [Tooltip("Ekranın ortasındaki crosshair Image'ı (opsiyonel).")]
    [SerializeField] private Image crosshair;

    [Tooltip("Ekranda ipucu yazısı: '[E] Al (Muz_105)' gibi (opsiyonel).")]
    [SerializeField] private TMP_Text hintText;

    [Header("Etkileşim")]
    [Tooltip("Ray'in görebileceği layer'lar: Box, ShelfSlot, DeliveryPoint. Player'ı SEÇME.")]
    [SerializeField] private LayerMask interactMask;

    [Tooltip("Kameradan atılan ray'in uzunluğu.")]
    [SerializeField] private float rayDistance = 10f;

    [Tooltip("Çarpılan nokta oyuncuya en fazla bu kadar uzak olabilir.")]
    [SerializeField] private float interactionRange = 3f;

    [Tooltip("Kutu yere bırakılırken oyuncuya göre konumu.")]
    [SerializeField] private Vector3 dropOffset = new Vector3(0f, 0.3f, 1f);

    [Header("Crosshair Renkleri")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color targetColor = Color.green;
    [Tooltip("Elde kutu varken baktığın yer uygun değilse (başka kutu, dolu bölme, sipariş yok).")]
    [SerializeField] private Color blockedColor = Color.red;

    private Camera cam;
    private GameInput gameInput;
    private CargoBox heldBox;
    private ShelfSlot highlightedSlot;

    public bool IsHolding => heldBox != null;
    public CargoBox HeldBox => heldBox;

    private void Start()
    {
        cam = Camera.main;
        gameInput = FindAnyObjectByType<GameInput>();
    }

    private void Update()
    {
        ScanTarget(out ShelfSlot slot, out CargoBox box, out DeliveryDesk desk);

        UpdateHighlight(slot);
        UpdateUI(slot, box, desk);

        if (gameInput.InteractPressed())
        {
            Interact(slot, box, desk);
        }
    }

    private void OnDisable()
    {
        if (highlightedSlot != null)
        {
            highlightedSlot.SetHighlight(false);
            highlightedSlot = null;
        }
    }

    /// <summary>Crosshair'in baktığı yerdeki raf bölmesini, teslimat masasını ve kutuyu bulur.</summary>
    private void ScanTarget(out ShelfSlot slot, out CargoBox box, out DeliveryDesk desk)
    {
        slot = null;
        box = null;
        desk = null;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, rayDistance, interactMask, QueryTriggerInteraction.Collide))
            return;

        // Çarpılan nokta oyuncuya çok uzaksa yok say
        if (Vector3.Distance(transform.position, hit.point) > interactionRange)
            return;

        slot = hit.collider.GetComponentInParent<ShelfSlot>();
        desk = hit.collider.GetComponentInParent<DeliveryDesk>();
        box = hit.collider.GetComponentInParent<CargoBox>();

        // Rafta veya masada duran kutu: kutuyu oradan al
        if (slot != null && slot.IsOccupied)
        {
            box = slot.CurrentBox;
        }
        if (desk != null && desk.HasBox)
        {
            box = desk.CurrentBox;
        }
    }

    /// <summary>Elde kutu varken baktığın boş bölmede yeşil önizlemeyi gösterir.</summary>
    private void UpdateHighlight(ShelfSlot slot)
    {
        ShelfSlot target = (IsHolding && slot != null && !slot.IsOccupied) ? slot : null;
        if (target == highlightedSlot) return;

        if (highlightedSlot != null) highlightedSlot.SetHighlight(false);
        highlightedSlot = target;
        if (highlightedSlot != null) highlightedSlot.SetHighlight(true);
    }

    /// <summary>Crosshair rengini ve ipucu yazısını günceller.</summary>
    private void UpdateUI(ShelfSlot slot, CargoBox box, DeliveryDesk desk)
    {
        string hint = "";
        Color color = normalColor;

        if (!IsHolding)
        {
            // Elin boş: bakılan kutu alınabilir
            if (box != null && (box.State == BoxState.Yerde || box.State == BoxState.Rafta))
            {
                hint = $"[E] Al  ({box.UniqueId})";
                color = targetColor;
            }
        }
        else
        {
            if (desk != null)
            {
                if (desk.HasBox)
                {
                    hint = "Masa dolu";
                    color = blockedColor;
                }
                else if (!desk.HasOrder)
                {
                    hint = "Şu an sipariş yok";
                    color = blockedColor;
                }
                else
                {
                    hint = $"[E] Teslim et  ({heldBox.UniqueId})";
                    color = targetColor;
                }
            }
            else if (slot != null && !slot.IsOccupied)
            {
                hint = $"[E] Rafa koy  ({heldBox.UniqueId})";
                color = targetColor;
            }
            else if (slot != null)
            {
                hint = "Bu bölme dolu";
                color = blockedColor;
            }
            else if (box != null)
            {
                hint = "Elin dolu";
                color = blockedColor;
            }
            // Hiçbir şeye bakmıyorsan: normal renk, yazı yok
        }

        if (crosshair != null) crosshair.color = color;

        if (hintText != null)
        {
            hintText.text = hint;
            hintText.gameObject.SetActive(hint != "");
        }
    }

    /// <summary>E tuşuna basılınca ne yapılacağına karar verir.</summary>
    private void Interact(ShelfSlot slot, CargoBox box, DeliveryDesk desk)
    {
        if (!IsHolding)
        {
            if (desk != null && desk.HasBox)
            {
                // Masadaki yanlış kutuyu geri al
                PickUp(desk.TakeBox());
            }
            else if (slot != null && slot.IsOccupied)
            {
                PickUp(slot.RemoveBox());
            }
            else if (box != null && box.State == BoxState.Yerde)
            {
                PickUp(box);
            }
        }
        else
        {
            if (desk != null)
            {
                if (!desk.HasBox) DeliverToDesk(desk);
            }
            else if (slot != null && !slot.IsOccupied)
            {
                PlaceOnShelf(slot);
            }
            else if (slot == null && box == null)
            {
                DropToGround();
            }
            // Dolu bölme veya başka kutu: bir şey yapma
        }
    }

    private void PickUp(CargoBox box)
    {
        if (box == null) return;

        heldBox = box;

        Rigidbody rb = box.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Elde iken collider kapalı: ray'e takılmaz, oyuncuyla çarpışmaz
        Collider col = box.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        box.transform.SetParent(holdPoint);
        box.transform.localPosition = Vector3.zero;
        box.transform.localRotation = Quaternion.identity;

        box.State = BoxState.Elde;
        SetCarryAnim(true);
    }

    private void PlaceOnShelf(ShelfSlot slot)
    {
        if (slot.PlaceBox(heldBox))
        {
            heldBox = null;
            SetCarryAnim(false);
        }
    }

    private void DeliverToDesk(DeliveryDesk desk)
    {
        // Sipariş yoksa masa kutuyu kabul etmez, kutu elde kalır
        if (desk.TryDeliver(heldBox))
        {
            heldBox = null;
            SetCarryAnim(false);
        }
    }

    private void DropToGround()
    {
        CargoBox box = heldBox;
        heldBox = null;

        box.transform.SetParent(null);
        box.transform.position = transform.position + transform.TransformDirection(dropOffset);
        box.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        Collider col = box.GetComponent<Collider>();
        if (col != null) col.enabled = true;

        Rigidbody rb = box.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }

        box.State = BoxState.Yerde;
        SetCarryAnim(false);
    }

    private void SetCarryAnim(bool carrying)
    {
        if (PlayerAnimations.Instance != null)
        {
            PlayerAnimations.Instance.CarryAnim(carrying);
        }
    }
}