using System;
using StardewValley;

namespace StardewModdingAPI.Utilities
{
    public class SDate : IEquatable<SDate>
    {
        private const int DaysInSeason = 28;
        private static readonly string[] Keys = { "spring", "summer", "fall", "winter" };

        public int Day { get; }
        public Season Season => (Season)SeasonIndex;
        public int SeasonIndex { get; }
        public string SeasonKey => Keys[SeasonIndex];
        public int Year { get; }
        public DayOfWeek DayOfWeek => (DayOfWeek)(Day % 7);
        public int DaysSinceStart => (Year - 1) * DaysInSeason * 4 + SeasonIndex * DaysInSeason + Day;

        public SDate(int day, string season) : this(day, season, (int)Game.Read("year"))
        {
        }

        public SDate(int day, Season season) : this(day, season, (int)Game.Read("year"))
        {
        }

        public SDate(int day, Season season, int year) : this(day, (int)season, year)
        {
        }

        public SDate(int day, string season, int year) : this(day, Array.IndexOf(Keys, season?.Trim().ToLowerInvariant()), year)
        {
        }

        private SDate(int day, int season, int year)
        {
            if (season < 0 || season >= Keys.Length) throw new ArgumentException("Unknown season");
            if (year < 1) throw new ArgumentException("The year must be at least 1");
            // day 0 only exists as the day before the game starts
            var first = season == 0 && year == 1 ? 0 : 1;
            if (day < first || day > DaysInSeason) throw new ArgumentException("Invalid day of the month: " + day);
            Day = day;
            SeasonIndex = season;
            Year = year;
        }

        public static SDate Now() => new SDate((int)Game.Read("dayOfMonth"), (string)Game.Read("currentSeason"), (int)Game.Read("year"));

        public static SDate FromDaysSinceStart(int daysSinceStart)
        {
            if (daysSinceStart < 0) throw new ArgumentException("The number of days can't be negative");
            if (daysSinceStart == 0) return new SDate(0, 0, 1);
            var index = daysSinceStart - 1;
            return new SDate(index % DaysInSeason + 1, index / DaysInSeason % 4, index / (DaysInSeason * 4) + 1);
        }

        public static SDate From(WorldDate date)
        {
            if (date == null) return null;
            return new SDate((int)Game.Member(date, "DayOfMonth"), Convert.ToInt32(Game.Member(date, "Season")), (int)Game.Member(date, "Year"));
        }

        public WorldDate ToWorldDate() => new WorldDate(Year, Season, Day);

        public SDate AddDays(int offset) => FromDaysSinceStart(DaysSinceStart + offset);

        public string ToLocaleString(bool withYear = true)
        {
            var season = char.ToUpperInvariant(SeasonKey[0]) + SeasonKey.Substring(1);
            return season + " " + Day + (withYear ? ", Year " + Year : "");
        }

        public override string ToString() => Day.ToString("00") + " " + SeasonKey + " Y" + Year;

        public bool Equals(SDate other) => this == other;
        public override bool Equals(object other) => other is SDate date && this == date;
        public override int GetHashCode() => DaysSinceStart;

        public static bool operator ==(SDate date, SDate other) => date?.DaysSinceStart == other?.DaysSinceStart;
        public static bool operator !=(SDate date, SDate other) => !(date == other);
        public static bool operator >(SDate date, SDate other) => date?.DaysSinceStart > other?.DaysSinceStart;
        public static bool operator >=(SDate date, SDate other) => date?.DaysSinceStart >= other?.DaysSinceStart;
        public static bool operator <(SDate date, SDate other) => date?.DaysSinceStart < other?.DaysSinceStart;
        public static bool operator <=(SDate date, SDate other) => date?.DaysSinceStart <= other?.DaysSinceStart;
    }
}
