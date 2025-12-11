using Android.App;
using Android.Runtime;

namespace LocationTracker
{
    [Application]
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("MainApplication constructor called");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR in MainApplication constructor: {ex}");
                throw;
            }
        }

        protected override MauiApp CreateMauiApp()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("MainApplication CreateMauiApp called");
                return MauiProgram.CreateMauiApp();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in CreateMauiApp: {ex}");
                throw;
            }
        }
    }
}
