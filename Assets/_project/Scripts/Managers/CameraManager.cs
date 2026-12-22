using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;

[DefaultExecutionOrder(100)]
public class CameraManager : MonoBehaviour
{
    enum VirtualCameras
    {
        CockpitCamera = 0,
        FollowCamera = 1,
        NoCamera = -1
    }

    [SerializeField] List<GameObject> _virtualCameras;
    bool _userCameraSwitchingEnabled = true;
    int _activeCameraIndex;
    CinemachineCamera _followVirtualCamera;
    CinemachineFollow _followComponent;
    CinemachineRotationComposer _rotationComposer;
    CameraTarget _savedFollowTarget;
    Vector3 _savedFollowOffset;
    TrackerSettings _savedTrackerSettings;
    Quaternion _savedFollowRotation;
    LensSettings _savedFollowLens;
    bool _savedComposerEnabled;
    Transform _takeoffCameraAnchor;
    bool _takeoffShotActive;
    Vector3 _takeoffShotStartPosition;
    Quaternion _takeoffShotStartRotation;
    Vector3 _takeoffFlybyOffset;
    bool _cutOnNextUpdate;
    CinemachineCamera _cockpitVcam;
    CinemachineBrain _brain;
    public bool HasConfiguredCameras => _virtualCameras != null && _virtualCameras.Count >= 2;
    public bool IsFollowCameraActive => _activeCameraIndex == (int)VirtualCameras.FollowCamera;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    VirtualCameras CameraKeyPressed
    {
        get
        {
            if (Keyboard.current == null) return VirtualCameras.NoCamera;
            for (int i = 0; i < _virtualCameras.Count; i++)
            {
                var key = Keyboard.current[(Key)(int)Key.Digit1 + i];
                if (key.wasPressedThisFrame)
                {
                    return (VirtualCameras)i;
                }
            }

            return VirtualCameras.NoCamera;
        }
    }

    /// <summary>
    /// Configures Cinemachine and selects the cockpit as the initial view.
    /// </summary>
    void Start()
    {
        ConfigureBrain();
        SetActiveCamera(VirtualCameras.CockpitCamera);
    }

    /// <summary>
    /// Finds the Cinemachine brain and cockpit camera, then enables manual camera updates.
    /// </summary>
    void ConfigureBrain()
    {
        _brain = FindAnyObjectByType<CinemachineBrain>();
        if (_brain == null) return;
        int asteroidLayer = LayerMask.NameToLayer("Asteroid");
        if (asteroidLayer >= 0 && _brain.TryGetComponent(out Camera outputCamera))
            outputCamera.cullingMask |= 1 << asteroidLayer;
        if (_virtualCameras != null && _virtualCameras.Count > 0 && _virtualCameras[0] != null)
            _cockpitVcam = _virtualCameras[0].GetComponentInChildren<CinemachineCamera>(true);
        _brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
        _brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
    }

    /// <summary>
    /// Updates Cinemachine after the solar-system simulation and applies any one-frame cut.
    /// </summary>
    void LateUpdate()
    {
        if (_brain == null || !_brain.isActiveAndEnabled) return;

        // SolarSystemManager has already updated the ship, camera anchor and world origin.
        CinemachineBlendDefinition blend = _brain.DefaultBlend;
        if (_cutOnNextUpdate)
            _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        _brain.ManualUpdate();
        _brain.DefaultBlend = blend;
        _cutOnNextUpdate = false;
    }

    /// <summary>
    /// Reads keyboard camera shortcuts when user switching is enabled.
    /// </summary>
    void Update()
    {
        if (_userCameraSwitchingEnabled)
            SetActiveCamera(CameraKeyPressed);
    }

    /// <summary>
    /// Enables or disables user-initiated camera switching.
    /// </summary>
    public void SetUserCameraSwitchingEnabled(bool enabled)
    {
        _userCameraSwitchingEnabled = enabled;
    }

    /// <summary>
    /// Selects the cockpit view and optionally requests an immediate cut.
    /// </summary>
    /// <param name="cut">Whether to cut to the cockpit when Cinemachine updates.</param>
    public void ShowCockpitCamera(bool cut = false)
    {
        _cutOnNextUpdate = cut;
        SetActiveCamera(VirtualCameras.CockpitCamera);
    }

