using Foundation;

namespace LocationTracker
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        protected override MauiApp CreateMauiApp()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("iOS AppDelegate CreateMauiApp called");
                return MauiProgram.CreateMauiApp();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in iOS CreateMauiApp: {ex}");
                throw;
            }
        }
    }
}
