using Android.App;
using Android.Content.PM;
using Android.OS;

namespace LocationTracker
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("MainActivity OnCreate called");
                base.OnCreate(savedInstanceState);
                System.Diagnostics.Debug.WriteLine("MainActivity OnCreate completed successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in MainActivity OnCreate: {ex}");
                throw;
            }
        }

        protected override void OnResume()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("MainActivity OnResume called");
                base.OnResume();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR in MainActivity OnResume: {ex}");
            }
        }

        protected override void OnPause()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("MainActivity OnPause called");
                base.OnPause();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR in MainActivity OnPause: {ex}");
            }
        }
    }
}
