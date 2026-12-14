using System;
using System.Collections.Generic;
using System.Linq;

namespace LogHound.Core;

public class ScanDetector
{
    public IReadOnlyList<Finding> Detect(
        IEnumerable<LogEntry> entries,
        int threshold,
        TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(entries);

        if (threshold < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(threshold), "Пороговое значение должно быть не меньше 1.");
        }

        if (window < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(window), "Временное окно не может быть отрицательным.");
        }

        var findings = new List<Finding>();

        var groupedByIp = entries
            .Where(e => e.Status == 404)
            .GroupBy(e => e.Ip);

        foreach (var group in groupedByIp)
        {
            var sortedEntries = group.OrderBy(e => e.Time).ToList();

            if (sortedEntries.Count < threshold)
            {
                continue;
            }

            var pathCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            int left = 0;

            for (int right = 0; right < sortedEntries.Count; right++)
            {
                string rightPath = sortedEntries[right].Path;
                pathCounts[rightPath] = pathCounts.GetValueOrDefault(rightPath) + 1;

                while (sortedEntries[right].Time - sortedEntries[left].Time > window)
                {
                    string leftPath = sortedEntries[left].Path;
                    if (--pathCounts[leftPath] == 0)
                    {
                        pathCounts.Remove(leftPath);
                    }
                    left++;
                }

                if (pathCounts.Count >= threshold)
                {
                    while (right + 1 < sortedEntries.Count &&
                           sortedEntries[right + 1].Time - sortedEntries[left].Time <= window)
                    {
                        right++;
                        string nextPath = sortedEntries[right].Path;
                        pathCounts[nextPath] = pathCounts.GetValueOrDefault(nextPath) + 1;
                    }

                    findings.Add(new Finding(
                        Ip: group.Key,
                        Count: pathCounts.Count,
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
