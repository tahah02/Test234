using System.ComponentModel.DataAnnotations;

namespace ChannelApp.DTOs;

public class CreateStudentRequest
{
    [Required(ErrorMessage = "The Name field is required.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "The Email field is required.")]
    public string Email { get; set; } = string.Empty;
}

public class StudentResponse
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
}