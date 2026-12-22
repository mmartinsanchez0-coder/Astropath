using System.Collections.Generic;
using UnityEngine;

public class AsteroidField : MonoBehaviour
{
    [SerializeField, Min(1)] private int _asteroidCount = 500;
    [SerializeField, Min(1f)] private float _radius = 300f;
    [SerializeField, Min(1f)] private float _maxScale = 5f;
    [SerializeField] private List<GameObject> _asteroidPrefab;

    const int BandCount = 3;
    const float VisibleDistance = 6000f;
    const float UnloadDistance = 6800f;
    const int DistantVerticesPerRock = 6;

    sealed class Rock
    {
        public GameObject prefab;
        public GameObject instance;
        public Vector3 position;
        public Quaternion rotation;
        public float scale;
        public float radius;
        public Vector3 collisionCenter;
        public Vector3 collisionExtents;
        public bool destroyed;
        public int sector;
    }

    readonly List<Rock> _rocks = new List<Rock>();
    Mesh _ringMesh;
    Vector3[] _ringVertices;
    bool _managed;
    int _sectorCount;
    int _currentSector = -1;
    public float HalfWidth { get; private set; }

    public float Radius => _radius;

    /// <summary>
    /// Builds and spawns the rocks for a standalone field. Managed fields are configured by the solar-system manager.
    /// </summary>
    void Start()
    {
        if (_managed) return;

        BuildRing(_radius, _asteroidCount, _radius * 0.08f, _maxScale);
        foreach (Rock rock in _rocks)
            Spawn(rock);
    }

    /// <summary>
    /// Builds Saturn's three asteroid bands and creates their distant mesh.
    /// </summary>
    /// <param name="radius">The radius of the middle band in Unity units.</param>
    public void ConfigureSaturnRing(float radius)
    {
        _managed = true;
        HalfWidth = 850f;
        float circumference = 2f * Mathf.PI * radius;
        BuildRing(radius, Mathf.CeilToInt(circumference / 320f) * BandCount, 600f, 145f,
            minRockRadius: 85f);
        BuildDistantRing();
    }

    /// <summary>
    /// Configures the radius, width and sector count of a streamed asteroid belt band.
    /// </summary>
    /// <param name="radius">The distance from the Sun to the middle of this belt band in Unity units.</param>
    public void ConfigureBeltBand(float radius)
    {
        _managed = true;
        _radius = radius;
        HalfWidth = 1100f;
        _sectorCount = Mathf.CeilToInt(2f * Mathf.PI * radius / 2400f);
    }

    /// <summary>
    /// Loads the seven sectors around the ship and discards sectors outside that window.
    /// </summary>
    void PrepareBeltSectors(Vector3 relativePosition)
    {
        if (_sectorCount == 0) return;
        float fraction = Mathf.Repeat(Mathf.Atan2(relativePosition.z, relativePosition.x) / (2f * Mathf.PI), 1f);
        int center = Mathf.Min(_sectorCount - 1, (int)(fraction * _sectorCount));
        if (center == _currentSector) return;
        _currentSector = center;

        for (int i = _rocks.Count - 1; i >= 0; i--)
        {
            Rock rock = _rocks[i];
            int distance = Mathf.Abs(rock.sector - center);
            if (Mathf.Min(distance, _sectorCount - distance) <= 3) continue;
            if (rock.instance != null) Destroy(rock.instance);
            _rocks.RemoveAt(i);
        }

        for (int offset = -3; offset <= 3; offset++)
        {
            int sector = (center + offset + _sectorCount) % _sectorCount;
            if (!_rocks.Exists(rock => rock.sector == sector))
                BuildRing(_radius, 18, 780f, 155f, sector, 90f);
        }
    }

