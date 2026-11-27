using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.UI;
using System.Collections.Generic;

namespace GeologyMappingSystem.Models;

public enum GeometryType
{
    Point,
    Line,
    Polygon
}

public enum FeatureCategory
{
    MineralPoint,
    SamplePoint,
    FaultPoint,
    FaultLine,
    FormationPolygon
}

public abstract class GeoFeature
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public FeatureCategory Category { get; set; }
    public GeometryType GeometryType { get; protected set; }
    public Geometry Geometry { get; set; } = null!;
    public Dictionary<string, object> Attributes { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    
    public abstract Symbol CreateSymbol();
    public Graphic CreateGraphic() => new(Geometry, CreateSymbol());
}

public class GeoPointFeature : GeoFeature
{
    public GeoPointFeature()
    {
        GeometryType = GeometryType.Point;
    }

    public GeoPointFeature(MapPoint point, FeatureCategory category) : this()
    {
        Geometry = point;
        Category = category;
    }

    public MapPoint MapPoint => Geometry as MapPoint ?? new MapPoint(0, 0);

    public override Symbol CreateSymbol()
    {
        return Category switch
        {
            FeatureCategory.MineralPoint => new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, System.Drawing.Color.Red, 12),
            FeatureCategory.SamplePoint => new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, System.Drawing.Color.Blue, 10),
            FeatureCategory.FaultPoint => new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Triangle, System.Drawing.Color.Black, 12),
            _ => new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, System.Drawing.Color.Gray, 10)
        };
    }
}

public class GeoLineFeature : GeoFeature
{
    public GeoLineFeature()
    {
        GeometryType = GeometryType.Line;
    }

    public GeoLineFeature(Polyline line, FeatureCategory category) : this()
    {
        Geometry = line;
        Category = category;
    }

    public Polyline Polyline => Geometry as Polyline ?? new Polyline(new List<MapPoint>());

    public override Symbol CreateSymbol()
    {
        return Category switch
        {
            FeatureCategory.FaultLine => new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, System.Drawing.Color.Brown, 3),
            _ => new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, System.Drawing.Color.Green, 2)
        };
    }
}

public class GeoPolygonFeature : GeoFeature
{
    public GeoPolygonFeature()
    {
        GeometryType = GeometryType.Polygon;
    }

    public GeoPolygonFeature(Polygon polygon, FeatureCategory category) : this()
    {
        Geometry = polygon;
        Category = category;
    }

    public Polygon Polygon => Geometry as Polygon ?? new Polygon(new List<MapPoint>());

    public override Symbol CreateSymbol()
    {
        return Category switch
        {
            FeatureCategory.FormationPolygon => new SimpleFillSymbol(SimpleFillSymbolStyle.Solid, System.Drawing.Color.FromArgb(60, 0, 128, 0), new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, System.Drawing.Color.Green, 2)),
            _ => new SimpleFillSymbol(SimpleFillSymbolStyle.Solid, System.Drawing.Color.FromArgb(60, 128, 0, 128), new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, System.Drawing.Color.Purple, 2))
        };
    }
}