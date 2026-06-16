using UnityEngine;

public class CharacterSpawner : MonoBehaviour
{
    
    [SerializeField] SelectedVehicle vehicleContainer;
   // [SerializeField] GameobjectVariable playerGameobjectVariable;
    
    private GameObject playerGameObject;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnEnable()
    {
     
        SetCharacter();
    }
    
    public void SetCharacter()
    {
        if (playerGameObject != null)
        {
            Destroy(playerGameObject);
        }
        
        var clone = Instantiate(vehicleContainer.selectedVehicle.avatarPrefab, transform.position, transform.rotation);
       // playerGameobjectVariable.Value = clone.gameObject;
        playerGameObject = clone.gameObject;
        vehicleContainer.selectedVehicle.SetAvatarProperties(clone);
    }

  
}
