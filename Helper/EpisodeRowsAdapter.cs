using System;
using System.Collections.Generic;
using System.Globalization;
using Android.Content;
using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Newtonsoft.Json;

namespace com.aa.tvshows.Helper
{
    public class EpisodeRowsAdapter : RecyclerView.Adapter
    {
        List<ShowEpisodeDetails> items = new List<ShowEpisodeDetails>();
        readonly HashSet<string> expanded = new HashSet<string>();
        readonly HashSet<string> pendingFocus = new HashSet<string>(); // rows that *just* expanded

        readonly HashSet<string> loadingSource = new HashSet<string>();

        public override int ItemCount => items.Count;

        private static string GetEpisodeKey(ShowEpisodeDetails episode)
        {
            if (!string.IsNullOrWhiteSpace(episode.EpisodeLink))
                return episode.EpisodeLink;

            return $"{episode.SeasonNumber}_{episode.EpisodeIndex}_{episode.EpisodeFullNameNumber}";
        }

        public void SetItems(IEnumerable<ShowEpisodeDetails> episodes)
        {
            items = [.. episodes ?? new List<ShowEpisodeDetails>()];
            NotifyDataSetChanged();
        }

        public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
        {
            var view = LayoutInflater.From(parent.Context).Inflate(Resource.Layout.item_episode, parent, false);
            return new EpisodeRowHolder(view,
                position =>
                {
                    if (position < 0 || position >= items.Count) return;
                    var key = GetEpisodeKey(items[position]);
                    if (!expanded.Remove(key))
                    {
                        expanded.Add(key);
                        pendingFocus.Add(key);
                    }
                    NotifyItemChanged(position);
                },
                PlayEpisode);
        }

        public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
        {
            if (holder is not EpisodeRowHolder row) return;

            var episode = items[position];
            var key = GetEpisodeKey(episode);
            var number = episode.EpisodeIndex > 0 ? episode.EpisodeIndex.ToString(CultureInfo.InvariantCulture) : string.Empty;
            row.Title.Text = string.IsNullOrEmpty(number) ? episode.EpisodeFullNameNumber : $"{number}. {episode.EpisodeFullNameNumber}";

            var meta = new List<string>();
            if (!string.IsNullOrEmpty(episode.EpisodeAirDate) && episode.EpisodeAirDate != "Unknown")
            {
                meta.Add(DateText.Short(episode.EpisodeAirDate));
            }
            if (!string.IsNullOrEmpty(episode.EpisodeRuntime)) meta.Add(episode.EpisodeRuntime);
            row.Meta.Text = string.Join("  •  ", meta);
            row.Meta.Visibility = meta.Count == 0 ? ViewStates.Gone : ViewStates.Visible;

            row.Overview.Text = episode.EpisodeSummary;
            row.Overview.Visibility = string.IsNullOrWhiteSpace(episode.EpisodeSummary) ? ViewStates.Gone : ViewStates.Visible;

            var isExpanded = expanded.Contains(key);
            var isLoading = loadingSource.Contains(key);

            row.Overview.SetMaxLines(isExpanded ? int.MaxValue : 3);
            row.PlayButton.Visibility = isExpanded ? ViewStates.Visible : ViewStates.Gone;
            row.PlayButton.Enabled = !isLoading;
            row.PlayButton.Text = isLoading
                ? row.PlayButton.Resources.GetString(Resource.String.action_loading)
                : row.PlayButton.Resources.GetString(Resource.String.action_play);

            AppView.LoadPicture(row.Thumb, episode.EpisodeImage);
            row.Number.Text = number;
            row.Number.Visibility = string.IsNullOrEmpty(episode.EpisodeImage) ? ViewStates.Visible : ViewStates.Gone;

            if (isExpanded && pendingFocus.Remove(episode.EpisodeLink))
            {
                // Post, not RequestFocus() directly - the button just became Visible this same pass
                // and isn't laid out/focusable yet until the next layout cycle.
                row.PlayButton.Post(() => row.PlayButton.RequestFocus());
            }
        }

