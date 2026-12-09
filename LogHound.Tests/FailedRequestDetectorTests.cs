using System;
using System.Collections.Generic;
using LogHound.Core;
using Xunit;

namespace LogHound.Tests
{
    public class FailedRequestDetectorTests
    {
        private readonly FailedRequestDetector _detector = new();
        private readonly DateTimeOffset _baseTime = new(2026, 12, 9, 10, 0, 0, TimeSpan.FromHours(3));

        private LogEntry CreateEntry(string ip, int secondsOffset, int status) => new()
        {
            Ip = ip,
            Time = _baseTime.AddSeconds(secondsOffset),
            Method = "POST",
            Path = "/login",
            Status = status
        };

        [Fact]
        public void Detect_ExactThresholdEntriesWithinWindow_ReturnsFinding()
        {
            var entries = new[]
            {
                CreateEntry("10.0.0.1", 0, 401),
                CreateEntry("10.0.0.1", 30, 401),
                CreateEntry("10.0.0.1", 60, 401)
            };
            var codes = new HashSet<int> { 401 };

            var findings = _detector.Detect(entries, codes, threshold: 3, window: TimeSpan.FromSeconds(60));

            var finding = Assert.Single(findings);
            Assert.Equal("10.0.0.1", finding.Ip);
            Assert.Equal(3, finding.Count);
            Assert.Equal(_baseTime, finding.First);
            Assert.Equal(_baseTime.AddSeconds(60), finding.Last);
        }

        [Fact]
        public void Detect_OneLessThanThresholdEntries_ReturnsEmpty()
        {
            var entries = new[]
            {
                CreateEntry("10.0.0.1", 0, 401),
                CreateEntry("10.0.0.1", 10, 401)
            };
            var codes = new HashSet<int> { 401 };

            var findings = _detector.Detect(entries, codes, threshold: 3, window: TimeSpan.FromSeconds(60));

            Assert.Empty(findings);
        }

        [Fact]
        public void Detect_EntriesSpreadWiderThanWindow_ReturnsEmpty()
        {
            var entries = new[]
            {
                CreateEntry("10.0.0.1", 0, 401),
                CreateEntry("10.0.0.1", 40, 401),
                CreateEntry("10.0.0.1", 80, 401)
            };
            var codes = new HashSet<int> { 401 };

            var findings = _detector.Detect(entries, codes, threshold: 3, window: TimeSpan.FromSeconds(60));

            Assert.Empty(findings);
        }

        [Fact]
        public void Detect_TwoIpsOnlyOneAttacking_ReturnsFindingOnlyForAttacker()
        {
            var entries = new[]
            {
                CreateEntry("10.0.0.1", 0, 401),
                CreateEntry("10.0.0.2", 5, 401),
                CreateEntry("10.0.0.1", 10, 401),
                CreateEntry("10.0.0.2", 15, 401),
                CreateEntry("10.0.0.1", 20, 401)
            };
            var codes = new HashSet<int> { 401 };

            var findings = _detector.Detect(entries, codes, threshold: 3, window: TimeSpan.FromSeconds(60));

            var finding = Assert.Single(findings);
            Assert.Equal("10.0.0.1", finding.Ip);
            Assert.Equal(3, finding.Count);
        }

        [Fact]
        public void Detect_UnorderedEntries_SortsAndDetectsAttack()
        {
            var entries = new[]
            {
                CreateEntry("10.0.0.1", 30, 401),
                CreateEntry("10.0.0.1", 0, 401),
                CreateEntry("10.0.0.1", 15, 401)
            };
            var codes = new HashSet<int> { 401 };

            var findings = _detector.Detect(entries, codes, threshold: 3, window: TimeSpan.FromSeconds(60));

            var finding = Assert.Single(findings);
            Assert.Equal("10.0.0.1", finding.Ip);
            Assert.Equal(3, finding.Count);
            Assert.Equal(_baseTime, finding.First);
            Assert.Equal(_baseTime.AddSeconds(30), finding.Last);
        }

        [Fact]
        public void Detect_MultipleCodesSetVsSingleCodeSet_FiltersCorrectly()
        {
            var entries = new[]
            {
                CreateEntry("10.0.0.1", 0, 401),
                CreateEntry("10.0.0.1", 10, 403),
                CreateEntry("10.0.0.1", 20, 401),
                CreateEntry("10.0.0.1", 30, 403)
            };

            var findingsCombined = _detector.Detect(
                entries,
                new HashSet<int> { 401, 403 },
                threshold: 3,
                window: TimeSpan.FromSeconds(60));

            var findingsOnly401 = _detector.Detect(
                entries,
                new HashSet<int> { 401 },
                threshold: 3,
                window: TimeSpan.FromSeconds(60));

            var finding = Assert.Single(findingsCombined);
            Assert.Equal(4, finding.Count);
            Assert.Empty(findingsOnly401);
        }
    }
}
