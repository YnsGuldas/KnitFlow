using DotNetEnv;
using KnitFlow_Api.Context;
using KnitFlow_Api.Services.AuthServices;
using KnitFlow_Api.Services.MlServices;
using KnitFlow_Api.Services.LogServices;
using KnitFlow_Api.Services.OrderServices;
using KnitFlow_Api.Services.PackagingServices;
using KnitFlow_Api.Services.ReportServices;
using KnitFlow_Api.Services.SettingsServices;
using KnitFlow_Api.Services.UserServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Reflection;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
Env.Load();
builder.Services.AddDbContext<KnitFlowContext>();
builder.Services.AddSingleton<DepperContext>();

builder.Services.AddAutoMapper(Assembly.GetExecutingAssembly());
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthService, AuthServices>();
builder.Services.AddScoped<ILogsServices, LogServices>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IPackagingService, PackagingService>();
builder.Services.AddScoped<IReportService,ReportService>();
builder.Services.AddScoped<ISettingsService, SettingsService>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IMlService, MlService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = Env.GetString("JWT_ISSUER"),
            ValidAudience = Env.GetString("JWT_AUDIENCE"),
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Env.GetString("JWT_KEY")))
        };
    });

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Login'den aldığın token'ı direkt buraya yapıştır."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();