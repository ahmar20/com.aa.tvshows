using Android.App;
using Android.Content;
using Android.OS;
using Android.Util;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using AndroidX.AppCompat.App;
using AndroidX.AppCompat.Widget;
using com.aa.tvshows.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace com.aa.tvshows
{
    [Activity(Label = "PlayerActivity", ScreenOrientation = Android.Content.PM.ScreenOrientation.SensorLandscape,
              ConfigurationChanges = Android.Content.PM.ConfigChanges.Orientation | Android.Content.PM.ConfigChanges.ScreenSize)]
    public class PlayerActivity : AppCompatActivity
    {
        const string VideoElementId = "playerVideo";

        WebView embedWebView;
        View webViewTopBar;
        ImageButton webViewBackButton;
        AppCompatSpinner webViewLinksSpinner;

        View cursorView;
        float cursorX, cursorY;
        bool pointerModeEnabled = true;
        bool isTvDevice;
        bool cursorInitialized;
        readonly Handler inactivityHandler = new(Looper.MainLooper);
        const long InactivityTimeoutMs = 3000;

        readonly Handler cursorMoveHandler = new(Looper.MainLooper);
        
        float cursorDirX, cursorDirY; // -1, 0, or 1 per axis
        float cursorSpeedPx;
        long lastMoveFrameTime;
        float maxSpeedBaselinePx;
        HashSet<Keycode> heldDirectionKeys = new HashSet<Keycode>();

        List<StreamingUri> mediaStreams;

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.player_view);

            mediaStreams = JsonConvert.DeserializeObject<List<StreamingUri>>(Intent.GetStringExtra("mediaStreams") ?? "[]") ?? [];

            InitializeViews();
            BindStreamSpinner();

            if (mediaStreams.Count > 0)
            {
                PlayStream(mediaStreams[0]);
            }
            else
            {
                Error.Instance.ShowErrorTip("No streams available to play.", this, ToastLength.Long);
                Finish();
            }
        }

        private void InitializeViews()
        {
            var pm = PackageManager;
            isTvDevice = pm.HasSystemFeature(global::Android.Content.PM.PackageManager.FeatureLeanback);
            pointerModeEnabled = isTvDevice;

            embedWebView = FindViewById<WebView>(Resource.Id.embedWebView);
            webViewTopBar = FindViewById<View>(Resource.Id.webViewTopBar);
            webViewBackButton = FindViewById<ImageButton>(Resource.Id.webViewBackButton);
            webViewLinksSpinner = FindViewById<AppCompatSpinner>(Resource.Id.webViewLinksSpinner);
            cursorView = FindViewById<View>(Resource.Id.cursorView);
            maxSpeedBaselinePx = Resources.DisplayMetrics.WidthPixels / 25f;

            if (embedWebView != null)
            {
                var settings = embedWebView.Settings;
                settings.JavaScriptEnabled = true;
                settings.DomStorageEnabled = true;
                settings.MediaPlaybackRequiresUserGesture = false;
                settings.LoadWithOverviewMode = true;
                settings.UseWideViewPort = true;
                settings.SetSupportZoom(false);
                settings.SetSupportMultipleWindows(false);
                settings.JavaScriptCanOpenWindowsAutomatically = false;

                embedWebView.SetWebViewClient(new WebViewClient());
                embedWebView.SetWebChromeClient(new TvWebChromeClient(this));

                embedWebView.Focusable = true;
                embedWebView.FocusableInTouchMode = true;
            }

            webViewBackButton?.Click += (s, e) => FinishPlaybackAndClose();
        }

        private void BindStreamSpinner()
        {
            if (mediaStreams.Count == 0 || webViewLinksSpinner == null) return;

            var titles = new List<string>();
            for (int i = 0; i < mediaStreams.Count; i++)
            {
                titles.Add(string.IsNullOrWhiteSpace(mediaStreams[i].StreamingQuality)
                    ? $"Source {i + 1}"
                    : mediaStreams[i].StreamingQuality);
            }

            webViewLinksSpinner.Adapter = new ArrayAdapter(this, Android.Resource.Layout.SimpleSpinnerDropDownItem, titles);
            webViewLinksSpinner.ItemSelected += (s, e) =>
            {
                if (e.Position >= 0 && e.Position < mediaStreams.Count)
                    PlayStream(mediaStreams[e.Position]);
            };
        }

        private void PlayStream(StreamingUri stream)
        {
            if (stream?.StreamingUrl == null || embedWebView == null) return;

            string url = stream.StreamingUrl.IsAbsoluteUri
                ? stream.StreamingUrl.AbsoluteUri
                : stream.StreamingUrl.OriginalString;

            embedWebView.SetWebViewClient(new TvEmbedWebViewClient(url));
            embedWebView.LoadUrl(url);
            embedWebView.RequestFocus();
            ShowControls();
        }

        private void ShowControls()
        {
            webViewTopBar?.Visibility = ViewStates.Visible;
            if (isTvDevice) ShowCursor();
            ResetInactivityTimer();
        }

        private void HideControls()
        {
            webViewTopBar?.Visibility = ViewStates.Gone;
            if (isTvDevice) HideCursor();
            inactivityHandler.RemoveCallbacksAndMessages(null);
        }

        private void ResetInactivityTimer()
        {
            inactivityHandler.RemoveCallbacksAndMessages(null);
            inactivityHandler.PostDelayed(HideControls, InactivityTimeoutMs);
        }

        private void ShowCursor()
        {
            if (cursorView == null || embedWebView == null || embedWebView.Width <= 0)
            {
                embedWebView?.Post(ShowCursor);
                return;
            }
            if (!cursorInitialized)
            {
                cursorX = embedWebView.Width / 2f;
                cursorY = embedWebView.Height / 2f;
                cursorInitialized = true;
            }
            UpdateCursorPosition();
            cursorView.Visibility = ViewStates.Visible;
        }

        private void HideCursor() => cursorView.Visibility = ViewStates.Gone;

        private void UpdateCursorPosition()
        {
            if (cursorView == null || embedWebView == null) return;
            cursorX = Math.Max(0, Math.Min(cursorX, embedWebView.Width - cursorView.Width));
            cursorY = Math.Max(0, Math.Min(cursorY, embedWebView.Height - cursorView.Height));
            cursorView.SetX(cursorX);
            cursorView.SetY(cursorY);
        }

        // --- Smooth continuous movement, independent of Android's own key-repeat ---

        private void CursorMoveTick()
        {
            if (cursorDirX == 0 && cursorDirY == 0) return; // loop ends itself

            long now = SystemClock.UptimeMillis();
            long dTime = now - lastMoveFrameTime;
            lastMoveFrameTime = now;

            float acceleration = 0.05f * dTime; // tune this multiplier for feel
            cursorSpeedPx = Math.Min(cursorSpeedPx + acceleration, maxSpeedBaselinePx);

            cursorX += cursorDirX * cursorSpeedPx;
            cursorY += cursorDirY * cursorSpeedPx;
            UpdateCursorPosition();
            ResetInactivityTimer();

            cursorMoveHandler.Post(CursorMoveTick); // next frame, no fixed delay
        }

        private void UpdateDirectionFromHeldKeys()
        {
            bool wasMoving = cursorDirX != 0 || cursorDirY != 0;

            cursorDirX = 0; cursorDirY = 0;
            if (heldDirectionKeys.Contains(Keycode.DpadLeft)) cursorDirX -= 1;
            if (heldDirectionKeys.Contains(Keycode.DpadRight)) cursorDirX += 1;
            if (heldDirectionKeys.Contains(Keycode.DpadUp)) cursorDirY -= 1;
            if (heldDirectionKeys.Contains(Keycode.DpadDown)) cursorDirY += 1;

            if (cursorDirX == 0 && cursorDirY == 0)
            {
                cursorSpeedPx = 0;
                return;
            }
            if (!wasMoving)
            {
                lastMoveFrameTime = SystemClock.UptimeMillis();
                cursorMoveHandler.RemoveCallbacksAndMessages(null);
                cursorMoveHandler.Post(CursorMoveTick);
            }
        }

        // --- Click routing: hit-test the top bar first, fall back to the page ---

        private void DispatchClickAtCursor()
        {
            if (embedWebView == null || cursorView == null) return;

            var screenPos = new int[2];
            cursorView.GetLocationOnScreen(screenPos);
            float screenX = screenPos[0] + cursorView.Width / 2f;
            float screenY = screenPos[1] + cursorView.Height / 2f;

            if (webViewTopBar?.Visibility == ViewStates.Visible)
            {
                if (IsPointInsideView(webViewBackButton, screenX, screenY))
                {
                    webViewBackButton.PerformClick();
                    return;
                }
                if (IsPointInsideView(webViewLinksSpinner, screenX, screenY))
                {
                    webViewLinksSpinner.PerformClick();
                    return;
                }
            }

            float x = cursorX + cursorView.Width / 2f;
            float y = cursorY + cursorView.Height / 2f;
            long downTime = SystemClock.UptimeMillis();

            var down = MotionEvent.Obtain(downTime, downTime, MotionEventActions.Down, x, y, 0);
            var up = MotionEvent.Obtain(downTime, downTime + 50, MotionEventActions.Up, x, y, 0);

            embedWebView.DispatchTouchEvent(down);
            embedWebView.DispatchTouchEvent(up);

            down.Recycle();
            up.Recycle();
        }

        private static bool IsPointInsideView(View view, float screenX, float screenY)
        {
            if (view == null || view.Visibility != ViewStates.Visible) return false;
            var rect = new Android.Graphics.Rect();
            if (!view.GetGlobalVisibleRect(rect)) return false;
            return rect.Contains((int)screenX, (int)screenY);
        }

        private static bool IsDirectionalKey(Keycode key) =>
            key == Keycode.DpadUp || key == Keycode.DpadDown || key == Keycode.DpadLeft || key == Keycode.DpadRight;

        private static bool IsEmbedUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;

            string lower = url.ToLowerInvariant();
            int queryIndex = lower.IndexOf('?');
            string pathOnly = queryIndex >= 0 ? lower[..queryIndex] : lower;

            bool isDirectVideo = pathOnly.EndsWith(".mp4")
                                 || pathOnly.EndsWith(".m3u8")
                                 || pathOnly.EndsWith(".mpd")
                                 || pathOnly.EndsWith(".webm")
                                 || pathOnly.EndsWith(".mkv");

            return !isDirectVideo;
        }

        private static string BuildVideoHtml(string url)
        {
            string lower = url.ToLowerInvariant();
            string scripts;

            if (lower.Contains(".m3u8"))
            {
                scripts = $@"
        <script src='https://cdn.jsdelivr.net/npm/hls.js@latest'></script>
        <script>
          var video = document.getElementById('{VideoElementId}');
          if (Hls.isSupported()) {{
            var hls = new Hls();
            hls.loadSource('{url}');
            hls.attachMedia(video);
            hls.on(Hls.Events.MANIFEST_PARSED, function() {{ video.play(); }});
          }} else if (video.canPlayType('application/vnd.apple.mpegurl')) {{
            video.src = '{url}';
            video.play();
          }}
        </script>";
            }
            else if (lower.Contains(".mpd"))
            {
                scripts = $@"
        <script src='https://cdn.dashjs.org/latest/dash.all.min.js'></script>
        <script>
          var player = dashjs.MediaPlayer().create();
          player.initialize(document.getElementById('{VideoElementId}'), '{url}', true);
        </script>";
            }
            else
            {
                scripts = $@"
        <script>
          var v = document.getElementById('{VideoElementId}');
          v.src = '{url}';
          v.play();
        </script>";
            }

            return $@"
    <html>
    <head>
      <meta name='viewport' content='width=device-width, initial-scale=1'>
      <style>
        html, body {{ margin:0; padding:0; background:#000; height:100%; }}
        video {{ width:100%; height:100%; object-fit:contain; }}
      </style>
    </head>
    <body>
      <video id='{VideoElementId}' playsinline controls></video>
      {scripts}
    </body>
    </html>";
        }

        public override bool DispatchKeyEvent(KeyEvent e)
        {
            if (embedWebView == null) return base.DispatchKeyEvent(e);

            if (e.Action == KeyEventActions.Up)
            {
                if (pointerModeEnabled && IsDirectionalKey(e.KeyCode))
                {
                    heldDirectionKeys.Remove(e.KeyCode);
                    UpdateDirectionFromHeldKeys();
                    return true;
                }
                return base.DispatchKeyEvent(e);
            }

            if (e.Action != KeyEventActions.Down)
                return base.DispatchKeyEvent(e);

            if (e.KeyCode == Keycode.Menu)
            {
                if (webViewTopBar?.Visibility == ViewStates.Visible) HideControls(); else ShowControls();
                return true;
            }

            if (!pointerModeEnabled)
                return base.DispatchKeyEvent(e);

            bool controlsVisible = webViewTopBar?.Visibility == ViewStates.Visible;

            switch (e.KeyCode)
            {
                case Keycode.DpadUp:
                case Keycode.DpadDown:
                case Keycode.DpadLeft:
                case Keycode.DpadRight:
                case Keycode.DpadCenter:
                case Keycode.ButtonA:
                case Keycode.Enter:
                    if (!controlsVisible) ShowControls();
                    else ResetInactivityTimer();
                    break;
            }
            
            switch (e.KeyCode)
            {
                // Cursor Movement
                case Keycode.DpadUp:
                case Keycode.DpadDown:
                case Keycode.DpadLeft:
                case Keycode.DpadRight:
                    heldDirectionKeys.Add(e.KeyCode);
                    UpdateDirectionFromHeldKeys();
                    return true;

                case Keycode.DpadCenter:
                case Keycode.ButtonA:
                case Keycode.Enter:
                    DispatchClickAtCursor();
                    return true;

                case Keycode.Back:
                    return base.DispatchKeyEvent(e);
            }

            return base.DispatchKeyEvent(e);
        }

        public override bool OnTouchEvent(MotionEvent e)
        {
            if (isTvDevice && (e.Action == MotionEventActions.Down || e.Action == MotionEventActions.HoverEnter))
            {
                if (webViewTopBar?.Visibility == ViewStates.Visible) HideControls(); else ShowControls();
                return true;
            }
            return base.OnTouchEvent(e);
        }

        protected override void OnPause()
        {
            base.OnPause();
            inactivityHandler.RemoveCallbacksAndMessages(null);
            cursorMoveHandler.RemoveCallbacksAndMessages(null);
            embedWebView?.OnPause();
        }

        protected override void OnResume()
        {
            base.OnResume();
            embedWebView?.OnResume();
        }

        public override void OnBackPressed()
        {
            if (embedWebView != null && embedWebView.CanGoBack())
            {
                embedWebView.GoBack();
                return;
            }
            FinishPlaybackAndClose();
            base.OnBackPressed();
        }

        protected override void OnDestroy()
        {
            inactivityHandler.RemoveCallbacksAndMessages(null);
            cursorMoveHandler.RemoveCallbacksAndMessages(null);
            ReleaseResources();
            base.OnDestroy();
        }

        private void FinishPlaybackAndClose()
        {
            ReleaseResources();
            Finish();
        }

        private void ReleaseResources()
        {
            if (embedWebView != null)
            {
                embedWebView.StopLoading();
                embedWebView.Destroy();
                embedWebView = null;
            }
        }
    }

    public class TvWebChromeClient(Activity activity) : WebChromeClient
    {
        readonly Activity activity = activity;
        View customView;
        ICustomViewCallback customViewCallback;

        public override void OnShowCustomView(View view, ICustomViewCallback callback)
        {
            if (customView != null) { callback.OnCustomViewHidden(); return; }
            customView = view;
            customViewCallback = callback;
            var decor = (FrameLayout)activity.Window.DecorView;
            decor.AddView(customView, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        }

        public override void OnHideCustomView()
        {
            if (customView == null) return;
            var decor = (FrameLayout)activity.Window.DecorView;
            decor.RemoveView(customView);
            customView = null;
            customViewCallback?.OnCustomViewHidden();
        }
    }

    public class TvEmbedWebViewClient(string originalUrl) : WebViewClient
    {
        readonly string allowedHost = Android.Net.Uri.Parse(originalUrl)?.Host;

        public override bool ShouldOverrideUrlLoading(WebView view, IWebResourceRequest request)
        {
            var host = request.Url?.Host;
            // Allow the embed's own host (and its subdomains/CDN) to navigate normally,
            // block everything else — this is what stops most ad-redirect popups.
            if (host != null && allowedHost != null && host.EndsWith(allowedHost))
                return false;

            return true;
        }

        public override void OnPageFinished(WebView view, string url)
        {
            base.OnPageFinished(view, url);

            // Best-effort fallback for pages whose <video> sits in the TOP frame
            // (does nothing, harmlessly, if it's behind a cross-origin iframe).
            view.EvaluateJavascript(@"
        (function() {
            try {
                document.addEventListener('keydown', function(e) {
                    if (e.keyCode === 13 || e.key === 'Enter') {
                        var v = document.querySelector('video');
                        if (v) { v.paused ? v.play() : v.pause(); }
                    }
                }, true);
            } catch (err) {}
        })();", null);
        }
    }
}