using Android.Content;
using Android.Runtime;
using Android.Webkit;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Epublisher.Services;
using System;
using System.IO;
using System.Linq;

namespace Epublisher.NativeServices
{
    internal static class AndroidWebViewConfigurator
    {
        public static void Register()
        {
            AppServices.PlatformWebViewConfigurator = Configure;
        }

        private static void Configure(NativeWebView webView)
        {
            webView.AdapterCreated += OnWebViewAdapterCreated;
        }
        private static void OnWebViewAdapterCreated(object? sender, WebViewAdapterEventArgs e)
        {
            if (e.TryGetPlatformHandle() is IAndroidWebViewPlatformHandle androidHandle)
            {
                var androidWebView = Java.Lang.Object.GetObject<WebView>(
                    androidHandle.WebKitWebView,
                    JniHandleOwnership.DoNotTransfer);

                if (androidWebView?.Settings is not null)
                {
                    androidWebView.Settings.AllowFileAccess = true;
                    androidWebView.Settings.AllowFileAccessFromFileURLs = true;
                    androidWebView.Settings.AllowUniversalAccessFromFileURLs = true;
                    if (sender is NativeWebView webView && webView.Source is not null)
                    {
                        var currentSource = webView.Source;
                        webView.Source = new Uri("about:blank");
                        webView.Source = currentSource;
                    }
                    return;
                }
            }
            App.Services.MessageAlerter.DisplayWarningAsync(
                    LocalizationManager
                    .GetAppResource("Warning.UnableGetWebViewHandler",
                    "Unable to get webView platform handle"));
        }
    }
}
