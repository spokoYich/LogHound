using System;
using System.Collections.Generic;
using System.IO;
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
                else
                {
                    Console.Error.WriteLine($"Ошибка: неизвестный параметр '{arg}'.");
                    return 1;
                }
            }

            try
            {
                foreach (string line in File.ReadLines(filePath))
                {
                    totalLines++;

                    if (LogParser.TryParse(line, out _))
                    {
                        parsedLines++;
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

            Console.WriteLine($"Всего строк: {totalLines}");
            Console.WriteLine($"Разобрано: {parsedLines}");
            Console.WriteLine($"Не разобрано: {failedLines}");

            return 0;
        }
    }
}
