using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Terra/Tile Definition", fileName = "New Tile Definition")]
public class TileDefinition : ScriptableObject
{
    [Header("Основная информация")]
    public string tileName = "Новый блок";

    [Header("=== ПАРАМЕТРЫ ГЕНЕРАЦИИ ===")]
    [Range(0f, 1f)]
    [Tooltip("Процент заполнения этого блока")]
    public float fillPercentage = 1f;

    [Range(0, 200)]
    [Tooltip("Минимальная глубина (Y)")]
    public int minDepth = 0;

    [Range(0, 200)]
    [Tooltip("Максимальная глубина (Y)")]
    public int maxDepth = 150;

    [Header("Жила / месторождение")]
    [Tooltip("Спавнить кластерами (жилами)?")]
    public bool isVein = false;

    [Range(1, 20)]
    [Tooltip("Размер жилы")]
    public int veinSize = 5;

    [Range(0f, 1f)]
    [Tooltip("Редкость жилы")]
    public float veinRarity = 0.15f;

    [Header("Физические свойства")]
    public int hardness = 1;
    public bool isSolid = true;
    public bool canBeMined = true;

    [Header("Освещение")]
    [Range(0, 15)]
    public int lightLevel = 0;

    [Header("Дроп")]
    public ItemData dropItem;
    public int dropAmount = 1;
    [Range(0f, 1f)]
    public float dropChance = 1f;

    [Header("Вариации")]
    public TileBase[] variants;
}