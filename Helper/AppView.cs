using Android.App;
using Android.Content;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;
using AndroidX.AppCompat.Widget;
using AndroidX.Core.Content;
using AndroidX.Core.Widget;
using AndroidX.SwipeRefreshLayout.Widget;
using com.aa.tvshows.Models;
using Square.Picasso;
using System;
using System.Threading.Tasks;

namespace com.aa.tvshows.Helper
{
    public static class AppView
    {
        /// <summary>Hooks a flat toolbar up as the support action bar with an up arrow (Settings, About, Genres).</summary>
        public static void SetActionBarForActivity(AndroidX.AppCompat.Widget.Toolbar toolbar, AppCompatActivity activity)
        {
            if (activity == null) throw new ArgumentNullException(nameof(activity));
            if (toolbar == null) throw new ArgumentNullException(nameof(toolbar));

            activity.SetSupportActionBar(toolbar);
            activity.SupportActionBar.SetDisplayShowHomeEnabled(true);
            activity.SupportActionBar.SetDisplayHomeAsUpEnabled(true);
        }

        public static void HandleItemShowEpisodeClick(object item, Context context)
        {
            var pageLink = string.Empty;
            if (item is MediaCard card)
            {
                pageLink = card.PageLink;
            }
            else if (item is CalenderScheduleList calenderItem)
            {
                pageLink = calenderItem.PageLink;
            }
            else if (item is ShowList showItem)
            {
                pageLink = showItem.PageLink;
            }
            else if (item is SearchList searchItem)
            {
                pageLink = searchItem.PageLink;
            }
            else if (item is EpisodeList episodeItem)
            {
                pageLink = episodeItem.PageLink;
            }
            else if (item is SearchSuggestionsData searchSuggestion)
            {
                pageLink = searchSuggestion.ItemLink;
            }
            else if (item is GenresShow genreShow)
            {
                pageLink = genreShow.PageLink;
            }
            else if (item is ShowEpisodeDetails episodeDetailLink)
            {
                pageLink = episodeDetailLink.EpisodeLink;
            }
            else if (item is SeriesDetails seriesDetailLink)
            {
                pageLink = seriesDetailLink.SeriesLink;
            }

            if (string.IsNullOrEmpty(pageLink))
            {
                Error.Instance.ShowErrorTip("Link is empty.", context);
                return;
            }

            // Episode pages were folded into the show's own page -- season rows expand inline
            // instead of pushing a separate screen (TMDB has no streams, so that screen never had
            // anything else to offer). An episode link now just opens its show.
            if (TMDbClient.IsEpisodeLink(pageLink) && TMDbClient.TryParseEpisodeLink(pageLink, out int showId, out _, out _))
            {
                pageLink = TMDbClient.LinkScheme + showId;
            }

            var intent = new Intent(context, typeof(ShowDetailActivity));
            intent.PutExtra("itemLink", pageLink);
            StartActivityWithTransition(context, intent);
        }

        /// <summary>Opens a new screen with a slide/fade instead of the default hard cut.</summary>
        public static void StartActivityWithTransition(Context context, Intent intent)
        {
            context.StartActivity(intent);
            (context as Activity)?.OverridePendingTransition(Resource.Animation.anim_enter, Resource.Animation.anim_exit);
        }

        /// <summary>Call instead of Finish() on a pushed screen so the back transition matches the forward one.</summary>
        public static void FinishWithTransition(Activity activity)
        {
            activity.Finish();
            activity.OverridePendingTransition(Resource.Animation.anim_pop_enter, Resource.Animation.anim_pop_exit);
        }

