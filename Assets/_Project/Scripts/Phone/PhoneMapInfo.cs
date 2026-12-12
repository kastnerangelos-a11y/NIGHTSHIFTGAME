using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift.Phone
{
    [Serializable]
    public class MapLabel
    {
        public string text;
        public Vector2 pos;      // world XZ
        public float angle;      // degrees, for street names along the road
        public int size = 13;
        public bool street;
        public bool fake;        // only on the "wrong" map
    }

    /// <summary>
    /// Phone map data baked from OpenStreetMap by the village builder (Editor/Village/VillageMapBake.cs):
    /// the rendered map, world bounds, home + workplace and labels. Resources/PhoneMapInfo.asset.
    /// </summary>
    public class PhoneMapInfo : ScriptableObject
    {
        public Texture2D map;
        [Tooltip("Same map with a street that does not exist (later nights).")]
        public Texture2D mapWrong;
        public Rect world;               // XZ rectangle covered by the texture
        public Vector2 home, station;    // world XZ
        public float homeToStationMetres;
        [Tooltip("The commute (home door -> station) along the road network, world XZ. Used by tests and the world validator.")]
        public Vector2[] route;
        public List<MapLabel> labels = new List<MapLabel>();

        private static PhoneMapInfo cached;
        public static PhoneMapInfo Instance => cached != null ? cached : cached = Resources.Load<PhoneMapInfo>("PhoneMapInfo");

        /// <summary>World XZ to texture UV (0..1).</summary>
        public Vector2 ToUV(Vector2 xz) => new Vector2((xz.x - world.xMin) / world.width, (xz.y - world.yMin) / world.height);
    }
}
