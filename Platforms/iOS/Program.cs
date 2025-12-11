using UIKit;

namespace LocationTracker
{
    public class Program
    {
        static void Main(string[] args)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("iOS Program Main called");
                UIApplication.Main(args, null, typeof(AppDelegate));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in iOS Program.Main: {ex}");
                throw;
            }
        }
    }
}