    /// <summary>
    /// Generates deterministic rock positions, rotations and sizes for a ring or an individual belt sector.
    /// </summary>
    void BuildRing(float radius, int count, float bandSpacing, float maxRockRadius, int sector = 0,
        float minRockRadius = 0f)
    {
        var prefabs = new List<GameObject>();
        var meshRadii = new List<float>();
        var meshBounds = new List<Bounds>();
        if (_asteroidPrefab != null)
        {
            foreach (GameObject prefab in _asteroidPrefab)
            {
                if (prefab == null || !prefab.TryGetComponent(out MeshFilter filter) ||
                    filter.sharedMesh == null || !prefab.TryGetComponent<MeshRenderer>(out _))
                    continue;

                Bounds bounds = filter.sharedMesh.bounds;
                float meshRadius = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
                if (meshRadius <= 0f) continue;

                prefabs.Add(prefab);
                meshRadii.Add(meshRadius);
                meshBounds.Add(bounds);
            }
        }

        if (prefabs.Count == 0)
        {
            Debug.LogWarning("AsteroidField requires at least one asteroid prefab with a mesh.", this);
            return;
        }

        _radius = radius;
        var random = new System.Random(163 + sector);
        int sectors = Mathf.Max(1, _sectorCount);
        int rocksPerBand = Mathf.CeilToInt((float)count / BandCount);
        for (int i = 0; i < count; i++)
        {
            int band = i % BandCount;
            float angleFraction = (i / BandCount + band / (float)BandCount + (float)random.NextDouble() * 0.65f)
                / rocksPerBand;
            float angle = (sector + angleFraction) * (2f * Mathf.PI / sectors);
            float distance = radius + (band - 1) * bandSpacing + Jitter(random, bandSpacing * 0.35f);
            float size = (float)random.NextDouble();
            float rockRadius = minRockRadius > 0f
                ? Mathf.Lerp(minRockRadius, maxRockRadius, size)
                : maxRockRadius * Mathf.Lerp(0.14f, 1f, size * size);
            int prefabIndex = random.Next(prefabs.Count);
            Vector3 position = new Vector3(Mathf.Cos(angle) * distance, Jitter(random, bandSpacing * 0.08f),
                Mathf.Sin(angle) * distance);
            Quaternion rotation = Quaternion.Euler(Jitter(random, 180f), Jitter(random, 180f), Jitter(random, 180f));
            float scale = rockRadius / meshRadii[prefabIndex];
            Bounds bounds = meshBounds[prefabIndex];
            _rocks.Add(new Rock
            {
                prefab = prefabs[prefabIndex],
                position = position,
                rotation = rotation,
                scale = scale,
                radius = rockRadius,
                collisionCenter = position + rotation * (bounds.center * scale),
                collisionExtents = bounds.extents * (scale * 0.85f),
                sector = sector
            });
        }
    }

    /// <summary>
    /// Samples a random value between the negative and positive extent.
    /// </summary>
    static float Jitter(System.Random random, float extent)
    {
        return ((float)random.NextDouble() * 2f - 1f) * extent;
    }

