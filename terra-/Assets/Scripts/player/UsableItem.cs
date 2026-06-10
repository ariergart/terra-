using UnityEngine;

public abstract class UsableItem : ScriptableObject
{
    public abstract void Use(Vector3 mouseWorldPos, PlayerController player, PlayerInventory inventory);
}