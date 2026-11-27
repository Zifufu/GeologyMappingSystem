using Esri.ArcGISRuntime.Data;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Mapping;
using Esri.ArcGISRuntime.Maui;
using Esri.ArcGISRuntime.Portal;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.Tasks.Geocoding;
using Esri.ArcGISRuntime.UI;
using GeologyMappingSystem.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

using Map = Esri.ArcGISRuntime.Mapping.Map;

namespace GeologyMappingSystem;

public enum EditorMode
{
    Select,
    DrawPoint,
    DrawLine,
    DrawPolygon,
    Route
}

public class MapViewModel : INotifyPropertyChanged
{
    private Map _map;
    private EditorMode _editorMode = EditorMode.Select;
    private GeoFeature? _selectedFeature;
    private ObservableCollection<GeoFeature> _features = [];
    private ObservableCollection<MapPoint> _currentVertices = [];
    private ObservableCollection<MapPoint> _routeStops = [];

    private LocatorTask? _locatorTask;

    public MapViewModel()
    {
        _map = new Map(BasemapStyle.ArcGISLightGray);

        PointsOverlay = new GraphicsOverlay();
        LinesOverlay = new GraphicsOverlay();
        PolygonsOverlay = new GraphicsOverlay();
        SearchResultsOverlay = new GraphicsOverlay();
        RouteOverlay = new GraphicsOverlay();
    }

    public async Task InitializeServicesAsync()
    {
        _locatorTask = await LocatorTask.CreateAsync(new Uri("https://geocode-api.arcgis.com/arcgis/rest/services/World/GeocodeServer"));
    }

    public Map Map
    {
        get => _map;
        set { _map = value; OnPropertyChanged(); }
    }

    public GraphicsOverlay PointsOverlay { get; }
    public GraphicsOverlay LinesOverlay { get; }
    public GraphicsOverlay PolygonsOverlay { get; }
    public GraphicsOverlay SearchResultsOverlay { get; }
    public GraphicsOverlay RouteOverlay { get; }

    public LocatorTask? LocatorTask => _locatorTask;

    public async Task<FeatureLayer> AddFeatureLayerAsync(Uri serviceUri)
    {
        try
        {
            var featureTable = new ServiceFeatureTable(serviceUri);
            var featureLayer = new FeatureLayer(featureTable);
            _map.OperationalLayers.Add(featureLayer);
            await featureLayer.LoadAsync();
            return featureLayer;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("添加要素图层失败", ex);
        }
    }

    public async Task LoadWebMapAsync(string portalItemId)
    {
        try
        {
            // 明确连接到 ArcGIS Online Portal
            var portal = await ArcGISPortal.CreateAsync(new Uri("https://www.arcgis.com/"));
            var portalItem = await PortalItem.CreateAsync(portal, portalItemId);
            
            if (portalItem.Type == PortalItemType.WebMap)
            {
                _map = new Map(portalItem);
                await _map.LoadAsync(); // 确保地图加载完成
                OnPropertyChanged(nameof(Map));
            }
            else
            {
                throw new InvalidOperationException($"指定的Portal Item类型是{portalItem.Type}，不是WebMap");
            }
        }
        catch (Exception ex)
        {
            var innerMsg = ex.InnerException?.Message ?? "";
            throw new InvalidOperationException($"加载WebMap失败: {ex.Message}\n{innerMsg}", ex);
        }
    }

    public async Task LoadWebSceneAsync(string portalItemId)
    {
        try
        {
            var portal = await ArcGISPortal.CreateAsync();
            var portalItem = await PortalItem.CreateAsync(portal, portalItemId);
            if (portalItem.Type == PortalItemType.WebScene)
            {
                var scene = new Scene(portalItem);
                OnPropertyChanged(nameof(Map));
            }
            else
            {
                throw new InvalidOperationException("指定的Portal Item不是WebScene");
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("加载WebScene失败", ex);
        }
    }

    public void ResetToDefaultMap()
    {
        _map = new Map(BasemapStyle.ArcGISLightGray);
        OnPropertyChanged(nameof(Map));
    }

    public EditorMode EditorMode
    {
        get => _editorMode;
        set { _editorMode = value; OnPropertyChanged(); }
    }

    public GeoFeature? SelectedFeature
    {
        get => _selectedFeature;
        set { _selectedFeature = value; OnPropertyChanged(); }
    }

    public ObservableCollection<GeoFeature> Features => _features;

    public ObservableCollection<MapPoint> CurrentVertices
    {
        get => _currentVertices;
        set { _currentVertices = value; OnPropertyChanged(); }
    }

    public ObservableCollection<MapPoint> RouteStops
    {
        get => _routeStops;
        set { _routeStops = value; OnPropertyChanged(); }
    }

    public void AddFeature(GeoFeature feature)
    {
        _features.Add(feature);

        switch (feature.GeometryType)
        {
            case Models.GeometryType.Point:
                PointsOverlay.Graphics.Add(feature.CreateGraphic());
                break;
            case Models.GeometryType.Line:
                LinesOverlay.Graphics.Add(feature.CreateGraphic());
                break;
            case Models.GeometryType.Polygon:
                PolygonsOverlay.Graphics.Add(feature.CreateGraphic());
                break;
        }
    }

    public void RemoveFeature(GeoFeature feature)
    {
        _features.Remove(feature);

        switch (feature.GeometryType)
        {
            case Models.GeometryType.Point:
                RemoveGraphicByGeometry(PointsOverlay, feature.Geometry);
                break;
            case Models.GeometryType.Line:
                RemoveGraphicByGeometry(LinesOverlay, feature.Geometry);
                break;
            case Models.GeometryType.Polygon:
                RemoveGraphicByGeometry(PolygonsOverlay, feature.Geometry);
                break;
        }

        if (SelectedFeature == feature)
            SelectedFeature = null;
    }

    private void RemoveGraphicByGeometry(GraphicsOverlay overlay, Geometry geometry)
    {
        var graphic = overlay.Graphics.FirstOrDefault(g => g.Geometry != null && g.Geometry.Equals(geometry));
        if (graphic != null)
            overlay.Graphics.Remove(graphic);
    }

    public void ClearAllFeatures()
    {
        _features.Clear();
        PointsOverlay.Graphics.Clear();
        LinesOverlay.Graphics.Clear();
        PolygonsOverlay.Graphics.Clear();
        SelectedFeature = null;
    }

    public void ClearSearchResults()
    {
        SearchResultsOverlay.Graphics.Clear();
    }

    public void ClearRoute()
    {
        RouteOverlay.Graphics.Clear();
        _routeStops.Clear();
    }

    public void AddRouteStop(MapPoint point)
    {
        _routeStops.Add(point);
    }

    public void ClearVertices()
    {
        _currentVertices.Clear();
    }

    public void AddVertex(MapPoint point)
    {
        _currentVertices.Add(point);
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public event PropertyChangedEventHandler? PropertyChanged;
}