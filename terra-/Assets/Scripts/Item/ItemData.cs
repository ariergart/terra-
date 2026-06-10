using UnityEngine;

[CreateAssetMenu(menuName = "Item")]
public class ItemData : ScriptableObject
{
    [Header("Основные данные")]
    public int id;
    public string itemName;
    public Sprite icon;
    public int maxStack = 99;

    [Header("Поведение предмета")]
    [Tooltip("Префаб объекта, который содержит компонент IItemAction (например WoodPickaxe)")]
    public GameObject itemActionPrefab;

    [Header("Настройки предмета")]
    public ScriptableObject itemSettings;
}