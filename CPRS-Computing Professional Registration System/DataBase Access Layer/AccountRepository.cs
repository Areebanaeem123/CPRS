using System.Data;
using CPRS_Computing_Professional_Registration_System.Interfaces;
using CPRS_Data_Access_Layer.Models;
using Dapper;
//Dapper is a lightweight ORM (Object-Relational Mapper) for .NET, which allows you to execute SQL queries and map the results to C# objects. It is known for its performance and simplicity, making it a popular choice for developers who want to work with databases in a more efficient way without the overhead of a full-fledged ORM like Entity Framework.
//In Dapper you allow SQL queries to be written inside code unlike Entity Framnework 
namespace CPRS_Computing_Professional_Registration_System.DataBase_Access_Layer;

public sealed class AccountRepository(ApplicationDbContext db) : IAccountRepository
{
    public async Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken)
        => await ScalarExistsAsync("SELECT COUNT(1) FROM dbo.Users WHERE NormalizedEmail = @NormalizedEmail", new { NormalizedEmail = normalizedEmail }, cancellationToken);


    public async Task<bool> PhoneExistsAsync(string phoneNumber, CancellationToken cancellationToken)
        => await ScalarExistsAsync("SELECT COUNT(1) FROM dbo.Users WHERE PhoneNumber = @PhoneNumber", new { PhoneNumber = phoneNumber }, cancellationToken);

    public async Task<bool> CnicExistsAsync(string cnic, CancellationToken cancellationToken)
        => await ScalarExistsAsync("SELECT COUNT(1) FROM dbo.Person WHERE CNIC = @Cnic", new { Cnic = cnic }, cancellationToken);

    public async Task<bool> PassportExistsAsync(string passportNumber, CancellationToken cancellationToken)
        => await ScalarExistsAsync("SELECT COUNT(1) FROM dbo.Person WHERE PassportNumber = @PassportNumber", new { PassportNumber = passportNumber }, cancellationToken);

    public async Task CreateUserAsync(ApplicationUser user, Person person, CancellationToken cancellationToken)
    {
        const string insertUserSql = """
            INSERT INTO dbo.Users
            (Id, FirstName, LastName, UserName, NormalizedUserName, Email, NormalizedEmail,
             EmailConfirmed, EmailVerificationCode, EmailVerificationCodeExpiresAt, PasswordHash,
             PhoneNumber, PhoneNumberConfirmed, PhotoUrl, Address,
             ConcurrencyStamp, SecurityStamp, RegistrationDate, LastLoginDate, LockoutEnabled,
             LockoutEndDateTimeUtc, TwoFactorEnabled, AccessFailedCount)
            VALUES
            (@Id, @FirstName, @LastName, @UserName, @NormalizedUserName, @Email, @NormalizedEmail,
             @EmailConfirmed, @EmailVerificationCode, @EmailVerificationCodeExpiresAt, @PasswordHash,
             @PhoneNumber, @PhoneNumberConfirmed, @PhotoUrl, @Address,
             @ConcurrencyStamp, @SecurityStamp, @RegistrationDate, @LastLoginDate, @LockoutEnabled,
             @LockoutEndDateTimeUtc, @TwoFactorEnabled, @AccessFailedCount);
            """;
        const string insertPersonSql = """
            INSERT INTO dbo.Person
                (Name, FatherName, CNIC, PassportNumber, DOB, Email, Nationality, PhoneNumber, IsPakistani, LoginId)
            SELECT
                @Name, @FatherName, @Cnic, @PassportNumber, @Dob, @Email, @Nationality, @PhoneNumber, @IsPakistani, @LoginId
            WHERE NOT EXISTS
                (SELECT 1 FROM dbo.Person WITH (UPDLOCK, HOLDLOCK) WHERE LoginId = @LoginId);
            IF @@ROWCOUNT = 0
                THROW 51000, 'A Person row already exists for this user.', 1;
            """;
        const string insertApplicantRoleSql = """
            INSERT INTO dbo.UsersRoles (UserId, RoleId)
            SELECT @UserId, @RoleId
            WHERE NOT EXISTS
                (SELECT 1 FROM dbo.UsersRoles WITH (UPDLOCK, HOLDLOCK)
                 WHERE UserId = @UserId AND RoleId = @RoleId);
            """;

        using var connection = db.CreateConnection();
        if (connection is not Microsoft.Data.SqlClient.SqlConnection sqlConnection)
            throw new InvalidOperationException("The configured database connection is not SQL Server.");

        await sqlConnection.OpenAsync(cancellationToken);
        await using var transaction = await sqlConnection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var roleId = await sqlConnection.QuerySingleOrDefaultAsync<string>(new CommandDefinition(
            "SELECT TOP (1) Id FROM dbo.Roles WITH (UPDLOCK, HOLDLOCK) WHERE Name = @RoleName",
            new { RoleName = "Applicant" },
            transaction,
            cancellationToken: cancellationToken));
        if (string.IsNullOrWhiteSpace(roleId))
            throw new InvalidOperationException("The Applicant role is not configured in dbo.Roles.");

        var personParameters = new DynamicParameters();
        personParameters.Add("Name", person.Name);
        personParameters.Add("FatherName", person.FatherName);
        personParameters.Add("Cnic", person.Cnic);
        personParameters.Add("PassportNumber", person.PassportNumber);
        personParameters.Add("Dob", person.Dob, DbType.Date);
        personParameters.Add("Email", person.Email);
        personParameters.Add("Nationality", person.Nationality);
        personParameters.Add("PhoneNumber", person.PhoneNumber);
        personParameters.Add("IsPakistani", person.IsPakistani);
        personParameters.Add("LoginId", person.LoginId);

        await sqlConnection.ExecuteAsync(new CommandDefinition(insertUserSql, user, transaction, cancellationToken: cancellationToken));
        await sqlConnection.ExecuteAsync(new CommandDefinition(insertPersonSql, personParameters, transaction, cancellationToken: cancellationToken));
        await sqlConnection.ExecuteAsync(new CommandDefinition(insertApplicantRoleSql,
            new { UserId = user.Id, RoleId = roleId }, transaction, cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<ApplicationUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT TOP (1) u.*, p.Name AS PersonName
            FROM dbo.Users u
            LEFT JOIN dbo.Person p ON p.LoginId = u.Id
            WHERE u.NormalizedEmail = @NormalizedEmail
            """;
        using var connection = db.CreateConnection();
        if (connection is not Microsoft.Data.SqlClient.SqlConnection sqlConnection)
            throw new InvalidOperationException("The configured database connection is not SQL Server.");
        await sqlConnection.OpenAsync(cancellationToken);
        return await sqlConnection.QuerySingleOrDefaultAsync<ApplicationUser>(new CommandDefinition(sql, new { NormalizedEmail = normalizedEmail }, cancellationToken: cancellationToken));
    }

    public async Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT TOP (1) * FROM dbo.Users WHERE Id = @Id";
        using var connection = db.CreateConnection();
        if (connection is not Microsoft.Data.SqlClient.SqlConnection sqlConnection)
            throw new InvalidOperationException("The configured database connection is not SQL Server.");
        await sqlConnection.OpenAsync(cancellationToken);
        return await sqlConnection.QuerySingleOrDefaultAsync<ApplicationUser>(new CommandDefinition(sql, new { Id = userId }, cancellationToken: cancellationToken));
    }

    public async Task SaveEmailVerificationCodeAsync(string userId, string code, DateTime expiresAt, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.Users
            SET EmailVerificationCode = @Code, EmailVerificationCodeExpiresAt = @ExpiresAt
            WHERE Id = @Id;
            """;
        await ExecuteAsync(sql, new { Id = userId, Code = code, ExpiresAt = expiresAt }, cancellationToken);
    }

    public async Task ConfirmEmailAsync(string userId, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.Users
            SET EmailConfirmed = 1,
                EmailVerificationCode = NULL,
                EmailVerificationCodeExpiresAt = NULL,
                SecurityStamp = @SecurityStamp
            WHERE Id = @Id;
            """;
        await ExecuteAsync(sql, new { Id = userId, SecurityStamp = Guid.NewGuid().ToString() }, cancellationToken);
    }

    public async Task UpdateLastLoginAsync(string userId, DateTime loginDate, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE dbo.Users SET LastLoginDate = @LoginDate WHERE Id = @Id;";
        await ExecuteAsync(sql, new { Id = userId, LoginDate = loginDate }, cancellationToken);
    }

    public async Task UpdatePasswordHashAsync(string userId, string passwordHash, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE dbo.Users SET PasswordHash = @PasswordHash WHERE Id = @Id;";
        await ExecuteAsync(sql, new { Id = userId, PasswordHash = passwordHash }, cancellationToken);
    }

    public async Task SavePasswordResetTokenAsync(string userId, string token, DateTime expiresAt, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.Users
            SET PasswordResetToken = @Token, PasswordResetTokenExpiresAt = @ExpiresAt
            WHERE Id = @Id;
            """;
        await ExecuteAsync(sql, new { Id = userId, Token = token, ExpiresAt = expiresAt }, cancellationToken);
    }

    public async Task ResetPasswordAsync(string userId, string passwordHash, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.Users
            SET PasswordHash = @PasswordHash,
                PasswordResetToken = NULL,
                PasswordResetTokenExpiresAt = NULL,
                SecurityStamp = @SecurityStamp,
                AccessFailedCount = 0,
                LockoutEndDateTimeUtc = NULL
            WHERE Id = @Id;
            """;
        await ExecuteAsync(sql, new { Id = userId, PasswordHash = passwordHash, SecurityStamp = Guid.NewGuid().ToString() }, cancellationToken);
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
    {
        using var connection = db.CreateConnection();
        if (connection is not Microsoft.Data.SqlClient.SqlConnection sqlConnection)
            throw new InvalidOperationException("The configured database connection is not SQL Server.");
        await sqlConnection.OpenAsync(cancellationToken);
        await sqlConnection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
    }

    private async Task<bool> ScalarExistsAsync(string sql, object parameters, CancellationToken cancellationToken)
    {
        using var connection = db.CreateConnection();
        if (connection is not Microsoft.Data.SqlClient.SqlConnection sqlConnection)
            throw new InvalidOperationException("The configured database connection is not SQL Server.");
        await sqlConnection.OpenAsync(cancellationToken);
        return await sqlConnection.ExecuteScalarAsync<int>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken)) > 0;
    }
}
