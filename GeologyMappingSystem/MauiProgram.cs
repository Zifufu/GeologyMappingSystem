using Esri.ArcGISRuntime;

namespace GeologyMappingSystem;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            })
            .UseArcGISRuntime(config =>
            {
                // ⭐ 只保留 API Key（关键）
                config.UseApiKey("AAPTahvJHgVmseTnnotiEJ1qa1A..oHsyJK_NLUjC-zpIKWy9DTY5K0j9Jz1xUtCxe5qnGZw8kc9AHz8LiVHx6aR_GnfesDG4D4Ugkyt6-O9qqCyX0_79wqZgaTVjoLC-JYMVeuDnSU3wXgdnlahx9gZJ9dPMy3Dzm39pIK8UENxNWrIHcxqmnxpFc8MOChqodH0URucbS6Oky-BWoky_e-PCSeB7xdg1N9eTzHIZk-_Is7ppEDRybT2tq9OxINQCQv1WGNqEVa6_fntF1Q..AT1_bP230izX");
            });

        return builder.Build();
    }
}