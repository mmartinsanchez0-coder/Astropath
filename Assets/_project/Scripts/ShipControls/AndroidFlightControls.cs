using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Gyroscope = UnityEngine.InputSystem.Gyroscope;

public sealed class AndroidFlightControls : MonoBehaviour, IMovementControls
{
    const float FullTiltDegrees = 28f;
    const float TiltDeadZone = 3f;
    const float TouchSteeringFraction = 0.15f;
    const float ThrottleTouchPadding = 0.055f;
    const float ThrottleDeadZone = 0.0075f;
    const float FullThrottleDrag = 0.085f;
    const float CockpitTouchHeight = 0.36f;
    public const float TurnDegreesPerSecond = 110f;

    readonly List<Renderer> _throttleRenderers = new List<Renderer>();
    Camera _cockpitCamera;
    TouchControl _throttleTouch;
    int _throttleTouchId;
    Vector2 _throttleStart;
    AttitudeSensor _attitude;
    Gyroscope _gyroscope;
    Quaternion _neutral;
    ScreenOrientation _orientation;
    bool _hasNeutral, _wasFlying;
    float _yaw;

    public float ThrustAmount { get; private set; }
    public float YawAmount => _yaw;
    public float PitchAmount => 0f;
    public float RollAmount => 0f;

    /// <summary>
    /// Finds the cockpit throttle handles and caches their renderers for touch hit testing.
    /// </summary>
    void Awake()
    {
        AnimateCockpitControls cockpit = GetComponentInChildren<AnimateCockpitControls>(true);
        if (cockpit == null || cockpit.Throttles == null) return;

        foreach (Transform throttle in cockpit.Throttles)
            if (throttle != null) _throttleRenderers.AddRange(throttle.GetComponentsInChildren<Renderer>());
    }

    /// <summary>
    /// Samples throttle and steering, enables available sensors, and recalibrates after flight starts or screen orientation changes.
    /// </summary>
    /// <param name="canFly">Whether flight input is currently permitted.</param>
    public void Sample(bool canFly)
    {
        ThrustAmount = 0f;
        if (!canFly)
        {
            _wasFlying = false;
            _throttleTouch = null;
            _yaw = 0f;
            return;
        }

        if (_attitude != AttitudeSensor.current || _gyroscope != Gyroscope.current)
        {
            _attitude = AttitudeSensor.current;
            _gyroscope = Gyroscope.current;
            if (_attitude != null) InputSystem.EnableDevice(_attitude);
            if (_gyroscope != null) InputSystem.EnableDevice(_gyroscope);
            _hasNeutral = false;
        }

        bool recenter = !_wasFlying || _orientation != Screen.orientation;
        _wasFlying = true;
        _orientation = Screen.orientation;
        if (recenter)
        {
            _hasNeutral = false;
            _throttleTouch = null;
        }

        float dragYaw = SampleTouches();
        float yaw = ReadYaw(dragYaw);
        _yaw = recenter ? 0f : Mathf.Lerp(_yaw, yaw, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
    }

    /// <summary>
    /// Captures a finger that touches a throttle handle, converts its vertical drag to thrust, and reads touch steering when sensors are unavailable.
    /// </summary>
    float SampleTouches()
    {
        Touchscreen screen = Touchscreen.current;
        if (screen == null)
        {
            _throttleTouch = null;
            return 0f;
        }

        if (_throttleTouch != null &&
            (!_throttleTouch.press.isPressed || _throttleTouch.touchId.ReadValue() != _throttleTouchId))
            _throttleTouch = null;

        if (_throttleTouch == null && SolarSystemManager.Instance?.ShowFlightHud == true)
        {
            foreach (TouchControl touch in screen.touches)
            {
                if (!touch.press.wasPressedThisFrame || !touch.press.isPressed) continue;
                Vector2 start = touch.startPosition.ReadValue();
                if (!TouchesThrottle(start)) continue;

                _throttleTouch = touch;
                _throttleTouchId = touch.touchId.ReadValue();
                _throttleStart = start;
                break;
            }
        }

        if (_throttleTouch != null)
        {
            float drag = (_throttleTouch.position.ReadValue().y - _throttleStart.y) / Screen.height;
            ThrustAmount = Mathf.Sign(drag) * Mathf.InverseLerp(ThrottleDeadZone, FullThrottleDrag, Mathf.Abs(drag));
        }

        if (_attitude != null || _gyroscope != null) return 0f;

        foreach (TouchControl touch in screen.touches)
        {
            if (touch == _throttleTouch || !touch.press.isPressed) continue;
            float delta = touch.position.ReadValue().x - touch.startPosition.ReadValue().x;
            return Mathf.Clamp(delta / (Screen.width * TouchSteeringFraction), -1f, 1f);
        }
        return 0f;
    }

    /// <summary>
    /// Accepts touches on the lower cockpit console or padded screen bounds around a visible throttle handle.
    /// </summary>
    bool TouchesThrottle(Vector2 point)
    {
        // The console remains usable when a widescreen phone crops the modeled handles.
        if (point.y <= Screen.height * CockpitTouchHeight) return true;

        if (_cockpitCamera == null) _cockpitCamera = Camera.main;
        if (_cockpitCamera == null) return false;

        Vector2 padding = Vector2.one * (Screen.height * ThrottleTouchPadding);
        foreach (Renderer handle in _throttleRenderers)
        {
            if (handle == null || !handle.enabled || !handle.gameObject.activeInHierarchy) continue;

            Bounds bounds = handle.localBounds;
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int corner = 0; corner < 8; corner++)
            {
                var localPoint = new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                Vector3 projected = _cockpitCamera.WorldToScreenPoint(handle.transform.TransformPoint(localPoint));
                if (projected.z < _cockpitCamera.nearClipPlane) continue;
                min = Vector2.Min(min, projected);
                max = Vector2.Max(max, projected);
            }

            if (!float.IsPositiveInfinity(min.x) && Rect.MinMaxRect(
                min.x - padding.x, min.y - padding.y, max.x + padding.x, max.y + padding.y).Contains(point))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Clears flight input and resets calibration state when the app loses focus.
    /// </summary>
    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) Sample(false);
    }

    /// <summary>
    /// Maps relative device tilt or gyroscope rotation to a signed steering value, with touch input as a fallback.
    /// </summary>
    /// <param name="dragYaw">The touch steering value to use if no sensor is available.</param>
    /// <returns>A signed steering amount from minus one to one.</returns>
    float ReadYaw(float dragYaw)
    {
        if (_attitude != null)
        {
            Quaternion attitude = _attitude.attitude.ReadValue();
            if (Quaternion.Dot(attitude, attitude) < 0.5f) return 0f;
            if (!_hasNeutral)
            {
                _neutral = attitude;
                _hasNeutral = true;
            }

            Vector3 deviceUp = (Quaternion.Inverse(_neutral) * attitude) * Vector3.up;
            float tilt = Mathf.Atan2(deviceUp.x, deviceUp.y) * Mathf.Rad2Deg;
            float amount = Mathf.InverseLerp(TiltDeadZone, FullTiltDegrees, Mathf.Abs(tilt));
            return Mathf.Sign(tilt) * amount;
        }

        if (_gyroscope != null)
            return Mathf.Clamp(_gyroscope.angularVelocity.ReadValue().z, -1f, 1f);

        return dragYaw;
    }
}
