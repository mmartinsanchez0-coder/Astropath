using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;


public class SkyboxSetter : MonoBehaviour
{
    
    [SerializeField]  List<Material> _skyboxMaterials;

    Skybox _skybox;

    /// <summary>
    /// Caches the Skybox component on this object.
    /// </summary>
    void Awake()
    {
        _skybox = GetComponent<Skybox>();
    }

    /// <summary>
    /// Applies the first configured skybox when this component is enabled.
    /// </summary>
    void OnEnable()
    {
        ChangeSkybox(0);
    }

    /// <summary>
    /// Applies the skybox material at the specified index when the index and component are valid.
    /// </summary>
    void ChangeSkybox(int skyBox)
    {
        if (_skybox != null && skyBox >= 0 && skyBox < _skyboxMaterials.Count)
        {
           _skybox.material = _skyboxMaterials[skyBox];
        }
    }
    
}
