using System;
using System.Collections.Generic;
using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;

namespace com.aa.tvshows.Helper
{
    /// <summary>TV show detail page: the season list on the left, replacing the dropdown used on
    /// phone. Same selected/focused-state styling as GenreAdapter, just for seasons.</summary>
    public class SeasonsAdapter : RecyclerView.Adapter
    {
        readonly List<SeasonData> seasons;
        int selected = -1;

        public event Action<int> ItemClick;

        public SeasonsAdapter(List<SeasonData> seasons)
        {
            this.seasons = seasons;
        }

        public override int ItemCount => seasons.Count;

        public void SetSelected(int position)
        {
            var previous = selected;
            selected = position;
            if (previous >= 0) NotifyItemChanged(previous);
            if (selected >= 0) NotifyItemChanged(selected);
        }

        public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
        {
            var view = LayoutInflater.From(parent.Context).Inflate(Resource.Layout.item_season, parent, false);
            return new SeasonHolder(view, position => ItemClick?.Invoke(position));
        }

        public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
        {
            if (holder is SeasonHolder season)
            {
                season.Name.Text = seasons[position].SeasonName;
                season.ItemView.Selected = position == selected;
            }
        }
    }

    public class SeasonHolder : RecyclerView.ViewHolder
    {
        public TextView Name { get; }

        public SeasonHolder(View itemView, Action<int> click) : base(itemView)
        {
            Name = itemView.FindViewById<TextView>(Resource.Id.season_name);
            itemView.Click += (s, e) =>
            {
                var position = AdapterPosition;
                if (position >= 0) click(position);
            };
        }
    }
}