    /// <summary>
    /// Selects the external follow camera and optionally requests an immediate cut.
    /// </summary>
    public void ShowFollowCamera(bool cut = false)
    {
        _cutOnNextUpdate |= cut;
        SetActiveCamera(VirtualCameras.FollowCamera);
    }

    /// <summary>
    /// Sets the fixed takeoff shot and records the offset used when the camera starts tracking the ship.
    /// </summary>
    /// <param name="fixedCameraPosition">The initial camera position in scene coordinates.</param>
    /// <param name="fixedCameraRotation">The initial camera rotation in scene coordinates.</param>
    /// <param name="flybyOffset">The offset from the ship at the flyby point.</param>
    public void StartTakeoffCameraShot(Vector3 fixedCameraPosition, Quaternion fixedCameraRotation,
        Vector3 flybyOffset = default)
    {
        StartFixedExternalShot(fixedCameraPosition, fixedCameraRotation);
        _takeoffShotStartPosition = fixedCameraPosition;
        _takeoffShotStartRotation = fixedCameraRotation;
        _takeoffFlybyOffset = flybyOffset;
    }

    /// <summary>
    /// Turns toward the ship while following its motion, then interpolates the camera pose and lens into the cockpit.
    /// </summary>
    /// <param name="shipPosition">The ship position in scene coordinates.</param>
    /// <param name="turnProgress">The normalized progress of the camera turn.</param>
    /// <param name="followProgress">The normalized progress of attaching camera movement to the ship.</param>
    /// <param name="approachProgress">The normalized progress of closing the gap to the cockpit.</param>
    public void UpdateTakeoffCameraShot(Vector3 shipPosition, float turnProgress, float followProgress,
        float approachProgress)
    {
        if (!_takeoffShotActive || _takeoffCameraAnchor == null || _cockpitVcam == null) return;

        float pan = Mathf.SmoothStep(0f, 1f, turnProgress);
        float approach = Mathf.SmoothStep(0f, 1f, approachProgress);
        Vector3 cockpitPosition = _cockpitVcam.transform.position;
        Quaternion cockpitRotation = _cockpitVcam.transform.rotation;
        // Pick up the ship's movement during the turn, then close the remaining gap in its frame.
        Vector3 trackingPosition = Vector3.Lerp(shipPosition + _takeoffFlybyOffset, cockpitPosition, approach);
        Vector3 cameraPosition = Vector3.Lerp(_takeoffShotStartPosition, trackingPosition,
            Mathf.SmoothStep(0f, 1f, followProgress));
        Vector3 lookDirection = shipPosition - cameraPosition;
        Quaternion panRotation = lookDirection.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(lookDirection.normalized, Vector3.up)
            : _takeoffShotStartRotation;
        Quaternion rotation = Quaternion.Slerp(_takeoffShotStartRotation, panRotation, pan);

        _takeoffCameraAnchor.position = cameraPosition;
        _followVirtualCamera.transform.rotation = Quaternion.Slerp(rotation, cockpitRotation,
            Mathf.SmoothStep(0f, 1f, (approach - 0.55f) / 0.45f));
        _followVirtualCamera.Lens = LensSettings.Lerp(_savedFollowLens, _cockpitVcam.Lens, approach);
    }

    /// <summary>
    /// Shifts the stored takeoff starting position when the floating origin moves.
    /// </summary>
    public void ShiftTakeoffCameraOrigin(Vector3 offset)
    {
        if (_takeoffShotActive) _takeoffShotStartPosition += offset;
    }

    /// <summary>
    /// Sets the fixed exterior shot used for landing or a crash, with an optional immediate cut.
    /// </summary>
    /// <param name="fixedCameraPosition">The fixed camera position in scene coordinates.</param>
    /// <param name="fixedCameraRotation">The fixed camera rotation in scene coordinates.</param>
    /// <param name="cut">Whether to cut to the exterior shot when Cinemachine updates.</param>
    public void StartLandingCameraShot(Vector3 fixedCameraPosition, Quaternion fixedCameraRotation, bool cut = false)
    {
        StartFixedExternalShot(fixedCameraPosition, fixedCameraRotation);
        _cutOnNextUpdate = cut;
    }

