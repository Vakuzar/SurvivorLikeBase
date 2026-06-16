using UnityEngine;

public class SelectMapTier : MonoBehaviour
{
  [SerializeField] private MapLevel selectedMapLevel;
  
  
  public void SelectTier(int tier)
  {
      if (selectedMapLevel != null)
      {
          selectedMapLevel.tier = tier;
      }
  }
}
