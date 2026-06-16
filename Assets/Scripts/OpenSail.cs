using UnityEngine;
using DG.Tweening;

public class OpenSail : MonoBehaviour
{
    
    [SerializeField] private GameObject sailTop;
    [SerializeField] private GameObject sailBottom;
    [SerializeField] private GameObject sailAxil;
  
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float openDuration = 2f;
    [SerializeField] private Ease takeoffEase = Ease.OutBack;

    private bool _hasSailed;

    public void OpenSails()
    {
        if (_hasSailed) return;
        
        

        _hasSailed = true;

        // Open the top sail
        sailTop.transform.DOLocalRotate(new Vector3(openAngle, 0, 0), openDuration)
            .SetEase(takeoffEase)
            .SetUpdate(UpdateType.Normal, true);

        // Open the bottom sail, when done rotate the axil 90 degrees
        sailBottom.transform.DOLocalRotate(new Vector3(-openAngle, 0, 0), openDuration)
            .SetEase(takeoffEase)
            .SetUpdate(UpdateType.Normal, true).OnComplete(() => 
            {
                //sailAxil.transform.DOLocalRotate(new Vector3(0, 0, 90), openDuration).SetEase(takeoffEase).SetUpdate(UpdateType.Normal, true);
            })
            .SetUpdate(UpdateType.Normal, true);
   
        
    }
}