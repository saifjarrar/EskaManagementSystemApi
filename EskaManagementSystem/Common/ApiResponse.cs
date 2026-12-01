using System.Net;

namespace EskaManagementSystem.Common
{
    public class ApiResponse
    {
        public HttpStatusCode Status { get; set; }
        public bool IsSuccess { get; set; }
        public List<string> Errors { get; set; } = [];
        public object Result { get; set; } = null!;
    }
}
