using Android.Content;
using com.aa.tvshows.Models;
using Square.Picasso;
using System.Collections.Generic;

namespace com.aa.tvshows.Helper
{
    /// <summary>
    /// One place that decides which image a tile uses and at what pixel size, so the tile itself and the
    /// background preloader ask Picasso for the exact same thing. Picasso's memory cache is keyed on url
    /// plus resize/crop, so a preload only helps if it matches how the tile will later request it.
    /// </summary>
    public static class CardImages
    {
        public static string Url(MediaCard card, CardLayout layout) =>
            layout == CardLayout.Wide ? card.Backdrop("w780") ?? card.Poster("w342") : card.Poster("w342");

        public static void Size(Context context, CardLayout layout, out int width, out int height)
        {
            var res = context.Resources;
            width = res.GetDimensionPixelSize(layout == CardLayout.Wide ? Resource.Dimension.card_wide_width : Resource.Dimension.card_poster_width);
            height = res.GetDimensionPixelSize(layout == CardLayout.Wide ? Resource.Dimension.card_wide_height : Resource.Dimension.card_poster_height);
        }

        /// <summary>
        /// Starts downloading and decoding every tile image of a row right away, at low priority, so it
        /// is already in Picasso's memory cache by the time the user scrolls there. Tiles that are on
        /// screen are requested at normal priority and always jump ahead of this queue.
        /// </summary>
        public static void Preload(Context context, IEnumerable<MediaCard> cards, CardLayout layout)
        {
            if (context == null || cards == null) return;
            AppView.EnsureImageLoader(context);
            Size(context, layout, out var w, out var h);
            var picasso = Picasso.Get();
            foreach (var card in cards)
            {
                var url = Url(card, layout);
                if (string.IsNullOrEmpty(url)) continue;
                picasso.Load(url)
                    .Resize(w, h)
                    .CenterCrop()
                    .Priority(Picasso.Priority.Low)
                    .Fetch();
            }
        }
    }
}
