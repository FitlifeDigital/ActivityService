using Activity.Api.Domain;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

// Registrér InactivityPolicy (skift til TimeSpan.FromMinutes(1) ved demo)
// Dependency Injection: registrerer regel (14 dage), lager og RabbitMQ-afsender
// Læser grænsen fra konfiguration (standard 14 dage), så den kan ændres ved demo uden at rette koden
var inactivityDays = builder.Configuration.GetValue("InactivityPolicy:Days", 14);
builder.Services.AddSingleton(new InactivityPolicy(TimeSpan.FromDays(inactivityDays)));
builder.Services.AddSingleton<IActivityRepository, InMemoryActivityRepository>();
builder.Services.AddSingleton<IInactivityEventPublisher, RabbitMqEventPublisher>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt");
        var key = jwt["Key"] ?? throw new InvalidOperationException("Jwt:Key mangler.");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();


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
app.MapHealthChecks("/health");

app.Run();