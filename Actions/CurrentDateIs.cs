using System;
using System.Text.RegularExpressions;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Game.Questing;
using DaggerfallWorkshop.Utility;

namespace Game.Mods.QuestActionsExtension.Actions
{
    public class CurrentDateIs : ActionTemplate
    {
        // Value of a part that was not written in the quest. Such a part is not checked.
        private const int Any = -1;

        // The position in the array is the number the game uses (month 0-11, weekday 0-6)
        private static readonly string[] MonthNames =
        {
            "morningstar", "sunsdawn", "firstseed", "rainshand", "secondseed", "midyear",
            "sunsheight", "lastseed", "hearthfire", "frostfall", "sunsdusk", "eveningstar",
        };

        private static readonly string[] WeekdayNames =
        {
            "sundas", "morndas", "tirdas", "middas", "turdas", "fredas", "loredas",
        };

        private int _day = Any;     // 1-30
        private int _month = Any;   // 0-11
        private int _weekday = Any; // 0-6, 0 = Sundas

        // Each part is optional: "(?: ... )?". "(?i)" ignores upper/lower case.
        public override string Pattern =>
            @"(?i)current-date is" +
            @"(?: day (?<day>\d+))?" +
            @"(?: month (?<month>\d+|[a-z]+))?" +
            @"(?: weekday (?<weekday>[a-z]+))?\s*$";

        public CurrentDateIs(Quest parentQuest) : base(parentQuest)
        {
            IsTriggerCondition = true;
            IsAlwaysOnTriggerCondition = true;
        }

        public override IQuestAction CreateNew(string source, Quest parentQuest)
        {
            Match match = Test(source);
            if (!match.Success) return null;

            // Read each part. A part that is not written stays "Any".
            int day = Any;
            int month = Any;
            int weekday = Any;

            if (match.Groups["day"].Success)
            {
                day = Parser.ParseInt(match.Groups["day"].Value);
                if (day < 1 || day > 30) return null; // not a real day
            }

            if (match.Groups["month"].Success)
            {
                month = ParseMonth(match.Groups["month"].Value);
                if (month == Any) return null; // not a real month
            }

            if (match.Groups["weekday"].Success)
            {
                weekday = Array.IndexOf(WeekdayNames, match.Groups["weekday"].Value.ToLower());
                if (weekday == -1) return null; // not a real weekday name
            }

            // "current-date is" with nothing after it would be always true, so refuse it
            if (day == Any && month == Any && weekday == Any) return null;

            return new CurrentDateIs(parentQuest)
            {
                _day = day,
                _month = month,
                _weekday = weekday,
            };
        }

        // Accepts "9" (the 9th month) or "hearthfire". Returns the game number 0-11, or Any if it is not valid.
        private static int ParseMonth(string text)
        {
            int number;
            if (int.TryParse(text, out number))
            {
                // The quest writer counts from 1, the game counts from 0
                return number >= 1 && number <= 12 ? number - 1 : Any;
            }

            int index = Array.IndexOf(MonthNames, text.ToLower());
            return index == -1 ? Any : index;
        }

        public override bool CheckTrigger(Task caller)
        {
            DaggerfallDateTime now = DaggerfallUnity.Instance.WorldTime.Now;

            // Reading DayOfMonth also fixes the date if it is out of range, so read it first
            int today = now.DayOfMonth;

            // Every written part must match. The first part that does not match makes the answer "no".
            if (_day != Any && _day != today) return false;
            if (_month != Any && _month != now.Month) return false;

            // Do not use now.DayValue: it is not the weekday. The weekday is the day counted from 0, in groups of 7.
            if (_weekday != Any && _weekday != now.Day % 7) return false;

            return true;
        }

        #region Serialization

        [FullSerializer.fsObject("v1")]
        public struct SaveDataV1
        {
            public int Day;
            public int Month;
            public int Weekday;
        }

        public override object GetSaveData()
        {
            return new SaveDataV1
            {
                Day = _day,
                Month = _month,
                Weekday = _weekday,
            };
        }

        public override void RestoreSaveData(object dataIn)
        {
            if (dataIn == null) return;

            var data = (SaveDataV1)dataIn;
            _day = data.Day;
            _month = data.Month;
            _weekday = data.Weekday;
        }

        #endregion
    }
}
