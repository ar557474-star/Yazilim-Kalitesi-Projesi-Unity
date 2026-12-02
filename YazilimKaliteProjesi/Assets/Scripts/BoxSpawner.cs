using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Kutu üretici. Sahnede boş bir objeye eklenir.
/// Belirlenen noktada 4 veya 6'şarlı dalgalar halinde kutu üretir.
/// Yeni dalga, spawn alanındaki kutuların hepsi alınınca ve bekleme süresi dolunca gelir.
/// Sahnedeki kutu sayısı raf bölmesi (ShelfSlot) sayısını geçmez.
/// </summary>
public class BoxSpawner : MonoBehaviour
{
    [Header("Ürünler")]
    [Tooltip("Üretilebilecek ürünler. Her birinin 'Box Prefab' alanı dolu olmalı.")]
    [SerializeField] private List<ProductData> products = new List<ProductData>();

    [Header("Dalga Ayarları")]
    [Tooltip("Bir dalgadaki kutu sayısı seçenekleri. Her dalgada bunlardan biri rastgele seçilir.")]
    [SerializeField] private int[] waveSizeOptions = { 4, 6 };

    [Tooltip("Oyun başladıktan kaç saniye sonra ilk dalga gelsin.")]
    [SerializeField] private float firstWaveDelay = 2f;

    [Tooltip("Alan boşaldıktan sonra yeni dalga için beklenecek süre (saniye).")]
    [SerializeField] private float delayBetweenWaves = 3f;

    [Tooltip("En fazla kaç dalga gelsin. 0 = sınırsız (raf kapasitesi yine sınırlar).")]
    [SerializeField] private int maxWaves = 0;

    [Header("Kutu Sınırı")]
    [Tooltip("Aynı anda sahnede bulunabilecek en fazla kutu (teslim edilmemişler). 0 = sadece raf bölmesi sayısı sınırlar. Raf sayısından büyük girsen de raf sayısı geçilmez.")]
    [SerializeField] private int maxActiveBoxes = 0;

