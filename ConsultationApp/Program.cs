var builder = WebApplication.CreateBuilder(args);

// Добавить сервисы
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Хранение заявок в памяти (потокобезопасный список)
var requests = new List<ConsultationRequest>();
var requestsLock = new object();

// GET /api/health — проверка статуса приложения
app.MapGet("/api/health", () =>
{
    return Results.Ok(new { status = "ok" });
})
.WithName("HealthCheck")
.WithOpenApi()
.Produces(200);

// POST /api/requests — создание новой заявки
app.MapPost("/api/requests", (ConsultationRequestInput input) =>
{
    // Валидация данных
    if (string.IsNullOrWhiteSpace(input.Fio))
        return Results.BadRequest("ФИО не может быть пустым");
    
    if (input.Fio.Length < 2)
        return Results.BadRequest("ФИО должно быть не менее 2 символов");

    if (string.IsNullOrWhiteSpace(input.Department))
        return Results.BadRequest("Отдел не может быть пустым");
    
    if (input.Department.Length < 2)
        return Results.BadRequest("Название отдела должно быть не менее 2 символов");

    if (string.IsNullOrWhiteSpace(input.Topic))
        return Results.BadRequest("Тема обращения не может быть пустой");
    
    if (input.Topic.Length < 5)
        return Results.BadRequest("Тема обращения должна быть не менее 5 символов");

    if (string.IsNullOrWhiteSpace(input.Priority))
        return Results.BadRequest("Приоритет не может быть пустым");
    
    // Проверка допустимых значений приоритета
    var validPriorities = new[] { "низкий", "средний", "высокий" };
    if (!validPriorities.Contains(input.Priority.ToLower()))
        return Results.BadRequest("Приоритет должен быть: низкий, средний или высокий");

    lock (requestsLock)
    {
        // создать внутреннюю модель с новым Id и временем
        var newRequest = new ConsultationRequest(
            requests.Count + 1,
            input.Fio,
            input.Department,
            input.Topic,
            input.Priority,
            DateTime.UtcNow);
        requests.Add(newRequest);
        return Results.Created($"/api/requests/{newRequest.Id}", newRequest);
    }
})
.WithName("CreateRequest")
.WithOpenApi()
.Produces(201)
.Produces(400);

// GET /api/requests — получение списка последних заявок (максимум 10)
app.MapGet("/api/requests", () =>
{
    lock (requestsLock)
    {
        var result = requests
            .OrderByDescending(r => r.Timestamp)
            .Take(10)
            .ToList();
        return Results.Ok(result);
    }
})
.WithName("GetRequests")
.WithOpenApi()
.Produces(200);

// Обслуживать index.html для всех остальных путей
app.MapFallbackToFile("index.html");

app.Run();

// Входная модель для создания новой заявки
record ConsultationRequestInput(
    string Fio,
    string Department,
    string Topic,
    string Priority
);

// Модель заявки для консультации
record ConsultationRequest(
    int Id,
    string Fio,
    string Department,
    string Topic,
    string Priority,
    DateTime Timestamp
)
{
    public ConsultationRequest(string fio, string department, string topic, string priority) 
        : this(0, fio, department, topic, priority, DateTime.UtcNow) { }
}

// Для интеграционных тестов WebApplicationFactory
public partial class Program { }
