
using Microsoft.EntityFrameworkCore;

namespace EskaManagementSystem.Data;

public class AppDBContext : DbContext
{
    public AppDBContext(DbContextOptions<AppDBContext> options)
        : base(options)
    {
    }
}
