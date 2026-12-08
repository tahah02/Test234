using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using ChannelApp.Models;
using ChannelApp.Data;
using ChannelApp.Services;
using ChannelApp.Repositories;

namespace ChannelApp.Tests;

public class UnitTests
{
    [Fact]
    public void UT_01_ValidStudentEntityInstantiation()
    {
        var student = new Student
        {
            Name = "Sarah Jenkins",
            Email = "sarah.jenkins@example.com"
        };

        student.Id.Should().Be(0);
        student.Name.Should().Be("Sarah Jenkins");
        student.Email.Should().Be("sarah.jenkins@example.com");
        student.EnrollmentDate.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task UT_02_StudentNameValidationRules()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var ctx = new AppDbContext(options);
        var repo = new StudentRepository(ctx);
        var service = new StudentService(repo);

        var request = new DTOs.CreateStudentRequest
        {
            Name = "   ",
            Email = "alex.rivera@example.com"
        };

        Func<Task> act = async () => await service.CreateStudentAsync(request);
        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainKey("name");
    }

    [Fact]
    public async Task UT_03_EmailRfc5322SyntaxValidation()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var ctx = new AppDbContext(options);
        var repo = new StudentRepository(ctx);
        var service = new StudentService(repo);

        var request = new DTOs.CreateStudentRequest
        {
            Name = "Muhammad Bilal",
            Email = "invalid-email-format"
        };

        Func<Task> act = async () => await service.CreateStudentAsync(request);
        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainKey("email");
    }

    [Fact]
    public async Task UT_04_EmailLowercaseNormalization()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var ctx = new AppDbContext(options);
        var repo = new StudentRepository(ctx);
        var service = new StudentService(repo);

        var request = new DTOs.CreateStudentRequest
        {
            Name = "Jane Doe",
            Email = "Jane.Doe@EXAMPLE.com"
        };

        var response = await service.CreateStudentAsync(request);
        response.Email.Should().Be("jane.doe@example.com");

        var dbStudent = await repo.GetByEmailAsync("jane.doe@example.com");
        dbStudent.Should().NotBeNull();
        dbStudent!.Email.Should().Be("jane.doe@example.com");
    }

    [Fact]
    public async Task UT_05_UnicodeNameLengthBoundaryVerification()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var ctx = new AppDbContext(options);
        var repo = new StudentRepository(ctx);
        var service = new StudentService(repo);

        var longName = new string('A', 151);
        var request = new DTOs.CreateStudentRequest
        {
            Name = longName,
            Email = "elena.rostova@example.com"
        };

        Func<Task> act = async () => await service.CreateStudentAsync(request);
        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainKey("name");
    }

    [Fact]
    public async Task UT_06_SqlitePragmaInterceptorConfigurationCheck()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pragma_{Guid.NewGuid():N}.db");
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={dbPath};Pooling=False")
            .AddInterceptors(new SqlitePragmaInterceptor())
            .Options;

        using (var ctx = new AppDbContext(opts))
        {
            await ctx.Database.OpenConnectionAsync();
            using var cmd = ctx.Database.GetDbConnection().CreateCommand();
            
            cmd.CommandText = "PRAGMA foreign_keys;";
            var fkResult = await cmd.ExecuteScalarAsync();
            Convert.ToInt32(fkResult).Should().Be(1);

            cmd.CommandText = "PRAGMA journal_mode;";
            var jmResult = await cmd.ExecuteScalarAsync();
            jmResult?.ToString()?.ToLowerInvariant().Should().Be("wal");
        }

        try { File.Delete(dbPath); } catch (IOException) { }
    }
}