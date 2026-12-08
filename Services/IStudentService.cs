using System.Threading;
using ChannelApp.DTOs;

namespace ChannelApp.Services;

public interface IStudentService
{
    Task<StudentResponse> CreateStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken = default);
}