        async void PlayEpisode(int position, Context context)
        {
            if (position < 0 || position >= items.Count) return;
            if (items[position] != null && DateTime.Parse(items[position].EpisodeAirDate) > DateTime.Now)
            {
                Error.Instance.ShowErrorTip("This episode is not watchable, the air date is in the future.", context);
                return;
            }
            var episode = items[position];
            var key = GetEpisodeKey(episode);
            if (loadingSource.Contains(key)) return;

            loadingSource.Add(key);
            NotifyItemChanged(position);

            var streams = new List<StreamingUri>();
            try
            {
                streams.AddRange(Sources.GenerateEmbedLinks(tmdbId: episode.ShowTmdbId, seasonNumber: episode.SeasonNumber, episodeNumber: episode.EpisodeIndex));
                //if (await WebData.SearchSeasonPageByImdbIdAsync(episode.EpisodeLink, seasonNumber: episode.SeasonNumber)
                //    is not Sources.HDHub4U_Season_Link seasonLink)
                //{
                //    Error.Instance.ShowErrorTip("Failed to find season page for the episode.", context);
                //}
                //else
                //{
                //    seasonLink.EpisodeNumber = episode.EpisodeIndex;
                //    var hlsLink = await WebData.GetEpisodeStreamingLinkFromSeasonPageAsync(seasonLink);
                //    hlsLink?.ForEach(link =>
                //    {
                //        if (!string.IsNullOrWhiteSpace(link))
                //            streams.Add(new StreamingUri
                //            {
                //                StreamingUrl = new Uri(link),
                //                StreamingQuality = "HLS",
                //                PosterUrl = episode.EpisodeImage
                //            });
                //    });
                //}
            }
            finally
            {
                loadingSource.Remove(key);
                var current = items.IndexOf(episode);
                if (current >= 0) NotifyItemChanged(current);
            }

            if (streams == null || streams.Count == 0)
            {
                Error.Instance.ShowErrorTip("No playback source is available for this episode yet.", context);
                return;
            }

            var firstUrl = streams[0].StreamingUrl?.OriginalString ?? string.Empty;
            var isDirectVideo = firstUrl.ToLowerInvariant().Contains(".mp4")
                                || firstUrl.ToLowerInvariant().Contains(".m3u8")
                                || firstUrl.ToLowerInvariant().Contains(".mpd");

            if (StorageData.GetUseExternalMediaPlayerSetting() && isDirectVideo)
            {
                var viewIntent = new Intent(Intent.ActionView);
                viewIntent.SetDataAndType(Android.Net.Uri.Parse(firstUrl), "video/*");
                context.StartActivity(Intent.CreateChooser(viewIntent, "Open video using"));
            }
            else
            {
                var intent = new Intent(context, typeof(PlayerActivity));
                intent.PutExtra("mediaStreams", JsonConvert.SerializeObject(streams));
                context.StartActivity(intent);
            }
        }
    }

    public class EpisodeRowHolder : RecyclerView.ViewHolder
    {
        public ImageView Thumb { get; }
        public TextView Number { get; }
        public TextView Title { get; }
        public TextView Meta { get; }
        public TextView Overview { get; }
        public Button PlayButton { get; }

        public EpisodeRowHolder(View itemView, Action<int> toggleExpand, Action<int, Context> play) : base(itemView)
        {
            Thumb = itemView.FindViewById<ImageView>(Resource.Id.ep_thumb);
            Number = itemView.FindViewById<TextView>(Resource.Id.ep_number);
            Title = itemView.FindViewById<TextView>(Resource.Id.ep_title);
            Meta = itemView.FindViewById<TextView>(Resource.Id.ep_meta);
            Overview = itemView.FindViewById<TextView>(Resource.Id.ep_overview);
            PlayButton = itemView.FindViewById<Button>(Resource.Id.ep_play_btn);

            itemView.Click += (s, e) =>
            {
                var position = AdapterPosition;
                if (position >= 0) toggleExpand(position);
            };
            PlayButton.Click += (s, e) =>
            {
                var position = AdapterPosition;
                if (position >= 0) play(position, itemView.Context);
            };
            PlayButton.SetOnKeyListener(new RowBoundaryKeyListener(direction =>
            {
                itemView.RequestFocus(); // hands off to the row's own default focus search
                return itemView.FocusSearch(direction);
            }));
        }
    }

    public static class DateText
    {
        public static string Short(string isoDate)
        {
            return DateTime.TryParse(isoDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)
                : isoDate;
        }
    }

    /// Catches a key press on one view and hands it to a callback instead of letting the system's
    /// default FocusSearch run from that exact view.
    public class RowBoundaryKeyListener(Func<FocusSearchDirection, View> redirect) : Java.Lang.Object, View.IOnKeyListener
    {
        readonly Func<FocusSearchDirection, View> redirect = redirect;

        public bool OnKey(View v, Keycode keyCode, KeyEvent e)
        {
            if (e.Action != KeyEventActions.Down) return false;
            FocusSearchDirection? direction = keyCode switch
            {
                Keycode.DpadUp => FocusSearchDirection.Up,
                Keycode.DpadDown => FocusSearchDirection.Down,
                Keycode.DpadLeft => FocusSearchDirection.Left,
                Keycode.DpadRight => FocusSearchDirection.Right,
                _ => null
            };
            if (direction == null) return false;

            var next = redirect(direction.Value);
            next?.RequestFocus();
            return true; // consumed either way - never let the default search run from the button itself
        }
    }
}