    /// <summary>
    /// Combines simplified rock shapes into a single mesh for the distant view of Saturn's ring.
    /// </summary>
    void BuildDistantRing()
    {
        if (_rocks.Count == 0) return;

        var directions = new[] { Vector3.up, Vector3.down, Vector3.right, Vector3.forward,
            Vector3.left, Vector3.back };
        var faces = new[] { 0, 3, 2, 0, 4, 3, 0, 5, 4, 0, 2, 5,
            1, 2, 3, 1, 3, 4, 1, 4, 5, 1, 5, 2 };
        _ringVertices = new Vector3[_rocks.Count * DistantVerticesPerRock];
        var triangles = new int[_rocks.Count * faces.Length];

        // Keep the complete ring visible from orbit with one mesh. The larger,
        // detailed prefab covers its low-poly counterpart near the ship.
        for (int rockIndex = 0; rockIndex < _rocks.Count; rockIndex++)
        {
            Rock rock = _rocks[rockIndex];
            int vertexStart = rockIndex * DistantVerticesPerRock;
            for (int i = 0; i < directions.Length; i++)
                _ringVertices[vertexStart + i] = rock.position + rock.rotation * directions[i] * rock.radius * 0.4f;
            for (int i = 0; i < faces.Length; i++)
                triangles[rockIndex * faces.Length + i] = vertexStart + faces[i];
        }

        _ringMesh = new Mesh { name = "Saturn ring distant rocks" };
        if (_ringVertices.Length > ushort.MaxValue)
            _ringMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        _ringMesh.MarkDynamic();
        _ringMesh.vertices = _ringVertices;
        _ringMesh.triangles = triangles;
        _ringMesh.RecalculateNormals();
        gameObject.AddComponent<MeshFilter>().sharedMesh = _ringMesh;
        MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = _rocks[0].prefab.GetComponent<MeshRenderer>().sharedMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>
    /// Spawns a detailed rock at its stored local pose. Managed fields use only the visual mesh because TryHit handles collisions.
    /// </summary>
    void Spawn(Rock rock)
    {
        if (_managed)
        {
            MeshRenderer source = rock.prefab.GetComponent<MeshRenderer>();
            rock.instance = new GameObject(rock.prefab.name);
            int asteroidLayer = LayerMask.NameToLayer("Asteroid");
            rock.instance.layer = asteroidLayer >= 0 ? asteroidLayer : rock.prefab.layer;
            rock.instance.transform.SetParent(transform, false);
            rock.instance.AddComponent<MeshFilter>().sharedMesh = rock.prefab.GetComponent<MeshFilter>().sharedMesh;
            MeshRenderer renderer = rock.instance.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            renderer.lightProbeUsage = source.lightProbeUsage;
            renderer.reflectionProbeUsage = source.reflectionProbeUsage;
            renderer.renderingLayerMask = source.renderingLayerMask;
        }
        else
        {
            rock.instance = Instantiate(rock.prefab, transform);
            if (rock.instance.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
        }

        rock.instance.transform.SetLocalPositionAndRotation(rock.position, rock.rotation);
        rock.instance.transform.localScale = Vector3.one * rock.scale;
    }

    /// <summary>
    /// Spawns nearby detailed rocks and unloads more distant ones using separate distance thresholds.
    /// </summary>
    /// <param name="shipLocalPosition">The ship's position relative to the field center.</param>
    public void UpdateVisibleRocks(Vector3 shipLocalPosition)
    {
        PrepareBeltSectors(shipLocalPosition);
        foreach (Rock rock in _rocks)
        {
            if (rock.destroyed) continue;

            float distanceSquared = (rock.position - shipLocalPosition).sqrMagnitude;
            if (rock.instance == null && distanceSquared < VisibleDistance * VisibleDistance)
                Spawn(rock);
            else if (rock.instance != null && distanceSquared > UnloadDistance * UnloadDistance)
            {
                Destroy(rock.instance);
                rock.instance = null;
            }
        }
    }

    /// <summary>
    /// Sweeps the ship's collision radius along its path, removes the first rock hit and reports the contact position.
    /// </summary>
    /// <param name="start">The path start relative to the field center.</param>
    /// <param name="end">The path end relative to the field center.</param>
    /// <param name="shipRadius">The ship's collision radius in Unity units.</param>
    /// <param name="impact">The first contact position relative to the field center.</param>
    /// <param name="asteroid">The asteroid component on the impacted rock's prefab, when present.</param>
    /// <returns>True if the swept path intersects an intact rock.</returns>
    public bool TryHit(Vector3 start, Vector3 end, float shipRadius, out Vector3 impact, out Asteroid asteroid)
    {
        PrepareBeltSectors(start);
        impact = default;
        asteroid = null;
        Vector3 path = end - start;
        float length = path.magnitude;
        Vector3 direction = length > 0f ? path / length : Vector3.zero;
        int closestIndex = -1;
        float closestDistance = float.PositiveInfinity;
        Camera flightCamera = Camera.main;

        // Only rendered obstacles can cause a crash. Sweep the entire movement segment
        // against their rotated mesh bounds to prevent tunnelling and premature impacts.
        for (int i = 0; i < _rocks.Count; i++)
        {
            Rock rock = _rocks[i];
            if (rock.destroyed || rock.instance == null || !rock.instance.activeInHierarchy) continue;
            if (!TryIntersectRock(rock, start, direction, length, shipRadius, out float entry) ||
                entry >= closestDistance) continue;
            if (!rock.instance.TryGetComponent(out Renderer visual) || !visual.enabled ||
                visual.forceRenderingOff || (flightCamera != null &&
                (flightCamera.cullingMask & (1 << rock.instance.layer)) == 0)) continue;

            closestDistance = entry;
            closestIndex = i;
        }

        if (closestIndex < 0) return false;

        Rock closestRock = _rocks[closestIndex];
        asteroid = closestRock.prefab.GetComponent<Asteroid>();
        closestRock.destroyed = true;
        if (closestRock.instance != null) Destroy(closestRock.instance);
        if (_ringMesh != null)
        {
            int firstVertex = closestIndex * DistantVerticesPerRock;
            for (int i = 0; i < DistantVerticesPerRock; i++)
                _ringVertices[firstVertex + i] = closestRock.position;
            _ringMesh.SetVertices(_ringVertices);
        }
        impact = start + direction * closestDistance;
        return true;
    }

    /// <summary>
    /// Finds the first contact with an ellipsoid fitted inside the rotated rock mesh, expanded by the ship radius.
    /// </summary>
    static bool TryIntersectRock(Rock rock, Vector3 start, Vector3 direction, float length,
        float shipRadius, out float entry)
    {
        entry = 0f;
        Vector3 axes = rock.collisionExtents + Vector3.one * Mathf.Max(0.01f, shipRadius);
        float radius = Mathf.Max(axes.x, axes.y, axes.z);
        Vector3 offset = start - rock.collisionCenter;
        float nearest = Mathf.Clamp(-Vector3.Dot(offset, direction), 0f, length);
        if ((offset + direction * nearest).sqrMagnitude > radius * radius) return false;

        Quaternion inverse = Quaternion.Inverse(rock.rotation);
        Vector3 reciprocalAxes = new Vector3(1f / axes.x, 1f / axes.y, 1f / axes.z);
        Vector3 localStart = Vector3.Scale(inverse * offset, reciprocalAxes);
        Vector3 localDirection = Vector3.Scale(inverse * direction, reciprocalAxes);
        float c = localStart.sqrMagnitude - 1f;
        if (c <= 0f) return true;
        float a = localDirection.sqrMagnitude;
        if (a <= 0f) return false;
        float b = Vector3.Dot(localStart, localDirection);
        float discriminant = b * b - a * c;
        if (b >= 0f || discriminant < 0f) return false;

        entry = (-b - Mathf.Sqrt(discriminant)) / a;
        return entry >= 0f && entry <= length;
    }

    /// <summary>
    /// Releases the runtime mesh used to display the distant ring.
    /// </summary>
    void OnDestroy()
    {
        if (_ringMesh != null) Destroy(_ringMesh);
    }
}
