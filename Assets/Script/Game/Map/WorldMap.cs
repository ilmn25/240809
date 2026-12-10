using System;
using System.Collections.Generic;

[Serializable]
public class MapMarker
{
    public ID id;
    public int x, z;
    public int y;
}

[Serializable]
public class WorldMap
{
    public byte[] Explored;
    public List<MapMarker> Markers = new List<MapMarker>();
}
