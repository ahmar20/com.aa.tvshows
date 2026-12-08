using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;
using AndroidX.Preference;
using com.aa.tvshows.Helper;

namespace com.aa.tvshows
{
	[Activity(Label = "Settings", ConfigurationChanges = Android.Content.PM.ConfigChanges.Orientation | Android.Content.PM.ConfigChanges.ScreenSize)]
	public class SettingsActivity : AppCompatActivity
	{
		public override void Finish()
		{
			base.Finish();
			OverridePendingTransition(Resource.Animation.anim_pop_enter, Resource.Animation.anim_pop_exit);
		}

		protected override void OnCreate(Bundle savedInstanceState)
		{
			base.OnCreate(savedInstanceState);

			// Create your application here
			SetContentView(Resource.Layout.settings_view);
			WindowInsetsHelper.Apply(FindViewById<View>(Resource.Id.screen_root), top: true, bottom: true, sides: true);
			AppView.SetActionBarForActivity(FindViewById<AndroidX.AppCompat.Widget.Toolbar>(Resource.Id.main_toolbar), this);
			SupportFragmentManager.BeginTransaction().Replace(Resource.Id.settingsRoot, new SettingsViewFragment()).Commit();
		}

		public override bool OnSupportNavigateUp()
		{
			OnBackPressed();
			return true;
		}
	}

	public class SettingsViewFragment : PreferenceFragmentCompat
	{
		public SettingsViewFragment()
		{
		}

        public override void OnCreatePreferences(Bundle savedInstanceState, string rootKey)
		{
			var rootPrefScreen = PreferenceManager.CreatePreferenceScreen(Activity);
			PreferenceScreen = rootPrefScreen;

			var uiCategory = new PreferenceCategory(Activity) { Title = "User Interface" };
			PreferenceScreen.AddPreference(uiCategory);
			uiCategory.AddPreference(new EditTextPreference(Activity)
			{
				DialogTitle = "Number of Video Links",
				DialogMessage = "Use 'all' or 0 or leave empty to show all available links or use a number to show that many. e.g. 15",
				Key = StorageData.ShowNumberOfLinksPref,
				Text = StorageData.GetNumberOfVideoLinksSetting(),
				Title = "Episode video links",
				Summary = "Choose maximum number of streaming links to display for an episode"
			});
			uiCategory.AddPreference(new CheckBoxPreference(Activity)
			{
				Key = StorageData.ShowLatestEpisodesOrderPref,
				Checked = StorageData.GetShowLatestEpisodesFirstSetting(),
				Title = "Seasons and Episodes display order",
				Summary = "Turn on to see latest episodes listed first for a TV Show",
				SummaryOff = "First episode will be listed first",
				SummaryOn = "Latest episode will be listed first"
			});

			var homeCategory = new PreferenceCategory(Activity) { Title = "Home Screen" };
			PreferenceScreen.AddPreference(homeCategory);
			var choices = TMDbClient.HomeRowChoices();
			var homeRowsPref = new MultiSelectListPreference(Activity)
			{
				Key = StorageData.HomeRowsPref,
				Title = "Home screen rows",
				DialogTitle = "Home screen rows",
				Summary = "Choose which rows (including genres) appear on the home screen. Fewer rows load faster."
			};
			homeRowsPref.SetEntries(choices.Select(c => c.Title).ToArray());
			homeRowsPref.SetEntryValues(choices.Select(c => c.Key).ToArray());
			homeRowsPref.Values = StorageData.GetHomeRows();
			homeCategory.AddPreference(homeRowsPref);

			var mediaCategory = new PreferenceCategory(Activity) { Title = "Media Player" };
			PreferenceScreen.AddPreference(mediaCategory);
			mediaCategory.AddPreference(new CheckBoxPreference(Activity)
			{
				Key = StorageData.UseExternalMediaPlayerPref,
				Title = "Choice of media player",
				Checked = StorageData.GetUseExternalMediaPlayerSetting(),
				SummaryOn = "Use external player to play video",
				SummaryOff = "Use internal player to play video"
			});

            var regionCategory = new PreferenceCategory(Activity) { Title = "Region" };
            PreferenceScreen.AddPreference(regionCategory);
            var countries = MetadataCache.GetCachedCountries(Activity)
							.Where(c => !string.IsNullOrEmpty(c.Code) && !string.IsNullOrEmpty(c.Name))
							.OrderBy(c => c.Name)
							.ToList();

            var regionPref = new ListPreference(Activity)
            {
                Key = StorageData.RegionPref,
                Title = "Country / Region",
                Value = StorageData.GetRegion(),
                SummaryProvider = ListPreference.SimpleSummaryProvider.Instance
            };
            if (countries.Count > 0)
            {
                regionPref.SetEntries(countries.Select(c => c.Name).ToArray());
                regionPref.SetEntryValues(countries.Select(c => c.Code).ToArray());
            }
            else
            {
                // Cache hasn't been populated yet (e.g. first run with no network) — a small fallback
                // so the picker isn't empty; it'll be replaced with the full TMDB list once MetadataCache syncs.
                regionPref.SetEntries(new[] { "United States", "United Kingdom", "Pakistan" });
                regionPref.SetEntryValues(new[] { "US", "GB", "PK" });
            }
            regionCategory.AddPreference(regionPref);

            var aboutCategory = new PreferenceCategory(Activity) { Title = "App" };
			PreferenceScreen.AddPreference(aboutCategory);
			var about = new Preference(Activity) { Key = "about_app", Title = "About", Summary = "Version, developer and open source libraries" };
			about.PreferenceClick += (s, e) => AppView.StartActivityWithTransition(Activity, new Intent(Activity, typeof(AboutActivity)));
			aboutCategory.AddPreference(about);
		}
	}
}