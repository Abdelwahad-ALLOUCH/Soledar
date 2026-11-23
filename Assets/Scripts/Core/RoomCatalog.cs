using UnityEngine;

/// <summary>
/// Region, room and landmark geometry for the pause-menu map. Bounds are
/// world-space rectangles matching each RoomDiscovery trigger, so a room is
/// charted exactly where the player discovers it. Undiscovered rooms stay off
/// the map entirely — the footer count ("n of m chambers charted") tells the
/// player the chart is incomplete without revealing where the missing rooms are.
///
/// Landmarks (Forgotten Benches and NPCs) are authored with the room that
/// reveals them; their positions mirror the scene transforms. Add a region here
/// when a new scene gets room triggers, then run
/// 'Tools > Soledar > Apply HUD Design (active scene)' so the pause overlay has
/// a Map page.
/// </summary>
public static class RoomCatalog
{
    public class Room
    {
        public string Id;
        public string Name;
        public Rect Bounds;
    }

    public enum LandmarkKind
    {
        Bench,
        Npc,
    }

    /// <summary>A bench or NPC drawn on the chart once its room is charted.</summary>
    public class Landmark
    {
        public LandmarkKind Kind;
        public string RoomId;
        public string Name;
        public Vector2 Position;
    }

    public class Region
    {
        public string SceneName;
        public string DisplayName;
        public Room[] Rooms;
        public Landmark[] Landmarks;
    }

    private static readonly Region sunkenMedina = new Region
    {
        SceneName = "SunkenMedina",
        DisplayName = "The Sunken Medina",
        // Triggers from SunkenMedinaBootstrap (centre + size -> world rect).
        Rooms = new[]
        {
            new Room { Id = "medina_start",    Name = "Medina Gate",   Bounds = Rect.MinMaxRect(-2f, -4f,  8f,  4f) },
            new Room { Id = "medina_street",   Name = "Sunken Street", Bounds = Rect.MinMaxRect(13f, -4f, 27f,  4f) },
            new Room { Id = "medina_rooftops", Name = "Rooftop Walk",  Bounds = Rect.MinMaxRect(30f,  4f, 46f, 16f) },
            new Room { Id = "broken_riad",     Name = "Broken Riad",   Bounds = Rect.MinMaxRect(50f,  0f, 64f, 10f) },
        },
        // Scene landmarks inside the four charted chambers. The city-wall and
        // upper-medina benches plus Aisha (x119) sit beyond the charted region,
        // so they stay off this map until those rooms join the catalog.
        Landmarks = new[]
        {
            new Landmark { Kind = LandmarkKind.Bench, RoomId = "medina_start",  Name = "Forgotten Bench (Plaza)",  Position = new Vector2(12f, 3.35f) },
            new Landmark { Kind = LandmarkKind.Bench, RoomId = "medina_street", Name = "Forgotten Bench (Street)", Position = new Vector2(29f, 4.35f) },
            new Landmark { Kind = LandmarkKind.Npc,   RoomId = "medina_start",  Name = "Old Cartographer",         Position = new Vector2(9f, 3.6f) },
            new Landmark { Kind = LandmarkKind.Npc,   RoomId = "medina_street", Name = "Silent Merchant",          Position = new Vector2(20f, 1.5f) },
        },
    };

    private static readonly Region silentPalace = new Region
    {
        SceneName = "SilentPalace",
        DisplayName = "The Silent Palace",
        // Triggers from SilentPalaceBootstrap (centre + size -> world rect).
        Rooms = new[]
        {
            new Room { Id = "palace_entry_hall",  Name = "Entry Hall", Bounds = Rect.MinMaxRect(1f,  0f, 19f, 12f) },
            new Room { Id = "palace_gallery",     Name = "Gallery",    Bounds = Rect.MinMaxRect(23f, 0f, 39f, 12f) },
            new Room { Id = "palace_upper_hall",  Name = "Upper Hall", Bounds = Rect.MinMaxRect(39f, 9f, 73f, 21f) },
        },
        Landmarks = new[]
        {
            new Landmark { Kind = LandmarkKind.Bench, RoomId = "palace_entry_hall", Name = "Forgotten Bench (Palace Entry)", Position = new Vector2(9f, 3.35f) },
            new Landmark { Kind = LandmarkKind.Bench, RoomId = "palace_upper_hall", Name = "Forgotten Bench (Silent Hall)",  Position = new Vector2(57f, 9.35f) },
            new Landmark { Kind = LandmarkKind.Npc,   RoomId = "palace_entry_hall", Name = "Lantern Keeper",                 Position = new Vector2(16.5f, 3.6f) },
        },
    };

    private static readonly Region[] regions = { sunkenMedina, silentPalace };

    /// <summary>Region charted by a scene, or null when the scene has no map.</summary>
    public static Region GetRegion(string sceneName)
    {
        for (int i = 0; i < regions.Length; i++)
        {
            if (regions[i].SceneName == sceneName)
                return regions[i];
        }

        return null;
    }

    /// <summary>World-space union of every room in the region.</summary>
    public static Rect GetBounds(Region region)
    {
        if (region == null || region.Rooms == null || region.Rooms.Length == 0)
            return new Rect(0f, 0f, 1f, 1f);

        Rect bounds = region.Rooms[0].Bounds;
        for (int i = 1; i < region.Rooms.Length; i++)
        {
            Rect room = region.Rooms[i].Bounds;
            bounds.xMin = Mathf.Min(bounds.xMin, room.xMin);
            bounds.yMin = Mathf.Min(bounds.yMin, room.yMin);
            bounds.xMax = Mathf.Max(bounds.xMax, room.xMax);
            bounds.yMax = Mathf.Max(bounds.yMax, room.yMax);
        }

        return bounds;
    }

    /// <summary>Room containing a world position, or null when standing in a corridor.</summary>
    public static Room FindRoom(Region region, Vector2 worldPosition)
    {
        if (region == null || region.Rooms == null) return null;

        for (int i = 0; i < region.Rooms.Length; i++)
        {
            if (region.Rooms[i].Bounds.Contains(worldPosition))
                return region.Rooms[i];
        }

        return null;
    }
}
