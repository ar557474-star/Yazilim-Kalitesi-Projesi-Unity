using UnityEngine;

/// <summary>
/// Raf bölmesi. Her bölmeye bir tane eklenir ve en fazla 1 kutu tutar.
/// Bu objenin konumu = kutunun tabanının oturacağı nokta (raf tahtasının üst yüzeyi, orta).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class ShelfSlot : MonoBehaviour
{
    [Tooltip("Elde kutu varken boş bölmede görünen yarı saydam yeşil küp (Collider'ı OLMAMALI).")]
    [SerializeField] private GameObject highlight;

    [Tooltip("Sahne başında bu bölmede duran kutu varsa buraya ver (opsiyonel).")]
    [SerializeField] private CargoBox currentBox;

    public bool IsOccupied => currentBox != null;
    public CargoBox CurrentBox => currentBox;

    // Script ilk eklendiğinde collider'ı hazırlar
    private void Reset()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.6f, 0.5f, 0.6f);
        col.center = new Vector3(0f, 0.25f, 0f);

        int layer = LayerMask.NameToLayer("ShelfSlot");
        if (layer >= 0) gameObject.layer = layer;
    }

    private void Awake()
    {
        SetHighlight(false);

        // Sahne başında atanmış bir kutu varsa rafa oturt
        CargoBox startBox = currentBox;
        currentBox = null;
        if (startBox != null)
        {
            PlaceBox(startBox);
        }
    }

    /// <summary>Yeşil önizlemeyi açar/kapatır. Bölme doluysa hiç açılmaz.</summary>
    public void SetHighlight(bool show)
    {
        if (highlight != null)
        {
            highlight.SetActive(show && !IsOccupied);
        }
    }

    /// <summary>Kutuyu bölmeye yerleştirir. Doluysa false döner.</summary>
    public bool PlaceBox(CargoBox box)
    {
        if (box == null || IsOccupied) return false;

        // Fizik kapalı, kutu raftan düşmesin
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

        // Collider açık kalmalı (tekrar alabilmek ve boyutunu ölçmek için)
        Collider col = box.GetComponent<Collider>();
        if (col != null) col.enabled = true;

        // Bölmeye bağla, dönüşü bölmeyle aynı yap
        box.transform.SetParent(transform);
        box.transform.localRotation = Quaternion.identity;
        box.transform.localPosition = Vector3.zero;
        Physics.SyncTransforms();

        // Kutunun alt yüzeyi ve ortası bölmenin noktasına gelecek şekilde kaydır
        if (col != null)
        {
            Bounds b = col.bounds;
            Vector3 bottomCenter = new Vector3(b.center.x, b.min.y, b.center.z);
            box.transform.position += transform.position - bottomCenter;
        }

        currentBox = box;
        box.State = BoxState.Rafta;
        SetHighlight(false);
        return true;
    }

    /// <summary>Kutuyu bölmeden ayırır ve döndürür. Bölme boş kalır.</summary>
    public CargoBox RemoveBox()
    {
        if (!IsOccupied) return null;

        CargoBox box = currentBox;
        currentBox = null;
        box.transform.SetParent(null);
        return box;
    }

    // Scene penceresinde bölmeyi göster: yeşil = boş, kırmızı = dolu
    private void OnDrawGizmos()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null) return;

        Gizmos.color = IsOccupied ? Color.red : Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(col.center, col.size);
    }
}