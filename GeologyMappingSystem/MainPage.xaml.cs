using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Mapping;
using Esri.ArcGISRuntime.Maui;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.Tasks.Geocoding;
using Esri.ArcGISRuntime.UI;
using GeologyMappingSystem.Models;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Map = Esri.ArcGISRuntime.Mapping.Map;

namespace GeologyMappingSystem;

public partial class MainPage : ContentPage
{
    private readonly MapViewModel _viewModel;
    private GraphicsOverlay _sketchOverlay;
    private bool _is3DMode = false;

    public MainPage()
    {
        InitializeComponent();
        _viewModel = new MapViewModel();
        BindingContext = _viewModel;
        _sketchOverlay = new GraphicsOverlay();

        InitializeMap();
    }

    private async void InitializeMap()
    {
        MyMapView.Map = _viewModel.Map;

        MyMapView.GraphicsOverlays.Add(_viewModel.PointsOverlay);
        MyMapView.GraphicsOverlays.Add(_viewModel.LinesOverlay);
        MyMapView.GraphicsOverlays.Add(_viewModel.PolygonsOverlay);
        MyMapView.GraphicsOverlays.Add(_viewModel.RouteOverlay);
        MyMapView.GraphicsOverlays.Add(_viewModel.SearchResultsOverlay);
        MyMapView.GraphicsOverlays.Add(_sketchOverlay);

        MyMapView.GeoViewTapped += OnMapTapped;
        MyMapView.GeoViewDoubleTapped += OnMapDoubleTapped;

        try
        {
            await _viewModel.InitializeServicesAsync();
        }
        catch
        {
        }
    }

    private bool IsNetworkAvailable()
    {
        return Connectivity.NetworkAccess == NetworkAccess.Internet;
    }

    private async void OnMapTapped(object? sender, GeoViewInputEventArgs e)
    {
        if (sender == null) return;

        switch (_viewModel.EditorMode)
        {
            case EditorMode.Select:
                await SelectFeatureAsync(e.Position);
                break;
            case EditorMode.DrawPoint:
                await DrawPointAsync(e.Location);
                break;
            case EditorMode.DrawLine:
                AddVertex(e.Location);
                break;
            case EditorMode.DrawPolygon:
                AddVertex(e.Location);
                break;
            case EditorMode.Route:
                await AddRouteStopAsync(e.Location);
                break;
        }
    }

    private async void OnMapDoubleTapped(object? sender, GeoViewInputEventArgs e)
    {
        if (sender == null) return;

        if (_viewModel.EditorMode == EditorMode.DrawLine && _viewModel.CurrentVertices.Count >= 2)
        {
            await FinishLineAsync();
        }
        else if (_viewModel.EditorMode == EditorMode.DrawPolygon && _viewModel.CurrentVertices.Count >= 3)
        {
            await FinishPolygonAsync();
        }
    }

    private async Task SelectFeatureAsync(Point screenPosition)
    {
        if (_is3DMode && MySceneView != null)
        {
            var identifyResults = await MySceneView.IdentifyGraphicsOverlaysAsync(screenPosition, 10, false);
            foreach (var result in identifyResults)
            {
                foreach (var graphic in result.Graphics)
                {
                    var feature = FindFeatureByGeometry(graphic.Geometry);
                    if (feature != null)
                    {
                        _viewModel.SelectedFeature = feature;
                        ShowAttributePanel(feature);
                        return;
                    }
                }
            }
        }
        else if (MyMapView != null)
        {
            var identifyResults = await MyMapView.IdentifyGraphicsOverlaysAsync(screenPosition, 10, false);
            foreach (var result in identifyResults)
            {
                foreach (var graphic in result.Graphics)
                {
                    var feature = FindFeatureByGeometry(graphic.Geometry);
                    if (feature != null)
                    {
                        _viewModel.SelectedFeature = feature;
                        ShowAttributePanel(feature);
                        return;
                    }
                }
            }
        }

        _viewModel.SelectedFeature = null;
        AttributePanel.Children.Clear();
    }

    private GeoFeature? FindFeatureByGeometry(Geometry? geometry)
    {
        if (geometry == null) return null;

        foreach (var feature in _viewModel.Features)
        {
            if (feature.Geometry != null && feature.Geometry.Equals(geometry))
            {
                return feature;
            }
        }
        return null;
    }

