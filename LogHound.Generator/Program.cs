using System.Globalization;
using System.Text;

if (args.Length < 2)
{
    Console.Error.WriteLine("Использование: LogHound.Generator <путь_к_файлу> <число_строк> [seed]");
    return 1;
}

string filePath = args[0];
if (!int.TryParse(args[1], out int totalLines) || totalLines < 8)
{
    Console.Error.WriteLine("Ошибка: число строк должно быть целым числом не менее 8.");
    return 1;
}

Random random;
if (args.Length >= 3)
{
    if (!int.TryParse(args[2], out int seed))
    {
        Console.Error.WriteLine("Ошибка: seed должен быть целым числом.");
        return 1;
    }
    random = new Random(seed);
}
else
{
    random = new Random();
}

var ipPool = Enumerable.Range(1, 25)
    .Select(i => $"192.168.1.{10 + i}")
    .ToList();

string[] methods = ["GET", "POST", "PUT", "DELETE"];
string[] paths = ["/", "/login", "/api/users", "/api/orders", "/products", "/about", "/dashboard"];

string attackerIp = ipPool[random.Next(ipPool.Count)];
int burstLength = Math.Min(totalLines, random.Next(8, 13));
int burstStartIndex = random.Next(0, totalLines - burstLength + 1);

DateTimeOffset currentTime = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(3));

string? directory = Path.GetDirectoryName(filePath);
if (!string.IsNullOrEmpty(directory))
{
    Directory.CreateDirectory(directory);
}

using var writer = new StreamWriter(filePath, false, Encoding.UTF8);

for (int i = 0; i < totalLines; i++)
{
    bool isAttackLine = i >= burstStartIndex && i < burstStartIndex + burstLength;

    string ip;
    string method;
    string path;
    int statusCode;

    if (isAttackLine)
    {
        ip = attackerIp;
        method = "POST";
        path = "/login";
        statusCode = 401;
        currentTime = currentTime.AddMilliseconds(random.Next(200, 750));
    }
    else
    {
        ip = ipPool[random.Next(ipPool.Count)];
        method = methods[random.Next(methods.Length)];
        path = paths[random.Next(paths.Length)];

        int roll = random.Next(100);
        statusCode = roll < 80 ? 200 : (roll < 90 ? 404 : (roll < 96 ? 403 : 500));
        currentTime = currentTime.AddMilliseconds(random.Next(100, 5000));
    }

    int responseSize = statusCode == 200 ? random.Next(512, 15000) : random.Next(128, 512);
    string formattedTime = currentTime.ToString("dd/MMM/yyyy:HH:mm:ss zzz", CultureInfo.InvariantCulture);

    string logLine = $"{ip} - - [{formattedTime}] \"{method} {path} HTTP/1.1\" {statusCode} {responseSize}";
    writer.WriteLine(logLine);
}

Console.WriteLine($"Файл успешно сгенерирован: {filePath} (строк: {totalLines})");
return 0;
