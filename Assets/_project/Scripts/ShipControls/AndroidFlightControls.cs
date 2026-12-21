using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public sealed class AndroidFlightControls : MonoBehaviour, IMovementControls
{
    const float GestureDeadZone = 0.0075f;
    const float FullThrottleDrag = 0.085f;
    const float FullSteeringDrag = 0.15f;
    const float TiltDeadZone = 5f;
    const float FullTilt = 28f;
    const float CalibrationSeconds = 0.4f;
    const float SensorTimeout = 2f;
    public const float TurnDegreesPerSecond = 110f;

    public enum ControlMode { Touch, Gyroscope }
    const string ControlPreference = "Astropath.FlightControl";

    Sensor _tiltSensor;
    Vector3 _filteredGravity, _neutralGravity;
    ScreenOrientation _orientation;
    float _calibrationTime, _invalidSensorTime;
    bool _calibrated, _hasGravity, _sensorFallback;

    TouchControl _flightTouch;
    int _flightTouchId;
    Vector2 _dragStart;

    public float ThrustAmount { get; private set; }
    public float YawAmount { get; private set; }
    public float PitchAmount => 0f;
    public float RollAmount => 0f;

    public static ControlMode SelectedMode =>
        (ControlMode)Mathf.Clamp(PlayerPrefs.GetInt(ControlPreference, (int)ControlMode.Touch), 0, 1);

    /// <summary>
    /// Remembers the control mode selected in the flight manual.
    /// </summary>
    public static void SetMode(ControlMode mode)
    {
        PlayerPrefs.SetInt(ControlPreference, (int)mode);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Samples both components of a flight touch so steering and throttle can be controlled simultaneously.
    /// </summary>
    /// <param name="canFly">Whether flight input is currently permitted.</param>
    public void Sample(bool canFly)
    {
        ThrustAmount = 0f;
        YawAmount = 0f;

        if (!canFly)
        {
            _flightTouch = null;
            ResetTilt();
            return;
        }

        if (SelectedMode == ControlMode.Gyroscope && !_sensorFallback)
        {
            if (SampleTilt()) return;
        }
        else if (SelectedMode == ControlMode.Touch)
        {
            ResetTilt();
        }

        SampleTouch();
    }

    /// <summary>
    /// Reads one finger and independently converts horizontal drag into yaw and vertical drag into throttle.
    /// </summary>
    void SampleTouch()
    {
        Touchscreen screen = Touchscreen.current;
        if (screen == null)
        {
            _flightTouch = null;
            return;
        }

        int activeTouches = 0;
        bool radarTouch = false;
        foreach (TouchControl touch in screen.touches)
        {
            if (!touch.press.isPressed) continue;
            activeTouches++;
            radarTouch |= CockpitHud.IsRadarPointer(touch.startPosition.ReadValue());
        }
        if (activeTouches >= 2 && radarTouch)
        {
            _flightTouch = null;
            return;
        }
        if (_flightTouch != null &&
            (!_flightTouch.press.isPressed || _flightTouch.touchId.ReadValue() != _flightTouchId))
            _flightTouch = null;

        if (_flightTouch == null)
        {
            foreach (TouchControl touch in screen.touches)
            {
                if (!touch.press.wasPressedThisFrame || !touch.press.isPressed) continue;
                if (CockpitHud.IsRadarPointer(touch.startPosition.ReadValue())) continue;

                _flightTouch = touch;
                _flightTouchId = touch.touchId.ReadValue();
                _dragStart = touch.startPosition.ReadValue();
                break;
            }
        }

        if (_flightTouch == null) return;

        Vector2 drag = _flightTouch.position.ReadValue() - _dragStart;
        float deadZonePixels = Screen.height * GestureDeadZone;
        YawAmount = Mathf.Sign(drag.x) * Mathf.InverseLerp(deadZonePixels, Screen.width * FullSteeringDrag, Mathf.Abs(drag.x));
        ThrustAmount = Mathf.Sign(drag.y) * Mathf.InverseLerp(deadZonePixels, Screen.height * FullThrottleDrag, Mathf.Abs(drag.y));
    }

    /// <summary>
    /// Samples gravity-based orientation, calibrates a neutral pose, and maps signed tilts to steering and throttle.
    /// </summary>
    /// <returns>True when the sensor mode is active, including while calibration is in progress.</returns>
    bool SampleTilt()
    {
        // Prefer the device's fused gravity sensor. A rotation vector also provides
        // gravity without integrating angular velocity or relying on magnetic heading.
        Sensor sensor = GravitySensor.current;
        if (sensor == null) sensor = AttitudeSensor.current;
        if (sensor == null) sensor = Accelerometer.current;
        if (sensor == null)
        {
            _sensorFallback = true;
            return false;
        }

        if (_tiltSensor != sensor || _orientation != Screen.orientation)
        {
            ResetTilt();
            _tiltSensor = sensor;
            _orientation = Screen.orientation;
        }
        if (!sensor.enabled) InputSystem.EnableDevice(sensor);

        Vector3 gravity;
        if (sensor is GravitySensor gravitySensor)
            gravity = gravitySensor.gravity.ReadValue();
        else if (sensor is AttitudeSensor attitudeSensor)
        {
            Quaternion attitude = attitudeSensor.attitude.ReadValue();
            gravity = Quaternion.Dot(attitude, attitude) > 0.5f
                ? Quaternion.Inverse(attitude) * Vector3.back : Vector3.zero;
        }
        else
            gravity = ((Accelerometer)sensor).acceleration.ReadValue();

        float magnitude = gravity.magnitude;
        if (float.IsNaN(magnitude) || float.IsInfinity(magnitude) || magnitude < 0.4f || magnitude > 1.8f)
        {
            _invalidSensorTime += Time.unscaledDeltaTime;
            if (_invalidSensorTime < SensorTimeout) return true;
            ResetTilt();
            _sensorFallback = true;
            return false;
        }
        _invalidSensorTime = 0f;
        gravity /= magnitude;

        if (!InputSystem.settings.compensateForScreenOrientation)
        {
            float angle = _orientation == ScreenOrientation.LandscapeLeft ? 90f :
                _orientation == ScreenOrientation.LandscapeRight ? -90f :
                _orientation == ScreenOrientation.PortraitUpsideDown ? 180f : 0f;
            gravity = Quaternion.AngleAxis(angle, Vector3.forward) * gravity;
        }

        float blend = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
        _filteredGravity = _hasGravity ? Vector3.Lerp(_filteredGravity, gravity, blend).normalized : gravity;
        _hasGravity = true;

        if (!_calibrated)
        {
            _calibrationTime += Time.unscaledDeltaTime;
            _neutralGravity = _filteredGravity;
            _calibrated = _calibrationTime >= CalibrationSeconds;
            return true;
        }

        // Reject extreme poses instead of letting an overturned phone jump across an angle wrap.
        if (Vector3.Dot(_neutralGravity, _filteredGravity) < 0.35f)
            return true;

        float sideways = Mathf.Asin(Mathf.Clamp(_filteredGravity.x, -1f, 1f)) * Mathf.Rad2Deg -
            Mathf.Asin(Mathf.Clamp(_neutralGravity.x, -1f, 1f)) * Mathf.Rad2Deg;
        float neutralPitch = Mathf.Atan2(-_neutralGravity.z, -_neutralGravity.y) * Mathf.Rad2Deg;
        float currentPitch = Mathf.Atan2(-_filteredGravity.z, -_filteredGravity.y) * Mathf.Rad2Deg;
        float forward = Mathf.DeltaAngle(neutralPitch, currentPitch);

        YawAmount = TiltAmount(sideways);
        ThrustAmount = TiltAmount(forward);
        return true;
    }

    /// <summary>
    /// Converts a relative tilt to a bounded input with a neutral dead zone.
    /// </summary>
    static float TiltAmount(float degrees)
    {
        return Mathf.Sign(degrees) * Mathf.InverseLerp(TiltDeadZone, FullTilt, Mathf.Abs(degrees));
    }

    /// <summary>
    /// Clears the neutral reference so the next flight or orientation change recalibrates the device.
    /// </summary>
    void ResetTilt()
    {
        _tiltSensor = null;
        _calibrationTime = _invalidSensorTime = 0f;
        _calibrated = _hasGravity = _sensorFallback = false;
    }

    /// <summary>
    /// Clears the active drag when the app loses focus so flight resumes with a fresh touch.
    /// </summary>
    /// <param name="hasFocus">Whether the app currently has focus.</param>
    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) Sample(false);
    }
}
