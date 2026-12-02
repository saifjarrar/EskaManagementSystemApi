using System.Net;

namespace EskaManagementSystem.Entities.Common;

public class ApiResponse<T>
{
    public HttpStatusCode Status { get; set; }

    public bool IsSuccess { get; set; }

    public List<string> Errors { get; set; } = [];

    public T? Result { get; set; }
}