using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using LogHound.Core;

namespace LogHound.Cli
{
    internal class Program
    {
        static int Main(string[] arr)
        {
            if (arr.Length == 0 || string.IsNullOrWhiteSpace(arr[0]) || arr[0].StartsWith("--"))
            {
                Console.Error.WriteLine("Ошибка: не указан путь к файлу логов.");
                return 1;
            }

            string filePath = arr[0];

            if (!File.Exists(filePath))
            {
                Console.Error.WriteLine($"Ошибка: файл не найден по пути '{filePath}'.");
                return 1;
            }

            long totalLines = 0;
            long parsedLines = 0;
            long failedLines = 0;

            HashSet<int> codes = new HashSet<int> { 401 };
            int threshold = 5;
            int window = 60;
            string? reportPath = null;
            string mode = "failed";
            string format = "text";

            for (int i = 1; i < arr.Length; i++)
            {
                string arg = arr[i];

                if (arg == "--codes")
                {
                    if (i + 1 >= arr.Length)
                    {
                        Console.Error.WriteLine("Ошибка: не указано значение для --codes.");
                        return 1;
                    }

                    string[] parts = arr[++i].Split(',', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 0)
                    {
                        Console.Error.WriteLine("Ошибка: список кодов --codes пуст.");
                        return 1;
                    }

                    codes.Clear();
                    foreach (string part in parts)
                    {
                        if (!int.TryParse(part.Trim(), out int code))
                        {
                            Console.Error.WriteLine($"Ошибка: код статуса '{part}' не является числом.");
                            return 1;
                        }
                        codes.Add(code);
                    }
                }
                else if (arg == "--threshold")
                {
                    if (i + 1 >= arr.Length || !int.TryParse(arr[++i], out threshold))
                    {
                        Console.Error.WriteLine("Ошибка: значение --threshold должно быть целым числом.");
                        return 1;
                    }

                    if (threshold < 1)
                    {
                        Console.Error.WriteLine("Ошибка: значение --threshold не может быть меньше 1.");
                        return 1;
                    }
                }
                else if (arg == "--window")
                {
                    if (i + 1 >= arr.Length || !int.TryParse(arr[++i], out window))
                    {
                        Console.Error.WriteLine("Ошибка: значение --window должно быть целым числом.");
                        return 1;
                    }

                    if (window < 1)
                    {
                        Console.Error.WriteLine("Ошибка: значение --window должно быть положительным числом.");
                        return 1;
                    }
                }
                else if (arg == "--report")
                {
                    if (i + 1 >= arr.Length || string.IsNullOrWhiteSpace(arr[i + 1]) || arr[i + 1].StartsWith("--"))
                    {
                        Console.Error.WriteLine("Ошибка: не указан путь к файлу отчёта для --report.");
                        return 1;
                    }

                    reportPath = arr[++i];
                }
                else if (arg == "--mode")
                {
                    if (i + 1 >= arr.Length)
                    {
                        Console.Error.WriteLine("Ошибка: не указано значение для --mode.");
                        return 1;
                    }

                    string modeValue = arr[++i].ToLowerInvariant();
                    if (modeValue != "failed" && modeValue != "scan")
                    {
                        Console.Error.WriteLine($"Ошибка: недопустимый режим '{modeValue}'. Допустимые значения: failed, scan.");
                        return 1;
                    }

                    mode = modeValue;
                }
                else if (arg == "--format")
                {
                    if (i + 1 >= arr.Length)
                    {
                        Console.Error.WriteLine("Ошибка: не указано значение для --format.");
                        return 1;
                    }

                    string formatValue = arr[++i].ToLowerInvariant();
                    if (formatValue != "text" && formatValue != "json")
                    {
                        Console.Error.WriteLine($"Ошибка: недопустимый формат '{formatValue}'. Допустимые значения: text, json.");
                        return 1;
                    }

                    format = formatValue;
                }
                else
                {
                    Console.Error.WriteLine($"Ошибка: неизвестный параметр '{arg}'.");
                    return 1;
                }
            }

            var entries = new List<LogEntry>();

            try
            {
                foreach (string line in File.ReadLines(filePath))
                {
                    totalLines++;

                    if (LogParser.TryParse(line, out LogEntry entry))
                    {
                        parsedLines++;
                        entries.Add(entry);
                    }
                    else
                    {
                        failedLines++;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Ошибка при чтении файла: {ex.Message}");
                return 1;
            }

            IReadOnlyList<Finding> findings;
            TimeSpan windowSpan = TimeSpan.FromSeconds(window);

            if (mode == "scan")
            {
                var scanDetector = new ScanDetector();
                findings = scanDetector.Detect(entries, threshold, windowSpan);
            }
            else
            {
                var failedDetector = new FailedRequestDetector();
                findings = failedDetector.Detect(entries, codes, threshold, windowSpan);
            }

            if (format == "json")
            {
                var jsonOptions = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };

                string jsonOutput = JsonSerializer.Serialize(findings, jsonOptions);
                Console.WriteLine(jsonOutput);
            }
            else
            {
                Console.WriteLine($"Всего строк: {totalLines}");
                Console.WriteLine($"Разобрано: {parsedLines}");
                Console.WriteLine($"Не разобрано: {failedLines}");

                if (findings.Count == 0)
                {
                    Console.WriteLine("Подозрительной активности не найдено");
                }
                else
                {
                    Console.WriteLine($"Обнаружено находок: {findings.Count}");
                    foreach (Finding finding in findings)
                    {
                        Console.WriteLine($"{finding.Ip} | count: {finding.Count} | {finding.First:O} — {finding.Last:O}");
                    }
                }
            }

            if (reportPath != null)
            {
                try
                {
                    var csvLines = new List<string> { "ip,count,first,last" };

                    foreach (Finding finding in findings)
                    {
                        string first = finding.First.ToString("O", CultureInfo.InvariantCulture);
                        string last = finding.Last.ToString("O", CultureInfo.InvariantCulture);
                        csvLines.Add($"{finding.Ip},{finding.Count},{first},{last}");
                    }

                    File.WriteAllLines(reportPath, csvLines, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"Ошибка при записи отчёта в '{reportPath}': {ex.Message}");
                    return 1;
                }
            }

            return 0;
        }
    }
}
