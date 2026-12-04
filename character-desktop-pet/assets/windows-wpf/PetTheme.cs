using System.Windows.Media;

namespace CharacterDesktopPet
{
    internal static class PetTheme
    {
        // Keep the identifier stable for this pet's saved preferences and single-instance lock.
        internal const string Id = "starling-starter";
        internal const string Name = "星星桌宠";
        internal const string Description = "在桌前陪你工作的小伙伴";
        internal const string Version = "1.1.2.0";
        internal static readonly int WeatherEvery = 5;
        internal static readonly bool Rain = true;

        internal static readonly Color Ink = Color.FromRgb(48, 40, 63);
        internal static readonly Color Muted = Color.FromRgb(106, 88, 112);
        internal static readonly Color Accent = Color.FromRgb(158, 80, 113);
        internal static readonly Color AccentSoft = Color.FromRgb(249, 226, 236);
        internal static readonly Color Panel = Color.FromRgb(255, 250, 252);
        internal static readonly Color Rule = Color.FromRgb(239, 221, 232);
        internal static readonly Color Paper = Color.FromRgb(254, 247, 232);
        internal static readonly Color Highlight = Color.FromRgb(250, 193, 111);
        internal static readonly Color Surface = Color.FromRgb(236, 222, 244);
        internal static readonly Color Shell = Color.FromRgb(160, 105, 148);
        internal static readonly Color Atmosphere = Color.FromRgb(91, 89, 153);
        internal static readonly Color Night = Color.FromRgb(36, 34, 73);
        internal static readonly Color Skin = Color.FromRgb(255, 217, 191);
        internal static readonly Color SkinShade = Color.FromRgb(239, 175, 151);

        // The emblem is drawn in a centered 9 by 9 area. Reuse it on selected surfaces.
        internal const string Emblem = "M0,-4 C.45,-1.45 1.45,-.45 4,0 C1.45,.45 .45,1.45 0,4 C-.45,1.45 -1.45,.45 -4,0 C-1.45,-.45 -.45,-1.45 0,-4 Z";

        internal static readonly string[] Replies =
        {
            "你回来啦！",
            "今天也一起加油\n(●'◡'●)",
            "让我伸个懒腰",
            "我在这里陪你呢",
            "慢慢来\n先歇一小会儿",
            "叮咚\n收到你的问候！"
        };
    }
}
