using Foundation;
using ObjCRuntime;

namespace TrailRunLogger;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp()
    {
        Class.ThrowOnInitFailure = false;
        return MauiProgram.CreateMauiApp();
    }
}