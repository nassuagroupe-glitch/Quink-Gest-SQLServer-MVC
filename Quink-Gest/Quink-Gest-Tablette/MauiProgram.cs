namespace QuinkGest.Tablette;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

#if ANDROID
        // Champs sans le soulignement Android : le cadre arrondi est dessiné par ChampTexte / ChampListe.
        var transparent = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("SansFilet", (h, _) => h.PlatformView.BackgroundTintList = transparent);
        Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("SansFilet", (h, _) => h.PlatformView.BackgroundTintList = transparent);
        Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("SansFilet", (h, _) => h.PlatformView.BackgroundTintList = transparent);
#endif

        return builder.Build();
    }
}
