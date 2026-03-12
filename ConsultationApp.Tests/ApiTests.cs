using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using Xunit;

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var r = await _client.GetAsync("/api/health");
        r.EnsureSuccessStatusCode();
        var content = await r.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal("ok", content["status"]);
    }

    [Fact]
    public async Task CreateAndRetrieveRequest_Succeeds()
    {
        var input = new
        {
            fio = "Тестовый",
            department = "Отдел тестов",
            topic = "Проверка создания",
            priority = "средний"
        };
        var post = await _client.PostAsJsonAsync("/api/requests", input);
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        var created = await post.Content.ReadFromJsonAsync<ConsultationRequestDto>();
        Assert.NotNull(created);
        Assert.Equal("Тестовый", created.fio);
        Assert.Equal("средний", created.priority);

        var listResponse = await _client.GetAsync("/api/requests");
        listResponse.EnsureSuccessStatusCode();
        var list = await listResponse.Content.ReadFromJsonAsync<List<ConsultationRequestDto>>();
        Assert.Contains(list, r => r.id == created.id);
    }

    [Theory]
    [InlineData("", "Отдел", "Тема", "низкий", "ФИО")]
    [InlineData("Иван", "", "Тема", "низкий", "Отдел")]
    [InlineData("Иван", "Отдел", "", "низкий", "Тема")]
    // use longer topic so priority validation triggers first
    [InlineData("Иван", "Отдел", "ТемаХ", "", "Приоритет")]
    public async Task CreateRequest_InvalidData_ReturnsBadRequest(string fio, string dept, string topic, string prio, string expectedMessagePart)
    {
        var input = new { fio, department = dept, topic, priority = prio };
        var post = await _client.PostAsJsonAsync("/api/requests", input);
        Assert.Equal(HttpStatusCode.BadRequest, post.StatusCode);
        var msg = await post.Content.ReadAsStringAsync();
        Assert.Contains(expectedMessagePart, msg, StringComparison.OrdinalIgnoreCase);
    }
}

record ConsultationRequestDto(int id, string fio, string department, string topic, string priority, DateTime timestamp);
