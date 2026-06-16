using UnityEngine;

public class ControlsDisplayManager : MonoBehaviour
{
   [SerializeField] private GameEvent showControlsEvent;
   [SerializeField] private GameEvent hideControlsEvent;
   
   [SerializeField] private float timeBeforeShowControls = 1f;
   [SerializeField] private float controlsDisplayDuration = 14f;
   
   // Start is called before the first frame update

   public void ShowControls()
   {
       Debug.Log("Showing controls");
       showControlsEvent.Raise();
       Invoke(nameof(HideControls), controlsDisplayDuration);
   }
   
   public void HideControls()
   {
       hideControlsEvent.Raise();
   }
}
