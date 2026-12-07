# Street Media

A free, open-source, native Android app for browsing TV shows — powered by [The Movie Database (TMDB)](https://www.themoviedb.org/). Hobby project, no affiliation to any person or business.

[![Latest release](https://img.shields.io/github/v/release/ahmar20/com.aa.tvshows?label=release&color=brightgreen)](https://github.com/ahmar20/com.aa.tvshows/releases/latest)
[![Downloads (total)](https://img.shields.io/github/downloads/ahmar20/com.aa.tvshows/total?label=downloads%20%28total%29)](https://github.com/ahmar20/com.aa.tvshows/releases)
[![Downloads (latest)](https://img.shields.io/github/downloads/ahmar20/com.aa.tvshows/latest/total?label=downloads%20%28latest%29)](https://github.com/ahmar20/com.aa.tvshows/releases/latest)
[![Stars](https://img.shields.io/github/stars/ahmar20/com.aa.tvshows?style=flat)](https://github.com/ahmar20/com.aa.tvshows/stargazers)
[![Forks](https://img.shields.io/github/forks/ahmar20/com.aa.tvshows?style=flat)](https://github.com/ahmar20/com.aa.tvshows/network/members)
[![Open issues](https://img.shields.io/github/issues/ahmar20/com.aa.tvshows)](https://github.com/ahmar20/com.aa.tvshows/issues)
[![Last commit](https://img.shields.io/github/last-commit/ahmar20/com.aa.tvshows)](https://github.com/ahmar20/com.aa.tvshows/commits)
[![Top language](https://img.shields.io/github/languages/top/ahmar20/com.aa.tvshows)](#)
![Platform](https://img.shields.io/badge/platform-Android%208.0%2B-3DDC84?logo=android&logoColor=white)
![.NET](https://img.shields.io/badge/.NET%20for%20Android-net10.0-512BD4?logo=dotnet&logoColor=white)

> **Status: in active development.** This started years ago as a web-scraping-based streaming app. It has since been rebuilt on the TMDB API — there is no web-scraping and streaming is based on web-embeddable links. See [What it does](#what-it-does) below for where things actually stand.

## What it does

- **Browse** trending/popular TV shows, by genre, along with search.
- **Show detail**: overview, seasons, episode list with air dates, images, streaming.
- **Schedule tab**: upcoming episodes for the shows you follow.
- **Favorites/watchlist**, with background notifications when a favorite show's next episode airs.
- **TV (Android TV / Leanback) support**: a left-rail navigation layout alongside the phone bottom-bar, so the app works on both form factors from one codebase (Not tested on TV yet).
- Background metadata refresh and local caching, so the show list stays warm between launches without re-hitting the TMDB API every time.

## Requirements

- Android 8.0 (API 26) or later. Also runs on Android TV (testing in progress).
- Your own [TMDB API key](https://www.themoviedb.org/settings/api) if you're building from source (see below).

## Installing without building

Prebuilt APKs are attached to each [Release](https://github.com/ahmar20/com.aa.tvshows/releases) — download the latest `.apk` and sideload it. The streaming sources are included from a private repo for now, which are only available in the prebuilt apk.

## Building from source

1. Install Visual Studio 2022 (17.8+) with the **.NET Multi-platform App UI development** workload, or just the .NET SDK with `dotnet workload install android`.
2. Get a free [TMDB API key](https://www.themoviedb.org/settings/api) and add it where `Helper/Secrets` expects it (not committed to the repo).
3. Clone the repo and open `com.aa.tvshows.slnx`.
4. Build/deploy `com.aa.tvshows` to a device or emulator (API 26+).

Built with .NET for Android (`net10.0-android`), AndroidX, Material Components, and [TMDB](https://www.themoviedb.org/)'s API for all show/episode data.

## Troubleshooting

If the app shows no data or seems stuck, it's almost always a TMDB connectivity issue in your region. For anything else (crashes, odd behavior), please open an [Issue](https://github.com/ahmar20/com.aa.tvshows/issues) with as much detail as you can.

## Contributing

Issues and pull requests are welcome — this is a hobby project maintained in whatever time is available alongside everyday work, so there's plenty of room to help (UI polish, dead-code cleanup from the pre-TMDB era, new features).

## Legal

All show/episode metadata and artwork is sourced from [TMDB](https://www.themoviedb.org/) via their public API. This app does not host any media content. All the content is available on publicly available websites.

This product uses the TMDB API but is not endorsed or certified by TMDB.
