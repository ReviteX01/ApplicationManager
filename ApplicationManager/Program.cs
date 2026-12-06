using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var databasePath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "ApplicationManager",
    "database.json");
var databaseDirectory = Path.GetDirectoryName(databasePath)!;
Directory.CreateDirectory(databaseDirectory);

var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
var database = LoadDatabase();
if (!File.Exists(databasePath))
{
    SaveDatabase();
}

while (true)
{
    var loginResult = Login();
    if (loginResult.Role == LoginRole.Exit)
    {
        break;
    }

    if (loginResult.Role == LoginRole.Admin)
    {
        AdminMenu();
    }
    else if (loginResult.Role == LoginRole.Student)
    {
        StudentMenu(loginResult.FirstName!, loginResult.LastName!, loginResult.Group!);
    }
}

LoginResult Login()
{
    while (true)
    {
        Console.Clear();
        Console.Write(
            "\t\tЛаскаво просимо в Application Manager!\n" +
            "==============================================================================\n" +
            "\tВведіть свої дані для доступу до системи у такому форматі:\n" +
            "Прізвище Ім'я Номер Групи\n" +
            "Для виходу введіть 0.\n");

        var input = Console.ReadLine();
        if (input == "admin")
        {
            return new LoginResult(LoginRole.Admin);
        }

        if (input == "0")
        {
            return new LoginResult(LoginRole.Exit);
        }

        if (input is not null &&
            (Regex.IsMatch(input, @"^\p{Lu}\p{Ll}* \p{Lu}\p{Ll}* \p{Lu}-\p{Nd}\p{Nd}$") ||
             Regex.IsMatch(input, @"^\p{Lu}\p{Ll}* \p{Lu}\p{Ll}* \p{Lu}\p{Lu}-\p{Nd}\p{Nd}$")))
        {
            var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return new LoginResult(LoginRole.Student, parts[1], parts[0], parts[2]);
        }

        Console.WriteLine("Неправильно введені дані, спробуйте ще раз!");
        Console.WriteLine("Натисніть клавішу Enter, щоб продовжити.");
        Console.ReadLine();
    }
}

void StudentMenu(string firstName, string lastName, string group)
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine($"Вітаємо, {firstName} {lastName} ({group})!");
        Console.WriteLine("1. Отримати сертифікат");
        Console.WriteLine("2. Створити запит");
        Console.WriteLine("3. Переглянути мої запити");
        Console.WriteLine("0. Вийти з облікового запису");
        Console.Write("Ваш вибір: ");

        switch (Console.ReadLine())
        {
            case "1":
                Console.Clear();
                Console.WriteLine("СЕРТИФІКАТ");
                Console.WriteLine("Цей сертифікат видано студенту:");
                Console.WriteLine($"{firstName} {lastName}");
                Console.WriteLine($"Група: {group}");
                Pause();
                break;
            case "2":
                CreateRequest(firstName, lastName, group);
                break;
            case "3":
                ShowStudentRequests(firstName, lastName, group);
                break;
            case "0":
                return;
            default:
                Console.WriteLine("Невідомий пункт меню.");
                Pause();
                break;
        }
    }
}

void CreateRequest(string firstName, string lastName, string group)
{
    Console.Clear();
    Console.WriteLine("Введіть текст запиту:");
    var text = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(text))
    {
        Console.WriteLine("Запит не може бути порожнім.");
        Pause();
        return;
    }

    database.Requests.Add(new StudentRequest
    {
        Id = database.Requests.Count == 0 ? 1 : database.Requests.Max(request => request.Id) + 1,
        FirstName = firstName,
        LastName = lastName,
        Group = group,
        Text = text,
        Resolved = 0,
        Approved = null,
        CreatedAt = DateTimeOffset.Now
    });
    SaveDatabase();
    Console.WriteLine("Запит збережено.");
    Pause();
}

void ShowStudentRequests(string firstName, string lastName, string group)
{
    Console.Clear();
    var requests = database.Requests
        .Where(request => request.FirstName == firstName && request.LastName == lastName && request.Group == group)
        .OrderBy(request => request.Id)
        .ToList();

    Console.WriteLine("МОЇ ЗАПИТИ");
    if (requests.Count == 0)
    {
        Console.WriteLine("У вас поки немає запитів.");
    }
    else
    {
        foreach (var request in requests)
        {
            Console.WriteLine($"\nЗапит №{request.Id} від {request.CreatedAt:yyyy-MM-dd HH:mm}");
            Console.WriteLine(request.Text);
            Console.WriteLine(GetRequestStatus(request));
        }
    }

    Pause();
}

