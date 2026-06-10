using UnityEngine;

[CreateAssetMenu(menuName = "Item/Settings/Pickaxe Settings")]
public class PickaxeSettings : ScriptableObject
{
    [Header("Название")]
    public string toolName = "Кирка";

    [Header("Параметры")]
    public float attackSpeed = 0.35f;     // задержка между ударами
    public int miningPower = 35;          // сила копания
    public float toolRange = 5.5f;        // дальность

    [Header("Дополнительно")]
    public string description = "";
}