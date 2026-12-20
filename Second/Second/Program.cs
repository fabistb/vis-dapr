using Second.Infastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddSecondServices();
builder.Services.AddHttpClient();
builder.Services.AddHealthChecks();

// Configure the HTTP request pipeline
var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();
app.MapActorsHandlers();

app.Run();