void AdminMenu()
{
    while (true)
    {
        Console.Clear();
        var openCount = database.Requests.Count(request => request.Resolved == 0);
        Console.WriteLine("ПАНЕЛЬ АДМІНІСТРАТОРА");
        Console.WriteLine($"1. Відкриті запити ({openCount} невирішених)");
        Console.WriteLine("0. Вийти з облікового запису");
        Console.Write("Ваш вибір: ");

        switch (Console.ReadLine())
        {
            case "1":
                ReviewOpenRequests();
                break;
            case "0":
                return;
            default:
                Console.WriteLine("Невідомий пункт меню.");
                Pause();
                break;
        }
    }
}

void ReviewOpenRequests()
{
    while (true)
    {
        Console.Clear();
        var requests = database.Requests
            .Where(request => request.Resolved == 0)
            .OrderBy(request => request.Id)
            .ToList();

        Console.WriteLine($"ВІДКРИТІ ЗАПИТИ ({requests.Count} невирішених)");
        if (requests.Count == 0)
        {
            Console.WriteLine("Невирішених запитів немає.");
            Pause();
            return;
        }

        for (var index = 0; index < requests.Count; index++)
        {
            var request = requests[index];
            Console.WriteLine($"\n{index + 1}. Запит №{request.Id} — {request.FirstName} {request.LastName}, група {request.Group}");
            Console.WriteLine(request.Text);
        }

        Console.WriteLine("Введіть номер запиту для розгляду або 0, щоб повернутися.");
        Console.Write("Ваш вибір: ");
        var input = Console.ReadLine();
        if (input == "0")
        {
            return;
        }

        if (!int.TryParse(input, out var selectedNumber) || selectedNumber < 1 || selectedNumber > requests.Count)
        {
            Console.WriteLine("Неправильний номер запиту.");
            Pause();
            continue;
        }

        var selectedRequest = requests[selectedNumber - 1];
        Console.WriteLine("1. Схвалити");
        Console.WriteLine("2. Відхилити");
        Console.WriteLine("0. Повернутися до списку");
        Console.Write("Ваш вибір: ");
        switch (Console.ReadLine())
        {
            case "1":
                ResolveRequest(selectedRequest, approved: true);
                break;
            case "2":
                ResolveRequest(selectedRequest, approved: false);
                break;
            case "0":
                break;
            default:
                Console.WriteLine("Невідомий пункт меню.");
                Pause();
                break;
        }
    }
}

void ResolveRequest(StudentRequest request, bool approved)
{
    request.Resolved = 1;
    request.Approved = approved;
    SaveDatabase();
    Console.WriteLine(approved ? "Запит схвалено." : "Запит відхилено.");
    Pause();
}

string GetRequestStatus(StudentRequest request)
{
    if (request.Resolved == 0)
    {
        return "Статус: очікує розгляду.";
    }

    return request.Approved == true ? "Статус: схвалено." : "Статус: відхилено.";
}

void Pause()
{
    Console.WriteLine("\nНатисніть клавішу Enter, щоб продовжити.");
    Console.ReadLine();
}

ApplicationDatabase LoadDatabase()
{
    if (!File.Exists(databasePath))
    {
        return new ApplicationDatabase();
    }

    var contents = File.ReadAllText(databasePath, Encoding.UTF8);
    return JsonSerializer.Deserialize<ApplicationDatabase>(contents) ?? new ApplicationDatabase();
}

void SaveDatabase()
{
    var contents = JsonSerializer.Serialize(database, jsonOptions);
    File.WriteAllText(databasePath, contents, Encoding.UTF8);
}

enum LoginRole
{
    Exit,
    Student,
    Admin
}

record LoginResult(LoginRole Role, string? FirstName = null, string? LastName = null, string? Group = null);

sealed class ApplicationDatabase
{
    public List<StudentRequest> Requests { get; set; } = [];
}

sealed class StudentRequest
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Group { get; set; } = "";
    public string Text { get; set; } = "";
    public int Resolved { get; set; }
    public bool? Approved { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
