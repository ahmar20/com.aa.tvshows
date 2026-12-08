using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Widget;
using AndroidX.Preference;
using Newtonsoft.Json;

namespace com.aa.tvshows.Helper
{
    public static class StorageData
    {
        private static readonly Context DataContext = Application.Context;
        private static readonly string GetAppDataPath = System.Environment.GetFolderPath
            (System.Environment.SpecialFolder.Personal, System.Environment.SpecialFolderOption.Create);
        private const string FavoritesFileName = "UserFavorites.json";
        private static readonly string FavoritesFilePath = GetAppDataPath + "/" + FavoritesFileName;
        private static readonly string InternalStoragePath = DataContext.FilesDir.AbsolutePath + "/" + DataContext.Resources.GetString(Resource.String.app_name);

        const string UserSettingsFileName = "user_settings";
        public static ISharedPreferences localPrefs = PreferenceManager.GetDefaultSharedPreferences(DataContext);
        public const string ShowNumberOfLinksPref = "show_all_links_setting";
        public const string ShowLatestEpisodesOrderPref = "seasons_episodes_order_setting";
        public const string UseExternalMediaPlayerPref = "use_external_player_setting";
        public const string ScheduleDaysBackPref = "schedule_days_back_setting";
        public const string ScheduleDaysForwardPref = "schedule_days_forward_setting";
        public const string RegionPref = "pref_region";
        public const string HomeRowsPref = "home_rows_setting";
        /// <summary>Rows shown on the home screen until the user picks their own in Settings.</summary>
        public static readonly string[] DefaultHomeRows = { "trending", "popular", "top_rated" };


        public static async Task<bool> IsMarkedFavorite(SeriesDetails series)
        {
            if (series is null) return false;

            if (await GetFavoriteSeriesDataForKey(series.SeriesLink) is SeriesDetails) return true;
            return false;
        }

        public static async Task<List<SeriesDetails>> GetSeriesListFromFavoritesFile()
        {
            if (await GetFavoritesFileData() is string fileData)
            {
                try
                {
                    if (JsonConvert.DeserializeObject<List<SeriesDetails>>(fileData) is List<SeriesDetails> seriesList)
                    {
                        return seriesList.OrderBy(a => a.Title).ToList();
                    }
                }
                catch(JsonReaderException)
                {
                    Error.Instance.ShowErrorTip("Favorites data is corrupt. Emptying file...", DataContext);
                    await SaveFavoritesFileData("");
                }
                catch(Exception e)
                {
                    Error.Instance.ShowErrorTip("Favorites loading error: " + e.Message, DataContext);
                }
            }
            return null;
        }

        public static async Task<bool> RemoveSeriesFromFavoritesFile(SeriesDetails series)
        {
            if (series is null) return false;

            List<SeriesDetails> seriesList;
            if (await GetSeriesListFromFavoritesFile() is List<SeriesDetails> savedSeries)
            {
                seriesList = savedSeries;
            }
            else
            {
                seriesList = new List<SeriesDetails>();
            }
            if (seriesList.Remove(seriesList.Where(a => a.SeriesLink == series.SeriesLink).FirstOrDefault()))
            {
                if (await SaveFavoritesFileData(JsonConvert.SerializeObject(seriesList)))
                {
                    return true;
                }
            }
            return false;
        }

        public static async Task<bool> ExportSavedFavoritesToFile()
        {
            if (await GetFavoritesFileData() is string favoritesFile)
            {
                try
                {
                    if (!Directory.Exists(InternalStoragePath))
                    {
                        Directory.CreateDirectory(InternalStoragePath);
                    }
                    if (await SaveFavoritesFileData(favoritesFile, InternalStoragePath + "/" + FavoritesFileName))
                    {
                        Error.Instance.ShowErrorTip("Favorites were successfully saved in " + InternalStoragePath + ".", DataContext, ToastLength.Long);
                        return true;
                    }
                    return false;
                }
                catch(Exception e)
                {
                    Error.Instance.ShowErrorTip(e.Message, DataContext);
                    return false;
                }
            }
            else
            {
                Error.Instance.ShowErrorTip("No favorites were found to export.", DataContext);
                return false;
            }
        }

