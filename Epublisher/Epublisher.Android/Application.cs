using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Epublisher.NativeServices;
using System;

namespace Epublisher.Android
{
    [Application]
    public class Application : AvaloniaAndroidApplication<App>
    {
        protected Application(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }
        public override void OnCreate()
        {
            AndroidWebViewConfigurator.Register();
            base.OnCreate();
            
            AndroidEnvironment.UnhandledExceptionRaiser += (sender, args) =>
            {
                Services.LogManager.Instance.Log(args.Exception);
            };
        }
        protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        {
            string androidPath = global::Android.App.Application.Context.GetExternalFilesDir(null)?.AbsolutePath
                         ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            App.InitServices(androidPath, new NativeServices.AndroidMessageAlerter());
            return base.CustomizeAppBuilder(builder)
            .WithInterFont();
        }
    }
}
