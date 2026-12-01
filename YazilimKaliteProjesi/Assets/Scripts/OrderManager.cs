using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Teslimat sonucu.
/// </summary>
public enum DeliveryResult
{
    NoOrder,
    Wrong,
    Correct
}

/// <summary>
/// Sipariş yöneticisi. Sahnede boş bir objeye eklenir.
/// Aynı anda tek sipariş verir: yerde veya rafta duran rastgele bir kutunun benzersiz ID'sini ister.
/// Süre dolunca ceza yoktur, sipariş "kaçırıldı" sayılır ve bir süre sonra yenisi gelir.
/// </summary>
public class OrderManager : MonoBehaviour
{
    [Header("Sipariş Süresi (saniye)")]
    [SerializeField] private float minOrderTime = 45f;
    [SerializeField] private float maxOrderTime = 60f;

    [Header("Bekleme (saniye)")]
    [Tooltip("Oyun başladıktan kaç saniye sonra ilk sipariş gelsin.")]
    [SerializeField] private float firstOrderDelay = 5f;

    [Tooltip("Bir sipariş bitince (teslim veya süre dolması) yenisi için beklenecek süre.")]
    [SerializeField] private float delayBetweenOrders = 3f;

    [Header("Anlık Durum (Salt Okunur / Debug)")]
    [SerializeField] private string currentOrderId = "";
    [SerializeField] private float remainingTime;
    [SerializeField] private int completedCount;
    [SerializeField] private int missedCount;
    [SerializeField] private int wrongCount;

    private bool hasOrder;
    private float waitTimer;

    // Arayüz ve diğer scriptler bu olayları dinler
    public event System.Action<string> OnOrderStarted;
    public event System.Action OnOrderCompleted;
    public event System.Action OnOrderMissed;
    public event System.Action OnWrongDelivery;

    public bool HasOrder => hasOrder;
    public string CurrentOrderId => currentOrderId;
    public float RemainingTime => remainingTime;
    public int CompletedCount => completedCount;
    public int MissedCount => missedCount;
    public int WrongCount => wrongCount;

    private void Start()
    {
        waitTimer = firstOrderDelay;
    }

    private void Update()
    {
        if (hasOrder)
        {
            remainingTime -= Time.deltaTime;
            if (remainingTime <= 0f)
            {
                MissOrder();
            }
        }
        else
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                TryStartOrder();
            }
        }
    }

    /// <summary>Yerde veya rafta duran bir kutuyu rastgele seçip sipariş verir.</summary>
    private void TryStartOrder()
    {
        List<CargoBox> candidates = new List<CargoBox>();
        foreach (CargoBox box in CargoBox.AllBoxes)
        {
            if (box == null) continue;

            // Elde taşınan veya teslim edilmiş kutu sipariş olmaz
            if (box.State == BoxState.Yerde || box.State == BoxState.Rafta)
            {
                candidates.Add(box);
            }
        }

        // Kutu yoksa (örneğin spawner henüz üretmediyse) 1 saniye sonra tekrar dene
        if (candidates.Count == 0)
        {
            waitTimer = 1f;
            return;
        }

        CargoBox chosen = candidates[Random.Range(0, candidates.Count)];
        currentOrderId = chosen.UniqueId;
        remainingTime = Random.Range(minOrderTime, maxOrderTime);
        hasOrder = true;

        OnOrderStarted?.Invoke(currentOrderId);
    }

    private void MissOrder()
    {
        missedCount++;
        EndOrder();
        OnOrderMissed?.Invoke();
    }

    private void EndOrder()
    {
        hasOrder = false;
        currentOrderId = "";
        remainingTime = 0f;
        waitTimer = delayBetweenOrders;
    }

    /// <summary>
    /// Masaya konan kutuyu kontrol eder.
    /// Sipariş yoksa NoOrder, ID eşleşmezse Wrong, eşleşirse Correct döner.
    /// </summary>
    public DeliveryResult CheckDelivery(CargoBox box)
    {
        if (!hasOrder || box == null) return DeliveryResult.NoOrder;

        if (box.UniqueId == currentOrderId)
        {
            completedCount++;
            EndOrder();
            OnOrderCompleted?.Invoke();
            return DeliveryResult.Correct;
        }

        wrongCount++;
        OnWrongDelivery?.Invoke();
        return DeliveryResult.Wrong;
    }
}