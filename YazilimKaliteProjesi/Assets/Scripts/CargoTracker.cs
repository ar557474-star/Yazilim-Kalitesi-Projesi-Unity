using UnityEngine;
using TMPro;

/// <summary>
/// Ürün takip sistemi. Sahnedeki kutuları durumlarına göre sayar ve 3 ayrı TextMeshPro'da gösterir.
/// Sahnede boş bir objeye eklenir (örnek: "CargoTracker").
/// Kutuların listesi CargoBox.AllBoxes'tan gelir, bir kutunun durumu değişince otomatik güncellenir.
/// </summary>
public class CargoTracker : MonoBehaviour
{
    [Header("Arayüz (TextMeshPro)")]
    [Tooltip("Yerde duran + elde taşınan kutu sayısı.")]
    [SerializeField] private TMP_Text groundText;

    [Tooltip("Raftaki kutu sayısı.")]
    [SerializeField] private TMP_Text shelfText;

    [Tooltip("Teslim edilen kutu sayısı.")]
    [SerializeField] private TMP_Text deliveredText;

    [Tooltip("Toplam kutu sayısı (opsiyonel).")]
    [SerializeField] private TMP_Text totalText;

    [Header("Anlık Sayılar (Salt Okunur / Debug)")]
    [SerializeField] private int groundCount;
    [SerializeField] private int shelfCount;
    [SerializeField] private int deliveredCount;

    public int GroundCount => groundCount;
    public int ShelfCount => shelfCount;
    public int DeliveredCount => deliveredCount;
    public int TotalCount => groundCount + shelfCount + deliveredCount;

    private void OnEnable()
    {
        CargoBox.OnAnyBoxChanged += Refresh;
    }

    private void OnDisable()
    {
        CargoBox.OnAnyBoxChanged -= Refresh;
    }

    private void Start()
    {
        Refresh();
    }

    /// <summary>Tüm kutuları durumuna göre yeniden sayar ve yazıları günceller.</summary>
    private void Refresh()
    {
        groundCount = 0;
        shelfCount = 0;
        deliveredCount = 0;

        foreach (CargoBox box in CargoBox.AllBoxes)
        {
            if (box == null) continue;

            switch (box.State)
            {
                case BoxState.Yerde:
                case BoxState.Elde:
                    groundCount++;
                    break;
                case BoxState.Rafta:
                    shelfCount++;
                    break;
                case BoxState.Araca:
                case BoxState.Teslim:
                    deliveredCount++;
                    break;
            }
        }

        if (groundText != null) groundText.text = groundCount.ToString();
        if (shelfText != null) shelfText.text = shelfCount.ToString();
        if (deliveredText != null) deliveredText.text = deliveredCount.ToString();
        if (totalText != null) totalText.text = TotalCount.ToString();
    }
}