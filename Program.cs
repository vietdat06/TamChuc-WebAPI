using Microsoft.EntityFrameworkCore;
using TChuc.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<TChuc.Services.IThongTinChuaService, TChuc.Services.ThongTinChuaService>();
builder.Services.AddScoped<TChuc.Services.ICongDucService, TChuc.Services.CongDucService>();
builder.Services.AddDbContext<TamChucDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
