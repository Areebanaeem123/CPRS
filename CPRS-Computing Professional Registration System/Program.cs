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
using CPRS_Business_Logic.Applications.Common;
using Interfaces.Applications.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

// Application startup configures services and middleware; controller actions handle incoming API requests.
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddDataProtection();
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:ConnectionString"] ?? "127.0.0.1:6379";
    options.InstanceName = builder.Configuration["Redis:InstanceName"] ?? "CPRS:";
});
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Set session timeout
    options.Cookie.Name = ".CPRS.Session";
    options.Cookie.HttpOnly = true;                // Make the cookie HTTP-only
    options.Cookie.IsEssential = true;             // Mark the cookie as essential
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContextFactory<CPRS_DatabaseContext>();
builder.Services.AddHttpClient<AASClient>(client =>
{
    var timeoutSeconds = builder.Configuration.GetValue("AAS:TimeoutSeconds", 15);
    if (timeoutSeconds <= 0)
        throw new InvalidOperationException("AAS:TimeoutSeconds must be greater than zero.");
    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
});
builder.Services.AddScoped<ApplicationDbContext>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<Account>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICurrentUser, AuthenticatedCurrentUser>();
builder.Services.AddScoped<IAddressBL, AddressBL>();
builder.Services.AddScoped<IBasicInfoBL, BasicInfoBL>();
builder.Services.AddScoped<IInstituteBL, InstituteBL>();
builder.Services.AddScoped<IProgramBL, ProgramBL>();
builder.Services.AddScoped<QualificationBL>();
builder.Services.AddScoped<IQualificationBL>(serviceProvider => serviceProvider.GetRequiredService<QualificationBL>());
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<IEmailSender, EmailSender>(i =>
    new EmailSender(
        builder.Configuration["EmailSender:Host"] ?? string.Empty,
        builder.Configuration.GetValue<int>("EmailSender:Port"),
        builder.Configuration.GetValue<bool>("EmailSender:EnableSSL"),
        builder.Configuration["EmailSender:UserName"] ?? string.Empty,
        builder.Configuration["EmailSender:Password"] ?? string.Empty
    )
);
builder.Services.AddScoped<IPasswordHasher<ApplicationUser>, PasswordHasher<ApplicationUser>>();
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:3000")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddScoped<CPRS_Computing_Professional_Registration_System.BusinessLogic.Applications.ComputingGraduate.QualificationBL>();
builder.Services.AddScoped<Interfaces.Membership.IMembershipBL, CPRS_Business_Logic.Membership.MembershipBL>();
builder.Services.AddScoped<IBankFeeBL, BankFeeBL>();
var app = builder.Build();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors("Frontend");
app.UseSession();
// Map attribute-routed controllers so their actions can receive HTTP requests.
app.MapControllers();

app.Run();
