using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MoldeMVC_Core.Data;
using MoldeMVC_Core.Utilitarios.Roles;
using MoldeMVC_Core.Utilitarios.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
//******************** UNA SOLA BASE: TiendaMVC_NetCore (Identity + Tienda) ********************
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Contexto de Identity (tablas AspNet...)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Contexto de la Tienda (Clientes, Pedidos, PedidosItems, Productos, Proveedor) con la MISMA cadena
builder.Services.AddDbContext<TiendaMvcNetCoreContext>(options =>
    options.UseSqlServer(connectionString));
//**********************************************************************************************

builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddControllersWithViews();

//******************** Configurar la autenticación *********************************
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    // Desactivar los requisitos de la contraseña (la clave de todos es 123)
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;

    // No requerimos la confirmación de cuenta para iniciar sesión
    options.SignIn.RequireConfirmedAccount = false;

    options.User.RequireUniqueEmail = false;
})
    //*****************
    //Para manejar los roles
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
//*******************************************************************************


//******************** Login federado con Microsoft ********************
/*
    Proveedor externo: cuenta Microsoft (Microsoft Entra ID).
    MicrosoftClientId = "Id. de aplicación cliente" del registro en Azure.
    MicrosoftSecretId = columna "Valor" del secreto de cliente (no el "Id. de secreto").
    Si alguna clave está vacía, no se registra Microsoft y la aplicación arranca igual.
*/
var microsoftClientId = builder.Configuration["MicrosoftClientId"];
var microsoftSecret = builder.Configuration["MicrosoftSecretId"];
if (!string.IsNullOrWhiteSpace(microsoftClientId) && !string.IsNullOrWhiteSpace(microsoftSecret))
{
    builder.Services.AddAuthentication()
        .AddMicrosoftAccount(opciones =>
        {
            opciones.ClientId = microsoftClientId;
            opciones.ClientSecret = microsoftSecret;
        });
}

//******************** Login federado con GitHub ********************
/*
    Proveedor externo: GitHub (OAuth App creada en Settings > Developer settings > OAuth Apps).
    GitHubClientId = "Client ID" de la OAuth App.
    GitHubClientSecret = "Client secret" generado en la OAuth App.
    El permiso user:email permite leer el correo aunque el usuario lo tenga privado.
    Si alguna clave está vacía, no se registra GitHub y la aplicación arranca igual.
*/
var gitHubClientId = builder.Configuration["GitHubClientId"];
var gitHubClientSecret = builder.Configuration["GitHubClientSecret"];
if (!string.IsNullOrWhiteSpace(gitHubClientId) && !string.IsNullOrWhiteSpace(gitHubClientSecret))
{
    builder.Services.AddAuthentication()
        .AddGitHub(opciones =>
        {
            opciones.ClientId = gitHubClientId;
            opciones.ClientSecret = gitHubClientSecret;
            opciones.Scope.Add("user:email");
        });
}

builder.Services.AddScoped<ServicioPermisos>();

// Los cambios de roles/permisos se aplican en la siguiente petición
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

var app = builder.Build();

//******************** Crear roles, usuarios y permisos al iniciar ********************
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        await RolesUsuarios.InitializeRoles(services);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error al inicializar los roles y usuarios.");
    }
}
//*************************************************************************************

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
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

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
