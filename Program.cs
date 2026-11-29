using GroupProject.Models;
using GroupProject.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Cryptography.X509Certificates;
using SendGrid;




//loads the env file in the project root - TL
// added saftey check to make sure site build does not fail if env is missing - TL
var envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envPath))
{
    DotNetEnv.Env.Load(envPath);
}
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
//Adds oracle and storage service - TL
builder.Services.AddScoped<IStorageService, OracleStorageService>();

var certsDir = Path.Combine(builder.Environment.ContentRootPath, "certs");

var connString = builder.Configuration.GetConnectionString("Default");
var dataSourceBuilder = new NpgsqlDataSourceBuilder(connString);

//TL- Added saftey check for dev certificate
var clientCertPath = Path.Combine(certsDir, "dev.pfx");

if(File.Exists(clientCertPath))
{
    var clientCert = new X509Certificate2(clientCertPath, "Unmudd13d");
    dataSourceBuilder.UseClientCertificate(clientCert);

}

// Added saftey check for ca.crt - TL

var caCertPath = Path.Combine(certsDir, "ca.crt");

if (File.Exists(caCertPath))
{
    var caCert = new X509Certificate2(caCertPath);
    dataSourceBuilder.UseRootCertificate(caCert);

}

var dataSource = dataSourceBuilder.Build();

builder.Services.AddDbContext<UnMuddledDbContext>(options =>
    options.UseNpgsql(dataSource));

//JM - Register typed HttpClient for postcodes.io API (UK postcode lookup)
builder.Services.AddHttpClient("PostcodesIo", client =>
{
    client.BaseAddress = new Uri("https://api.postcodes.io/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

//JM - Register typed HttpClient for Nominatim API (Town and City lookup)
builder.Services.AddHttpClient("Nominatim", client =>
{
    client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("UnMuddledRecyclingApp/1.0 (admin@unmuddled.co.uk)");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddScoped<IGeocodeService, GeocodeService>();

//adds sendrid to builder services -TL
builder.Services.AddTransient<ISendGridClient>(provider =>
{
    //TL - Gets api key from env
    var apiKey = Environment.GetEnvironmentVariable("SENDGRID_API_KEY");
    
    //TL - Sets API key from env to the variable required by sendgrid
    var options = new SendGridClientOptions 
    { 
        ApiKey = apiKey 
    };
    
    return new SendGridClient(options);
});

//TL - Adds email sender service
builder.Services.AddTransient<EmailService>();
builder.Services.AddTransient<IEmailSender<User>, EmailService>();


// Add Identity services with custom password and user options-RW
builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 8;
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = true;//Set to true so only verified accounts can login. Change if needed for testing -RW
    options.SignIn.RequireConfirmedAccount = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
}).AddEntityFrameworkStores<UnMuddledDbContext>()
    .AddDefaultTokenProviders();
// TQ- register EncryptionKeyProvider and EncryptionService to services 
builder.Services
    .AddSingleton<IEncryptionKeyProvider, EncryptionKeyProvider>()
    .AddSingleton<IEncryptionService, EncryptionService>();

var app = builder.Build();

await SeedService.SeedDatabase(app.Services);
// TQ- self-check encryption in dev env
if( app.Environment.IsDevelopment() && !app.Services
        .GetRequiredService<IEncryptionService>()
        .Test())
{
    Console.WriteLine( "Encryption self-check FAILED" );
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();