using System;
using System.Collections.Generic;

namespace com.aa.tvshows.Helper
{
    public static class Sources
    {
        /// <summary>
        /// HDHUB4U can be accessed to search for TV Shows
        /// using IMDB ID and then their relevant page can
        /// be searched for Episode Links for each Season.
        /// </summary>
        public const string HDHub4U_Base_Link = "https://new16.hdhub4u.cl/";
        public const string HDHub4U_Search_Url = "https://search.pingora.fyi/collections/post/documents/search";
        // https://play4u.org/series/ttXXXXXX/s-XX/ep-XX
        public const string Play4U_Base_Link = "https://play4u.org";

        public static List<string> HLS_Stream_Servers =
            new List<string>
            {
                "hdstream4u.com"
            };
        
        /// <summary>
        /// Web-based Playback Sources
        /// </summary>
        public const string Vidfast_Base_Link = "https://vidfast.vc";
        
        /// <inheritdoc cref="Vidfast_Base_Link"/>
        public const string Vidnest_Base_Link = "https://vidnest.fun";

        public const string Cinesrc_Base_Link = "https://cinesrc.st";
        
        /// <inheritdoc cref="Vidfast_Base_Link"/>
        public const string Vixsrc_Base_Link = "https://vixsrc.to";

        private static string GetVidfastEmbedLink(string tmdbId, int seasonNumber, int episodeNumber)
        {
            if (string.IsNullOrEmpty(tmdbId) || seasonNumber == 0 || episodeNumber == 0) throw new Exception("TMDb ID, Season Number or Episode Number cannot be empty.");
            // Format: https://vidfast.vc/tv/{id}/{season}/{episode}
            return Vidfast_Base_Link + $"/tv/{tmdbId}/{seasonNumber}/{episodeNumber}";
        }

        private static string GetVidnestEmbedLink(string tmdbId, int seasonNumber, int episodeNumber)
        {
            if (string.IsNullOrEmpty(tmdbId) || seasonNumber == 0 || episodeNumber == 0) throw new Exception("TMDb ID, Season Number or Episode Number cannot be empty.");
            // Format: https://vidnest.fun/tv/{id}/{season}/{episode}
            return Vidnest_Base_Link + $"/tv/{tmdbId}/{seasonNumber}/{episodeNumber}";
        }

        private static string GetCinesrcEmbedLink(string tmdbId, int seasonNumber, int episodeNumber)
        {
            if (string.IsNullOrEmpty(tmdbId) || seasonNumber == 0 || episodeNumber == 0) throw new Exception("TMDb ID, Season Number or Episode Number cannot be empty.");
            // Format: https://cinesrc.st/embed/tv/1396?s=1&e=1
            return Vidnest_Base_Link + $"/embed/tv/{tmdbId}?s={seasonNumber}&e={episodeNumber}";
        }

        private static string GetVixsrcEmbedLink(string tmdbId, int seasonNumber, int episodeNumber)
        {
            if (string.IsNullOrEmpty(tmdbId) || seasonNumber == 0 || episodeNumber == 0) throw new Exception("TMDb ID, Season Number or Episode Number cannot be empty.");
            // Format: https://vixsrc.to/tv/{id}/{season}/{episode}
            return Vixsrc_Base_Link + $"/tv/{tmdbId}/{seasonNumber}/{episodeNumber}";
        }

        public static List<StreamingUri> GenerateEmbedLinks(string tmdbId, int seasonNumber, int episodeNumber)
        {
            return
            [
                new StreamingUri() { StreamingQuality = "Embed-01", StreamingUrl = new Uri(GetVidfastEmbedLink(tmdbId, seasonNumber, episodeNumber)) },

                new StreamingUri() { StreamingQuality = "Embed-02", StreamingUrl = new Uri(GetVidnestEmbedLink(tmdbId, seasonNumber, episodeNumber)) },

                new StreamingUri() { StreamingQuality = "Embed-03", StreamingUrl = new Uri(GetCinesrcEmbedLink(tmdbId, seasonNumber, episodeNumber)) },

                new StreamingUri() { StreamingQuality = "Embed-04", StreamingUrl = new Uri(GetVixsrcEmbedLink(tmdbId, seasonNumber, episodeNumber)) }
            ];
        }

        public class HDHub4U_Season_Link
        {
            public string PostTitle { get; set; }
            public string Permalink { get; set; }
            public string ImdbId { get; set; }

            /// <summary>
            /// Only to be used to get streaming link from the season page
            /// </summary>
            public int EpisodeNumber { get; set; }
        }
    }
}
