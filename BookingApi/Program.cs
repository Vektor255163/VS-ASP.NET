using BookingApi.Data;
using BookingApi.Models;
using BookingApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<BookingOptions>(
    builder.Configuration.GetSection("Booking"));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("BookingDb"));

builder.Services.AddScoped<IBookingService, BookingService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Сид начальных данных (InMemory не применяет HasData автоматически при EnsureCreated,
// поэтому прогоняем EnsureCreated + явный сид, если пусто)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (!db.Rooms.Any())
    {
        db.Rooms.AddRange(
            new Room { Name = "Альфа", Capacity = 4 },
            new Room { Name = "Бета", Capacity = 8 },
            new Room { Name = "Гамма", Capacity = 12 });
        db.SaveChanges();
    }
    if (!db.Bookings.Any())
    {
        var d = new DateTime(2025, 1, 15);
        var alpha = db.Rooms.First(r => r.Name == "Альфа");
        var beta = db.Rooms.First(r => r.Name == "Бета");
        db.Bookings.AddRange(
            new Booking { RoomId = alpha.Id, EmployeeName = "Иванов",
                Start = d.AddHours(9), End = d.AddHours(10) },
            new Booking { RoomId = alpha.Id, EmployeeName = "Петров",
                Start = d.AddHours(11), End = d.AddHours(12) },
            new Booking { RoomId = beta.Id, EmployeeName = "Сидоров",
                Start = d.AddHours(14), End = d.AddHours(15) });
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();