        public static async Task<bool> ImportSavedFavoritesFromFile()
        {
            return false;
        }

        private static async Task<SeriesDetails> GetFavoriteSeriesDataForKey(string seriesLink)
        {
            if (string.IsNullOrEmpty(seriesLink)) return null;

            if (await GetSeriesListFromFavoritesFile() is List<SeriesDetails> seriesData)
            {
                return seriesData.Where(a => a.SeriesLink == seriesLink).FirstOrDefault();
            }
            return null;
        }

        private static async Task<string> GetFavoritesFileData()
        {
            try
            {
                if (File.Exists(FavoritesFilePath))
                {
                    return await File.ReadAllTextAsync(FavoritesFilePath);
                }
            }
            catch (Exception ex)
            {
                Error.Instance.ShowErrorTip(ex.Message, DataContext);
            }

            return null;
        }

        public static async Task<bool> SaveSeriesToFavoritesFile(SeriesDetails series)
        {
            if (series is null) return false;

            List<SeriesDetails> seriesList;
            if (await GetSeriesListFromFavoritesFile() is List<SeriesDetails> savedSeries)
            {
                seriesList = savedSeries;
            }
            else
            {
                seriesList = new List<SeriesDetails>();
            }
            if (seriesList.Where(a => a.SeriesLink == series.SeriesLink).FirstOrDefault() is SeriesDetails saved)
            {
                // already here
                if (!seriesList.Remove(saved)) return false;
                seriesList.Add(series);
            }
            else
            {
                seriesList.Add(series);
            }
            if (!await SaveFavoritesFileData(JsonConvert.SerializeObject(seriesList)))
            {
                return false;
            }
            return true;
        }

        private static async Task<bool> SaveFavoritesFileData(string data, string path = default)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || string.IsNullOrWhiteSpace(path)) path = FavoritesFilePath;

                if (File.Exists(path))
                {
                    await File.WriteAllTextAsync(path, data);
                }
                else
                {
                    using var writer = File.CreateText(path);
                    await writer.WriteAsync(data);
                }
                return true;
            }
            catch (Exception ex)
            {
                Error.Instance.ShowErrorTip(ex.Message, DataContext);
            }

            return false;
        }

        public static bool GetShowLatestEpisodesFirstSetting()
        {
            return localPrefs.GetBoolean(ShowLatestEpisodesOrderPref, false);
        }

        public static string GetNumberOfVideoLinksSetting()
        {
            return localPrefs.GetString(ShowNumberOfLinksPref, "all");
        }

        public static bool GetUseExternalMediaPlayerSetting()
        {
            return localPrefs.GetBoolean(UseExternalMediaPlayerPref, false);
        }

        public static int GetScheduleDaysBack() => localPrefs.GetInt(ScheduleDaysBackPref, 1);

        public static void SetScheduleDaysBack(int days) => localPrefs.Edit().PutInt(ScheduleDaysBackPref, days).Commit();

        public static int GetScheduleDaysForward() => localPrefs.GetInt(ScheduleDaysForwardPref, 7);

        public static void SetScheduleDaysForward(int days) => localPrefs.Edit().PutInt(ScheduleDaysForwardPref, days).Commit();

        /// <summary>Keys of the home rows to show (see TMDbClient.HomeRowChoices); the default three when nothing is chosen.</summary>
        public static HashSet<string> GetHomeRows()
        {
            var stored = localPrefs.GetStringSet(HomeRowsPref, null);
            return stored == null || stored.Count == 0 ? new HashSet<string>(DefaultHomeRows) : new HashSet<string>(stored);
        }

        public static string GetHomeRowsSignature() => string.Join(",", GetHomeRows().OrderBy(k => k, StringComparer.Ordinal));

        public static string GetRegion()
        {
            var stored = localPrefs.GetString(RegionPref, null);
            if (!string.IsNullOrEmpty(stored)) return stored;

            try
            {
                var deviceCountry = Java.Util.Locale.Default.Country;
                if (!string.IsNullOrEmpty(deviceCountry)) return deviceCountry.ToUpperInvariant();
            }
            catch (Exception) { }

            return "US";
        }

        public static void SetRegion(string region) => localPrefs.Edit().PutString(RegionPref, region).Commit();

    }
}