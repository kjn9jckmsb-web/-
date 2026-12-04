using System;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace CharacterDesktopPet
{
    internal sealed class PetPreferences
    {
        internal const int MinimumSize = 10, MaximumSize = 500;
        private readonly string path;

        internal bool MuteKeyboard, MuteTouch;
        internal bool ShowReplies = true;
        internal int SizePercent = 100;
        internal int KeyboardVolume = 100;
        private int weatherClicks;
        internal WeatherCity City = WeatherCity.Unconfigured;

        private PetPreferences(string path)
        {
            this.path = path;
        }

        internal static PetPreferences Load(string path)
        {
            var preferences = new PetPreferences(path);
            try
            {
                XElement file = XElement.Load(path);
                preferences.MuteKeyboard = ReadBool(file, "muteKeyboard", false);
                preferences.MuteTouch = ReadBool(file, "muteTouch", false);
                preferences.ShowReplies = ReadBool(file, "showReplies", true);
                int size;
                if (int.TryParse((string)file.Element("sizePercent"), out size))
                    preferences.SizePercent = Math.Max(MinimumSize, Math.Min(MaximumSize, size));
                int volume;
                if (int.TryParse((string)file.Element("keyboardVolume"), out volume))
                    preferences.KeyboardVolume = Math.Max(0, Math.Min(100, volume));
                int clicks;
                if (int.TryParse((string)file.Element("weatherClicks"), out clicks) && clicks >= 0 && clicks < PetTheme.WeatherEvery)
                    preferences.weatherClicks = clicks;
                double latitude, longitude;
                string city = (string)file.Element("city");
                if (!string.IsNullOrWhiteSpace(city)
                    && double.TryParse((string)file.Element("latitude"), NumberStyles.Float, CultureInfo.InvariantCulture, out latitude)
                    && double.TryParse((string)file.Element("longitude"), NumberStyles.Float, CultureInfo.InvariantCulture, out longitude)
                    && Math.Abs(latitude) <= 90 && Math.Abs(longitude) <= 180)
                    preferences.City = new WeatherCity(city, latitude, longitude);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (XmlException) { }
            return preferences;
        }

        internal static PetPreferences LoadLocal()
        {
            return Load(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CharacterDesktopPets", PetTheme.Id, "settings.xml"));
        }

        internal bool CountDialogueClick()
        {
            if (PetTheme.WeatherEvery < 1) return false;
            weatherClicks = (weatherClicks + 1) % PetTheme.WeatherEvery;
            return weatherClicks == 0;
        }

        internal void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string next = path + ".new";
                new XElement("petSettings",
                    new XElement("muteKeyboard", MuteKeyboard),
                    new XElement("muteTouch", MuteTouch),
                    new XElement("showReplies", ShowReplies),
                    new XElement("sizePercent", SizePercent),
                    new XElement("keyboardVolume", KeyboardVolume),
                    new XElement("weatherClicks", weatherClicks),
                    new XElement("city", City.Name),
                    new XElement("latitude", City.Latitude),
                    new XElement("longitude", City.Longitude)).Save(next);
                if (File.Exists(path)) File.Replace(next, path, null);
                else File.Move(next, path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static bool ReadBool(XElement file, string name, bool fallback)
        {
            bool value;
            return bool.TryParse((string)file.Element(name), out value) ? value : fallback;
        }
    }
}
