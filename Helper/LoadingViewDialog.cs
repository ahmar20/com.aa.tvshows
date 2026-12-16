using System;
using Android.Content;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using AndroidX.AppCompat.App;
using Google.Android.Material.Button;

namespace com.aa.tvshows.Helper
{
    public sealed class LoadingViewDialogForWebView
    {
        private static readonly Lazy<LoadingViewDialogForWebView> _instance = new(() => new LoadingViewDialogForWebView());

        public static LoadingViewDialogForWebView Instance => _instance.Value;

        private AlertDialog dialog;
        private WebView webView;
        private Button hostContinueBtn;
        private Context context;

        private JavaValueCallbackForStreamLink javaCallbackForStream;
        private JavaValueCallbackForPageHtml javaCallbackForHtml;

        public const int WebViewID = Resource.Id.host_view;
        public const int LoadingViewID = Resource.Id.loading_parent;
        public const int HostContinueBtnID = Resource.Id.host_continue_btn;
        public const int HostPanelID = Resource.Id.host_panel;

        public event EventHandler<string> OnStreamFound;
        public event EventHandler<string> OnHtmlReceived;
        public event EventHandler<string> OnError;
        public event EventHandler OnCancelled;

        private LoadingViewDialogForWebView()
        {
        }

        /// <summary>
        /// Displays the dialog and loads the specified URL.
        /// </summary>
        public void Show(Context activity, string url, string hostName = null, bool continueSilent = true)
        {
            if (dialog != null && dialog.IsShowing)
                HideDialog();
            context = activity;
            var parentView = LayoutInflater.From(context).Inflate(Resource.Layout.loading_webview_dialog, null, false);

            dialog = new AlertDialog.Builder(context).SetView(parentView).Create();

            dialog.SetCancelable(true);
            dialog.SetCanceledOnTouchOutside(false);

            webView = parentView.FindViewById<WebView>(WebViewID);

            hostContinueBtn = parentView.FindViewById<Button>(HostContinueBtnID);

            InitializeCallbacks();

            if (continueSilent) 
                HideView(HostPanelID);
            else
                ShowView(HostPanelID);

            hostContinueBtn.Click += HostContinueBtn_Click;
            dialog.DismissEvent += Dialog_DismissEvent;

            dialog.Show();

            // Start loading the requested page.
            LoadUrl(url, hostName);
        }

        private void InitializeCallbacks()
        {
            if (javaCallbackForStream == null)
            {
                javaCallbackForStream = new JavaValueCallbackForStreamLink();

                javaCallbackForStream.ValueReceived += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e))
                    {
                        OnStreamFound?.Invoke(this, e);
                    }
                };
            }

            if (javaCallbackForHtml == null)
            {
                javaCallbackForHtml = new JavaValueCallbackForPageHtml();

                javaCallbackForHtml.ValueReceived += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e))
                    {
                        OnHtmlReceived?.Invoke(this, e);
                    }
                    else
                    {
                        OnError?.Invoke(this, "Unable to retrieve page HTML.");
                    }
                };
            }
        }

        private void HostContinueBtn_Click(object sender, EventArgs e)
        {
            if (webView == null)
                return;

            webView.EvaluateJavascript(WebData.GetPageHtmlScript, javaCallbackForHtml);
        }

        private void LoadUrl(string url, string hostName)
        {
            if (webView == null || string.IsNullOrWhiteSpace(url))
                return;

            new LoadingWebView(webView, host: hostName, javaCallback: javaCallbackForStream, startAction: () => ShowView(LoadingViewID), stopAction: () => HideView(LoadingViewID));

            webView.LoadUrl(url);
        }

        private void Dialog_DismissEvent(object sender, EventArgs e)
        {
            OnCancelled?.Invoke(sender, e);

            Cleanup();
        }

        private void Cleanup()
        {
            if (webView != null)
            {
                webView.StopLoading();
                webView.LoadUrl("about:blank");
                webView.Destroy();
            }

            webView = null;
            hostContinueBtn = null;
            context = null;
            dialog = null;

            OnCancelled = null;
            OnStreamFound = null;
            OnHtmlReceived = null;
            OnError = null;
        }

        public void HideDialog()
        {
            if (dialog?.IsShowing == true)
                dialog.Dismiss();
        }

        public void ShowView(int viewId)
        {
            dialog?.FindViewById<View>(viewId)?.Visibility = ViewStates.Visible;
        }

        public void HideView(int viewId)
        {
            dialog?.FindViewById<View>(viewId)?.Visibility = ViewStates.Gone;
        }
    }
}