    private void ShowAttributePanel(GeoFeature feature)
    {
        AttributePanel.Children.Clear();

        AttributePanel.Children.Add(new Label { Text = $"名称: {feature.Name}", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 5) });
        AttributePanel.Children.Add(new Label { Text = $"类型: {feature.GeometryType}", Margin = new Thickness(0, 5) });
        AttributePanel.Children.Add(new Label { Text = $"分类: {feature.Category}", Margin = new Thickness(0, 5) });
        AttributePanel.Children.Add(new Label { Text = $"创建时间: {feature.CreatedAt:yyyy-MM-dd HH:mm}", Margin = new Thickness(0, 5) });

        if (feature.Attributes.Count > 0)
        {
            AttributePanel.Children.Add(new BoxView { HeightRequest = 1, Color = Colors.Gray, Margin = new Thickness(0, 10) });
            AttributePanel.Children.Add(new Label { Text = "属性:", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 5) });
            foreach (var attr in feature.Attributes)
            {
                AttributePanel.Children.Add(new Label { Text = $"  {attr.Key}: {attr.Value}", Margin = new Thickness(0, 2) });
            }
        }
    }

    private async Task DrawPointAsync(MapPoint point)
    {
        var category = await DisplayActionSheetAsync("选择点类型", "取消", null,
            nameof(FeatureCategory.MineralPoint),
            nameof(FeatureCategory.SamplePoint),
            nameof(FeatureCategory.FaultPoint));

        if (category == null || category == "取消")
            return;

        var pointFeature = new GeoPointFeature(point, Enum.Parse<FeatureCategory>(category))
        {
            Name = $"点_{DateTime.Now:HHmmss}"
        };
        _viewModel.AddFeature(pointFeature);
    }

    private void AddVertex(MapPoint point)
    {
        _viewModel.AddVertex(point);
        UpdateSketchOverlay();
    }

    private void UpdateSketchOverlay()
    {
        _sketchOverlay.Graphics.Clear();

        foreach (var vertex in _viewModel.CurrentVertices)
        {
            var vertexSymbol = new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, System.Drawing.Color.Red, 8);
            _sketchOverlay.Graphics.Add(new Graphic(vertex, vertexSymbol));
        }

        if (_viewModel.CurrentVertices.Count >= 2)
        {
            var lineSymbol = new SimpleLineSymbol(SimpleLineSymbolStyle.Dash, System.Drawing.Color.Red, 2);
            var polyline = new Polyline(_viewModel.CurrentVertices);
            _sketchOverlay.Graphics.Add(new Graphic(polyline, lineSymbol));
        }

        if (_viewModel.EditorMode == EditorMode.DrawPolygon && _viewModel.CurrentVertices.Count >= 3)
        {
            var fillSymbol = new SimpleFillSymbol(SimpleFillSymbolStyle.Vertical, System.Drawing.Color.FromArgb(128, 255, 0, 0), null);
            var polygon = new Polygon(_viewModel.CurrentVertices);
            _sketchOverlay.Graphics.Add(new Graphic(polygon, fillSymbol));
        }
    }

    private async Task FinishLineAsync()
    {
        if (_viewModel.CurrentVertices.Count < 2) return;

        var category = await DisplayActionSheetAsync("选择线类型", "取消", null,
            nameof(FeatureCategory.FaultLine));

        if (category == null || category == "取消")
        {
            _viewModel.ClearVertices();
            _sketchOverlay.Graphics.Clear();
            return;
        }

        var polyline = new Polyline(_viewModel.CurrentVertices);
        var lineFeature = new GeoLineFeature(polyline, Enum.Parse<FeatureCategory>(category))
        {
            Name = $"线_{DateTime.Now:HHmmss}"
        };
        _viewModel.AddFeature(lineFeature);

        _viewModel.ClearVertices();
        _sketchOverlay.Graphics.Clear();
    }

    private async Task FinishPolygonAsync()
    {
        if (_viewModel.CurrentVertices.Count < 3) return;

        var category = await DisplayActionSheetAsync("选择面类型", "取消", null,
            nameof(FeatureCategory.FormationPolygon));

        if (category == null || category == "取消")
        {
            _viewModel.ClearVertices();
            _sketchOverlay.Graphics.Clear();
            return;
        }

        var polygon = new Polygon(_viewModel.CurrentVertices);
        var polygonFeature = new GeoPolygonFeature(polygon, Enum.Parse<FeatureCategory>(category))
        {
            Name = $"面_{DateTime.Now:HHmmss}"
        };
        _viewModel.AddFeature(polygonFeature);

        _viewModel.ClearVertices();
        _sketchOverlay.Graphics.Clear();
    }

    private async Task AddRouteStopAsync(MapPoint point)
    {
        _viewModel.AddRouteStop(point);

        var stopSymbol = new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Cross, System.Drawing.Color.Blue, 15);
        _viewModel.RouteOverlay.Graphics.Add(new Graphic(point, stopSymbol));

        if (_viewModel.RouteStops.Count >= 2)
        {
            await CalculateRouteAsync();
        }
    }

    private async Task CalculateRouteAsync()
    {
        try
        {
            if (_viewModel.RouteStops.Count < 2) return;

            var polyline = new Polyline(_viewModel.RouteStops);
            var lineSymbol = new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, System.Drawing.Color.Blue, 3);

            var existingRouteGraphics = _viewModel.RouteOverlay.Graphics
                .Where(g => g.Geometry is Polyline)
                .ToList();
            foreach (var g in existingRouteGraphics)
            {
                _viewModel.RouteOverlay.Graphics.Remove(g);
            }

            _viewModel.RouteOverlay.Graphics.Add(new Graphic(polyline, lineSymbol));

            var distance = GeometryEngine.LengthGeodetic(polyline, LinearUnits.Kilometers);
            await DisplayAlertAsync("路线规划", $"两点间直线距离: {distance:F2} 公里", "确定");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("路线计算失败", ex.Message, "确定");
        }
    }

    private void OnSelectModeClicked(object? sender, EventArgs e)
    {
        _viewModel.EditorMode = EditorMode.Select;
        _viewModel.ClearVertices();
        _sketchOverlay.Graphics.Clear();
    }

    private void OnDrawPointModeClicked(object? sender, EventArgs e)
    {
        _viewModel.EditorMode = EditorMode.DrawPoint;
        _viewModel.ClearVertices();
        _sketchOverlay.Graphics.Clear();
    }

    private void OnDrawLineModeClicked(object? sender, EventArgs e)
    {
        _viewModel.EditorMode = EditorMode.DrawLine;
        _viewModel.ClearVertices();
        _sketchOverlay.Graphics.Clear();
    }

    private void OnDrawPolygonModeClicked(object? sender, EventArgs e)
    {
        _viewModel.EditorMode = EditorMode.DrawPolygon;
        _viewModel.ClearVertices();
        _sketchOverlay.Graphics.Clear();
    }

    private void OnRouteModeClicked(object? sender, EventArgs e)
    {
        _viewModel.EditorMode = EditorMode.Route;
        _viewModel.ClearRoute();
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_viewModel.SelectedFeature != null)
        {
            var confirm = await DisplayAlertAsync("确认删除", $"确定要删除 \"{_viewModel.SelectedFeature.Name}\" 吗？", "是", "否");
            if (confirm)
            {
                _viewModel.RemoveFeature(_viewModel.SelectedFeature);
                AttributePanel.Children.Clear();
            }
        }
        else
        {
            await DisplayAlertAsync("提示", "请先选择一个要素", "确定");
        }
    }

    private async void OnClearAllClicked(object? sender, EventArgs e)
    {
        var confirm = await DisplayAlertAsync("确认清除", "确定要清除所有要素、路线和搜索结果吗？", "是", "否");
        if (confirm)
        {
            _viewModel.ClearAllFeatures();
            _viewModel.ClearRoute();
            _viewModel.ClearSearchResults();
            _sketchOverlay.Graphics.Clear();
            AttributePanel.Children.Clear();
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                ReferenceHandler = ReferenceHandler.Preserve
            };
            var json = JsonSerializer.Serialize(_viewModel.Features, options);
            var filePath = Path.Combine(FileSystem.AppDataDirectory, "geology_data.json");
            await File.WriteAllTextAsync(filePath, json);
            await DisplayAlertAsync("保存成功", $"数据已保存到:\n{filePath}", "确定");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("保存失败", ex.Message, "确定");
        }
    }

    private async void OnImportClicked(object? sender, EventArgs e)
    {
        try
        {
            var filePath = Path.Combine(FileSystem.AppDataDirectory, "geology_data.json");
            if (!File.Exists(filePath))
            {
                await DisplayAlertAsync("导入失败", "没有找到数据文件", "确定");
                return;
            }

            var json = await File.ReadAllTextAsync(filePath);
            var options = new JsonSerializerOptions
            {
                ReferenceHandler = ReferenceHandler.Preserve
            };
            var features = JsonSerializer.Deserialize<ObservableCollection<GeoFeature>>(json, options);

            if (features != null)
            {
                _viewModel.ClearAllFeatures();
                foreach (var feature in features)
                {
                    _viewModel.AddFeature(feature);
                }
                await DisplayAlertAsync("导入成功", $"已导入 {features.Count} 个要素", "确定");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("导入失败", ex.Message, "确定");
        }
    }

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                ReferenceHandler = ReferenceHandler.Preserve
            };
            var json = JsonSerializer.Serialize(_viewModel.Features, options);
            var filePath = Path.Combine(FileSystem.AppDataDirectory, $"geology_export_{DateTime.Now:yyyyMMdd_HHmmss}.json");
            await File.WriteAllTextAsync(filePath, json);
            await DisplayAlertAsync("导出成功", $"数据已导出到:\n{filePath}", "确定");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("导出失败", ex.Message, "确定");
        }
    }

    private async void OnSearchClicked(object? sender, EventArgs e)
    {
        if (!IsNetworkAvailable())
        {
            await DisplayAlertAsync("提示", "网络不可用，请检查网络连接", "确定");
            return;
        }

        var address = await DisplayPromptAsync("地址搜索", "请输入要搜索的地址:");
        if (string.IsNullOrWhiteSpace(address))
            return;

        await SearchAddressAsync(address);
    }

    private void OnSearchEntryCompleted(object? sender, EventArgs e)
    {
        if (sender is Entry entry && !string.IsNullOrWhiteSpace(entry.Text))
        {
            _ = SearchAddressAsync(entry.Text);
        }
    }

    private async Task SearchAddressAsync(string address)
    {
        try
        {
            if (_viewModel.LocatorTask == null)
            {
                await DisplayAlertAsync("搜索失败", "地理编码服务未初始化", "确定");
                return;
            }

            _viewModel.ClearSearchResults();

            var results = await _viewModel.LocatorTask.GeocodeAsync(address);

            if (results.Count == 0)
            {
                await DisplayAlertAsync("搜索结果", "未找到匹配的地址", "确定");
                return;
            }

            var resultSymbol = new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, System.Drawing.Color.Green, 15);
            foreach (var result in results.Take(5))
            {
                if (result.DisplayLocation != null)
                {
                    var graphic = new Graphic(result.DisplayLocation, resultSymbol);
                    graphic.Attributes["Label"] = result.Label;
                    _viewModel.SearchResultsOverlay.Graphics.Add(graphic);
                }
            }

            var firstResult = results[0];
            var displayLocation = firstResult.DisplayLocation;
            if (displayLocation != null && MyMapView != null)
            {
                await MyMapView.SetViewpointCenterAsync(displayLocation, 5000);
            }

            await DisplayAlertAsync("搜索结果", $"找到 {results.Count} 个结果\n第一个: {firstResult.Label}", "确定");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("搜索失败", ex.Message, "确定");
        }
    }

    private async void OnAddFeatureLayerClicked(object? sender, EventArgs e)
    {
        if (!IsNetworkAvailable())
        {
            await DisplayAlertAsync("提示", "网络不可用，请检查网络连接", "确定");
            return;
        }

        var url = await DisplayPromptAsync(
            "添加要素图层",
            "请输入要素服务URL:\n\n示例: https://services1.arcgis.com/xxx/arcgis/rest/services/xxx/FeatureServer/0",
            initialValue: "https://services.arcgis.com/P3ePLMYs2RVChkJx/arcgis/rest/services/USA_States_Generalized_Boundaries/FeatureServer/0");

        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            var layer = await _viewModel.AddFeatureLayerAsync(new Uri(url));
            if (layer.FullExtent != null && MyMapView != null)
            {
                await MyMapView.SetViewpointGeometryAsync(layer.FullExtent, 50);
            }
            await DisplayAlertAsync("成功", "要素图层已添加", "确定");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("添加失败", ex.Message, "确定");
        }
    }

    private async void OnLoadWebMapClicked(object? sender, EventArgs e)
    {
        if (!IsNetworkAvailable())
        {
            await DisplayAlertAsync("提示", "网络不可用，请检查网络连接", "确定");
            return;
        }

        var itemId = await DisplayPromptAsync(
            "加载WebMap",
            "请输入Portal Item ID:\n\n官方示例:\n• Santa Monica Mountains: 41281c51f9de45edaf1c8ed44bb10e30\n• 世界地图: b835346e184c46a78da734b3fc235a82",
            initialValue: "41281c51f9de45edaf1c8ed44bb10e30");
        if (string.IsNullOrEmpty(itemId))
            return;

        try
        {
            await _viewModel.LoadWebMapAsync(itemId.Trim());

            if (MyMapView != null)
            {
                MyMapView.Map = _viewModel.Map;

                MyMapView.GraphicsOverlays.Clear();

                MyMapView.GraphicsOverlays.Add(_viewModel.PointsOverlay);
                MyMapView.GraphicsOverlays.Add(_viewModel.LinesOverlay);
                MyMapView.GraphicsOverlays.Add(_viewModel.PolygonsOverlay);
                MyMapView.GraphicsOverlays.Add(_viewModel.RouteOverlay);
                MyMapView.GraphicsOverlays.Add(_viewModel.SearchResultsOverlay);
                MyMapView.GraphicsOverlays.Add(_sketchOverlay);

                await _viewModel.Map.LoadAsync();
                if (_viewModel.Map.InitialViewpoint != null)
                {
                    await MyMapView.SetViewpointAsync(_viewModel.Map.InitialViewpoint);
                }
            }

            await DisplayAlertAsync("成功", "WebMap已加载", "确定");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("加载失败", ex.Message, "确定");
        }
    }

    private async void OnToggle3DModeClicked(object? sender, EventArgs e)
    {
        if (_is3DMode)
        {
            await SwitchTo2D();
        }
        else
        {
            await SwitchTo3D();
        }
    }

    private async Task SwitchTo3D()
    {
        try
        {
            var scene = new Scene(BasemapStyle.ArcGISImageryStandard);

            var elevationSource = new ArcGISTiledElevationSource(
                new Uri("https://elevation3d.arcgis.com/arcgis/rest/services/WorldElevation3D/Terrain3D/ImageServer"));
            scene.BaseSurface.ElevationSources.Add(elevationSource);

            if (MySceneView != null && MyMapView != null)
            {
                var currentViewpoint = MyMapView.GetCurrentViewpoint(ViewpointType.CenterAndScale);
                MapPoint? centerPoint = null;
                double heading = 0;
                double pitch = 75;
                double roll = 0;

                if (currentViewpoint?.TargetGeometry is MapPoint mp)
                {
                    centerPoint = mp;
                }
                else
                {
                    centerPoint = new MapPoint(-118.2437, 34.0522, SpatialReference.Create(4326));
                }

                var camera = new Camera(centerPoint, heading, pitch, roll);

                MyMapView.GeoViewTapped -= OnMapTapped;
                MyMapView.GeoViewDoubleTapped -= OnMapDoubleTapped;

                MyMapView.GraphicsOverlays.Remove(_viewModel.PointsOverlay);
                MyMapView.GraphicsOverlays.Remove(_viewModel.LinesOverlay);
                MyMapView.GraphicsOverlays.Remove(_viewModel.PolygonsOverlay);
                MyMapView.GraphicsOverlays.Remove(_viewModel.RouteOverlay);
                MyMapView.GraphicsOverlays.Remove(_viewModel.SearchResultsOverlay);
                MyMapView.GraphicsOverlays.Remove(_sketchOverlay);

                MyMapView.IsVisible = false;
                MySceneView.IsVisible = true;

                MySceneView.Scene = scene;
                await scene.LoadAsync();

                await MySceneView.SetViewpointCameraAsync(camera);

                MySceneView.GraphicsOverlays.Add(_viewModel.PointsOverlay);
                MySceneView.GraphicsOverlays.Add(_viewModel.LinesOverlay);
                MySceneView.GraphicsOverlays.Add(_viewModel.PolygonsOverlay);
                MySceneView.GraphicsOverlays.Add(_viewModel.RouteOverlay);
                MySceneView.GraphicsOverlays.Add(_viewModel.SearchResultsOverlay);
                MySceneView.GraphicsOverlays.Add(_sketchOverlay);

                MySceneView.GeoViewTapped += OnMapTapped;
                MySceneView.GeoViewDoubleTapped += OnMapDoubleTapped;

                _is3DMode = true;
                await DisplayAlertAsync("3D模式", "已切换到3D场景\n拖动鼠标旋转视角，滚轮缩放", "确定");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("切换失败", ex.Message, "确定");
        }
    }

    private async Task SwitchTo2D()
    {
        try
        {
            if (MySceneView != null && MyMapView != null)
            {
                MySceneView.GeoViewTapped -= OnMapTapped;
                MySceneView.GeoViewDoubleTapped -= OnMapDoubleTapped;

                MySceneView.GraphicsOverlays.Remove(_viewModel.PointsOverlay);
                MySceneView.GraphicsOverlays.Remove(_viewModel.LinesOverlay);
                MySceneView.GraphicsOverlays.Remove(_viewModel.PolygonsOverlay);
                MySceneView.GraphicsOverlays.Remove(_viewModel.RouteOverlay);
                MySceneView.GraphicsOverlays.Remove(_viewModel.SearchResultsOverlay);
                MySceneView.GraphicsOverlays.Remove(_sketchOverlay);

                MySceneView.IsVisible = false;
                MyMapView.IsVisible = true;

                MyMapView.GraphicsOverlays.Add(_viewModel.PointsOverlay);
                MyMapView.GraphicsOverlays.Add(_viewModel.LinesOverlay);
                MyMapView.GraphicsOverlays.Add(_viewModel.PolygonsOverlay);
                MyMapView.GraphicsOverlays.Add(_viewModel.RouteOverlay);
                MyMapView.GraphicsOverlays.Add(_viewModel.SearchResultsOverlay);
                MyMapView.GraphicsOverlays.Add(_sketchOverlay);

                MyMapView.GeoViewTapped += OnMapTapped;
                MyMapView.GeoViewDoubleTapped += OnMapDoubleTapped;

                _is3DMode = false;
                await DisplayAlertAsync("2D模式", "已切换回2D地图", "确定");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("切换失败", ex.Message, "确定");
        }
    }

    private async void OnResetMapClicked(object? sender, EventArgs e)
    {
        if (_is3DMode && MySceneView != null)
        {
            await SwitchTo2D();
        }

        _viewModel.ResetToDefaultMap();
        
        // 清除所有数据和结果
        _viewModel.ClearAllFeatures();
        _viewModel.ClearRoute();
        _viewModel.ClearSearchResults();
        _sketchOverlay.Graphics.Clear();
        AttributePanel.Children.Clear();

        if (MyMapView != null)
        {
            MyMapView.Map = _viewModel.Map;

            MyMapView.GraphicsOverlays.Clear();
            MyMapView.GraphicsOverlays.Add(_viewModel.PointsOverlay);
            MyMapView.GraphicsOverlays.Add(_viewModel.LinesOverlay);
            MyMapView.GraphicsOverlays.Add(_viewModel.PolygonsOverlay);
            MyMapView.GraphicsOverlays.Add(_viewModel.RouteOverlay);
            MyMapView.GraphicsOverlays.Add(_viewModel.SearchResultsOverlay);
            MyMapView.GraphicsOverlays.Add(_sketchOverlay);
        }

        _viewModel.EditorMode = EditorMode.Select;
        await DisplayAlertAsync("重置", "地图已重置为默认状态，所有数据已清除", "确定");
    }
}