    [Header("Konum")]
    [Tooltip("Kutuların dizileceği alanın merkezi (zeminde boş bir obje). Boşsa bu objenin kendisi kullanılır.")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Kutular arası mesafe. X = yan yana, Y = arka arkaya.")]
    [SerializeField] private Vector2 spacing = new Vector2(1f, 1f);

    [Tooltip("Kutuların zeminden ne kadar yukarıda bırakılacağı.")]
    [SerializeField] private float spawnHeight = 0.3f;

    [Header("Alan Kontrolü")]
    [Tooltip("Kutuların bulunduğu layer (Box). Boş bırakılırsa 'Box' layer'ı otomatik seçilir.")]
    [SerializeField] private LayerMask boxLayer;

    [Tooltip("Alan kontrol kutusunun yüksekliği.")]
    [SerializeField] private float areaHeight = 1.5f;

    [Tooltip("Alan kontrol kutusunun kenarlardan taşma payı.")]
    [SerializeField] private float areaPadding = 0.3f;

    [Header("Bildirim")]
    [Tooltip("Bildirim paneli (Image objesi).")]
    [SerializeField] private GameObject notificationPanel;

    [Tooltip("Panelin altındaki yazı (TextMeshPro).")]
    [SerializeField] private TMP_Text notificationText;

    [Tooltip("{0} yerine kutu sayısı yazılır.")]
    [SerializeField] private string messageFormat = "{0} yeni kutu geldi!";

    [Tooltip("Bildirimin ekranda kalma süresi (saniye).")]
    [SerializeField] private float notificationDuration = 3f;

    private int slotCount;
    private int wavesSpawned;
    private Coroutine notificationRoutine;

    public int WavesSpawned => wavesSpawned;

    private Transform Origin => spawnPoint != null ? spawnPoint : transform;

    // Gerçek sınır: raf bölmesi sayısı ve (varsa) senin koyduğun maksimumdan küçük olanı
    private int EffectiveLimit => maxActiveBoxes > 0 ? Mathf.Min(slotCount, maxActiveBoxes) : slotCount;

    private void Start()
    {
        if (boxLayer.value == 0)
        {
            int layer = LayerMask.NameToLayer("Box");
            if (layer >= 0) boxLayer = 1 << layer;
        }

        // Kapasite: sahnedeki toplam raf bölmesi sayısı
        slotCount = FindObjectsByType<ShelfSlot>(FindObjectsSortMode.None).Length;
        Debug.Log($"[BoxSpawner] Raf bölmesi sayısı: {slotCount}, geçerli kutu sınırı: {EffectiveLimit}");

        if (notificationPanel != null) notificationPanel.SetActive(false);

        if (products.Count == 0)
        {
            Debug.LogWarning("[BoxSpawner] 'Products' listesi boş, kutu üretilemez!");
            return;
        }

        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(firstWaveDelay);

        while (maxWaves == 0 || wavesSpawned < maxWaves)
        {
            // 1) Alan boşalana kadar bekle
            yield return new WaitUntil(IsAreaEmpty);

            // 2) Dalgalar arası bekleme
            yield return new WaitForSeconds(delayBetweenWaves);

            if (!IsAreaEmpty()) continue;

            // 3) Raf kapasitesine göre dalga boyutunu seç
            int size = PickWaveSize();
            if (size <= 0)
            {
                // Raflarda yer yok, teslimat yapılıp yer açılmasını bekle
                yield return new WaitForSeconds(1f);
                continue;
            }

            // 4) Kutuları üret
            int spawned = SpawnWave(size);
            if (spawned > 0)
            {
                wavesSpawned++;
                ShowNotification(spawned);
            }

            // Yeni kutuların fiziğe tanıtılması için kısa bekleme
            yield return new WaitForSeconds(1f);
        }
    }

    /// <summary>Raflarda boş yer kalmadıysa 0 döner, yoksa sığan bir dalga boyutu seçer.</summary>
    private int PickWaveSize()
    {
        int capacity = EffectiveLimit - CountActiveBoxes();

        List<int> valid = new List<int>();
        foreach (int option in waveSizeOptions)
        {
            if (option > 0 && option <= capacity) valid.Add(option);
        }

        if (valid.Count == 0) return 0;
        return valid[Random.Range(0, valid.Count)];
    }

    /// <summary>Teslim edilmemiş (yerde, elde veya rafta) kutu sayısı.</summary>
    private int CountActiveBoxes()
    {
        int count = 0;
        foreach (CargoBox box in CargoBox.AllBoxes)
        {
            if (box == null) continue;
            if (box.State == BoxState.Teslim || box.State == BoxState.Araca) continue;
            count++;
        }
        return count;
    }

    private int SpawnWave(int size)
    {
        GetGrid(size, out int columns, out int rows);
        Quaternion rotation = Quaternion.Euler(0f, Origin.eulerAngles.y, 0f);

        int spawned = 0;
        for (int i = 0; i < size; i++)
        {
            ProductData product = PickProduct();
            if (product == null) continue;

            Vector3 position = GetGridPosition(i, columns, rows);
            Instantiate(product.boxPrefab, position, rotation);
            spawned++;
        }

        Physics.SyncTransforms();
        return spawned;
    }

    private ProductData PickProduct()
    {
        List<ProductData> valid = new List<ProductData>();
        foreach (ProductData product in products)
        {
            if (product != null && product.boxPrefab != null) valid.Add(product);
        }

        if (valid.Count == 0)
        {
            Debug.LogWarning("[BoxSpawner] Hiçbir ürünün 'Box Prefab' alanı dolu değil!");
            return null;
        }

        return valid[Random.Range(0, valid.Count)];
    }

    // ---------- Izgara ve alan hesapları ----------

    /// <summary>4 kutu = 2x2, 6 kutu = 3x2 gibi 2 sıralı bir ızgara hesaplar.</summary>
    private void GetGrid(int count, out int columns, out int rows)
    {
        columns = Mathf.Max(1, Mathf.CeilToInt(count / 2f));
        rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)columns));
    }

    private Vector3 GetGridPosition(int index, int columns, int rows)
    {
        int col = index % columns;
        int row = index / columns;

        float x = (col - (columns - 1) / 2f) * spacing.x;
        float z = (row - (rows - 1) / 2f) * spacing.y;

        Transform o = Origin;
        return o.position + o.right * x + o.forward * z + Vector3.up * spawnHeight;
    }

    private int LargestWaveSize()
    {
        int max = 1;
        foreach (int option in waveSizeOptions) max = Mathf.Max(max, option);
        return max;
    }

    private void GetAreaBox(out Vector3 center, out Vector3 halfExtents, out Quaternion rotation)
    {
        GetGrid(LargestWaveSize(), out int columns, out int rows);

        halfExtents = new Vector3(
            (columns - 1) * spacing.x / 2f + areaPadding,
            areaHeight / 2f,
            (rows - 1) * spacing.y / 2f + areaPadding);

        center = Origin.position + Vector3.up * (areaHeight / 2f);
        rotation = Quaternion.Euler(0f, Origin.eulerAngles.y, 0f);
    }

    /// <summary>Spawn alanında hiç kutu kalmadı mı? (Elde taşınan kutunun collider'ı kapalı olduğu için sayılmaz.)</summary>
    private bool IsAreaEmpty()
    {
        GetAreaBox(out Vector3 center, out Vector3 halfExtents, out Quaternion rotation);
        return !Physics.CheckBox(center, halfExtents, rotation, boxLayer, QueryTriggerInteraction.Ignore);
    }

    // ---------- Bildirim ----------

    private void ShowNotification(int count)
    {
        if (notificationPanel == null) return;

        if (notificationText != null)
        {
            notificationText.text = string.Format(messageFormat, count);
        }

        if (notificationRoutine != null) StopCoroutine(notificationRoutine);
        notificationRoutine = StartCoroutine(HideNotificationAfterDelay());
    }

    private IEnumerator HideNotificationAfterDelay()
    {
        notificationPanel.SetActive(true);
        yield return new WaitForSeconds(notificationDuration);
        notificationPanel.SetActive(false);
        notificationRoutine = null;
    }

    // ---------- Scene penceresinde görselleştirme ----------

    private void OnDrawGizmosSelected()
    {
        GetAreaBox(out Vector3 center, out Vector3 halfExtents, out Quaternion rotation);

        // Alan kontrol kutusu
        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);

        // En büyük dalganın kutu konumları
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = Color.cyan;
        int largest = LargestWaveSize();
        GetGrid(largest, out int columns, out int rows);
        for (int i = 0; i < largest; i++)
        {
            Gizmos.DrawWireSphere(GetGridPosition(i, columns, rows), 0.2f);
        }
    }
}