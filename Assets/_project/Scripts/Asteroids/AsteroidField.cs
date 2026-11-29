using System.Collections.Generic;
using UnityEngine;

public class AsteroidField : MonoBehaviour
{
    [SerializeField, Min(1)] private int _asteroidCount = 500;
    [SerializeField, Min(1f)] private float _radius = 300f;
    [SerializeField, Min(1f)] private float _maxScale = 5f;
    [SerializeField] private List<GameObject> _asteroidPrefab;

    const int BandCount = 3;
    const float VisibleDistance = 4500f;
    const float UnloadDistance = 5200f;
    const int DistantVerticesPerRock = 6;

    sealed class Rock
    {
        public GameObject prefab;
        public GameObject instance;
        public Vector3 position;
        public Quaternion rotation;
        public float scale;
        public float radius;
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
        BuildRing(radius, Mathf.CeilToInt(circumference / 135f) * BandCount, 600f, 92f);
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
                BuildRing(_radius, 30, 780f, 110f, sector);
        }
    }

    /// <summary>
    /// Generates deterministic rock positions, rotations and sizes for a ring or an individual belt sector.
    /// </summary>
    void BuildRing(float radius, int count, float bandSpacing, float maxRockRadius, int sector = 0)
    {
        var prefabs = new List<GameObject>();
        var meshRadii = new List<float>();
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
            float rockRadius = maxRockRadius * Mathf.Lerp(0.14f, 1f, size * size);
            int prefabIndex = random.Next(prefabs.Count);
            _rocks.Add(new Rock
            {
                prefab = prefabs[prefabIndex],
                position = new Vector3(Mathf.Cos(angle) * distance, Jitter(random, bandSpacing * 0.08f),
                    Mathf.Sin(angle) * distance),
                rotation = Quaternion.Euler(Jitter(random, 180f), Jitter(random, 180f), Jitter(random, 180f)),
                scale = rockRadius / meshRadii[prefabIndex],
                radius = rockRadius,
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
    /// Instantiates a detailed rock at its stored local pose and disables physics contacts for managed fields.
    /// </summary>
    void Spawn(Rock rock)
    {
        rock.instance = Instantiate(rock.prefab, transform);
        rock.instance.transform.SetLocalPositionAndRotation(rock.position, rock.rotation);
        rock.instance.transform.localScale = Vector3.one * rock.scale;
        if (rock.instance.TryGetComponent(out Rigidbody body))
        {
            body.isKinematic = true;
            if (_managed) body.detectCollisions = false;
        }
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

        // Test the whole movement segment, including rocks not yet loaded for rendering.
        for (int i = 0; i < _rocks.Count; i++)
        {
            Rock rock = _rocks[i];
            if (rock.destroyed) continue;

            Vector3 offset = rock.position - start;
            float radius = rock.radius + shipRadius;
            float projection = Vector3.Dot(offset, direction);
            float perpendicularSquared = offset.sqrMagnitude - projection * projection;
            if (perpendicularSquared > radius * radius) continue;

            float halfChord = Mathf.Sqrt(radius * radius - perpendicularSquared);
            float entry = Mathf.Max(0f, projection - halfChord);
            if (projection + halfChord < 0f || entry > length || entry >= closestDistance) continue;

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
    /// Releases the runtime mesh used to display the distant ring.
    /// </summary>
    void OnDestroy()
    {
        if (_ringMesh != null) Destroy(_ringMesh);
    }
}
