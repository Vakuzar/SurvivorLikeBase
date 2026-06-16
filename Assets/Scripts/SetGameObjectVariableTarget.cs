using System;
using Unity.Cinemachine;
using UnityEngine;

public class SetGameObjectVariableTarget : MonoBehaviour
{
   [SerializeField] private CinemachineCamera cinemachineCamera;
   
   [SerializeField] private GameobjectVariable gameObjectVariable;


   private void Start()
   {
      cinemachineCamera.Target.TrackingTarget = gameObjectVariable.Value.transform;
   }
}
