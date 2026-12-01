using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Sipariş bildirimi. Ekranın köşesindeki Image panelinin altındaki TextMeshPro'ları günceller.
/// Sadece görüntüyü yönetir, sipariş mantığı OrderManager'dadır.
/// </summary>
public class OrderUI : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private OrderManager orderManager;

    [Tooltip("Ürün ID'sinin yazılacağı yazı.")]
    [SerializeField] private TMP_Text idText;

    [Tooltip("Kalan sürenin yazılacağı yazı.")]
    [SerializeField] private TMP_Text timeText;

    [Tooltip("Kısa geri bildirim yazısı: 'Doğru teslimat!', 'Yanlış ürün!' (opsiyonel).")]
    [SerializeField] private TMP_Text feedbackText;

    [Header("Yazı Ayarları")]
    [SerializeField] private string orderFormat = "Sipariş: {0}";
    [SerializeField] private string noOrderText = "Sipariş bekleniyor...";
    [SerializeField] private string timeFormat = "{0} sn";
    [SerializeField] private float feedbackDuration = 2f;

    [Header("Az Süre Uyarısı")]
    [SerializeField] private float lowTimeThreshold = 10f;
    [SerializeField] private Color normalTimeColor = Color.white;
    [SerializeField] private Color lowTimeColor = Color.red;

    private Coroutine feedbackRoutine;

    private void Awake()
    {
        if (orderManager == null) orderManager = FindAnyObjectByType<OrderManager>();
    }

    private void OnEnable()
    {
        if (orderManager == null) return;

        orderManager.OnOrderStarted += HandleOrderStarted;
        orderManager.OnOrderCompleted += HandleOrderCompleted;
        orderManager.OnOrderMissed += HandleOrderMissed;
        orderManager.OnWrongDelivery += HandleWrongDelivery;
    }

    private void OnDisable()
    {
        if (orderManager == null) return;

        orderManager.OnOrderStarted -= HandleOrderStarted;
        orderManager.OnOrderCompleted -= HandleOrderCompleted;
        orderManager.OnOrderMissed -= HandleOrderMissed;
        orderManager.OnWrongDelivery -= HandleWrongDelivery;
    }

    private void Start()
    {
        ShowNoOrder();
        if (feedbackText != null) feedbackText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (orderManager == null || !orderManager.HasOrder || timeText == null) return;

        float remaining = orderManager.RemainingTime;
        timeText.text = string.Format(timeFormat, Mathf.CeilToInt(remaining));
        timeText.color = remaining <= lowTimeThreshold ? lowTimeColor : normalTimeColor;
    }

    private void HandleOrderStarted(string orderId)
    {
        if (idText != null) idText.text = string.Format(orderFormat, orderId);
        if (timeText != null) timeText.color = normalTimeColor;
    }

    private void HandleOrderCompleted()
    {
        ShowNoOrder();
        ShowFeedback("Doğru teslimat!");
    }

    private void HandleOrderMissed()
    {
        ShowNoOrder();
        ShowFeedback("Süre doldu!");
    }

    private void HandleWrongDelivery()
    {
        ShowFeedback("Yanlış ürün!");
    }

    private void ShowNoOrder()
    {
        if (idText != null) idText.text = noOrderText;
        if (timeText != null)
        {
            timeText.text = "";
            timeText.color = normalTimeColor;
        }
    }

    private void ShowFeedback(string message)
    {
        if (feedbackText == null) return;

        feedbackText.text = message;

        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(HideFeedbackAfterDelay());
    }

    private IEnumerator HideFeedbackAfterDelay()
    {
        feedbackText.gameObject.SetActive(true);
        yield return new WaitForSeconds(feedbackDuration);
        feedbackText.gameObject.SetActive(false);
        feedbackRoutine = null;
    }
}
