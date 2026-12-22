using CPRS_Computing_Professional_Registration_System.BusinessLogic;
using CPRS_Computing_Professional_Registration_System.DataBase_Access_Layer;
using CPRS_Computing_Professional_Registration_System.Interfaces;
using CPRS_Data_Access_Layer.Models;
using CPRS_Business_Logic.AddressBL;
using CPRS_Business_Logic.Basic_Information;
using CPRS_Business_Logic.Institute;
using CPRS_Business_Logic.Program;
using CPRS_Business_Logic.ApiInfrastructure.Client;
using Interfaces.Address;
using Interfaces.Basic_Information;
using Interfaces.Institute;
using Interfaces.Program;
using CPRS_Computing_Professional_Registration_System.BusinessLogic.Applications.ComputingGraduate;
using CPRS_Computing_Professional_Registration_System.Interfaces.Applications.ComputingGraduate;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
// Application startup configures services and middleware; controller actions handle incoming API requests.
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContextFactory<CPRS_DatabaseContext>();
builder.Services.AddHttpClient<AASClient>();
builder.Services.AddScoped<ApplicationDbContext>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<Account>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICurrentUser, AuthenticatedCurrentUser>();
builder.Services.AddScoped<IAddressBL, AddressBL>();
builder.Services.AddScoped<IBasicInfoBL, BasicInfoBL>();
builder.Services.AddScoped<IInstituteBL, InstituteBL>();
builder.Services.AddScoped<IProgramBL, ProgramBL>();
builder.Services.AddScoped<IQualificationBL, QualificationBL>();
builder.Services.AddScoped<IPasswordHasher<ApplicationUser>, PasswordHasher<ApplicationUser>>();
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:3000")
        .AllowAnyHeader()
        .AllowAnyMethod()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();
//testing the database connectivity below: 
//****************************************
app.MapGet("/api/test-database", async (
    ApplicationDbContext db,
    CancellationToken cancellationToken) =>
{
    try
    {
        await using var connection =
            (SqlConnection)db.CreateConnection();

        // Open connection to SQL Server
        await connection.OpenAsync(cancellationToken);

        // Execute SQL query
        using var command = new SqlCommand(
            "SELECT DB_NAME()",
            connection
        );

        var databaseName =
            await command.ExecuteScalarAsync(cancellationToken);

        return Results.Ok(new
        {
            success = true,
            message = "Database connected successfully!",
            database = databaseName
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(
            title: "Database connection failed",
            detail: ex.Message,
            statusCode: 503
        );
    }
});
//****************************************

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");

// Map attribute-routed controllers so their actions can receive HTTP requests.
app.MapControllers();

app.Run();
