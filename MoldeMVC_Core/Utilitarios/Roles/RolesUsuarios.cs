using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MoldeMVC_Core.Utilitarios.Roles
{
    public class RolesUsuarios
    {
        public static async Task InitializeRoles(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

            //******************** Creación de roles mediante código ********************
            string[] roles = { "SuperAdmin", "Administrador", "Proveedor", "Cliente" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
            //*******************************************************************************

            //********************Creación de usuarios mediante código ********************
            // Existe un solo SuperAdmin (root) y un solo Administrador (admin)
            var users = new[]
            {
                new { Username = "root",   Email = "root@hotmail.com",   Password = "123", Roles = new[] { "SuperAdmin" } },
                new { Username = "admin",  Email = "admin@hotmail.com",  Password = "123", Roles = new[] { "Administrador" } },
                new { Username = "agente", Email = "agente@hotmail.com", Password = "123", Roles = new[] { "Proveedor" } }
            };
            //**********************************************************************************

            foreach (var userInfo in users)
            {
                var user = await userManager.FindByNameAsync(userInfo.Username);
                if (user == null)
                {
                    // Solo se crea el usuario si no existe
                    user = new IdentityUser
                    {
                        UserName = userInfo.Username,
                        Email = userInfo.Email,
                        EmailConfirmed = true
                    };
                    var result = await userManager.CreateAsync(user, userInfo.Password);
                    if (!result.Succeeded) continue;
                }

                // Se garantiza que el usuario tenga el rol que le corresponde
                foreach (var role in userInfo.Roles)
                {
                    if (!await userManager.IsInRoleAsync(user, role))
                    {
                        await userManager.AddToRoleAsync(user, role);
                    }
                }
            }

            //******************** Usuarios del script que son clientes ********************
            // COMANDANTE y PLUTARCO ya vienen en el script y están ligados a la tabla Clientes
            string[] usuariosCliente = { "COMANDANTE", "PLUTARCO" };
            foreach (var nombre in usuariosCliente)
            {
                var userCliente = await userManager.FindByNameAsync(nombre);
                if (userCliente != null && !await userManager.IsInRoleAsync(userCliente, "Cliente"))
                {
                    await userManager.AddToRoleAsync(userCliente, "Cliente");
                }
            }
            //******************************************************************************

            //******************** Permisos predeterminados de cada rol (examen actualizado) ********************
            // El admin es el ÚNICO que hace el CRUD de Clientes, Proveedores y Productos
            // (también tiene Pedidos e Items para el CRUD de Pedidos de la Sección B)
            await AsignarPermisosSiNoTiene(roleManager, "Administrador", new[]
            {
                "Clientes.Ver", "Clientes.Crear", "Clientes.Actualizar", "Clientes.Eliminar",
                "Proveedores.Ver", "Proveedores.Crear", "Proveedores.Actualizar", "Proveedores.Eliminar",
                "Productos.Ver", "Productos.Crear", "Productos.Actualizar", "Productos.Eliminar",
                "Pedidos.Ver", "Pedidos.Crear", "Pedidos.Actualizar", "Pedidos.Eliminar",
                "PedidosItems.Ver", "PedidosItems.Crear", "PedidosItems.Actualizar", "PedidosItems.Eliminar"
            });

            //******************** Proveedor, Cliente y SuperAdmin: accesos FIJOS según el enunciado ********************
            // Cada vez que arranca la aplicación se dejan EXACTAMENTE estos permisos
            // (se quitan los que sobren y se agregan los que falten). Ellos no tienen dashboard ON/OFF.

            // root (SuperAdmin) no tiene permisos de tablas: solo Ver Roles y Registrar
            await FijarPermisos(roleManager, "SuperAdmin", Array.Empty<string>());

            // El rol Proveedor SOLO LISTA Proveedores y Productos
            await FijarPermisos(roleManager, "Proveedor", PermisosProveedor);

            // El rol Cliente SOLO LISTA Pedidos, PedidosItems y Productos
            await FijarPermisos(roleManager, "Cliente", PermisosCliente);
            //**************************************************************************************************************
            //***************************************************************************************************
        }

        //******************** Accesos fijos (los usa también la pantalla Ver Roles -> llave) ********************
        public static readonly string[] PermisosProveedor = { "Proveedores.Ver", "Productos.Ver" };
        public static readonly string[] PermisosCliente = { "Pedidos.Ver", "PedidosItems.Ver", "Productos.Ver" };
        //********************************************************************************************************

        // Deja al rol EXACTAMENTE con estos permisos
        private static async Task FijarPermisos(RoleManager<IdentityRole> roleManager, string nombreRol, string[] permisos)
        {
            var rol = await roleManager.FindByNameAsync(nombreRol);
            if (rol == null) return;

            var claims = await roleManager.GetClaimsAsync(rol);

            foreach (var claim in claims.Where(c => c.Type == "Permission" && !permisos.Contains(c.Value)))
            {
                await roleManager.RemoveClaimAsync(rol, claim);
            }

            foreach (var permiso in permisos)
            {
                if (!claims.Any(c => c.Type == "Permission" && c.Value == permiso))
                {
                    await roleManager.AddClaimAsync(rol, new Claim("Permission", permiso));
                }
            }
        }

        // Solo siembra los permisos si el rol aún no tiene ninguno,
        // así no se pisan los cambios hechos luego por root en la pantalla de permisos
        private static async Task AsignarPermisosSiNoTiene(RoleManager<IdentityRole> roleManager, string nombreRol, string[] permisos)
        {
            var rol = await roleManager.FindByNameAsync(nombreRol);
            if (rol == null) return;

            var claims = await roleManager.GetClaimsAsync(rol);
            if (claims.Any(c => c.Type == "Permission")) return;

            foreach (var permiso in permisos)
            {
                await roleManager.AddClaimAsync(rol, new Claim("Permission", permiso));
            }
        }
    }
}