        /// <summary>
        /// Empty / error state. With <paramref name="isFavorite"/> it is the "My List is empty" message;
        /// otherwise it is the connection error. The retry button only shows when there is something to retry.
        /// </summary>
        public static void SetEmptyView(LinearLayoutCompat view, bool show, bool isFavorite = false, Action retryAction = default)
        {
            if (view is null) return;

            view.Visibility = show ? ViewStates.Visible : ViewStates.Gone;
            view.RemoveAllViews();
            if (!show)
            {
                return;
            }
            var context = view.Context;
            var parent = LayoutInflater.From(view.Context).Inflate(Resource.Layout.empty_view, null, false);
            // inflating with a null root loses the proper LayoutParams subtype for this parent, which
            // otherwise left the icon+text shrink-wrapped into a narrow column instead of spanning the screen
            parent.LayoutParameters = new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            var emptyHeader = parent.FindViewById<AppCompatTextView>(Resource.Id.empty_view_header);
            var emptyContent = parent.FindViewById<AppCompatTextView>(Resource.Id.empty_view_content);
            var emptyImage = parent.FindViewById<AppCompatImageView>(Resource.Id.empty_view_tagline_image);
            var emptyRetryBtn = parent.FindViewById<AppCompatButton>(Resource.Id.empty_view_retry_btn);
            if (isFavorite)
            {
                emptyHeader.Text = context.Resources.GetString(Resource.String.empty_favorites_header);
                emptyContent.Text = context.Resources.GetString(Resource.String.empty_favorites_content);
                emptyImage.SetImageDrawable(ContextCompat.GetDrawable(parent.Context, Resource.Drawable.baseline_favorite_24));
            }
            else
            {
                emptyHeader.Text = context.Resources.GetString(Resource.String.internet_error_header);
                emptyContent.Text = context.Resources.GetString(Resource.String.internet_error_content);
                emptyImage.SetImageDrawable(ContextCompat.GetDrawable(parent.Context, Resource.Drawable.sharp_error_outline_24));
            }

            if (retryAction == null)
            {
                emptyRetryBtn.Visibility = ViewStates.Gone;
            }
            else
            {
                emptyRetryBtn.Click += delegate { view.RemoveAllViews(); retryAction.Invoke(); };
            }
            if (!isFavorite) AnimHelper.SetAlphaAnimation(emptyImage);
            view.AddView(parent);
        }

        public static void ShowLoadingView(View view, bool show)
        {
            if (view is null) return;
            if (view is SwipeRefreshLayout swipe)
            {
                if (swipe.Refreshing && show) return;
                swipe.Enabled = !show;
                swipe.Refreshing = show;
            }
            else if (view is ContentLoadingProgressBar prog)
            {
                prog.Indeterminate = true;
                prog.Visibility = show ? ViewStates.Visible : ViewStates.Gone;
            }
            else
            {
                view.Visibility = show ? ViewStates.Visible : ViewStates.Gone;
            }
        }

        /// <summary>
        /// Loads artwork into a tile, hero or thumbnail. The view's own background (the dark card shape)
        /// is the placeholder, so tiles never flash a loading image; a missing url just leaves it blank.
        /// </summary>
        public static void LoadPicture(ImageView imageView, string url) => LoadPicture(imageView, url, 0, 0);

        /// <summary>
        /// Same, but with an explicit pixel size (instead of waiting to measure the view) so the request
        /// matches what CardImages.Preload asked for and is served straight from the memory cache.
        /// </summary>
        public static void LoadPicture(ImageView imageView, string url, int width, int height)
        {
            if (imageView == null) return;
            EnsureImageLoader(imageView.Context);

            var picasso = Picasso.Get();
            picasso.CancelRequest(imageView);
            if (string.IsNullOrEmpty(url))
            {
                imageView.SetImageDrawable(null);
                return;
            }
            var request = picasso.Load(url);
            if (width > 0 && height > 0) request = request.Resize(width, height);
            else request = request.Fit();
            request.CenterCrop().Into(imageView);
        }

        static bool imageLoaderReady;

        /// <summary>
        /// Picasso's default memory cache is only ~15% of the app heap, which is too small to keep a whole
        /// home screen of preloaded posters, so older ones get evicted and re-decoded while scrolling. This
        /// installs a bigger one (up to a quarter of the heap). Must run before the first Picasso.Get().
        /// </summary>
        public static void EnsureImageLoader(Context context)
        {
            if (imageLoaderReady || context == null) return;
            imageLoaderReady = true;
            try
            {
                var maxBytes = Java.Lang.Runtime.GetRuntime().MaxMemory();
                var cacheBytes = (int)System.Math.Min(maxBytes / 4, 96L * 1024 * 1024);
                var picasso = new Picasso.Builder(context.ApplicationContext)
                    .MemoryCache(new Square.Picasso.LruCache(cacheBytes))
                    .Build();
                Picasso.SetSingletonInstance(picasso);
            }
            catch (System.Exception)
            {
                // Picasso was already created elsewhere - keep its default cache.
            }
        }

        public static async void LoadImageIntoView<T>(T imageLink, AppCompatImageView imageView)
        {
            Picasso picassoContext = Picasso.Get();
            RequestCreator picassoRequest = null;
            if (imageLink is string link)
            {
                picassoRequest = picassoContext.Load(link);
            }
            else if (imageLink is Task<string> linkTask)
            {
                string imageUri = await linkTask;
                picassoRequest = picassoContext.Load(string.IsNullOrEmpty(imageUri) ? "com.aa.tvshows" : imageUri);
            }
            else
            {
                throw new Exception("invalid image link");
            }
            picassoRequest.Error(Resource.Drawable.no_image)
                .Placeholder(Resource.Drawable.loading)
                .Into(imageView);
        }
    }
}
