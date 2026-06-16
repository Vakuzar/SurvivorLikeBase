using System;
using UnityEngine;

public class StringVariableToTMP : MonoBehaviour
{
   [SerializeField] private StringVariable stringVariable;
   [SerializeField] private TMPro.TMP_Text textComponent;


   private void Update()
   {
      textComponent.text = stringVariable.Value;
   }
}
