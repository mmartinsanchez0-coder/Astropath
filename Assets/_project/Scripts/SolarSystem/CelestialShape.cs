using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds geographic and irregular celestial surfaces with UV coordinates and measured axis proportions.</summary>
public static class CelestialShape
{
    const int LongitudeSteps = 48;
    const int LatitudeSteps = 24;

    /// <summary>
    /// Returns full-axis diameters in kilometres and an artistic surface roughness for selected irregular moons.
    /// </summary>
    static bool TryGetDimensions(string id, out Vector3 axes, out float roughness)
    {
        roughness = 0.10f;
        // NASA Mars/Jovian/Neptunian Satellite Fact Sheets (full axes, with Y as the shortest axis).
        switch (id)
        {
            case "Earth":    axes = Vector3.one * 12742f; roughness = 0f; return true;
            case "Phobos":   axes = new Vector3(26.06f, 18.28f, 22.80f); roughness = 0.09f; return true;
            case "Deimos":   axes = new Vector3(15f, 10.4f, 12.1f); roughness = 0.06f; return true;
            case "Metis":    axes = new Vector3(60f, 34f, 40f); return true;
            case "Adrastea": axes = new Vector3(20f, 14f, 16f); return true;
            case "Amalthea": axes = new Vector3(250f, 128f, 146f); roughness = 0.13f; return true;
            case "Thebe":    axes = new Vector3(116f, 84f, 98f); return true;
            case "Proteus":  axes = new Vector3(440f, 404f, 416f); roughness = 0.12f; return true;
            case "Mimas":    axes = new Vector3(416f, 382f, 394f); roughness = 0f; return true;
            case "Tethys":   axes = new Vector3(1076f, 1052f, 1056f); roughness = 0f; return true;
            default:         axes = Vector3.one; return false;
        }
    }

    /// <summary>Returns the vertical-to-horizontal ratio used to approximate the body's shape in album previews.</summary>
    public static float AlbumAspectRatio(string id)
    {
        if (id == "Haumea") return 0.6286765f / 1.4227941f;
        return TryGetDimensions(id, out Vector3 axes, out _) ? axes.y / axes.x : 1f;
    }

    /// <summary>
    /// Builds a low-polygon UV-mapped mesh whose full local bounds match the physical axes divided by the nominal diameter.
    /// </summary>
    /// <param name="id">The body identifier used by the orbital catalog.</param>
    /// <param name="diameterKm">The mean physical diameter used for the body's root scale.</param>
    public static Mesh Create(string id, float diameterKm)
    {
        if (!TryGetDimensions(id, out Vector3 axes, out float roughness) || diameterKm <= 0f)
            return null;

        bool geographic = id == "Earth";
        int longitudeSteps = geographic ? 96 : LongitudeSteps;
        int latitudeSteps = geographic ? 48 : LatitudeSteps;
        int stride = longitudeSteps + 1;
        var vertices = new Vector3[(latitudeSteps + 1) * stride];
        var uv = new Vector2[vertices.Length];
        var triangles = new List<int>(longitudeSteps * latitudeSteps * 6);
        float seed = 0f;
        foreach (char character in id) seed = (seed * 31f + character) % 97f;

        Vector3 min = Vector3.one * float.PositiveInfinity;
        Vector3 max = Vector3.one * float.NegativeInfinity;
        for (int latitude = 0; latitude <= latitudeSteps; latitude++)
        {
            float v = latitude / (float)latitudeSteps;
            float theta = v * Mathf.PI;
            for (int longitude = 0; longitude <= longitudeSteps; longitude++)
            {
                float u = longitude / (float)longitudeSteps;
                float phi = (longitude == longitudeSteps ? 0f : u) * 2f * Mathf.PI;
                Vector3 direction = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi),
                    Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                if (geographic) direction = GeographicDirection(90f - v * 180f, (longitude == longitudeSteps ? 0f : u) * 360f - 180f);
                if (latitude == 0) direction = Vector3.up;
                else if (latitude == latitudeSteps) direction = Vector3.down;

                float relief = roughness > 0f ? SurfaceRelief(direction, seed) : 0f;
                Vector3 vertex = direction * (0.5f * (1f + roughness * relief));
                int index = latitude * stride + longitude;
                vertices[index] = vertex;
                uv[index] = new Vector2(u, 1f - v);
                min = Vector3.Min(min, vertex);
                max = Vector3.Max(max, vertex);

                if (latitude == latitudeSteps || longitude == longitudeSteps) continue;
                int below = index + stride;
                if (latitude != 0)
                {
                    triangles.Add(index); triangles.Add(index + 1); triangles.Add(below);
                }
                if (latitude != latitudeSteps - 1)
                {
                    triangles.Add(index + 1); triangles.Add(below + 1); triangles.Add(below);
                }
            }
        }

        // Preserve the measured full axes even after adding relief.
        Vector3 span = max - min;
        Vector3 center = (min + max) * 0.5f;
        Vector3 scale = new Vector3(axes.x / (diameterKm * span.x),
            axes.y / (diameterKm * span.y), axes.z / (diameterKm * span.z));
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = Vector3.Scale(vertices[i] - center, scale);

        Mesh mesh = new Mesh { name = id + " surface" };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        SmoothUvSeams(mesh, stride, longitudeSteps, latitudeSteps);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>
    /// Converts geographic latitude and east longitude into a unit direction matching the equirectangular Earth texture.
    /// </summary>
    public static Vector3 GeographicDirection(float latitudeDegrees, float longitudeDegrees)
    {
        float latitude = latitudeDegrees * Mathf.Deg2Rad;
        float longitude = longitudeDegrees * Mathf.Deg2Rad;
        return new Vector3(-Mathf.Cos(latitude) * Mathf.Sin(longitude), Mathf.Sin(latitude),
            Mathf.Cos(latitude) * Mathf.Cos(longitude)).normalized;
    }
    /// <summary>
    /// Samples deterministic multi-axis noise, avoiding a discontinuity at the texture seam.
    /// </summary>
    static float SurfaceRelief(Vector3 direction, float seed)
    {
        float broad = (Mathf.PerlinNoise(seed + direction.x * 2.8f, direction.y * 2.8f) +
            Mathf.PerlinNoise(seed + direction.y * 3.2f, direction.z * 3.2f) +
            Mathf.PerlinNoise(seed + direction.z * 3.5f, direction.x * 3.5f)) / 3f;
        float fine = Mathf.PerlinNoise(seed + direction.x * 8f, direction.z * 8f + direction.y * 4f);
        return (broad * 0.75f + fine * 0.25f - 0.5f) * 2f;
    }

    /// <summary>
    /// Averages normals at the duplicated longitude seam and poles of the UV sphere.
    /// </summary>
    static void SmoothUvSeams(Mesh mesh, int stride, int longitudeSteps, int latitudeSteps)
    {
        Vector3[] normals = mesh.normals;
        for (int latitude = 1; latitude < latitudeSteps; latitude++)
        {
            int first = latitude * stride;
            int last = first + longitudeSteps;
            Vector3 normal = (normals[first] + normals[last]).normalized;
            normals[first] = normals[last] = normal;
        }

        for (int pole = 0; pole <= latitudeSteps; pole += latitudeSteps)
        {
            int start = pole * stride;
            Vector3 normal = Vector3.zero;
            for (int j = 0; j < stride; j++) normal += normals[start + j];
            normal.Normalize();
            for (int j = 0; j < stride; j++) normals[start + j] = normal;
        }
        mesh.normals = normals;
    }
}
