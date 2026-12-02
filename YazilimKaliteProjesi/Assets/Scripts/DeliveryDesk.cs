using System.Collections;
using UnityEngine;

/// <summary>
/// Teslimat masası. ReceptionDesk'in üstündeki boş bir noktaya (boş obje) eklenir.
/// Oyuncu kutuyu bu noktaya koyar. Doğru kutuysa kaybolur, yanlışsa masada kalır ve geri alınır.
/// Bu objenin konumu = kutunun tabanının oturacağı nokta (masanın üst yüzeyi).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class DeliveryDesk : MonoBehaviour
{
    [SerializeField] private OrderManager orderManager;

    [Tooltip("Doğru kutu masaya konduktan kaç saniye sonra kaybolsun.")]
    [SerializeField] private float hideDelay = 0.5f;

    [Tooltip("Kutunun teslim için duracağı nokta (masanın üstündeki boş obje). Boşsa bu objenin kendi konumu kullanılır.")]
    [SerializeField] private Transform placePoint;

    private CargoBox currentBox;

    // Kutunun oturacağı nokta (atanmamışsa bu objenin kendisi)
    private Transform PlacePoint => placePoint != null ? placePoint : transform;

    public bool HasBox => currentBox != null;
    public CargoBox CurrentBox => currentBox;
    public bool HasOrder => orderManager != null && orderManager.HasOrder;

    // Script ilk eklendiğinde collider'ı hazırlar
    private void Reset()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.6f, 0.5f, 0.6f);
        col.center = new Vector3(0f, 0.25f, 0f);

        int layer = LayerMask.NameToLayer("DeliveryPoint");
        if (layer >= 0) gameObject.layer = layer;
    }

    private void Awake()
    {
        if (orderManager == null) orderManager = FindAnyObjectByType<OrderManager>();
    }

    /// <summary>
    /// Kutuyu masaya koyar ve siparişle karşılaştırır.
    /// Sipariş yoksa veya masa doluysa kutuyu almaz (false döner).
    /// </summary>
    public bool TryDeliver(CargoBox box)
    {
        if (box == null || HasBox || orderManager == null) return false;

        DeliveryResult result = orderManager.CheckDelivery(box);
        if (result == DeliveryResult.NoOrder) return false;

        PlaceOnDesk(box);

        if (result == DeliveryResult.Correct)
        {
            // Teslim edildi: sayaç güncellenir, kutu kısa süre sonra kapanır
            box.State = BoxState.Teslim;
            StartCoroutine(HideAfterDelay(box));
        }
        else
        {
            // Yanlış kutu: masada kalır, oyuncu geri alabilir
            box.State = BoxState.Yerde;
        }

        return true;
    }

    /// <summary>Masadaki yanlış kutuyu geri verir. Teslim edilmek üzere olan kutuyu vermez.</summary>
    public CargoBox TakeBox()
    {
        if (currentBox == null || currentBox.State != BoxState.Yerde) return null;

        CargoBox box = currentBox;
        currentBox = null;
        box.transform.SetParent(null);
        return box;
    }

    private IEnumerator HideAfterDelay(CargoBox box)
    {
        yield return new WaitForSeconds(hideDelay);

        // Destroy değil, kapat: yoksa teslim edilen kutu sayısı düşer
        box.gameObject.SetActive(false);
        if (currentBox == box) currentBox = null;
    }

    /// <summary>Kutuyu masadaki noktaya oturtur (ShelfSlot ile aynı mantık).</summary>
    private void PlaceOnDesk(CargoBox box)
    {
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

        Collider col = box.GetComponent<Collider>();
        if (col != null) col.enabled = true;

        box.transform.SetParent(PlacePoint);
        box.transform.localRotation = Quaternion.identity;
        box.transform.localPosition = Vector3.zero;
        Physics.SyncTransforms();

        if (col != null)
        {
            Bounds b = col.bounds;
            Vector3 bottomCenter = new Vector3(b.center.x, b.min.y, b.center.z);
            box.transform.position += PlacePoint.position - bottomCenter;
        }

        currentBox = box;
    }

    // Scene penceresinde teslimat noktasını göster
    private void OnDrawGizmos()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null) return;

        // Etkileşim alanı (ray'in çarpacağı trigger)
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(col.center, col.size);

        // Kutunun duracağı nokta
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(PlacePoint.position, 0.1f);
    }
}