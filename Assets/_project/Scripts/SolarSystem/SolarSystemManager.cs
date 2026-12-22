using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Calcula la posición real de planetas y lunas, muestra cada prefab solo cuando la nave
/// se acerca, y desplaza el "origen flotante" para que la nave nunca se aleje del (0,0,0)
/// (así Unity no pierde precisión con distancias enormes).
/// </summary>
// Después de ShipController (-20) y antes de LateUpdate/Cinemachine: la nave ya se ha movido este frame.
[DefaultExecutionOrder(20)]
public class SolarSystemManager : MonoBehaviour
{
    public static SolarSystemManager Instance { get; private set; }

    [Header("Nave")]
    [SerializeField] Transform _ship;
    [SerializeField] Rigidbody _shipBody;
    [Tooltip("Objetos que deben moverse junto con la nave al recentrar (p. ej. Camera Setup)")]
    [SerializeField] Transform[] _shiftWithShip;
    [Tooltip("Altura inicial sobre la superficie de la Tierra, en unidades")]
    [SerializeField] float _spawnAltitude = 60f;
    [Tooltip("Latitud del punto de salida; por defecto, Madrid")]
    [SerializeField, Range(-90f, 90f)] float _spawnLatitudeDegrees = 40.4168f;
    [Tooltip("Longitud del punto de salida; por defecto, Madrid")]
    [SerializeField, Range(-180f, 180f)] float _spawnLongitudeDegrees = -3.7038f;

    [Header("Prefabs (el nombre del prefab = nombre del cuerpo: Sun, Mercury, ..., Triton)")]
    [SerializeField] List<GameObject> _prefabs = new List<GameObject>();

    [Header("Anillo de Saturno")]
    [SerializeField] AsteroidField _saturnRingPrefab;
    [SerializeField, Min(1f)] float _saturnRingSpeed = 330f;
    const float AsteroidSlowMargin = 650f;
    const float ShipAsteroidCollisionRadius = 4f;
    const float SaturnRingVisibleDistance = 600000f;
    const float BeltVisibleDistance = 8500f;
    const float BeltSpeed = 650f;
    readonly List<AsteroidZone> _asteroidZones = new List<AsteroidZone>();
    int _remainingRequiredAsteroidZones;

    class AsteroidZone
    {
        public AsteroidField field;
        public Body center;
        public float speed;
        public bool isBelt;
        public int entrySide;
        public int requiredExitSide;
    }

    [Header("Tiempo")]
    [Tooltip("Vacío = fecha de hoy. Formato: 2026-10-29 12:00")]
    [SerializeField] string _startDateUtc = "";
    [Tooltip("0 = planetas quietos en su posición real de hoy. 1 = tiempo real")]
    [SerializeField] float _planetTimeScale = 0f;
    [Tooltip("Segundos simulados por segundo real para las lunas (60 = 1 s es 1 minuto)")]
    [SerializeField] float _moonTimeScale = 60f;

    [Header("Visibilidad")]
    [Tooltip("Un cuerpo aparece cuando la nave está a menos de (diámetro x este valor)")]
    [SerializeField] float _showFactor = 400f;
    [SerializeField] float _maxVisibleDistance = 5600000f;
    const double SunRenderDistance = 5200000.0;
    const float SunDisplayScale = 1.5f;
    const double SunMinimumAngularDiameter = 1.5 * Math.PI / 180.0;
    const double SunDangerRadiusFactor = 1.04;
    const float SunMinimumApproachSpeed = 20000f;
    [Tooltip("Aumento visual de las lunas para distinguirlas mejor desde la nave")]
    [SerializeField, Min(1f)] float _moonDisplayScale = 4f;
    [Tooltip("Minimum visible diameter for small moons, in Unity units.")]
    [SerializeField, Min(1f)] float _minimumMoonDiameter = 220f;
    [Tooltip("Alcance del radar en unidades astronómicas (10 UA ≈ un tercio del sistema solar)")]
    [SerializeField, Min(0.1f)] float _radarRangeAu = 10f;
    [Tooltip("Maximum distance displayed in the local cockpit radar, in astronomical units.")]
    [SerializeField, Min(0.001f)] float _radarLocalRangeAu = 0.15f;
    [Tooltip("Distancia al origen a partir de la cual se recentra el mundo")]
    [SerializeField] float _shiftThreshold = 100000f;
    [Tooltip("Distancia ANTES del radio de parada (2,08 x radio) a la que empieza el efecto de aterrizaje")]
    [SerializeField, Min(0f)] float _landingApproachDistance = 5000f;
    [Tooltip("Radar: distancia (UA) hasta la que la escala es casi lineal; más allá se comprime de forma logarítmica")]
    [SerializeField, Min(0.001f)] float _radarNearAu = 0.05f;
    // Con coordenadas de ~100000 unidades un float solo tiene precisión de ~0,008 unidades,
    // lo que hace vibrar la cabina y la nave. Se recentra mucho antes aunque el Inspector
    // tenga un valor mayor.
    const float MaxFloatingOriginRadius = 3000f;
    [Header("Misión")]
    [Tooltip("Número de pistas que se muestran al empezar la misión")]
    [SerializeField, Range(1, 5)] int _hintsShown = 3;
    [Tooltip("0 = cualquier destino. Si no, solo cuerpos a menos de estas UA de la Tierra (Eris está a ~96 UA)")]
    [SerializeField, Min(0f)] float _maxTargetDistanceAu = 0f;
    [Tooltip("La nave solo se mueve en el plano del sistema solar: se ignoran inclinaciones orbitales para que todos los cuerpos sean alcanzables")]
    [SerializeField] bool _flattenSystem = true;
    MissionPanel _missionPanel;
    IntroSequence _intro;
    bool _introPlayed;
    [SerializeField] AudioClip _introMusic;
    AudioSource _musicSource;
    const string MusicPreference = "Astropath.MusicEnabled";
    public static bool MusicEnabled => PlayerPrefs.GetInt(MusicPreference, 1) != 0;
    int _missionLevel = 1;
    const int NewMissionsBetweenRepeats = 4;
    const string NewMissionCountPreference = "Astropath.NewMissionsSinceRepeat";
    const string LastMissionTargetPreference = "Astropath.LastMissionTarget";
    [Tooltip("Activa la sincronización vertical (evita el tirón por frames irregulares con la nave a gran velocidad)")]
    [SerializeField] bool _forceVSync = true;
    [Header("Cinemática de despegue")]
    [Tooltip("Fracción de la altura de la pantalla que ocupa la Tierra en el plano general del despegue")]
    [SerializeField, Range(0.3f, 0.95f)] float _takeoffShotPlanetFill = 0.66f;
    string[] _missionHints;
    string _missionKind;
    [Header("Despegue y aterrizaje automáticos")]
    [SerializeField, Min(0.1f)] float _takeoffDuration = 8f;
    [SerializeField, Min(0.1f)] float _landingMinimumDuration = 4f;
    [SerializeField, Min(0.1f)] float _landingMaximumDuration = 12f;
    [Tooltip("Altura de captura atmosférica como múltiplo del radio visible del cuerpo")]
    [SerializeField, Min(0f)] float _atmosphereHeightFactor = 0.25f;
    [Tooltip("Distancia extra que la nave debe ganar tras despegar antes de permitir un aterrizaje")]
    [SerializeField, Min(0f)] float _departureClearanceDistance = 6000f;

    class Body
    {
        public string id;
        public double diameterUnits;
        public GameObject prefab;
        public GameObject instance;
        public Mesh surfaceMesh;
        public Renderer[] surfaceRenderers;
        public Transform solarGlow;
        public SolarSystemData.Planet planet;
        public SolarSystemData.Moon moon;
        public bool invalidPositionLogged;
        public double x, y, z;      // posición absoluta en el universo (doble precisión)
    }

    static readonly int SolarDirectionId = Shader.PropertyToID("_SolarDirection");
    MaterialPropertyBlock _solarLightingProperties;
    readonly List<Body> _bodies = new List<Body>();
    readonly Dictionary<string, Body> _byId = new Dictionary<string, Body>();
    double _startDays;
    double _ox, _oy, _oz;           // posición del universo que corresponde al (0,0,0) de la escena
    Texture2D _mapDotTexture;
    Texture2D _radarBackgroundTexture;
    GUIStyle _mapLabelStyle;
    GUIStyle _mapHeaderStyle;
    GUIStyle _missionTitleStyle;
    GUIStyle _missionBodyStyle;
    GUIStyle _missionButtonStyle;
    string _flightMessage;
    float _flightMessageUntil;
    GameObject _flightStatusPanel;
    Text _flightStatusText;
    enum FlightSequence { MissionBriefing, FreeFlight, Takeoff, Landing, MissionComplete }
    FlightSequence _flightSequence;
    ShipController _shipController;
    Renderer[] _shipRenderers;
    bool[] _shipRendererStates;
    bool _shipDestroyed;
    CameraManager _cameraManager;
    Body _sequencePlanet;
    string _lastLandedBodyId;
    string _missionTargetId;
    string _missionHint;
    string _missionResultHeading;
    string _missionResultMessage;
    bool _missionSucceeded;
    bool _restartMissionRequested;
    double _asteroidResultAt;
    bool _asteroidCrashInBelt;
    bool _restoreKinematic;
    double _sequenceStartTime;
    int _sequenceStartFrame;
    double _sequenceDuration;
    double _sequenceStartX, _sequenceStartY, _sequenceStartZ;
    double _sequenceTargetX, _sequenceTargetY, _sequenceTargetZ;
    Quaternion _sequenceStartRotation, _sequenceTargetRotation;
    const float TakeoffTurnLead = 0.045f;
    const float TakeoffTurnTail = 0.11f;
    const float TakeoffFlybySpeed = 75f;
    float _takeoffPassTime;
    float _takeoffPassDistance;
    float _takeoffFlybySlope;
    Vector3 _launchDirection;
    Quaternion _earthSurfaceRotation = Quaternion.identity;
    double _previousShipWorldX, _previousShipWorldY, _previousShipWorldZ;
    bool _hasPreviousShipWorldPosition;

    public bool ShowFlightHud => _flightSequence == FlightSequence.FreeFlight &&
                                 (_cameraManager == null || !_cameraManager.IsFollowCameraActive);
    public bool CanAbandonMobileMission => _flightSequence == FlightSequence.Takeoff ||
        _flightSequence == FlightSequence.FreeFlight || _flightSequence == FlightSequence.Landing;

    /// <summary>
    /// Requests a return to the level selection screen if a mission is in progress.
    /// </summary>
    public void AbandonMobileMission()
    {
        if (!CanAbandonMobileMission) return;
        MissionScoreHistory.FinishMission(MissionScoreHistory.Outcome.Abandoned, null, 0);
        StartAnotherMission();
    }

    /// <summary>Posición del Sol en coordenadas de la escena (para orientar la luz).</summary>
    public Vector3 SunScenePosition { get { return new Vector3((float)(-_ox), (float)(-_oy), (float)(-_oz)); } }

    /// <summary>
    /// Initializes the UI and cameras, resolves the player ship, registers celestial bodies and creates asteroid zones.
    /// </summary>
    void Awake()
    {
        Instance = this;
        if (Application.platform == RuntimePlatform.Android) gameObject.AddComponent<MobileExitMenu>();
        CreateFlightStatusOverlay();
        _missionPanel = MissionPanel.Create(transform);
        _intro = IntroSequence.Create(transform);
        if (_forceVSync)
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
        }
        if (FindAnyObjectByType<CockpitHud>() == null) gameObject.AddComponent<CockpitHud>();

