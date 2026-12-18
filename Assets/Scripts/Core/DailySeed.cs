using System;

namespace Tilevault.Core
{
    // Pure and stable: every player on a given UTC date gets the same board, today and in a year.
    public static class DailySeed
    {
        public static ulong ForDate(int year, int month, int day)
        {
            ulong packed = (ulong)(year * 10000 + month * 100 + day);

            // SplitMix64's finaliser as an avalanche, so consecutive days give unrelated boards.
            ulong z = packed + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public static ulong ForDate(DateTime date) => ForDate(date.Year, date.Month, date.Day);

        public static int DayNumber(DateTime date) => date.Year * 10000 + date.Month * 100 + date.Day;

        public static DateTime FromDayNumber(int dayNumber) =>
            new DateTime(dayNumber / 10000, dayNumber / 100 % 100, dayNumber % 100);
    }
}
