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
        Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("SansFilet", (h, _) => h.PlatformView.BackgroundTintList = transparent);
        Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("SansFilet", (h, _) => h.PlatformView.BackgroundTintList = transparent);
        Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("SansFilet", (h, _) => h.PlatformView.BackgroundTintList = transparent);

        // Téléphone : champs moins hauts, donc sans marge interne verticale (sinon le bas des lettres est coupé).
        if (Ui.Ecran.Telephone)
        {
            static void Resserrer(Android.Widget.TextView v)
            {
                v.SetPadding(v.PaddingLeft, 0, v.PaddingRight, 0);
                v.Gravity = Android.Views.GravityFlags.CenterVertical | Android.Views.GravityFlags.Start;
            }
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("Resserre", (h, _) => Resserrer(h.PlatformView));
            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("Resserre", (h, _) => Resserrer(h.PlatformView));
            Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("Resserre", (h, _) => Resserrer(h.PlatformView));
        }
#endif

        return builder.Build();
    }
}
