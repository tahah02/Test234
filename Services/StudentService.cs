using System.Threading;
using System.Globalization;
using System.Text.RegularExpressions;
using ChannelApp.DTOs;
using ChannelApp.Models;
using ChannelApp.Repositories;

namespace ChannelApp.Services;

public class DuplicateEmailException : Exception
{
    public DuplicateEmailException(string message) : base(message) { }
}

public class ValidationException : Exception
{
    public Dictionary<string, string[]> Errors { get; }
    public ValidationException(Dictionary<string, string[]> errors) : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }
}

public class StudentService : IStudentService
{
    private readonly IStudentRepository _repository;
    private static readonly Regex EmailRegex = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.Compiled);

    public StudentService(IStudentRepository repository)
    {
        _repository = repository;
    }

    public async Task<StudentResponse> CreateStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, List<string>>();

        var trimmedName = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedName))
        {
            errors["name"] = new List<string> { "The Name field is required and cannot be empty." };
        }
        else
        {
            int runeCount = trimmedName.EnumerateRunes().Count();
            if (runeCount > 150)
            {
                errors["name"] = new List<string> { "The Name field must not exceed 150 characters." };
            }
        }

        var normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            errors["email"] = new List<string> { "The Email field is required." };
        }
        else if (normalizedEmail.Length > 254 || !EmailRegex.IsMatch(normalizedEmail))
        {
            errors["email"] = new List<string> { "The Email field is invalid." };
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors.ToDictionary(k => k.Key, v => v.Value.ToArray()));
        }

        var existing = await _repository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (existing != null)
        {
            throw new DuplicateEmailException($"A student with email '{normalizedEmail}' already exists.");
        }

        var student = new Student
        {
            Name = trimmedName,
            Email = normalizedEmail,
            EnrollmentDate = DateTime.UtcNow
        };

        var created = await _repository.AddAsync(student, cancellationToken);

        return new StudentResponse
        {
            Id = created.Id,
            Name = created.Name,
            Email = created.Email,
            EnrollmentDate = created.EnrollmentDate
        };
    }
}