        _shipController = _ship != null ? _ship.GetComponent<ShipController>() : null;
        if (_shipController == null)
        {
            _shipController = FindAnyObjectByType<ShipController>() ??
                FindAnyObjectByType<ShipController>(FindObjectsInactive.Include);
        }
        if (_shipController != null)
        {
            _ship = _shipController.transform;
            if (!_ship.gameObject.activeSelf) _ship.gameObject.SetActive(true);
            _shipRenderers = _ship.GetComponentsInChildren<Renderer>(true);
            _shipRendererStates = new bool[_shipRenderers.Length];
            if (_shipBody == null) _shipBody = _ship.GetComponent<Rigidbody>();
        }
        GameObject cameraManagerObject = GameObject.Find("CameraManager");
        _cameraManager = cameraManagerObject != null
            ? cameraManagerObject.GetComponent<CameraManager>()
            : null;
        if (_cameraManager == null || !_cameraManager.HasConfiguredCameras)
        {
            CameraManager[] cameraManagers = FindObjectsByType<CameraManager>();
            foreach (CameraManager candidate in cameraManagers)
            {
                if (candidate == null || !candidate.HasConfiguredCameras) continue;
                _cameraManager = candidate;
                break;
            }
        }
        if (_shiftWithShip == null || _shiftWithShip.Length == 0)
        {
            GameObject cameraSetup = GameObject.Find("Camera Setup");
            if (cameraSetup != null) _shiftWithShip = new[] { cameraSetup.transform };
        }
        var prefabByName = new Dictionary<string, GameObject>();
        foreach (GameObject p in _prefabs)
        {
            if (p == null) continue;
            prefabByName[p.name] = p;
        }

        AddBody("Sun", SolarSystemData.SunDiameterKm, prefabByName, null, null);
        foreach (var p in SolarSystemData.Planets) AddBody(p.Id, p.DiameterKm, prefabByName, p, null);
        foreach (var m in SolarSystemData.Moons) AddBody(m.Id, m.DiameterKm, prefabByName, null, m);

        if (_saturnRingPrefab != null)
        {
            Body saturn = _byId["Saturn"];
            float diameter = (float)saturn.diameterUnits * DisplayScale(saturn);
            float radius = Mathf.Max(diameter * 1.35f,
                diameter * 1.04f + _landingApproachDistance + 1800f);
            AddAsteroidZone(saturn, radius, _saturnRingSpeed, false);
            Body sun = _byId["Sun"];
            AddAsteroidZone(sun, 2.20f * (float)SolarSystemData.AuToUnits, BeltSpeed, true);
            AddAsteroidZone(sun, 2.65f * (float)SolarSystemData.AuToUnits, BeltSpeed, true);
            AddAsteroidZone(sun, 3.10f * (float)SolarSystemData.AuToUnits, BeltSpeed, true);
        }

