using System.Threading;
using Microsoft.AspNetCore.Mvc;
using ChannelApp.DTOs;
using ChannelApp.Services;

namespace ChannelApp.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _studentService;

    public StudentsController(IStudentService studentService)
    {
        _studentService = studentService;
    }

    [HttpPost]
    public async Task<ActionResult<StudentResponse>> CreateStudent([FromBody] CreateStudentRequest request, CancellationToken cancellationToken)
    {
        var student = await _studentService.CreateStudentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(CreateStudent), new { id = student.Id }, student);
    }
}