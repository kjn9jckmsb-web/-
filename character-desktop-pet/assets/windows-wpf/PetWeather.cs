using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace CharacterDesktopPet
{
    internal sealed class WeatherCity
    {
        internal static readonly WeatherCity Unconfigured = new WeatherCity("", 0, 0);
        internal readonly string Name;
        internal readonly double Latitude, Longitude;
        internal bool IsConfigured { get { return Name.Length != 0; } }

        internal WeatherCity(string name, double latitude, double longitude)
        {
            Name = name;
            Latitude = latitude;
            Longitude = longitude;
        }
    }

    internal static class PetWeather
    {
        private static readonly HttpClient Client = CreateClient();
        private static readonly object ForecastLock = new object();
        private const string ForecastUrl = "https://api.open-meteo.com/v1/forecast";
        private const string CityUrl = "https://geocoding-api.open-meteo.com/v1/search";
        private static WeatherCity forecastCity;
        private static Task<string> recentForecast;
        private static DateTime forecastRequested;

        private static HttpClient CreateClient()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            return new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        }

        internal static Task<string> ReadAsync(WeatherCity city)
        {
            lock (ForecastLock)
            {
                DateTime now = DateTime.UtcNow;
                if (forecastCity == city && now - forecastRequested < TimeSpan.FromMinutes(1))
                    return recentForecast;
                forecastCity = city;
                forecastRequested = now;
                return recentForecast = FetchAsync(city);
            }
        }

        private static async Task<string> FetchAsync(WeatherCity city)
        {
            string url = string.Format(CultureInfo.InvariantCulture,
                "{0}?latitude={1}&longitude={2}&current=temperature_2m,weather_code", ForecastUrl, city.Latitude, city.Longitude);
            try
            {
                return Describe(city, await Client.GetStringAsync(url).ConfigureAwait(false));
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return city.Name + " · 天气暂不可用";
        }

        internal static async Task<WeatherCity> FindCityAsync(string name)
        {
            string query = name.Trim();
            if (query.Length < 2 || query.Length > 70) return null;
            string url = CityUrl + "?name=" + Uri.EscapeDataString(query.Replace('，', ',')) + "&count=1&language=zh";
            string json = await Client.GetStringAsync(url).ConfigureAwait(false);
            var response = new JavaScriptSerializer().Deserialize<Locations>(json);
            if (response == null || response.results == null || response.results.Length == 0) return null;
            Location result = response.results[0];
            if (string.IsNullOrWhiteSpace(result.name) || !result.latitude.HasValue || !result.longitude.HasValue)
                return null;
            return new WeatherCity(result.name, result.latitude.Value, result.longitude.Value);
        }

        internal static string Describe(WeatherCity city, string json)
        {
            var response = new JavaScriptSerializer().Deserialize<Forecast>(json);
            if (response == null || response.current == null
                || !response.current.temperature_2m.HasValue || !response.current.weather_code.HasValue)
                return city.Name + " · 天气暂不可用";
            Current current = response.current;
            return string.Format(CultureInfo.InvariantCulture, "{0} · {1}  {2:0.#} °C",
                city.Name, WeatherLabel(current.weather_code.Value), current.temperature_2m.Value);
        }

        private static string WeatherLabel(int code)
        {
            if (code == 0) return "晴";
            if (code == 1 || code == 2) return "多云";
            if (code == 3) return "阴";
            if (code == 45 || code == 48) return "雾";
            if (code >= 51 && code <= 57) return "毛毛雨";
            if (code == 61 || code == 63 || code == 65) return "雨";
            if (code == 66 || code == 67) return "冻雨";
            if (code >= 71 && code <= 77) return "雪";
            if (code >= 80 && code <= 82) return "阵雨";
            if (code == 85 || code == 86) return "阵雪";
            if (code >= 95 && code <= 99) return "雷阵雨";
            return "天气未知";
        }

        private sealed class Forecast
        {
            public Current current { get; set; }
        }

        private sealed class Current
        {
            public double? temperature_2m { get; set; }
            public int? weather_code { get; set; }
        }

        private sealed class Locations
        {
            public Location[] results { get; set; }
        }

        private sealed class Location
        {
            public string name { get; set; }
            public double? latitude { get; set; }
            public double? longitude { get; set; }
        }
    }
}
