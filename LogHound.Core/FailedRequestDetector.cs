using System;
using System.Collections.Generic;
using System.Linq;

namespace LogHound.Core;

public record Finding(
    string Ip,
    int Count,
    DateTimeOffset First,
    DateTimeOffset Last
);

public class FailedRequestDetector
{
    public IReadOnlyList<Finding> Detect(
        IEnumerable<LogEntry> entries,
        ISet<int> codes,
        int threshold,
        TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(codes);

        if (threshold < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(threshold), "Пороговое значение должно быть не меньше 1");
        }

        if (window < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(window), "Временное окно не может быть отрицательным");
        }

    }

        if (codes.Count == 0)
        {
            return Array.Empty<Finding>();
        }

        var findings = new List<Finding>();
        var groupedByIp = entries
            .Where(e => codes.Contains(e.Status))
            .GroupBy(e => e.Ip);

        foreach (var group in groupedByIp)
        {
            var sortedEntries = group.OrderBy(e => e.Time).ToList();

            if (sortedEntries.Count < threshold)
            {
                continue;
            }

            int left = 0;
            for (int right = 0; right < sortedEntries.Count; right++)
            {
                while (sortedEntries[right].Time - sortedEntries[left].Time > window)
                {
                    left++;
                }

                int currentCount = right - left + 1;
                if (currentCount >= threshold)
                {
                    while (right + 1 < sortedEntries.Count &&
                           sortedEntries[right + 1].Time - sortedEntries[left].Time <= window)
                    {
                        right++;
                    }

                    findings.Add(new Finding(
                        Ip: group.Key,
                        Count: right - left + 1,
                        First: sortedEntries[left].Time,
                        Last: sortedEntries[right].Time
                    ));
                    break;
                }
            }
        }
        return findings;
    }
}
