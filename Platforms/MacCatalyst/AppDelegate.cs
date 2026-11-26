using Foundation;
using Lab5_Solodovnyk.Services;
using UIKit;

namespace Lab5_Solodovnyk;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override bool OpenUrl(UIApplication application, NSUrl url, NSDictionary options)
    {
        var link = url?.AbsoluteString;

        if (!string.IsNullOrEmpty(link) && link.StartsWith(DeepLinkHandler.Scheme + "://"))
        {
            DeepLinkHandler.Handle(link);
            return true;
        }

        return base.OpenUrl(application, url!, options);
    }
}