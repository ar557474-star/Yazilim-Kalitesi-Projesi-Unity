using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kutunun o anki durumu.
/// </summary>
public enum BoxState
{
    Yerde,
    Elde,
    Rafta,
    Araca,
    Teslim
}

/// <summary>
/// Her kutu prefab'ına eklenir. Ürün türünü, benzersiz ID'yi ve durumu tutar.
/// </summary>
public class CargoBox : MonoBehaviour
{
    // Tüm kutular için ortak sayaç. Her yeni kutu bir sonraki numarayı alır.
    private static int nextUniqueId = 101;

    [Tooltip("Bu kutunun ürün türü (ProductData dosyası).")]
    [SerializeField] private ProductData product;

    [Tooltip("Otomatik verilir, elle değiştirme.")]
    [SerializeField] private string uniqueId;

    [SerializeField] private BoxState state = BoxState.Yerde;

    public ProductData Product => product;
    public string UniqueId => uniqueId;
    public string ProductId => product != null ? product.productId : "--";
    public string ProductName => product != null ? product.productName : "Tanımsız";

    //
    public static readonly List<CargoBox> AllBoxes = new List<CargoBox>();
    public static event Action OnAnyBoxChanged;


    public BoxState State
    {
        get => state;
        set
        {
            if (state == value) return;
            state = value;
            OnAnyBoxChanged?.Invoke();
        }
    }

    private void Awake()
    {
        uniqueId = ProductId + "_" + nextUniqueId;
        nextUniqueId++;

        if (product == null)
        {
            Debug.LogWarning($"[{name}] CargoBox üzerinde ProductData atanmamış!");

        }
        //Debug.Log(uniqueId);
        AllBoxes.Add(this);
        OnAnyBoxChanged?.Invoke();
    }
    private void OnDestroy()
    {
        AllBoxes.Remove(this);
        OnAnyBoxChanged?.Invoke();
    }
}