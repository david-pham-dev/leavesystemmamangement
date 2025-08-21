 using Microsoft.EntityFrameworkCore;
using LeaveSystem.Data;
using Microsoft.EntityFrameworkCore.SqlServer;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using LeaveSystem.Models;
using Microsoft.OpenApi.Models;
using LeaveSystem.Hubs;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<TokenProvider>();
builder.Services.AddAuthorization();
builder.Services.AddSignalR();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Leave Management API", Version = "v1" });

    // Add JWT Authentication to Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).
AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!)),
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
    };
});
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
//builder.Services.AddCors(options =>
//{
//    options.AddPolicy("AllowReact", policy =>
//    {
//        policy.WithOrigins("http://localhost:3000") // React dev server
//              .AllowAnyHeader()
//              .AllowAnyMethod();
//    });
//});
builder.Services.AddCors(options =>
{
    if (builder.Environment.IsDevelopment())
    {
        // Development CORS - more permissive for local testing
        options.AddPolicy("AllowReact", policy =>
        {
            policy.WithOrigins("http://localhost:3000")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials(); // If you need cookies/auth
        });
    }
    else
    {
        // Production CORS - strict, specific domains only
        options.AddPolicy("AllowReact", policy =>
        {
            policy.WithOrigins("https://witty-island-0baf24000.1.azurestaticapps.net")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials(); // If you need cookies/auth
        });
    }
});
Console.WriteLine("DB Connection: " + builder.Configuration.GetConnectionString("AZURE_SQL_CONNECTIONSTRINGS"));
var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("AllowReact");
app.MapGet("/", () => "Hello world!");
//from Typescript Tutorial.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapHub<NotiHub>("/notiHub");
app.MapControllers();
Console.WriteLine("JWT:Secret = " + builder.Configuration["Jwt:Secret"]);
Console.WriteLine("JWT:Issuer = " + builder.Configuration["Jwt:Issuer"]);
Console.WriteLine("JWT:Audience = " + builder.Configuration["Jwt:Audience"]);
Console.WriteLine("SQL Connection = " + builder.Configuration.GetConnectionString("DefaultConnection"));


try
{
    app.Run();
}
catch (Exception ex)
{
    Console.WriteLine("App crashed on startup: " + ex.Message);
    throw;
}

