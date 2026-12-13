using AdoNetDataService.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ProductRepository>();

var app = builder.Build();

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
