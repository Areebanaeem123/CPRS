using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace CPRS_Computing_Professional_Registration_System.DataBase_Access_Layer;

public sealed class ApplicationDbContext(IConfiguration configuration)
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
}
