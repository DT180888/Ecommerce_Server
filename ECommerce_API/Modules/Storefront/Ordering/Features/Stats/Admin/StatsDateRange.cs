using System;

namespace ECommerce_API.Modules.Ordering.Features.Stats
{
    public static class StatsDateRange
    {
        public static (DateTime Start, DateTime End, TimeSpan Duration) Resolve(DateTime? from, DateTime? to)
        {
            var end = to ?? DateTime.UtcNow;
            var start = from ?? end.AddDays(-30);

            if (start > end)
            {
                (start, end) = (end, start);
            }

            return (start, end, end - start);
        }

        public static (DateTime PrevStart, DateTime PrevEnd) ResolvePreviousPeriod(DateTime start, DateTime end)
        {
            var duration = end - start;
            if (duration <= TimeSpan.Zero)
            {
                duration = TimeSpan.FromDays(30);
            }

            var prevStart = start - duration;
            var prevEnd = start;
            return (prevStart, prevEnd);
        }

        public static double CalculateGrowth(double current, double previous)
        {
            if (previous == 0)
            {
                return current > 0 ? 100.0 : 0.0;
            }

            return Math.Round(((current - previous) / previous) * 100.0, 1);
        }
    }
}

