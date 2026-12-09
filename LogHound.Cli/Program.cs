using System;
using System.IO;
using LogHound.Core;

namespace LogHound.Cli
{
    internal class Program
    {
        static int Main(string[] arr)
        {
            //Проверка аргумента
            if (arr.Length == 0 || string.IsNullOrWhiteSpace(arr[0]))
            {
                Console.Error.WriteLine("Ошибка: не указан путь к файлу логов.");
                return 1;
            }

            string filePath = arr[0];

            //Cуществует ли файл
            if (!File.Exists(filePath))
            {
                Console.Error.WriteLine($"Ошибка: файл не найден по пути '{filePath}'.");
                return 1;
            }

            long totalLines = 0;
            long parsedLines = 0;
            long failedLines = 0;

            try
            {
                //Построчное чтение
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
                // Защита необработанных исключений
                Console.Error.WriteLine($"Ошибка при чтении файла: {ex.Message}");
                return 1;
            }

            // Вывод
            Console.WriteLine($"Всего строк: {totalLines}");
            Console.WriteLine($"Разобрано: {parsedLines}");
            Console.WriteLine($"Не разобрано: {failedLines}");

            return 0;
        }
    }
}