        _startDays = ParseStartDays();
    }

    /// <summary>
    /// Instantiates an asteroid field and configures it as a streamed belt band or Saturn's ring.
    /// </summary>
    void AddAsteroidZone(Body center, float radius, float speed, bool isBelt)
    {
        AsteroidField field = Instantiate(_saturnRingPrefab, transform);
        field.name = isBelt ? "Cinturón de asteroides" : "Anillo de Saturno";
        if (isBelt) field.ConfigureBeltBand(radius);
        else field.ConfigureSaturnRing(radius);
        field.gameObject.SetActive(false);
        _asteroidZones.Add(new AsteroidZone { field = field, center = center, speed = speed, isBelt = isBelt });
    }

    /// <summary>
    /// Registers a celestial body and associates it with the prefab of the same name when available.
    /// </summary>
    void AddBody(string id, double diameterKm, Dictionary<string, GameObject> prefabs,
                 SolarSystemData.Planet planet, SolarSystemData.Moon moon)
    {
        var b = new Body
        {
            id = id,
            diameterUnits = diameterKm * SolarSystemData.KmToUnits,
            planet = planet,
            moon = moon
        };
        if (!prefabs.TryGetValue(id, out b.prefab))
            Debug.LogWarning("SolarSystemManager: falta el prefab '" + id + "' en la lista (el nombre debe coincidir exactamente).");
        _bodies.Add(b);
        _byId[id] = b;
    }

    /// <summary>
    /// Verifies that the player ship is active, places it at Earth and opens the mission briefing.
    /// </summary>
    void Start()
    {
        if (_shipController == null || !_ship.gameObject.activeInHierarchy)
        {
            Debug.LogError("SolarSystemManager: no se encontró una nave con ShipController en la escena.");
            enabled = false;
            return;
        }
        PlaceShipAtEarth();
        PlayMusic(_introMusic, 0.40f, loop: true);
        BeginMissionBriefing();
    }

    /// <summary>
    /// Plays a soundtrack cue at a fixed volume independent of the listener's position.
    /// </summary>
    /// <param name="clip">The soundtrack cue to play.</param>
    /// <param name="volume">The playback volume on a scale from zero to one.</param>
    /// <param name="loop">Whether to repeat the cue when it ends.</param>
    void PlayMusic(AudioClip clip, float volume, bool loop)
    {
        if (clip == null) return;
        if (_musicSource == null)
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
        }
        if (_musicSource.clip == clip && _musicSource.isPlaying) return;

        _musicSource.clip = clip;
        _musicSource.volume = volume;
        _musicSource.loop = loop;
        _musicSource.mute = !MusicEnabled;
        _musicSource.Play();
    }

    /// <summary>
    /// Saves the player's music preference and immediately applies it to the soundtrack without affecting sound effects.
    /// </summary>
    public static void SetMusicEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(MusicPreference, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (Instance != null && Instance._musicSource != null)
            Instance._musicSource.mute = !enabled;
    }

    /// <summary>
    /// Processes restart and crash-result requests, advances the solar system in free flight and checks for arrivals.
    /// </summary>
    void Update()
    {
        if (MobileExitMenu.BlocksInput)
        {
            if (_asteroidResultAt > 0.0) _asteroidResultAt += Time.unscaledDeltaTime;
            return;
        }

        if (_restartMissionRequested)
        {
            _restartMissionRequested = false;
            RestartMissionNow();
            return;
        }

        if (_asteroidResultAt > 0.0 && Time.unscaledTimeAsDouble >= _asteroidResultAt)
        {
            _asteroidResultAt = 0.0;
            _missionPanel?.ShowResult(false, _missionResultHeading, _missionResultMessage,
                _asteroidCrashInBelt ? Localization.Text("DATO CURIOSO · CINTURÓN DE ASTEROIDES", "FUN FACT · ASTEROID BELT", "DADA CURIOSA · CINTURÓ D'ASTEROIDES") :
                    Localization.Text("DATO CURIOSO · SATURNO", "FUN FACT · SATURN", "DADA CURIOSA · SATURN"),
                _asteroidCrashInBelt ? Localization.Text("Ceres es el objeto más grande del cinturón principal.",
                    "Ceres is the largest object in the main asteroid belt.", "Ceres és l'objecte més gran del cinturó principal.") :
                    MissionContent.RandomFact("Saturn"), StartAnotherMission, ExitGame, MissionScoreHistory.LastRecord);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (_flightStatusPanel != null && !string.IsNullOrEmpty(_flightMessage) && Time.time > _flightMessageUntil)
        {
            _flightStatusPanel.SetActive(false);
            _flightMessage = null;
        }

        // Vuelo libre: la nave ya se movió en ShipController.Update (mismo frame). Se recentra el
        // mundo y se comprueban llegadas AQUÍ, antes de LateUpdate, para que cámara, radar y
        // planetas vean siempre el mismo origen.
        if (_flightSequence == FlightSequence.FreeFlight)
        {
            ShiftOriginIfNeeded();
            double t = Time.timeAsDouble;
            ComputeUniverse(_startDays + t * _planetTimeScale / 86400.0,
                            _startDays + t * _moonTimeScale / 86400.0);
            TryBeginBodyLanding();
        }
    }

    /// <summary>
    /// Calculates the lowest approach speed limit imposed by the nearby asteroid zones.
    /// </summary>
    /// <param name="shipPosition">The ship's position in scene coordinates.</param>
    /// <param name="deltaTime">The current frame duration in seconds.</param>
    /// <returns>The speed limit in Unity units per second, or positive infinity outside free flight or when no asteroid zones are configured.</returns>
    public float GetAsteroidSpeedLimit(Vector3 shipPosition, float deltaTime)
    {
        if (_flightSequence != FlightSequence.FreeFlight)
            return float.PositiveInfinity;

        float approachRate = Mathf.Min(6f, 0.8f / Mathf.Max(deltaTime, 0.001f));
        float limit = float.PositiveInfinity;
        foreach (AsteroidZone zone in _asteroidZones)
        {
            double distance = DistanceFromAsteroids(zone, shipPosition);
            limit = Mathf.Min(limit, zone.speed + (float)Math.Max(0.0, distance - AsteroidSlowMargin) * approachRate);
        }
        return limit;
    }

    /// <summary>
    /// Gradually limits the ship's speed near the solar surface so the pilot has time to change course.
    /// </summary>
    public float GetSunSpeedLimit(Vector3 shipPosition)
    {
        if (_flightSequence != FlightSequence.FreeFlight || !_byId.TryGetValue("Sun", out Body sun))
            return float.PositiveInfinity;

        double dx = _ox + shipPosition.x - sun.x;
        double dy = _oy + shipPosition.y - sun.y;
        double dz = _oz + shipPosition.z - sun.z;
        double distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        double dangerRadius = GetDisplayedRadius(sun) * SunDangerRadiusFactor;
        return SunMinimumApproachSpeed + (float)(Math.Max(0.0, distance - dangerRadius) / 5.0);
    }

    /// <summary>
    /// Limits flight speed near small satellites so the pilot has time to identify and approach them.
    /// </summary>
    public float GetSatelliteSpeedLimit(Vector3 shipPosition, float deltaTime)
    {
        if (_flightSequence != FlightSequence.FreeFlight) return float.PositiveInfinity;
        double x = _ox + shipPosition.x, y = _oy + shipPosition.y, z = _oz + shipPosition.z;
        float approachRate = Mathf.Min(1.5f, 0.8f / Mathf.Max(deltaTime, 0.001f));
        float limit = float.PositiveInfinity;
        foreach (Body body in _bodies)
        {
            if (body.moon == null || body.prefab == null || body.diameterUnits * DisplayScale(body) > 1000.0) continue;
            double dx = body.x - x, dy = body.y - y, dz = body.z - z;
            double distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            limit = Mathf.Min(limit, 1000f + (float)Math.Max(0.0, distance - 4500.0) * approachRate);
        }
        return limit;
    }

    /// <summary>
    /// Computes a conservative distance from the asteroid zone using its radial width and the ship's height above the orbital plane.
    /// </summary>
    double DistanceFromAsteroids(AsteroidZone zone, Vector3 scenePosition)
    {
        double x = _ox + scenePosition.x - zone.center.x;
        double y = _oy + scenePosition.y - zone.center.y;
        double z = _oz + scenePosition.z - zone.center.z;
        double radialGap = Math.Abs(Math.Sqrt(x * x + z * z) - zone.field.Radius) - zone.field.HalfWidth;
        return Math.Max(radialGap, Math.Abs(y));
    }

    /// <summary>
    /// Sweeps the requested ship movement against nearby asteroid fields and starts the crash sequence at the first contact.
    /// </summary>
    /// <param name="start">The start of the movement in scene coordinates.</param>
    /// <param name="end">The proposed end of the movement in scene coordinates.</param>
    /// <param name="impact">The ship position at the first impact, in scene coordinates.</param>
    /// <returns>True if the movement hit an asteroid and began the crash sequence.</returns>
    public bool TryHitAsteroid(Vector3 start, Vector3 end, out Vector3 impact)
    {
        impact = default;
        if (_flightSequence != FlightSequence.FreeFlight) return false;

        float reach = AsteroidSlowMargin + Vector3.Distance(start, end);
        foreach (AsteroidZone zone in _asteroidZones)
        {
            if (DistanceFromAsteroids(zone, start) > reach) continue;
            Vector3 center = BodyScenePosition(zone.center);
            if (!zone.field.TryHit(start - center, end - center, ShipAsteroidCollisionRadius,
                out Vector3 localImpact, out Asteroid asteroid)) continue;

            impact = center + localImpact;
            Transform anchor = zone.field.transform;
            anchor.position = center;
            anchor.gameObject.SetActive(true);
            BeginAsteroidCrash(impact, asteroid, zone);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Applies free-flight travel to the double-precision world origin so the ship stays close to the scene origin.
    /// </summary>
    /// <param name="ship">The transform requesting movement.</param>
    /// <param name="destination">The proposed ship position in scene coordinates.</param>
    /// <returns>True if this manager applied the movement for the player ship during free flight.</returns>
    public bool MoveFreeFlightShip(Transform ship, Vector3 destination)
    {
        if (ship != _ship || _flightSequence != FlightSequence.FreeFlight) return false;

        TrackAsteroidCrossings(ship.position, destination);

        // Integrate flight into the double-precision origin. The ship and its cameras
        // stay close to zero even when the ship covers thousands of units per frame.
        _ox += destination.x;
        _oy += destination.y;
        _oz += destination.z;
        Vector3 oldPosition = ship.position;
        if (oldPosition != Vector3.zero)
        {
            ship.position = Vector3.zero;
            if (_shipBody != null) _shipBody.position = Vector3.zero;
            CinemachineCore.OnTargetObjectWarped(ship, -oldPosition);
        }
        return true;
    }

    /// <summary>
    /// Tracks required asteroid crossings and awards the single mission bonus after all required bands are crossed.
    /// </summary>
    void TrackAsteroidCrossings(Vector3 start, Vector3 end)
    {
        if (_remainingRequiredAsteroidZones == 0) return;
        foreach (AsteroidZone zone in _asteroidZones)
        {
            if (zone.requiredExitSide == 0) continue;
            double height = _oy + end.y - zone.center.y;
            if (Math.Abs(height) > 250.0)
            {
                zone.entrySide = 0;
                continue;
            }
            int startSide = AsteroidBandSide(zone, start);
            int endSide = AsteroidBandSide(zone, end);
            if (startSide != 0 && endSide == 0) zone.entrySide = startSide;
            if (endSide == 0 || zone.entrySide == 0) continue;
            if (endSide != zone.entrySide && endSide == zone.requiredExitSide)
            {
                zone.requiredExitSide = 0;
                _remainingRequiredAsteroidZones--;
                if (_remainingRequiredAsteroidZones == 0 && MissionScoreHistory.AwardAsteroidBonus())
                    ShowFlightStatus(Localization.Text("Asteroides esquivados · +4 puntos", "Asteroids avoided · +4 points",
                        "Asteroides esquivats · +4 punts"), 2.5f);
            }
            zone.entrySide = 0;
        }
    }

    /// <summary>
    /// Returns which radial side of an asteroid band a position occupies, or zero when it is inside the band.
    /// </summary>
    int AsteroidBandSide(AsteroidZone zone, Vector3 position)
    {
        return AsteroidBandSide(zone, _ox + position.x, _oz + position.z);
    }

    /// <summary>
    /// Determines the radial side of the asteroid band from absolute solar-system coordinates.
    /// </summary>
    static int AsteroidBandSide(AsteroidZone zone, double worldX, double worldZ)
    {
        double x = worldX - zone.center.x;
        double z = worldZ - zone.center.z;
        double radialOffset = Math.Sqrt(x * x + z * z) - zone.field.Radius;
        double boundary = zone.field.HalfWidth + 200.0;
        if (radialOffset < -boundary) return -1;
        if (radialOffset > boundary) return 1;
        return 0;
    }

    /// <summary>
    /// Defines the required crossings for the selected destination: every main belt band for outer destinations,
    /// and the Saturn ring when the destination lies inside it. Optional detours cannot earn points.
    /// </summary>
    void ConfigureMissionAsteroidCrossings()
    {
        _remainingRequiredAsteroidZones = 0;
        Body home = _byId["Earth"];
        _byId.TryGetValue(_missionTargetId ?? string.Empty, out Body target);
        bool crossesEntireBelt = target != null;
        foreach (AsteroidZone zone in _asteroidZones)
        {
            zone.entrySide = 0;
            zone.requiredExitSide = 0;
            if (!zone.isBelt || !crossesEntireBelt) continue;
            if (AsteroidBandSide(zone, home.x, home.z) != -1 || AsteroidBandSide(zone, target.x, target.z) != 1)
                crossesEntireBelt = false;
        }
        if (target == null) return;
        foreach (AsteroidZone zone in _asteroidZones)
        {
            if (zone.isBelt && crossesEntireBelt) zone.requiredExitSide = 1;
            else if (!zone.isBelt && (target.id == zone.center.id || target.moon?.Parent == zone.center.id) &&
                AsteroidBandSide(zone, home.x, home.z) == 1 && AsteroidBandSide(zone, target.x, target.z) == -1)
                zone.requiredExitSide = -1;
            if (zone.requiredExitSide != 0) _remainingRequiredAsteroidZones++;
        }
    }

    /// <summary>
    /// Converts a celestial body's absolute position to floating-origin scene coordinates.
    /// </summary>
    Vector3 BodyScenePosition(Body body)
    {
        return new Vector3((float)(body.x - _ox), (float)(body.y - _oy), (float)(body.z - _oz));
    }

    /// <summary>
    /// Creates the canvas, panel and text used for temporary flight status messages.
    /// </summary>
    void CreateFlightStatusOverlay()
    {
        GameObject canvasObject = new GameObject("Flight Status Overlay");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        _flightStatusPanel = new GameObject("Flight Status Panel");
        _flightStatusPanel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = _flightStatusPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.zero;
        panelRect.pivot = Vector2.zero;
        panelRect.anchoredPosition = new Vector2(24f, 24f);
        panelRect.sizeDelta = new Vector2(280f, 56f);
        Image panelImage = _flightStatusPanel.AddComponent<Image>();
        panelImage.color = new Color(0.015f, 0.035f, 0.065f, 0.92f);
        panelImage.raycastTarget = false;

        GameObject accentObject = new GameObject("Accent");
        accentObject.transform.SetParent(_flightStatusPanel.transform, false);
        RectTransform accentRect = accentObject.AddComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(4f, 0f);
        accentRect.anchoredPosition = Vector2.zero;
        Image accentImage = accentObject.AddComponent<Image>();
        accentImage.color = new Color(0.12f, 0.82f, 1f, 1f);
        accentImage.raycastTarget = false;

        GameObject textObject = new GameObject("Status Text");
        textObject.transform.SetParent(_flightStatusPanel.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 4f);
        textRect.offsetMax = new Vector2(-10f, -4f);
        _flightStatusText = textObject.AddComponent<Text>();
        _flightStatusText.font = Font.CreateDynamicFontFromOSFont("Arial", 24);
        if (_flightStatusText.font == null)
            _flightStatusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _flightStatusText.fontSize = 24;
        _flightStatusText.fontStyle = FontStyle.Bold;
        _flightStatusText.color = Color.white;
        _flightStatusText.alignment = TextAnchor.MiddleLeft;
        _flightStatusText.raycastTarget = false;
        _flightStatusPanel.SetActive(false);
    }

    /// <summary>
    /// Shows a flight status message until its display time elapses.
    /// </summary>
    void ShowFlightStatus(string message, float duration)
    {
        _flightMessage = message;
        _flightMessageUntil = Time.time + duration;
        if (_flightStatusText != null)
        {
            _flightStatusText.text = message;
            _flightStatusText.fontSize = 24;
            _flightStatusText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _flightStatusText.verticalOverflow = VerticalWrapMode.Truncate;
        }
        if (_flightStatusPanel != null)
        {
            RectTransform rect = _flightStatusPanel.GetComponent<RectTransform>();
            if (rect != null) rect.sizeDelta = new Vector2(280f, 56f);
            _flightStatusPanel.SetActive(true);
        }
    }

    /// <summary>
    /// Parses the configured UTC start time or uses the current time, then converts it to days since the orbital epoch.
    /// </summary>
    double ParseStartDays()
    {
        DateTime when = DateTime.UtcNow;
        if (!string.IsNullOrEmpty(_startDateUtc))
        {
            if (!DateTime.TryParse(_startDateUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out when))
            {
                Debug.LogWarning("SolarSystemManager: fecha no válida, se usa la de hoy.");
                when = DateTime.UtcNow;
            }
        }
        DateTime j2000 = new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        return (when - j2000).TotalDays;
    }

    /// <summary>
    /// Computes absolute planet and moon positions and optionally flattens them to the flight plane.
    /// </summary>
    void ComputeUniverse(double planetDays, double moonDays)
    {
        foreach (Body b in _bodies)
        {
            if (b.planet != null)
            {
                SolarSystemData.PlanetPosition(b.planet, planetDays, out b.x, out b.y, out b.z);
                if (_flattenSystem) b.y = 0.0;
            }
            else if (b.moon == null)
            {
                b.x = 0; b.y = 0; b.z = 0;          // el Sol está en el centro
            }
        }
        foreach (Body b in _bodies)
        {
            if (b.moon == null) continue;
            Body parent = _byId[b.moon.Parent];
            double dx, dy, dz;
            SolarSystemData.MoonOffset(b.moon, moonDays, out dx, out dy, out dz, _flattenSystem);
            b.x = parent.x + dx;
            b.y = parent.y + dy;
            b.z = parent.z + dz;
        }
    }

    /// <summary>
    /// Places the ship above Earth's configured launch site and resets the scene origin and rigidbody at that point.
    /// </summary>
    void PlaceShipAtEarth()
    {
        ComputeUniverse(_startDays, _startDays);
        Body earth = _byId["Earth"];

        // Align Spain on the anti-solar side so the launch heads away from the Sun.
        Vector3 earthToSun = new Vector3((float)(-earth.x), 0f, (float)(-earth.z)).normalized;
        float sunBearing = Mathf.Atan2(earthToSun.x, earthToSun.z) * Mathf.Rad2Deg;
        _earthSurfaceRotation = Quaternion.AngleAxis(sunBearing + 180f + _spawnLongitudeDegrees, Vector3.up);
        if (earth.instance != null) earth.instance.transform.rotation = _earthSurfaceRotation;
        Vector3 geographicDirection = CelestialShape.GeographicDirection(_spawnLatitudeDegrees, _spawnLongitudeDegrees);
        Vector3 launchDirection = _earthSurfaceRotation * geographicDirection;
        _launchDirection = launchDirection;
        double r = GetDisplayedRadius(earth) + _spawnAltitude;

        // El origen de escena queda sobre España, a la altura configurada.
        _ox = earth.x + launchDirection.x * r;
        _oy = earth.y + launchDirection.y * r;
        _oz = earth.z + launchDirection.z * r;

        _ship.position = Vector3.zero;
        _ship.rotation = Quaternion.LookRotation(launchDirection);
        if (_shipBody != null)
        {
            _shipBody.position = Vector3.zero;
            if (!_shipBody.isKinematic)
            {
                _shipBody.linearVelocity = Vector3.zero;
                _shipBody.angularVelocity = Vector3.zero;
            }
        }
        Physics.SyncTransforms();
    }

    /// <summary>
    /// Starts the automatic Earth departure and calculates the fixed camera position and timing for the flyby.
    /// </summary>
    void BeginTakeoff(Body earth)
    {
        double radius = GetDisplayedRadius(earth);
        double atmosphereHeight = Math.Max(radius * _atmosphereHeightFactor, 100.0);
        double targetAltitude = Math.Max(atmosphereHeight + _departureClearanceDistance, 300.0);
        double targetRadius = radius + targetAltitude;
        // Keep the launch planet disarmed as a landing target until the ship has
        // cleared the departure zone. Otherwise the arrival detector can turn the
        // cinematic takeoff straight back into an automatic landing.
        _lastLandedBodyId = earth.id;
        // Con el sistema aplanado la nave termina el despegue en el plano del sistema solar
        // (y = 0) y mirando hacia fuera en horizontal, para poder volar a todos los cuerpos.
        Vector3 takeoffDirection = _launchDirection;
        Quaternion takeoffRotation = _ship.rotation;
        if (_flattenSystem)
        {
            takeoffDirection = new Vector3(_launchDirection.x, 0f, _launchDirection.z);
            if (takeoffDirection.sqrMagnitude < 1e-4f) takeoffDirection = Vector3.forward;
            takeoffDirection.Normalize();
            takeoffRotation = Quaternion.LookRotation(takeoffDirection, Vector3.up);
        }
        BeginFlightSequence(FlightSequence.Takeoff, earth,
            earth.x + takeoffDirection.x * targetRadius,
            earth.y + takeoffDirection.y * targetRadius,
            earth.z + takeoffDirection.z * targetRadius,
            takeoffRotation, _takeoffDuration);
        // Plano general: la cámara se coloca SOBRE LA TRAYECTORIA, a la distancia a la que la Tierra
        // entera ocupa ~2/3 de la pantalla (se supone un FOV vertical de ~60°). La nave sale de la
        // superficie y cruza el plano general; la cámara la sigue y se acerca hasta entrar en cabina.
        Vector3 startScene = _ship.position;
        Vector3 endScene = new Vector3(
            (float)(earth.x + takeoffDirection.x * targetRadius - _ox),
            (float)(earth.y + takeoffDirection.y * targetRadius - _oy),
            (float)(earth.z + takeoffDirection.z * targetRadius - _oz));
        Vector3 earthScene = new Vector3((float)(earth.x - _ox), (float)(earth.y - _oy), (float)(earth.z - _oz));
        Vector3 path = endScene - startScene;
        float halfAngle = Mathf.Clamp(_takeoffShotPlanetFill * 30f, 5f, 60f) * Mathf.Deg2Rad;
        float shotDistance = (float)(radius / Math.Sin(halfAngle));
        // Punto de la trayectoria a 'shotDistance' del centro de la Tierra (raíz mayor de la ecuación).
        Vector3 fromEarth = startScene - earthScene;
        float qa = path.sqrMagnitude;
        float qb = 2f * Vector3.Dot(path, fromEarth);
        float qc = fromEarth.sqrMagnitude - shotDistance * shotDistance;
        float disc = qb * qb - 4f * qa * qc;
        float s01 = disc > 0f && qa > 1e-3f ? (-qb + Mathf.Sqrt(disc)) / (2f * qa) : 0.5f;
        s01 = Mathf.Clamp(s01, 0.1f, 0.92f);
        Vector3 pathDirection = path.normalized;
        Vector3 pathSide = Vector3.Cross(pathDirection, Vector3.up).normalized;
        Vector3 flybyOffset = pathSide * 35f;
        Vector3 cameraPosition = startScene + path * s01 + flybyOffset;
        Quaternion cameraRotation = Quaternion.LookRotation(earthScene - cameraPosition, Vector3.up);
        _takeoffPassDistance = s01;
        float originalPassTime = 0.5f - Mathf.Sin(Mathf.Asin(1f - 2f * s01) / 3f);
        _takeoffPassTime = Mathf.Clamp(originalPassTime, 0.42f, 0.60f);
        _takeoffFlybySlope = Mathf.Min(TakeoffFlybySpeed * (float)_sequenceDuration / Mathf.Max(1f, path.magnitude),
            s01, 1f - s01);
        _cameraManager?.StartTakeoffCameraShot(cameraPosition, cameraRotation, flybyOffset);
    }

    // Intersección del segmento p0->p1 (movimiento de la nave en un paso de física) con una
    // esfera. Devuelve true si la nave ENTRA en la esfera durante el paso (aunque termine
    // muy dentro de ella) y t (0..1) es la fracción del segmento en la que cruza la superficie.
    // Solo cuenta si la nave se está acercando.
    /// <summary>
    /// Tests whether a movement segment enters a sphere while approaching it and reports the fraction where entry occurs.
    /// </summary>
    static bool SegmentEntersSphere(double p0x, double p0y, double p0z,
                                    double p1x, double p1y, double p1z,
                                    double cx, double cy, double cz,
                                    double radius, out double t)
    {
        t = 0.0;
        double dx = p1x - p0x, dy = p1y - p0y, dz = p1z - p0z;
        double fx = p0x - cx, fy = p0y - cy, fz = p0z - cz;
        double a = dx * dx + dy * dy + dz * dz;
        if (a < 1e-9) return false;                         // nave quieta
        double b = fx * dx + fy * dy + fz * dz;
        if (b >= 0.0) return false;                         // se aleja
        double c = fx * fx + fy * fy + fz * fz - radius * radius;
        if (c <= 0.0) return true;                          // ya estaba dentro y se acerca
        double disc = b * b - a * c;
        if (disc < 0.0) return false;                       // pasa de largo
        t = (-b - Math.Sqrt(disc)) / a;
        return t <= 1.0;
    }

    /// <summary>
    /// Tests the ship's travel against the Sun and planetary approach spheres and starts the appropriate sequence.
    /// </summary>
    void TryBeginBodyLanding()
    {
        if (_ship == null) return;

        Vector3 scenePosition = _ship.position;
        double shipX = _ox + scenePosition.x;
        double shipY = _oy + scenePosition.y;
        double shipZ = _oz + scenePosition.z;
        // Posición del paso de física anterior, en coordenadas absolutas (no le afecta el recentrado).
        double prevX = _hasPreviousShipWorldPosition ? _previousShipWorldX : shipX;
        double prevY = _hasPreviousShipWorldPosition ? _previousShipWorldY : shipY;
        double prevZ = _hasPreviousShipWorldPosition ? _previousShipWorldZ : shipZ;
        _previousShipWorldX = shipX;
        _previousShipWorldY = shipY;
        _previousShipWorldZ = shipZ;
        _hasPreviousShipWorldPosition = true;

        Vector3 shipVelocity = _shipController != null ? _shipController.Velocity : Vector3.zero;

        // The danger zone begins just outside the rendered solar surface.
        Body sun = _byId["Sun"];
        double sunCaptureDistance = GetDisplayedRadius(sun) * SunDangerRadiusFactor;
        double sunT;
        if (SegmentEntersSphere(prevX, prevY, prevZ, shipX, shipY, shipZ,
                                sun.x, sun.y, sun.z, sunCaptureDistance, out sunT))
        {
            Vector3 sunEntry = new Vector3(
                (float)(prevX + (shipX - prevX) * sunT - _ox),
                (float)(prevY + (shipY - prevY) * sunT - _oy),
                (float)(prevZ + (shipZ - prevZ) * sunT - _oz));
            BeginSunExplosion(sun, sunEntry);
            return;
        }

        Body nearest = null;
        double nearestT = double.MaxValue;
        double entryX = 0.0, entryY = 0.0, entryZ = 0.0;

        foreach (Body body in _bodies)
        {
            if (body.planet == null && body.moon == null) continue;

            double radius = GetDisplayedRadius(body);

            if (body.id == _lastLandedBodyId)
            {
                double ldx = shipX - body.x;
                double ldy = shipY - body.y;
                double ldz = shipZ - body.z;
                double landedDistance = Math.Sqrt(ldx * ldx + ldy * ldy + ldz * ldz);
                float outwardSpeed = landedDistance > 0.001
                    ? Vector3.Dot(shipVelocity, new Vector3((float)(ldx / landedDistance),
                        (float)(ldy / landedDistance), (float)(ldz / landedDistance)))
                    : 0f;
                // Keep the launch body locked until the ship has actually moved
                // outward beyond the clearance radius, not just rotated or drifted.
                if (landedDistance <= radius + GetAtmosphereHeight(radius) + _departureClearanceDistance ||
                    outwardSpeed <= 0.5f)
                    continue;
                _lastLandedBodyId = null;
            }

            // El aterrizaje EMPIEZA un poco antes del radio de parada (2,08 x radio), para que se
            // vea la maniobra de aproximación. Se comprueba el SEGMENTO recorrido en el paso de
            // física, no solo la posición final: a alta velocidad la nave avanza miles de unidades
            // por paso y antes atravesaba el planeta antes de que se detectara.
            GetLandingDistances(body, radius, out _, out double triggerDistance);
            double t;
            if (!SegmentEntersSphere(prevX, prevY, prevZ, shipX, shipY, shipZ,
                                     body.x, body.y, body.z, triggerDistance, out t))
                continue;
            if (t >= nearestT) continue;

            nearest = body;
            nearestT = t;
            entryX = prevX + (shipX - prevX) * t;
            entryY = prevY + (shipY - prevY) * t;
            entryZ = prevZ + (shipZ - prevZ) * t;
        }

        // La secuencia arranca en el punto exacto donde la nave cruzó la zona de captura.
        if (nearest != null) BeginLanding(nearest, entryX, entryY, entryZ);
    }

    /// <summary>
    /// Limits landing zones for small moons and their parent planets so nearby destinations remain reachable.
    /// </summary>
    void GetLandingDistances(Body body, double radius, out double holdDistance, out double triggerDistance)
    {
        holdDistance = radius * 2.08;
        double approach = body.moon != null
            ? Math.Min(_landingApproachDistance, Math.Max(50.0, radius * 3.0))
            : _landingApproachDistance;
        triggerDistance = holdDistance + approach;

        if (body.planet == null) return;
        foreach (SolarSystemData.Moon moon in SolarSystemData.Moons)
        {
            if (moon.Parent != body.id) continue;
            double orbit = moon.OrbitKm * SolarSystemData.KmToUnits * SolarSystemData.MoonOrbitScale;
            Body satellite = _byId[moon.Id];
            GetLandingDistances(satellite, GetDisplayedRadius(satellite), out _, out double satelliteTrigger);
            double clearance = Math.Min(orbit * 0.90, orbit - satelliteTrigger - 100.0);
            holdDistance = Math.Max(radius * 1.1, Math.Min(holdDistance, orbit * 0.78));
            triggerDistance = Math.Max(holdDistance, Math.Min(triggerDistance, clearance));
        }
    }

    /// <summary>
    /// Calculates the landing path and duration, then places the exterior camera for the approach.
    /// </summary>
    void BeginLanding(Body planet, double shipX, double shipY, double shipZ)
    {
        double dx = shipX - planet.x;
        double dy = shipY - planet.y;
        double dz = shipZ - planet.z;
        double length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        Vector3 outward = length > 0.001
            ? new Vector3((float)(dx / length), (float)(dy / length), (float)(dz / length))
            : -_ship.forward;

        double radius = GetDisplayedRadius(planet);
        // Stop the landing sequence on the same atmospheric boundary that
        // triggered it. Previously the cinematic drove the ship to radius +
        // clearance, which could put it inside the visible body.
        GetLandingDistances(planet, radius, out double targetRadius, out _);
        Vector3 approachDirection = -outward;
        Vector3 up = Mathf.Abs(Vector3.Dot(approachDirection, Vector3.up)) > 0.98f
            ? Vector3.forward : Vector3.up;
        Quaternion landingRotation = Quaternion.LookRotation(approachDirection, up);
        Vector3 targetScene = new Vector3(
            (float)(planet.x + outward.x * targetRadius - _ox),
            (float)(planet.y + outward.y * targetRadius - _oy),
            (float)(planet.z + outward.z * targetRadius - _oz));
        Vector3 entryScene = new Vector3((float)(shipX - _ox), (float)(shipY - _oy), (float)(shipZ - _oz));
        float localDistance = Vector3.Distance(entryScene, targetScene);
        float duration = Mathf.Clamp(localDistance / 1500f, _landingMinimumDuration, _landingMaximumDuration);

        BeginFlightSequence(FlightSequence.Landing, planet,
            planet.x + outward.x * targetRadius,
            planet.y + outward.y * targetRadius,
            planet.z + outward.z * targetRadius,
            landingRotation, duration);
        // Empezar el movimiento en el punto de entrada y no en la posición del paso actual
        // (que a gran velocidad puede estar ya dentro del planeta).
        _sequenceStartX = shipX;
        _sequenceStartY = shipY;
        _sequenceStartZ = shipZ;
        Vector3 planetCenter = new Vector3(
            (float)(planet.x - _ox),
            (float)(planet.y - _oy),
            (float)(planet.z - _oz));
        // Cámara pegada detrás del punto de entrada, casi sobre el eje de aproximación:
        // la nave aparece grande delante de la cámara y se aleja hacia el planeta.
        Vector3 cameraSide = Vector3.Cross(outward, up).normalized;
        if (cameraSide.sqrMagnitude < 0.001f) cameraSide = Vector3.right;
        float cameraBack = 160f;
        Vector3 cameraPosition = entryScene + outward * cameraBack
            + cameraSide * 40f + Vector3.up * 25f;
        Vector3 cameraFocus = targetScene;
        Quaternion cameraRotation = Quaternion.LookRotation(cameraFocus - cameraPosition, up);
        _cameraManager?.StartLandingCameraShot(cameraPosition, cameraRotation);
    }

    /// <summary>
    /// Disables the ship, plays the solar explosion and opens the failed mission result.
    /// </summary>
    void BeginSunExplosion(Body sun, Vector3 shipScenePosition)
    {
        if (_flightSequence != FlightSequence.FreeFlight) return;

        Vector3 sunScenePosition = new Vector3((float)(sun.x - _ox), (float)(sun.y - _oy), (float)(sun.z - _oz));
        Vector3 outward = shipScenePosition - sunScenePosition;
        if (outward.sqrMagnitude < 0.001f) outward = -_ship.forward;
        else outward.Normalize();

        DisableDestroyedShip();

        SpawnShipExplosion(shipScenePosition);
        _missionSucceeded = false;
        var score = MissionScoreHistory.FinishMission(MissionScoreHistory.Outcome.SolarCrash, "Sun", 0);
        _missionResultHeading = Localization.Text("ZONA CRÍTICA DEL SOL", "SOLAR DANGER ZONE", "ZONA CRÍTICA DEL SOL");
        _missionResultMessage = Localization.Text("Has entrado en la zona crítica del Sol.", "You entered the Sun's danger zone.", "Has entrat a la zona crítica del Sol.");
        _missionPanel?.ShowResult(false, _missionResultHeading,
            Localization.Text("Has entrado en la zona crítica del Sol: la nave no ha resistido el calor.",
                "You entered the Sun's danger zone: the ship could not withstand the heat.",
                "Has entrat a la zona crítica del Sol: la nau no ha resistit la calor."),
            Localization.Text("DATO CURIOSO · EL SOL", "FUN FACT · THE SUN", "DADA CURIOSA · EL SOL"), MissionContent.RandomSunFact(), StartAnotherMission, ExitGame, score);
        if (_flightStatusPanel != null) _flightStatusPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Vector3 cameraPosition = shipScenePosition + outward * 5000f;
        Vector3 lookDirection = -outward;
        Vector3 cameraUp = Mathf.Abs(Vector3.Dot(lookDirection, Vector3.up)) > 0.98f
            ? Vector3.forward : Vector3.up;
        _cameraManager?.SetUserCameraSwitchingEnabled(false);
        _cameraManager?.StartLandingCameraShot(cameraPosition, Quaternion.LookRotation(lookDirection, cameraUp));
        _flightSequence = FlightSequence.MissionComplete;
        ForceFollowCamera();
    }

    /// <summary>
    /// Plays one explosion at the impact point and frames it from a nearby exterior camera before showing the failed result.
    /// </summary>
    void BeginAsteroidCrash(Vector3 position, Asteroid asteroid, AsteroidZone zone)
    {
        _flightSequence = FlightSequence.MissionComplete;
        DisableDestroyedShip();
        if (asteroid != null)
            asteroid.TryPlayExplosion(position, zone.field.transform);
        _missionSucceeded = false;
        MissionScoreHistory.FinishMission(MissionScoreHistory.Outcome.AsteroidCrash, null, 0);
        _missionResultHeading = Localization.Text("NAVE DESTRUIDA", "SHIP DESTROYED", "NAU DESTRUÏDA");
        _asteroidCrashInBelt = zone.isBelt;
        _missionResultMessage = zone.isBelt ? Localization.Text("La nave ha chocado en el cinturón de asteroides.",
            "The ship collided in the asteroid belt.", "La nau ha xocat al cinturó d'asteroides.") :
            Localization.Text("La nave ha chocado con un asteroide del anillo de Saturno.",
                "The ship hit an asteroid in Saturn's ring.", "La nau ha xocat amb un asteroide de l'anell de Saturn.");
        _asteroidResultAt = Time.unscaledTimeAsDouble + 2.5;
        ShowFlightStatus(Localization.Text("Nave destruida", "Ship destroyed", "Nau destruïda"), 2.5f);

        Vector3 offset = -_ship.forward * 35f + _ship.right * 22f + Vector3.up * 9f;
        _cameraManager?.SetUserCameraSwitchingEnabled(false);
        _cameraManager?.StartLandingCameraShot(position + offset, Quaternion.LookRotation(-offset), cut: true);
    }

    /// <summary>
    /// Locks flight controls, stops any dynamic rigidbody and hides the ship renderers while saving their previous states.
    /// </summary>
    void DisableDestroyedShip()
    {
        _shipDestroyed = true;
        _shipController?.SetFlightControlsEnabled(false);
        if (_shipBody != null && !_shipBody.isKinematic)
        {
            _shipBody.linearVelocity = Vector3.zero;
            _shipBody.angularVelocity = Vector3.zero;
            _shipBody.isKinematic = true;
        }
        if (_shipRenderers == null) return;
        for (int i = 0; i < _shipRenderers.Length; i++)
        {
            Renderer renderer = _shipRenderers[i];
            if (renderer == null) continue;
            _shipRendererStates[i] = renderer.enabled;
            renderer.enabled = false;
        }
    }

    /// <summary>
    /// Creates and plays the procedural ship explosion with an optional scale and transform anchor.
    /// </summary>
    void SpawnShipExplosion(Vector3 scenePosition, float scale = 1f, Transform anchor = null)
    {
        GameObject explosionObject = new GameObject("Ship Explosion");
        explosionObject.transform.SetParent(anchor != null ? anchor : transform, true);
        explosionObject.transform.position = scenePosition;
        ParticleSystem particles = explosionObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.duration = 1.6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(120f * scale, 600f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(12f * scale, 55f * scale);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.42f, 0.08f, 1f));
        main.simulationSpace = anchor != null ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)120) });
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 16f * scale;
        shape.radiusThickness = 0.75f;

        ParticleSystemRenderer particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null) particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader != null)
        {
            Material explosionMaterial = new Material(particleShader);
            if (explosionMaterial.HasProperty("_BaseColor"))
                explosionMaterial.SetColor("_BaseColor", new Color(1f, 0.46f, 0.08f, 1f));
            if (explosionMaterial.HasProperty("_Color"))
                explosionMaterial.SetColor("_Color", new Color(1f, 0.46f, 0.08f, 1f));
            particleRenderer.material = explosionMaterial;
            Destroy(explosionMaterial, 5f);
        }
        particles.Play();
        Destroy(explosionObject, 5f);
    }

    /// <summary>
    /// Returns the configured visual enlargement for the Sun, planets, moons and dwarf planets.
    /// </summary>
    float DisplayScale(Body b)
    {
        if (b.id == "Sun") return SunDisplayScale;
        if (b.moon != null)
            return Mathf.Max(Mathf.Max(1f, _moonDisplayScale), _minimumMoonDiameter / (float)b.diameterUnits);
        if (MissionContent.IsDwarfPlanet(b.id)) return Mathf.Max(1f, _moonDisplayScale);
        return b.planet != null ? SolarSystemData.PlanetDisplayScale : 1f;
    }

    /// <summary>
    /// Estimates the body's visible radius using its configured diameter and active renderer bounds.
    /// </summary>
    double GetDisplayedRadius(Body body)
    {
        double displayScale = DisplayScale(body);
        double radius = body.diameterUnits * 0.5 * displayScale;
        if (body.id == "Sun" || body.id == "Earth") return radius;
        if (body.instance != null && body.instance.activeInHierarchy)
        {
            Renderer[] renderers = body.instance.GetComponentsInChildren<Renderer>();
            foreach (Renderer bodyRenderer in renderers)
            {
                if (bodyRenderer == null || !bodyRenderer.enabled) continue;
                Vector3 extents = bodyRenderer.bounds.extents;
                radius = Math.Max(radius, Math.Max(extents.x, Math.Max(extents.y, extents.z)));
            }
        }
        return radius;
    }

    /// <summary>
    /// Returns the atmospheric capture height for the specified visible radius, including the minimum height.
    /// </summary>
    double GetAtmosphereHeight(double displayedRadius)
    {
        return Math.Max(displayedRadius * _atmosphereHeightFactor, 100.0);
    }

    /// <summary>
    /// Records the automatic flight path, timing and rotations, then locks pilot controls and initializes the exterior view.
    /// </summary>
    void BeginFlightSequence(FlightSequence sequence, Body planet,
                             double targetX, double targetY, double targetZ,
                             Quaternion targetRotation, float duration)
    {
        _flightSequence = sequence;
        _sequencePlanet = planet;
        Vector3 currentPosition = _ship.position;
        _sequenceStartX = _ox + currentPosition.x;
        _sequenceStartY = _oy + currentPosition.y;
        _sequenceStartZ = _oz + currentPosition.z;
        _sequenceTargetX = targetX;
        _sequenceTargetY = targetY;
        _sequenceTargetZ = targetZ;
        _sequenceStartRotation = _ship.rotation;
        _sequenceTargetRotation = targetRotation;
        _sequenceStartTime = Time.timeAsDouble;
        _sequenceStartFrame = Time.frameCount;
        _sequenceDuration = Math.Max(0.1, duration);
        ShowFlightStatus(sequence == FlightSequence.Takeoff ? Localization.Text("Toca para saltar", "Tap to skip", "Toca per saltar") :
            Localization.Text("Aterrizando", "Landing", "Aterratge"),
                         (float)_sequenceDuration);

        if (_shipController != null) _shipController.SetFlightControlsEnabled(false);
        if (_shipBody != null)
        {
            _restoreKinematic = _shipBody.isKinematic;
            if (!_shipBody.isKinematic)
            {
                _shipBody.linearVelocity = Vector3.zero;
                _shipBody.angularVelocity = Vector3.zero;
            }
            _shipBody.isKinematic = true;
        }
        if (_cameraManager != null)
        {
            _cameraManager.SetUserCameraSwitchingEnabled(false);
            _cameraManager.ShowFollowCamera();
        }
    }

    /// <summary>
    /// Detects a fresh tap or click during takeoff, ignoring the briefing acceptance and pause menu input.
    /// </summary>
    bool TakeoffSkipRequested()
    {
        if (_flightSequence != FlightSequence.Takeoff || Time.frameCount == _sequenceStartFrame ||
            MobileExitMenu.BlocksInput) return false;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        Touchscreen screen = Touchscreen.current;
        if (screen != null)
        {
            foreach (var touch in screen.touches)
                if (touch.press.wasPressedThisFrame) return true;
        }
        return false;
    }

    /// <summary>
    /// Advances the automatic flight and camera motion, then starts free flight or shows the landing outcome at completion.
    /// </summary>
    void UpdateFlightSequence()
    {
        double elapsed = Time.timeAsDouble - _sequenceStartTime;
        float progress = TakeoffSkipRequested() ? 1f : Mathf.Clamp01((float)(elapsed / _sequenceDuration));
        bool isTakeoff = _flightSequence == FlightSequence.Takeoff;
        float turnStart = _takeoffPassTime - TakeoffTurnLead;
        float turnEnd = _takeoffPassTime + TakeoffTurnTail;
        float easedProgress = isTakeoff
            ? GetTakeoffPathProgress(progress, turnStart, turnEnd)
            : Mathf.SmoothStep(0f, 1f, progress);
        double absoluteX = _sequenceStartX + (_sequenceTargetX - _sequenceStartX) * easedProgress;
        double absoluteY = _sequenceStartY + (_sequenceTargetY - _sequenceStartY) * easedProgress;
        double absoluteZ = _sequenceStartZ + (_sequenceTargetZ - _sequenceStartZ) * easedProgress;
        Vector3 localPosition = new Vector3(
            (float)(absoluteX - _ox),
            (float)(absoluteY - _oy),
            (float)(absoluteZ - _oz));
        Quaternion rotation = Quaternion.Slerp(_sequenceStartRotation, _sequenceTargetRotation, easedProgress);

        if (_shipBody != null) _shipBody.position = localPosition;
        _ship.position = localPosition;
        _ship.rotation = rotation;
        if (_shipBody != null) _shipBody.rotation = rotation;

        if (isTakeoff)
            _cameraManager?.UpdateTakeoffCameraShot(localPosition,
                Mathf.InverseLerp(turnStart, turnEnd, progress),
                Mathf.InverseLerp(_takeoffPassTime, turnEnd, progress),
                Mathf.InverseLerp(_takeoffPassTime, 1f, progress));

        if (progress < 1f) return;

        if (_flightSequence == FlightSequence.Landing)
        {
            if (_sequencePlanet != null) _lastLandedBodyId = _sequencePlanet.id;
            ShowMissionResult(_sequencePlanet);
            if (_shipBody != null) _shipBody.isKinematic = true;
            // Landing ends the mission: leave controls locked and keep the external view.
            _flightSequence = FlightSequence.MissionComplete;
            _sequencePlanet = null;
            ForceFollowCamera();
            return;
        }

        if (_flightSequence == FlightSequence.Takeoff && _shipBody != null)
        {
            _shipBody.isKinematic = _restoreKinematic;
            if (!_shipBody.isKinematic)
            {
                _shipBody.linearVelocity = Vector3.zero;
                _shipBody.angularVelocity = Vector3.zero;
            }
        }
        if (_flightSequence == FlightSequence.Takeoff && _flightStatusPanel != null)
        {
            _flightStatusPanel.SetActive(false);
            _flightMessage = null;
        }
        if (_shipController != null) _shipController.SetFlightControlsEnabled(true);
        if (_cameraManager != null)
        {
            _cameraManager.EndFixedExternalShot();
            _cameraManager.ShowCockpitCamera(cut: true);
            _cameraManager.SetUserCameraSwitchingEnabled(true);
        }
        _hasPreviousShipWorldPosition = false;
        _flightSequence = FlightSequence.FreeFlight;
        _sequencePlanet = null;
    }

    /// <summary>
    /// Computes normalized distance along the takeoff path with a slower interval around the camera flyby.
    /// </summary>
    float GetTakeoffPathProgress(float time, float turnStart, float turnEnd)
    {
        // Ease into and out of the flyby while matching its speed at both ends.
        float startDistance = _takeoffPassDistance - TakeoffTurnLead * _takeoffFlybySlope;
        float endDistance = _takeoffPassDistance + TakeoffTurnTail * _takeoffFlybySlope;
        if (time < turnStart)
        {
            float t = time / turnStart;
            return Mathf.SmoothStep(0f, startDistance, t) + turnStart * _takeoffFlybySlope * t * t * (t - 1f);
        }
        if (time <= turnEnd)
            return _takeoffPassDistance + (time - _takeoffPassTime) * _takeoffFlybySlope;

        float remaining = 1f - turnEnd;
        float approach = (time - turnEnd) / remaining;
        float easing = 1f - approach;
        return Mathf.SmoothStep(endDistance, 1f, approach) +
            remaining * _takeoffFlybySlope * approach * easing * easing;
    }

    /// <summary>
    /// Selects the exterior follow camera when a camera manager is available.
    /// </summary>
    void ForceFollowCamera()
    {
        if (_cameraManager != null) _cameraManager.ShowFollowCamera();
    }

    /// <summary>
    /// Resets briefings and flight controls, frames Earth and starts the intro or difficulty selection.
    /// </summary>
    void BeginMissionBriefing()
    {
        _missionResultHeading = null;
        _missionResultMessage = null;
        _flightMessage = null;
        if (_flightStatusPanel != null) _flightStatusPanel.SetActive(false);
        _flightSequence = FlightSequence.MissionBriefing;
        _shipController?.SetFlightControlsEnabled(false);
        if (_shipBody != null && !_shipBody.isKinematic)
        {
            _shipBody.linearVelocity = Vector3.zero;
            _shipBody.angularVelocity = Vector3.zero;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Body earth = _byId["Earth"];
        double radius = GetDisplayedRadius(earth);
        double targetAltitude = Math.Max(GetAtmosphereHeight(radius) + _departureClearanceDistance, 300.0);
        float cameraLead = (float)(targetAltitude - _spawnAltitude + 20.0);
        Quaternion cameraRotation = Quaternion.LookRotation(-_launchDirection, Vector3.up);
        _cameraManager?.SetUserCameraSwitchingEnabled(false);
        _cameraManager?.StartTakeoffCameraShot(
            _ship.position + _launchDirection * cameraLead, cameraRotation);

        // Primera vez: intro del juego. Después, selección de nivel y misión.
        if (!_introPlayed && _intro != null)
        {
            _introPlayed = true;
            _intro.Play(ShowMainMenu);
        }
        else ShowMainMenu();
    }

    /// <summary>
    /// Opens the initial menu while pilot controls are disabled during mission preparation.
    /// </summary>
    void ShowMainMenu()
    {
        if (_flightSequence != FlightSequence.MissionBriefing) return;
        _missionPanel?.ShowMainMenu(ShowLevelSelect);
    }

    /// <summary>
    /// Opens the difficulty selector when the game is in the briefing state.
    /// </summary>
    void ShowLevelSelect()
    {
        if (_flightSequence != FlightSequence.MissionBriefing) return;
        _missionPanel?.ShowLevelSelect(_missionLevel, OnLevelSelected);
    }

    // Nivel 1: planetas. Nivel 2: + satélites principales. Nivel 3: cualquier cuerpo celeste.
    /// <summary>
    /// Filters destinations by level and range, schedules occasional revisits, and presents the selected target's clues.
    /// </summary>
    void OnLevelSelected(int level)
    {
        if (_flightSequence != FlightSequence.MissionBriefing) return;
        _missionLevel = level;

        List<Body> undiscovered = new List<Body>();
        List<Body> discovered = new List<Body>();
        Body home = _byId["Earth"];
        double maxDistance = _maxTargetDistanceAu * SolarSystemData.AuToUnits;
        foreach (Body candidate in _bodies)
        {
            if (candidate.id == "Sun" || candidate.id == "Earth") continue;
            if (candidate.planet == null && candidate.moon == null) continue;
            if (!MissionContent.HasHints(candidate.id)) continue;
            if (MissionContent.LevelOf(candidate.id) > level) continue;
            if (maxDistance > 0.0)
            {
                double ex = candidate.x - home.x, ey = candidate.y - home.y, ez = candidate.z - home.z;
                if (Math.Sqrt(ex * ex + ey * ey + ez * ez) > maxDistance) continue;
            }
            if (CelestialAlbum.IsDiscovered(candidate.id)) discovered.Add(candidate);
            else undiscovered.Add(candidate);
        }
        // Avoid consecutive destinations whenever the selected level offers an alternative.
        string previousTarget = PlayerPrefs.GetString(LastMissionTargetPreference, string.Empty);
        if (undiscovered.Count + discovered.Count > 1)
        {
            undiscovered.RemoveAll(candidate => candidate.id == previousTarget);
            discovered.RemoveAll(candidate => candidate.id == previousTarget);
        }

        // Schedule one repeat after four new missions, postponing it when no suitable discovered body is available.
        int newMissions = PlayerPrefs.GetInt(NewMissionCountPreference, 0);
        List<Body> destinations = undiscovered.Count == 0 ||
            (discovered.Count > 0 && newMissions >= NewMissionsBetweenRepeats) ? discovered : undiscovered;
        if (destinations.Count == 0)
        {
            _missionPanel?.Hide();
            BeginTakeoff(_byId["Earth"]);
            return;
        }

        Body target = destinations[UnityEngine.Random.Range(0, destinations.Count)];
        _missionTargetId = target.id;
        _missionKind = MissionContent.GetKindPhrase(target.id);
        _missionHints = MissionContent.PickHints(target.id, _hintsShown);
        _missionPanel?.ShowBriefing(_missionKind, _missionHints, AcceptMission);
    }

    /// <summary>
    /// Records the accepted destination for future mission selection, closes the briefing and starts Earth's takeoff.
    /// </summary>
    void AcceptMission()
    {
        if (_flightSequence != FlightSequence.MissionBriefing) return;
        // Advance the repeat schedule only when the player accepts the destination.
        int newMissions = Mathf.Clamp(PlayerPrefs.GetInt(NewMissionCountPreference, 0), 0, NewMissionsBetweenRepeats);
        PlayerPrefs.SetInt(NewMissionCountPreference, CelestialAlbum.IsDiscovered(_missionTargetId) ? 0 :
            Mathf.Min(newMissions + 1, NewMissionsBetweenRepeats));
        PlayerPrefs.SetString(LastMissionTargetPreference, _missionTargetId);
        PlayerPrefs.Save();
        MissionScoreHistory.BeginMission(_missionLevel, _missionTargetId);
        ConfigureMissionAsteroidCrossings();
        _missionPanel?.Hide();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BeginTakeoff(_byId["Earth"]);
    }

    /// <summary>
    /// Queues a fresh mission for the next update.
    /// </summary>
    void StartAnotherMission()
    {
        _restartMissionRequested = true;
    }

    /// <summary>
    /// Restores the ship and camera after the previous mission, returns to Earth and reopens the briefing.
    /// </summary>
    void RestartMissionNow()
    {
        _asteroidResultAt = 0.0;
        _cameraManager?.EndFixedExternalShot();
        _cameraManager?.SetUserCameraSwitchingEnabled(false);
        if (_shipDestroyed && _shipRenderers != null)
        {
            for (int i = 0; i < _shipRenderers.Length; i++)
                if (_shipRenderers[i] != null) _shipRenderers[i].enabled = _shipRendererStates[i];
        }
        _shipDestroyed = false;
        if (_shipBody != null)
        {
            _shipBody.isKinematic = true;   // la nave se mueve con el Transform, no con la física
        }
        _shipController?.SetFlightControlsEnabled(true);
        _lastLandedBodyId = null;
        _hasPreviousShipWorldPosition = false;
        _flightSequence = FlightSequence.FreeFlight;
        PlaceShipAtEarth();
        BeginMissionBriefing();
    }

    /// <summary>
    /// Stops Play Mode in the Unity Editor or quits the built application.
    /// </summary>
    public static void ExitGame()
    {
        MissionScoreHistory.FinishMission(MissionScoreHistory.Outcome.Abandoned, null, 0);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Ends and saves any unfinished mission when the application is closed by the operating system.
    /// </summary>
    void OnApplicationQuit()
    {
        MissionScoreHistory.FinishMission(MissionScoreHistory.Outcome.Abandoned, null, 0);
    }

    /// <summary>
    /// Compares the landing destination to the mission target and displays the outcome and a fact.
    /// </summary>
    void ShowMissionResult(Body arrivedBody)
    {
        if (arrivedBody == null) return;
        _missionSucceeded = arrivedBody.id == _missionTargetId;
        if (_missionSucceeded) CelestialAlbum.Discover(arrivedBody.id);
        var score = MissionScoreHistory.FinishMission(_missionSucceeded ? MissionScoreHistory.Outcome.Success :
            MissionScoreHistory.Outcome.WrongDestination, arrivedBody.id, arrivedBody.moon != null ? 12 : 10);
        string arrivedName = MissionContent.GetName(arrivedBody.id);
        string fact = MissionContent.RandomFact(arrivedBody.id);
        _missionResultHeading = _missionSucceeded ? Localization.Text("MISIÓN COMPLETADA", "MISSION COMPLETE", "MISSIÓ COMPLETADA") :
            Localization.Text("MISIÓN NO COMPLETADA", "MISSION FAILED", "MISSIÓ NO COMPLETADA");
        string headline = _missionSucceeded
            ? string.Format(Localization.Text("¡Objetivo cumplido! Has aterrizado en {0}.", "Objective achieved! You landed on {0}.",
                "Objectiu assolit! Has aterrat a {0}."), arrivedName)
            : string.Format(Localization.Text("Has llegado a {0}, pero la misión era llegar a {1}.",
                "You reached {0}, but the mission destination was {1}.", "Has arribat a {0}, però la destinació de la missió era {1}."),
                arrivedName, MissionContent.GetName(_missionTargetId));
        _missionResultMessage = headline;
        if (_flightStatusPanel != null) _flightStatusPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _missionPanel?.ShowResult(_missionSucceeded, _missionResultHeading, headline,
            Localization.Text("DATO CURIOSO · ", "FUN FACT · ", "DADA CURIOSA · ") + arrivedName.ToUpperInvariant(), fact, StartAnotherMission, ExitGame, score);
    }

    /// <summary>Finds the existing planetary surface texture in the body's prefab for the educational album.</summary>
    public Texture GetAlbumTexture(string id)
    {
        if (!_byId.TryGetValue(id, out Body body) || body.prefab == null) return null;
        foreach (Renderer renderer in body.prefab.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material == null) continue;
                if (material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") is Texture surface) return surface;
                if (material.HasProperty("_MainTex") && material.GetTexture("_MainTex") is Texture texture) return texture;
            }
        }
        return null;
    }

    /// <summary>
    /// Updates cinematic flight, positions visible celestial bodies and asteroid fields, and synchronizes any origin shift.
    /// </summary>
    void LateUpdate()
    {
        SanitizeShipTransform();
        double t = Time.timeAsDouble;
        ComputeUniverse(_startDays + t * _planetTimeScale / 86400.0,
                        _startDays + t * _moonTimeScale / 86400.0);

        // En vuelo libre el recentrado lo hace Update. Aquí solo se recentra con la nave
        // cinemática (briefing, despegue, aterrizaje) y ANTES de colocarla, para que su
        // posición ya use el origen nuevo.
        bool shiftedOrigin = _flightSequence != FlightSequence.FreeFlight && ShiftOriginIfNeeded();

        if (_flightSequence == FlightSequence.MissionBriefing)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ForceFollowCamera();
        }
        else if (_flightSequence == FlightSequence.Takeoff || _flightSequence == FlightSequence.Landing)
        {
            UpdateFlightSequence();
            if (_flightSequence == FlightSequence.FreeFlight)
                shiftedOrigin |= ShiftOriginIfNeeded();
            // CameraManager.Start can run after SolarSystemManager.Start and
            // reset the shot to the cockpit. Reassert the external cinematic view.
            if (_flightSequence == FlightSequence.Takeoff)
                ForceFollowCamera();
        }
        else if (_flightSequence == FlightSequence.MissionComplete)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ForceFollowCamera();
        }

        double sx = _ox + _ship.position.x;
        double sy = _oy + _ship.position.y;
        double sz = _oz + _ship.position.z;

        foreach (AsteroidZone zone in _asteroidZones)
        {
            Vector3 center = BodyScenePosition(zone.center);
            Vector3 shipRelative = _ship.position - center;
            bool visible = zone.isBelt ? DistanceFromAsteroids(zone, _ship.position) < BeltVisibleDistance :
                shipRelative.sqrMagnitude < SaturnRingVisibleDistance * SaturnRingVisibleDistance;
            zone.field.gameObject.SetActive(visible);
            if (visible)
            {
                zone.field.transform.position = center;
                zone.field.UpdateVisibleRocks(shipRelative);
            }
        }

        foreach (Body b in _bodies)
        {
            if (b.prefab == null) continue;

            double dx = b.x - sx, dy = b.y - sy, dz = b.z - sz;
            if (!IsFinite(dx) || !IsFinite(dy) || !IsFinite(dz) ||
                !IsFinite(b.diameterUnits) || b.diameterUnits <= 0.0)
            {
                if (b.instance != null) b.instance.SetActive(false);
                if (!b.invalidPositionLogged)
                {
                    Debug.LogError("SolarSystemManager: posición o tamaño no finito para " + b.id + "; se oculta para evitar corromper sus bounds.");
                    b.invalidPositionLogged = true;
                }
                continue;
            }
            double dist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (b.id == "Sun")
            {
                UpdateSunDisplay(b, dist, dx, dy, dz);
                continue;
            }
            double show = b.diameterUnits * DisplayScale(b) * _showFactor;
            if (b.moon != null)
                show = Math.Max(show, b.moon.OrbitKm * SolarSystemData.KmToUnits * SolarSystemData.MoonOrbitScale * 2.0);
            show = Math.Min(show, _maxVisibleDistance);

            bool visible = b.instance != null && b.instance.activeSelf;
            if (!visible && dist < show) Show(b);
            else if (visible && dist > show * 1.1) b.instance.SetActive(false);

            if (b.instance != null && b.instance.activeSelf)
            {
                double px = b.x - _ox, py = b.y - _oy, pz = b.z - _oz;
                if (!IsFinite(px) || !IsFinite(py) || !IsFinite(pz) ||
                    Math.Abs(px) > float.MaxValue || Math.Abs(py) > float.MaxValue || Math.Abs(pz) > float.MaxValue)
                {
                    b.instance.SetActive(false);
                    Debug.LogError("SolarSystemManager: coordenadas fuera del rango de Unity para " + b.id + "; se oculta el cuerpo.");
                    continue;
                }
                b.instance.transform.position = new Vector3((float)px, (float)py, (float)pz);
                UpdateBodySunlight(b);
            }
        }

        // Sync after the ship and all celestial transforms have been updated,
        // so physics never processes a frame with mixed pre/post-shift bounds.
        if (shiftedOrigin) Physics.SyncTransforms();
    }

    /// <summary>
    /// Keeps the textured solar sphere within the camera range and gives it a minimum angular diameter at the outer planets.
    /// </summary>
    void UpdateSunDisplay(Body sun, double distance, double dx, double dy, double dz)
    {
        if (sun.instance == null || !sun.instance.activeSelf) Show(sun);

        double scale = distance > SunRenderDistance ? SunRenderDistance / distance : 1.0;
        double renderDistance = distance * scale;
        double radius = GetDisplayedRadius(sun) * scale;
        double minimumRadius = renderDistance * Math.Sin(SunMinimumAngularDiameter * 0.5);
        sun.instance.transform.position = _ship.position +
            new Vector3((float)(dx * scale), (float)(dy * scale), (float)(dz * scale));
        sun.instance.transform.localScale = Vector3.one * (float)(2.0 * Math.Max(radius, minimumRadius));
        if (sun.solarGlow != null && distance > 0.0)
        {
            Vector3 direction = new Vector3((float)(dx / distance), (float)(dy / distance), (float)(dz / distance));
            sun.solarGlow.rotation = Quaternion.FromToRotation(Vector3.forward, direction);
        }
    }

    /// <summary>
    /// Sets the direction from the body toward the real Sun for its surface shaders, independently of the floating origin.
    /// </summary>
    void UpdateBodySunlight(Body body)
    {
        if (body.surfaceRenderers == null || !_byId.TryGetValue("Sun", out Body sun)) return;
        double dx = sun.x - body.x;
        double dy = sun.y - body.y;
        double dz = sun.z - body.z;
        double distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (distance <= 0.0) return;

        Vector4 direction = new Vector4((float)(dx / distance), (float)(dy / distance), (float)(dz / distance), 1f);
        if (_solarLightingProperties == null) _solarLightingProperties = new MaterialPropertyBlock();
        foreach (Renderer surface in body.surfaceRenderers)
        {
            if (surface == null) continue;
            surface.GetPropertyBlock(_solarLightingProperties);
            _solarLightingProperties.SetVector(SolarDirectionId, direction);
            surface.SetPropertyBlock(_solarLightingProperties);
        }
    }
    /// <summary>
    /// Instantiates a celestial body's display prefab on first use, configures its scale and trigger colliders, and activates it.
    /// </summary>
    void Show(Body b)
    {
        if (b.instance == null)
        {
            b.instance = Instantiate(b.prefab, transform);
            b.instance.name = b.id;
            if (b.id == "Earth") b.instance.transform.rotation = _earthSurfaceRotation;
            b.surfaceRenderers = b.instance.GetComponentsInChildren<Renderer>(true);
            if (b.id == "Sun") b.solarGlow = b.instance.transform.Find("Solar Glow");
            float displayScale = DisplayScale(b);
            b.instance.transform.localScale = Vector3.one * (float)b.diameterUnits * displayScale;
            b.surfaceMesh = CelestialShape.Create(b.id, (float)(b.diameterUnits / SolarSystemData.KmToUnits));
            if (b.surfaceMesh != null && b.instance.TryGetComponent(out MeshFilter surface))
                surface.sharedMesh = b.surfaceMesh;
            if (displayScale > 1f)
            {
                SphereCollider collider = b.instance.GetComponent<SphereCollider>();
                if (collider != null)
                {
                    if (b.surfaceMesh != null)
                    {
                        Vector3 extents = b.surfaceMesh.bounds.extents;
                        collider.radius = Mathf.Max(extents.x, Mathf.Max(extents.y, extents.z));
                    }
                    collider.radius /= displayScale;
                }
            }
            foreach (Collider bodyCollider in b.instance.GetComponentsInChildren<Collider>(true))
                if (bodyCollider != null) bodyCollider.isTrigger = true;
            b.instance.hideFlags |= HideFlags.HideInHierarchy;
        }
        b.instance.SetActive(true);
    }

    /// <summary>
    /// Repositions the ship and camera setup near the scene origin when the ship exceeds the recentering threshold.
    /// </summary>
    bool ShiftOriginIfNeeded()
    {
        if (_ship == null) return false;

        Vector3 d = _ship.position;
        float threshold = Mathf.Min(_shiftThreshold, MaxFloatingOriginRadius);
        if (d.sqrMagnitude < threshold * threshold) return false;

        _ox += d.x; _oy += d.y; _oz += d.z;
        // La nave es cinemática y se mueve con el Transform: se desplaza el Transform y el cuerpo a la vez.
        _ship.position -= d;
        if (_shipBody != null) _shipBody.position = _ship.position;
        // Tell Cinemachine the target teleported so its damping history moves
        // with the floating origin instead of pulling the camera across the scene.
        CinemachineCore.OnTargetObjectWarped(_ship, -d);
        if (_shiftWithShip != null)
            foreach (Transform tr in _shiftWithShip)
                if (tr != null && tr != _ship) tr.position -= d;
        _cameraManager?.ShiftTakeoffCameraOrigin(-d);
        return true;
    }

    /// <summary>
    /// Repairs invalid ship positions or rotations before propagating them to the simulation and cameras.
    /// </summary>
    void SanitizeShipTransform()
    {
        if (_ship == null) return;

        Vector3 p = _ship.position;
        if (!IsFinite(p.x) || !IsFinite(p.y) || !IsFinite(p.z))
        {
            Debug.LogError("SolarSystemManager: la posición de la nave dejó de ser finita; se recoloca en el origen.");
            if (_shipBody != null)
            {
                _shipBody.position = Vector3.zero;
                if (!_shipBody.isKinematic)
                {
                    _shipBody.linearVelocity = Vector3.zero;
                    _shipBody.angularVelocity = Vector3.zero;
                }
            }
            else _ship.position = Vector3.zero;
        }

        Quaternion q = _ship.rotation;
        if (!IsFinite(q.x) || !IsFinite(q.y) || !IsFinite(q.z) || !IsFinite(q.w))
        {
            Debug.LogError("SolarSystemManager: la rotación de la nave dejó de ser finita; se restablece.");
            _ship.rotation = Quaternion.identity;
            if (_shipBody != null && !_shipBody.isKinematic) _shipBody.angularVelocity = Vector3.zero;
        }
    }

    /// <summary>
    /// Checks whether a double-precision value is neither NaN nor infinite.
    /// </summary>
    static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>
    /// Checks whether a single-precision value is neither NaN nor infinite.
    /// </summary>
    static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public struct RadarContact
    {
        public Vector2 position;   // dentro del círculo unidad; (0,1) = justo delante de la nave
        public float elevation;    // -1..1 (por debajo / por encima del plano de la nave)
        public float size;         // tamaño del punto en píxeles de referencia
        public Color color;
        public bool isSun;
        public string label;       // nombre corto del cuerpo
        public bool showLabel;
        public double distanceUnits;
    }

    public float RadarRangeAu => _radarRangeAu;
    public float LocalRadarRangeAu => Mathf.Min(Mathf.Max(0.001f, _radarLocalRangeAu), Mathf.Max(0.1f, _radarRangeAu) * 0.1f);

    /// <summary>
    /// Converts a normalized radar ring radius to the corresponding distance in astronomical units.
    /// </summary>
    /// <param name="fraction">The normalized position of the ring, measured from the center of the radar.</param>
    /// <returns>The represented distance in astronomical units.</returns>
    public float GetRadarRingAu(float fraction, bool local = false, float rangeOverrideAu = 0f)
    {
        double range = rangeOverrideAu > 0f ? rangeOverrideAu : local ? LocalRadarRangeAu : Math.Max(0.1f, _radarRangeAu);
        double near = local ? Math.Min(0.003, range * 0.2) : Math.Max(0.001, _radarNearAu);
        return (float)(near * (Math.Exp(fraction * Math.Log(1.0 + range / near)) - 1.0));
    }

    /// <summary>
    /// Replaces the supplied list with radar contacts positioned relative to the ship and scaled to the radar range.
    /// </summary>
    /// <param name="contacts">The reusable list to clear and populate.</param>
    public void FillRadarContacts(List<RadarContact> contacts, bool local = false, float rangeOverrideAu = 0f)
    {
        contacts.Clear();
        if (_ship == null || _bodies.Count == 0) return;

        double shipX = _ox + _ship.position.x;
        double shipY = _oy + _ship.position.y;
        double shipZ = _oz + _ship.position.z;
        double radarRange = (rangeOverrideAu > 0f ? rangeOverrideAu : local ? LocalRadarRangeAu : Math.Max(0.1f, _radarRangeAu)) * SolarSystemData.AuToUnits;
        Quaternion worldToShip = Quaternion.Inverse(_flattenSystem ? Quaternion.Euler(0f, _ship.eulerAngles.y, 0f) : _ship.rotation);

        foreach (Body body in _bodies)
        {
            if (body.planet == null && body.moon == null && body.id != "Sun") continue;
            if (local && body.prefab == null) continue;
            double dx = body.x - shipX;
            double dy = body.y - shipY;
            double dz = body.z - shipZ;
            double distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (distance < 1.0) continue;
            bool outOfRange = distance > radarRange;
            if (outOfRange && (local || body.moon != null)) continue;

            Vector3 u = worldToShip * new Vector3((float)(dx / distance), (float)(dy / distance), (float)(dz / distance));
            float radarDistance = GetRadarMapDistance(distance, radarRange, 1f, local);
            Color color = GetRadarBodyColor(body);
            if (outOfRange) color.a = 0.45f;
            contacts.Add(new RadarContact
            {
                position = new Vector2(u.x, u.z) * radarDistance,
                elevation = Mathf.Clamp(u.y, -1f, 1f),
                size = local && body.moon != null ? 6f : GetRadarDotSize(body),
                color = color,
                isSun = body.id == "Sun",
                label = body.id == "Sun" ? Localization.Text("Sol", "Sun", "Sol") : MissionContent.GetShortName(body.id),
                showLabel = local || body.moon == null,
                distanceUnits = distance
            });
        }
        if (local) contacts.Sort((a, b) => a.distanceUnits.CompareTo(b.distanceUnits));
    }

    /// <summary>
    /// Lazily creates reusable textures and styles for the radar and map display.
    /// </summary>
    void EnsureMapGuiResources()
    {
        if (_mapDotTexture == null)
        {
            const int textureSize = 32;
            _mapDotTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "Solar system map dot",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[textureSize * textureSize];
            for (int py = 0; py < textureSize; py++)
            for (int px = 0; px < textureSize; px++)
            {
                float dx = (px + 0.5f - textureSize * 0.5f) / (textureSize * 0.5f);
                float dy = (py + 0.5f - textureSize * 0.5f) / (textureSize * 0.5f);
                float alpha = Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * textureSize * 0.5f);
                pixels[py * textureSize + px] = new Color(1f, 1f, 1f, alpha);
            }
            _mapDotTexture.SetPixels(pixels);
            _mapDotTexture.Apply();
        }

        if (_radarBackgroundTexture == null)
        {
            const int textureSize = 256;
            _radarBackgroundTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "Navigation radar background",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[textureSize * textureSize];
            for (int py = 0; py < textureSize; py++)
            for (int px = 0; px < textureSize; px++)
            {
                float dx = (px + 0.5f - textureSize * 0.5f) / (textureSize * 0.5f);
                float dy = (py + 0.5f - textureSize * 0.5f) / (textureSize * 0.5f);
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                Color pixel = Color.clear;
                if (radius <= 1f)
                {
                    pixel = new Color(0.02f, 0.09f, 0.12f, 0.72f);
                    float ringDistance = Mathf.Min(Mathf.Abs(radius - 1f),
                        Mathf.Min(Mathf.Abs(radius - 0.66f), Mathf.Abs(radius - 0.33f)));
                    if (ringDistance < 0.012f || Mathf.Abs(dx) < 0.004f || Mathf.Abs(dy) < 0.004f)
                        pixel = new Color(0.2f, 0.7f, 0.78f, 0.45f);
                }
                pixels[py * textureSize + px] = pixel;
            }
            _radarBackgroundTexture.SetPixels(pixels);
            _radarBackgroundTexture.Apply();
        }

        if (_mapLabelStyle == null)
            _mapLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.MiddleLeft };
        if (_mapHeaderStyle == null)
            _mapHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        if (_missionTitleStyle == null)
            _missionTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.35f, 0.86f, 1f) }
            };
        if (_missionBodyStyle == null)
            _missionBodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true,
                normal = { textColor = new Color(0.9f, 0.94f, 1f) }
            };
        if (_missionButtonStyle == null)
            _missionButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };
    }

    /// <summary>
    /// Draws a tinted map marker centered at the specified point.
    /// </summary>
    void DrawMapDot(Vector2 point, float size, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(point.x - size * 0.5f, point.y - size * 0.5f, size, size), _mapDotTexture);
    }

    /// <summary>
    /// Chooses the radar marker size for the specified celestial body.
    /// </summary>
    static float GetRadarDotSize(Body body)
    {
        if (body.id == "Sun") return 24f;
        if (body.moon != null) return 3.5f;
        double earthDiameterUnits = 12742.0 * SolarSystemData.KmToUnits;
        return Mathf.Clamp(6f * Mathf.Sqrt((float)(body.diameterUnits / earthDiameterUnits)), 3f, 14f);
    }

    /// <summary>
    /// Chooses the radar marker color for the specified celestial body.
    /// </summary>
    static Color GetRadarBodyColor(Body body)
    {
        if (body.id == "Sun") return new Color(1f, 0.72f, 0.12f, 1f);
        if (body.moon != null) return new Color(0.78f, 0.86f, 0.93f, 1f);
        return GetMapPlanetColor(body.id);
    }

    /// <summary>
    /// Returns a deterministic unit direction for placing an overlapping contact on the radar.
    /// </summary>
    static Vector2 GetStableRadarDirection(string bodyId)
    {
        int angleIndex = 17;
        if (bodyId != null)
            foreach (char character in bodyId) angleIndex = (angleIndex * 31 + character) % 360;
        float angle = angleIndex * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    // Escala continua y creciente: r = R * ln(1 + d/d0) / ln(1 + Dmax/d0).
    // Para d << d0 es prácticamente lineal (proporción real cerca de la nave); para d >> d0
    // crece de forma logarítmica, así que lo lejano se "encoge" sin salirse del radar.
    /// <summary>
    /// Maps distance to a radar radius using a linear near range and logarithmic compression farther away.
    /// </summary>
    float GetRadarMapDistance(double distance, double radarRange, float mapRadius, bool local = false)
    {
        double near = local ? Math.Min(0.003 * SolarSystemData.AuToUnits, radarRange * 0.2) : Math.Max(0.001, _radarNearAu) * SolarSystemData.AuToUnits;
        double clamped = Math.Min(distance, radarRange);
        double fraction = Math.Log(1.0 + clamped / near) / Math.Log(1.0 + radarRange / near);
        return (float)(fraction * mapRadius);
    }

    /// <summary>
    /// Returns the display color associated with a celestial body identifier.
    /// </summary>
    static Color GetMapPlanetColor(string id)
    {
        switch (id)
        {
            case "Mercury": return new Color(0.68f, 0.62f, 0.56f);
            case "Venus": return new Color(0.96f, 0.72f, 0.35f);
            case "Earth": return new Color(0.18f, 0.58f, 1f);
            case "Mars": return new Color(0.93f, 0.31f, 0.19f);
            case "Jupiter": return new Color(0.84f, 0.57f, 0.34f);
            case "Saturn": return new Color(0.91f, 0.79f, 0.48f);
            case "Uranus": return new Color(0.42f, 0.85f, 0.86f);
            case "Neptune": return new Color(0.25f, 0.42f, 0.96f);
            case "Ceres": return new Color(0.7f, 0.7f, 0.72f);
            case "Eris": return new Color(0.88f, 0.9f, 1f);
            case "Haumea": return new Color(0.8f, 0.9f, 0.95f);
            case "Makemake": return new Color(0.82f, 0.5f, 0.38f);
            default: return Color.white;
        }
    }

    /// <summary>
    /// Releases generated radar and map textures using the appropriate Unity destruction method.
    /// </summary>
    void OnDestroy()
    {
        foreach (Body body in _bodies)
        {
            if (body.surfaceMesh == null) continue;
            if (Application.isPlaying) Destroy(body.surfaceMesh);
            else DestroyImmediate(body.surfaceMesh);
        }
        if (Application.isPlaying)
        {
            if (_mapDotTexture != null) Destroy(_mapDotTexture);
            if (_radarBackgroundTexture != null) Destroy(_radarBackgroundTexture);
        }
        else
        {
            if (_mapDotTexture != null) DestroyImmediate(_mapDotTexture);
            if (_radarBackgroundTexture != null) DestroyImmediate(_radarBackgroundTexture);
        }
    }

    /// <summary>
    /// Logs the absolute coordinates of all registered celestial bodies from the editor context menu.
    /// </summary>
    [ContextMenu("Escribir posiciones en la consola")]
    void LogPositions()
    {
        foreach (Body b in _bodies)
            Debug.Log(b.id + ": X=" + b.x.ToString("F0") + "  Y=" + b.y.ToString("F0") + "  Z=" + b.z.ToString("F0"));
    }
}

