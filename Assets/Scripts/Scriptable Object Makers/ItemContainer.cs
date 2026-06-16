using UnityEngine;

[CreateAssetMenu(fileName = "ItemContainer", menuName = "Scriptable Objects/ItemContainer")]
public class ItemContainer : ScriptableObject
{
    public Sprite itemImage;
    public string itemName;
    public string itemDescription;
    public string itemProperties;
    public bool discovered = false;
    
}