    /// <summary>
    /// Temporarily replaces the follow camera's target and tracking settings with a fixed shot anchor.
    /// </summary>
    void StartFixedExternalShot(Vector3 fixedCameraPosition, Quaternion fixedCameraRotation)
    {
        if (!CacheFollowCamera())
        {
            ShowFollowCamera();
            return;
        }

        if (_takeoffShotActive && _takeoffCameraAnchor != null)
        {
            _takeoffCameraAnchor.position = fixedCameraPosition;
            _followVirtualCamera.transform.rotation = fixedCameraRotation;
            ShowFollowCamera();
            return;
        }

        if (!_takeoffShotActive)
        {
            _savedFollowTarget = _followVirtualCamera.Target;
            _savedFollowOffset = _followComponent.FollowOffset;
            _savedTrackerSettings = _followComponent.TrackerSettings;
            _savedFollowRotation = _followVirtualCamera.transform.rotation;
            _savedFollowLens = _followVirtualCamera.Lens;
            _savedComposerEnabled = _rotationComposer != null && _rotationComposer.enabled;
        }

        GameObject anchorObject = new GameObject("Takeoff Camera Anchor");
        Transform followRoot = _followVirtualCamera.transform.parent;
        if (followRoot != null) anchorObject.transform.SetParent(followRoot, true);
        anchorObject.transform.position = fixedCameraPosition;
        _takeoffCameraAnchor = anchorObject.transform;

        _followComponent.FollowOffset = Vector3.zero;
        TrackerSettings tracker = _followComponent.TrackerSettings;
        tracker.PositionDamping = Vector3.zero;
        _followComponent.TrackerSettings = tracker;
        if (_rotationComposer != null) _rotationComposer.enabled = false;
        _followVirtualCamera.transform.rotation = fixedCameraRotation;
        _followVirtualCamera.Target = new CameraTarget
        {
            TrackingTarget = _takeoffCameraAnchor,
            CustomLookAtTarget = true
        };
        _takeoffShotActive = true;
        ShowFollowCamera();
    }

    /// <summary>
    /// Restores the follow camera's target, tracking settings, rotation and lens, then removes the temporary anchor.
    /// </summary>
    public void EndFixedExternalShot()
    {
        if (!_takeoffShotActive) return;

        if (CacheFollowCamera())
        {
            _followVirtualCamera.Target = _savedFollowTarget;
            _followComponent.FollowOffset = _savedFollowOffset;
            _followComponent.TrackerSettings = _savedTrackerSettings;
            _followVirtualCamera.transform.rotation = _savedFollowRotation;
            _followVirtualCamera.Lens = _savedFollowLens;
            if (_rotationComposer != null) _rotationComposer.enabled = _savedComposerEnabled;
        }
        if (_takeoffCameraAnchor != null)
        {
            if (Application.isPlaying) Destroy(_takeoffCameraAnchor.gameObject);
            else DestroyImmediate(_takeoffCameraAnchor.gameObject);
        }
        _takeoffCameraAnchor = null;
        _takeoffShotActive = false;
    }

    /// <summary>
    /// Finds and caches the exterior virtual camera and its follow and rotation components.
    /// </summary>
    bool CacheFollowCamera()
    {
        if (_followVirtualCamera != null && _followComponent != null) return true;
        if (_virtualCameras == null) return false;

        if (_virtualCameras.Count < 2 || _virtualCameras[1] == null) return false;
        _followVirtualCamera = _virtualCameras[1].GetComponentInChildren<CinemachineCamera>(true);
        if (_followVirtualCamera == null) return false;
        _followComponent = _followVirtualCamera.GetComponent<CinemachineFollow>();
        _rotationComposer = _followVirtualCamera.GetComponent<CinemachineRotationComposer>();
        return _followComponent != null;
    }

    /// <summary>
    /// Restores the normal follow configuration when the camera manager is disabled.
    /// </summary>
    void OnDisable()
    {
        EndFixedExternalShot();
    }

    // Update is called once per frame
    /// <summary>
    /// Activates the requested virtual camera and deactivates the others.
    /// </summary>
    void SetActiveCamera(VirtualCameras activeCamera)
    {
        if (activeCamera == VirtualCameras.NoCamera)
        {
            return;
        }

        _activeCameraIndex = (int)activeCamera;
        if (_virtualCameras == null) return;
        for (int i = 0; i < _virtualCameras.Count; i++)
        {
            GameObject camera = _virtualCameras[i];
            if (camera == null) continue;
            camera.SetActive(i == (int)activeCamera);
        }
    }
}
