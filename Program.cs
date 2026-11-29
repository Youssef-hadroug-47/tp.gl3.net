using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Catalogue database (SQL Server / CinemaDb)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"))
        .LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information));

// Rental database (SQL Server / RentalDb)
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection2"))
        .LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information));

// MongoDB: customer reviews live outside the relational catalogue.
var mongoSection = builder.Configuration.GetSection("MongoDb");
builder.Services.Configure<MongoDbSettings>(mongoSection);
var mongoSettings = mongoSection.Get<MongoDbSettings>() ?? new MongoDbSettings();

builder.Services.AddSingleton<IMongoClient>(_ =>
{
    var clientSettings = MongoClientSettings.FromConnectionString(mongoSettings.ConnectionString);
    clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
    clientSettings.ConnectTimeout = TimeSpan.FromSeconds(3);
    return new MongoClient(clientSettings);
});

builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<IRentalService, RentalService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Required by the controllers that use attribute routing ([Route], [HttpGet], ...).
app.MapControllers();

app.Run();
