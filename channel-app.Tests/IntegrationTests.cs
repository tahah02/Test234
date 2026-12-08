using System;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ChannelApp;
using ChannelApp.Models;
using ChannelApp.DTOs;
using ChannelApp.Data;

namespace ChannelApp.Tests;

public class IntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public IntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task IT_01_SuccessfulStudentCreation()
    {
        var client = _factory.CreateClient();
        var payload = new CreateStudentRequest
        {
            Name = "Jane Doe",
            Email = "jane.doe.it1@example.com"
        };

        var response = await client.PostAsJsonAsync("/api/students", payload);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var created = await response.Content.ReadFromJsonAsync<StudentResponse>();
        created.Should().NotBeNull();
        created!.Id.Should().BeGreaterThan(0);
        created.Name.Should().Be("Jane Doe");
        created.Email.Should().Be("jane.doe.it1@example.com");
        created.EnrollmentDate.Should().NotBe(default(DateTime));
    }

    [Fact]
    public async Task IT_02_PersistenceVerificationInSqlite()
    {
        var client = _factory.CreateClient();
        var email = "jane.doe.it2@example.com";
        var payload = new CreateStudentRequest
        {
            Name = "Jane Doe",
            Email = email
        };

        await client.PostAsJsonAsync("/api/students", payload);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var student = await db.Students.FirstOrDefaultAsync(s => s.Email == email);
        student.Should().NotBeNull();
        student!.Name.Should().Be("Jane Doe");
        student.EnrollmentDate.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task IT_03_DuplicateEmailConflictRejection()
    {
        var client = _factory.CreateClient();
        var email = "jane.doe.it3@example.com";
        var payload = new CreateStudentRequest
        {
            Name = "Jane Doe",
            Email = email
        };

        var res1 = await client.PostAsJsonAsync("/api/students", payload);
        res1.StatusCode.Should().Be(HttpStatusCode.Created);

        var res2 = await client.PostAsJsonAsync("/api/students", payload);
        res2.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task IT_04_ValidationFailureBadRequest()
    {
        var client = _factory.CreateClient();
        var payload = new CreateStudentRequest
        {
            Name = "",
            Email = "not-an-email"
        };

        var response = await client.PostAsJsonAsync("/api/students", payload);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task IT_05_UnauthenticatedPublicAccessVerification()
    {
        var client = _factory.CreateClient();
        var payload = new CreateStudentRequest
        {
            Name = "Alex Rivera",
            Email = "alex.rivera.it5@example.com"
        };

        var response = await client.PostAsJsonAsync("/api/students", payload);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task IT_06_SqliteWalModeAndHealthCheckVerification()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/healthz");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        using var conn = db.Database.GetDbConnection();
        await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA journal_mode;";
        var mode = await cmd.ExecuteScalarAsync();
        mode?.ToString()?.ToLowerInvariant().Should().Be("wal");
    }
}