# 地质填图系统 (GeologyMappingSystem)

基于 ArcGIS Maps SDK for .NET 和 .NET MAUI 开发的跨平台地质填图应用程序。

## 项目简介

本项目是一个功能完整的地质填图系统，支持在 Windows、Android、iOS 和 macOS 平台上运行。系统提供了地图显示、要素绘制、地址搜索、路径规划、3D场景等核心功能，适用于野外地质调查和数据采集场景。

## 技术栈

- **.NET MAUI** - 跨平台应用开发框架
- **ArcGIS Maps SDK for .NET (300.0.0)** - 专业地理信息系统开发组件
- **C# / .NET 10** - 编程语言和运行环境

## 功能模块

### 1. 地图显示

- 2D地图显示（基于 ArcGIS Light Gray 底图）
- 3D场景切换（带地形高程数据）
- WebMap 加载（支持 Portal Item ID）
- 要素图层添加（支持 FeatureServer URL）

### 2. 要素绘制

支持绘制三种类型的地质要素：

| 类型 | 分类 | 符号 |
|------|------|------|
| 点 | 矿点 (MineralPoint) | 红色圆形 |
| 点 | 样品点 (SamplePoint) | 蓝色圆形 |
| 点 | 断层点 (FaultPoint) | 黑色三角形 |
| 线 | 断层线 (FaultLine) | 棕色实线 |
| 面 | 地层区 (FormationPolygon) | 绿色填充 |

**操作方式：**
- 绘制点：点击"点"按钮，在地图上单击
- 绘制线：点击"线"按钮，单击添加顶点，双击完成
- 绘制面：点击"面"按钮，单击添加顶点，双击完成

### 3. 地址搜索

- 支持输入地址进行地理编码查询
- 显示搜索结果位置标记
- 自动定位到第一个结果

**使用方式：**
- 在顶部搜索栏输入地址，按回车键
- 或点击"搜索"按钮弹出输入框

### 4. 路径规划

- 支持两点间路线绘制
- 计算直线距离（公里）
- 显示路线起点和终点标记

**使用方式：**
- 点击"路线"按钮进入路线模式
- 在地图上点击两个位置
- 自动显示路线和距离

### 5. 数据管理

| 功能 | 描述 |
|------|------|
| 保存 | 将要素数据保存为 JSON 文件 |
| 导入 | 从 JSON 文件恢复要素数据 |
| 导出 | 导出要素数据到带时间戳的 JSON 文件 |
| 删除 | 删除选中的单个要素 |
| 全部清除 | 清除所有要素、路线和搜索结果 |
| 重置 | 重置地图到默认状态，清除所有数据 |

### 6. 属性查看

- 点击"选择"按钮进入选择模式
- 单击要素查看详细信息
- 显示名称、类型、分类、创建时间等属性

## 项目结构

```
GeologyMappingSystem/
├── GeologyMappingSystem/
│   ├── Models/
│   │   └── GeoFeature.cs          # 地理要素模型定义
│   ├── Platforms/
│   │   ├── Android/               # Android 平台配置
│   │   ├── iOS/                   # iOS 平台配置
│   │   ├── MacCatalyst/           # macOS 平台配置
│   │   └── Windows/               # Windows 平台配置
│   ├── Resources/
│   │   ├── AppIcon/               # 应用图标
│   │   ├── Fonts/                 # 字体资源
│   │   └── Splash/                # 启动画面
│   ├── App.xaml                   # 应用定义
│   ├── App.xaml.cs                # 应用入口
│   ├── AppShell.xaml              # 应用外壳
│   ├── MainPage.xaml              # 主页面布局
│   ├── MainPage.xaml.cs           # 主页面逻辑
│   ├── MapViewModel.cs            # 地图视图模型
│   ├── MauiProgram.cs             # MAUI 配置
│   └── GeologyMappingSystem.csproj # 项目文件
└── README.md                      # 项目说明
```

## 核心类说明

### MapViewModel

地图业务逻辑管理类，负责：
- 地图和图层管理
- GraphicsOverlay 管理（点、线、面、路线、搜索结果）
- 地理编码服务初始化
- WebMap/WebScene 加载
- 要素的添加、删除、清除操作

### MainPage

主页面交互逻辑类，负责：
- 地图事件处理（单击、双击）
- 绘制模式管理
- 地址搜索和路径规划
- 2D/3D场景切换
- 数据导入导出

### GeoFeature

地理要素抽象基类，派生出：
- `GeoPointFeature` - 点要素
- `GeoLineFeature` - 线要素
- `GeoPolygonFeature` - 面要素

## 环境配置

### 前置要求

- Visual Studio 2022 或更高版本
- .NET 10 SDK
- ArcGIS Developer Account（获取 API Key）

### API Key 配置

在 `MauiProgram.cs` 中配置您的 ArcGIS API Key：

```csharp
.UseArcGISRuntime(config =>
{
    config.UseApiKey("YOUR_API_KEY");
});
```

获取 API Key：
1. 登录 [ArcGIS Developer Dashboard](https://developers.arcgis.com/dashboard/)
2. 创建新的 API Key
3. 配置所需的服务权限（Basemap、Geocoding、Routing 等）

### 编译运行

```bash
# Windows 平台
dotnet build -f net10.0-windows10.0.19041.0

# Android 平台
dotnet build -f net10.0-android

# 运行项目
dotnet run
```

## 使用示例

### 加载 WebMap

1. 点击左侧工具栏的 "WebMap" 按钮
2. 输入 Portal Item ID（如：`41281c51f9de45edaf1c8ed44bb10e30`）
3. 等待加载完成

### 添加要素图层

1. 点击 "图层" 按钮
2. 输入 FeatureServer URL
3. 图层将自动添加并缩放到图层范围

### 切换 3D 场景

1. 点击 "3D" 按钮
2. 地图切换为带地形高程的 3D 场景
3. 拖动鼠标旋转视角，滚轮缩放
4. 再次点击 "3D" 返回 2D 模式

## 示例数据

### WebMap Portal Item IDs

| 名称 | Item ID |
|------|---------|
| Santa Monica Mountains | 41281c51f9de45edaf1c8ed44bb10e30 |
| 世界地图 | b835346e184c46a78da734b3fc235a82 |

### FeatureServer URLs

| 名称 | URL |
|------|-----|
| 美国州界 | https://services.arcgis.com/P3ePLMYs2RVChkJx/arcgis/rest/services/USA_States_Generalized_Boundaries/FeatureServer/0 |

## 数据存储

要素数据以 JSON 格式存储在应用数据目录：

- `geology_data.json` - 保存的要素数据
- `geology_export_YYYYMMDD_HHMMSS.json` - 导出的要素数据

存储路径：`FileSystem.AppDataDirectory`

## 许可证

本项目仅供学习和研究使用。

## 参考文档

- [ArcGIS Maps SDK for .NET](https://developers.arcgis.com/net/)
- [.NET MAUI 官方文档](https://learn.microsoft.com/dotnet/maui)
- [ArcGIS Maps SDK for .NET MAUI](https://developers.arcgis.com/net/maui/)