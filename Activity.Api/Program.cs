using Activity.Api.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

// Registrér InactivityPolicy (skift til TimeSpan.FromMinutes(1) ved demo)
builder.Services.AddSingleton(new InactivityPolicy(TimeSpan.FromDays(14)));
builder.Services.AddSingleton<IActivityRepository, InMemoryActivityRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();