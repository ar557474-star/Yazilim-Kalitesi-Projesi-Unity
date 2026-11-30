using UnityEngine;

/// <summary>
/// Ürün türü. Her ürün için bir tane oluşturulur (Muz, Elma, Süt...).
/// Project penceresinde sağ tık > Create > Warehouse > Product Data
/// </summary>
[CreateAssetMenu(fileName = "NewProduct")]
public class ProductData : ScriptableObject
{
    [Tooltip("Ürün türünün numarası. Her ürün için farklı olmalı (1, 2, 3...).")]
    public string productId;

    [Tooltip("Ekranda görünecek ürün adı.")]
    public string productName;

    [Tooltip("Bu ürünün kutu modeli (prefab).")]
    public GameObject boxPrefab;
}