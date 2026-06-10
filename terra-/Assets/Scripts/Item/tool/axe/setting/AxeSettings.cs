using UnityEngine;

[CreateAssetMenu(menuName = "Items/Settings/Axe")]
public class AxeSettings : ScriptableObject
{
    [Header("Chop")]
    public float chopPower = 1f;
    public float chopThreshold = 1f;
    public float range = 5.5f;
}
