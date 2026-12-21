using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Provides the educational album's catalog and stores successfully discovered bodies on the device.</summary>
public static class CelestialAlbum
{
    public sealed class Entry
    {
        public string id;
        public int category;
        public SolarSystemData.Planet planet;
        public SolarSystemData.Moon moon;
    }

    const string DiscoveryPrefix = "Astropath.Discovered.";
    static List<Entry> _catalog;

    /// <summary>
    /// Builds the album from the same mission destinations and physical data used by the game.
    /// </summary>
    public static IReadOnlyList<Entry> Catalog
    {
        get
        {
            if (_catalog != null) return _catalog;
            _catalog = new List<Entry>();
            foreach (var planet in SolarSystemData.Planets)
                if (planet.Id != "Earth" && MissionContent.HasHints(planet.Id))
                    _catalog.Add(new Entry { id = planet.Id, planet = planet, category = MissionContent.IsDwarfPlanet(planet.Id) ? 1 : 0 });
            foreach (var moon in SolarSystemData.Moons)
                if (MissionContent.HasHints(moon.Id))
                    _catalog.Add(new Entry { id = moon.Id, moon = moon, category = 2 });
            return _catalog;
        }
    }

    /// <summary>
    /// Records a successful first visit without changing the original discovery date on subsequent visits.
    /// </summary>
    public static bool Discover(string id)
    {
        if (string.IsNullOrEmpty(id) || IsDiscovered(id)) return false;
        foreach (Entry entry in Catalog)
        {
            if (entry.id != id) continue;
            PlayerPrefs.SetString(DiscoveryPrefix + id, DateTime.UtcNow.ToString("o"));
            PlayerPrefs.Save();
            return true;
        }
        return false;
    }

    /// <summary>Checks whether the player already unlocked a body.</summary>
    public static bool IsDiscovered(string id) => PlayerPrefs.HasKey(DiscoveryPrefix + id);

    /// <summary>Returns the original discovery timestamp for chronological sorting, placing locked bodies last.</summary>
    public static long DiscoveryOrder(string id)
    {
        return DateTime.TryParse(PlayerPrefs.GetString(DiscoveryPrefix + id, ""), out DateTime date)
            ? date.ToUniversalTime().Ticks : long.MaxValue;
    }

    /// <summary>Returns the player's original discovery date using local date formatting.</summary>
    public static string DiscoveryDate(string id)
    {
        return DateTime.TryParse(PlayerPrefs.GetString(DiscoveryPrefix + id, ""), out DateTime date)
            ? date.ToLocalTime().ToString("dd/MM/yyyy") : "—";
    }

    /// <summary>Returns the localized category name used by the album tabs and body details.</summary>
    public static string CategoryName(int category)
    {
        if (category == 0) return Localization.Text("Planetas", "Planets", "Planetes");
        if (category == 1) return Localization.Text("Planetas enanos", "Dwarf planets", "Planetes nans");
        return Localization.Text("Satélites", "Moons", "Satèl·lits");
    }

    /// <summary>Returns the recorded discovery year or period for each body, where a historical date exists.</summary>
    public static string HistoricalDiscovery(string id)
    {
        switch (id)
        {
            case "Mercury": case "Venus": case "Mars": case "Jupiter": case "Saturn": case "Moon":
                return Localization.Text("Antigüedad", "Antiquity", "Antiguitat");
            case "Uranus": return "1781";
            case "Neptune": case "Triton": return "1846";
            case "Ceres": return "1801";
            case "Pluto": return "1930";
            case "Eris": return Localization.Text("2005 (anuncio)", "2005 (announcement)", "2005 (anunci)");
            case "Haumea": return "2004–2005";
            case "Makemake": case "Dysnomia": return "2005";
            case "Io": case "Europa": case "Ganymede": case "Callisto": return "1610";
            case "Titan": return "1655";
            case "Enceladus": case "Mimas": return "1789";
            case "Tethys": return "1684";
            case "Phobos": case "Deimos": return "1877";
            case "Metis": case "Adrastea": case "Thebe": return "1979";
            case "Amalthea": return "1892";
            case "Miranda": return "1948";
            case "Ariel": case "Umbriel": return "1851";
            case "Titania": case "Oberon": return "1787";
            case "Proteus": return "1989";
            default: return "—";
        }
    }

    /// <summary>Formats the body's physical diameter, orbital distance and period without applying gameplay scales.</summary>
    public static string PhysicalData(Entry entry)
    {
        double diameter = entry.moon != null ? entry.moon.DiameterKm : entry.planet.DiameterKm;
        double days = entry.moon != null ? entry.moon.PeriodDays : Math.Sqrt(Math.Pow(entry.planet.A, 3)) * 365.25;
        string distance = entry.moon != null ? entry.moon.OrbitKm.ToString("N0") + " km" : entry.planet.A.ToString("0.###") + Localization.Text(" UA", " AU", " UA");
        string period = days >= 365.25 ? (days / 365.25).ToString("0.##") + Localization.Text(" años", " years", " anys") :
            days.ToString("0.##") + Localization.Text(" días", " days", " dies");
        return Localization.Text("Diámetro medio: ", "Mean diameter: ", "Diàmetre mitjà: ") + diameter.ToString("N1") + " km\n" +
            Localization.Text("Distancia orbital: ", "Orbital distance: ", "Distància orbital: ") + distance + "\n" +
            Localization.Text("Periodo orbital: ", "Orbital period: ", "Període orbital: ") + period + "\n" +
            Localization.Text("Descubrimiento: ", "Discovery: ", "Descobriment: ") + HistoricalDiscovery(entry.id);
    }
}
