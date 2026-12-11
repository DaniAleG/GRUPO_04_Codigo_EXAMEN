//******************** Controlador de Gestión de Roles (CRUD) ********************
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MoldeMVC_Core.Models;
using MoldeMVC_Core.Utilitarios.Roles;
using System.Security.Claims;

namespace MoldeMVC_Core.Controllers
{
    /*
        Ver Roles (Sección C):
        - Llave    -> Permisos : dashboard del CRUD (switch ON/OFF) de CLIENTES, PROVEEDORES y PRODUCTOS
                                 (solo Administrador y los roles nuevos; SuperAdmin, Proveedor y Cliente
                                  tienen accesos fijos según el enunciado y se muestran solo para ver)
        - Lápiz    -> Edit     : cambia la descripción de cualquier rol y el nombre de los roles nuevos (ej: Bodeguero)
        - Papelera -> Delete   : elimina el rol (solo roles nuevos y sin usuarios)
        - Nombre   -> Details  : ver el detalle del rol
        Los 4 roles del sistema NO se eliminan ni se renombran.
    */
    //******************** Solo root (SuperAdmin) ve y modifica los roles ********************
    [Authorize(Roles = "SuperAdmin")]
    public class RolesController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<RolesController> _logger;

        //******************** Roles base: NO se pueden eliminar ni renombrar ********************
        private static readonly string[] RolesBase = { "SuperAdmin", "Administrador", "Proveedor", "Cliente" };
        //****************************************************************************************

        //******************** Descripción fija de los roles base ********************
        private static readonly Dictionary<string, string> DescripcionBase = new(StringComparer.OrdinalIgnoreCase)
        {
            { "SuperAdmin", "Modifica los roles y registra clientes y proveedores" },
            { "Administrador", "CRUD de Clientes, Proveedores y Productos" },
            { "Proveedor", "Solo lista Proveedores y Productos" },
            { "Cliente", "Solo lista Pedidos, Items de Pedidos y Productos" }
        };
        // Los roles nuevos guardan su descripción como claim en AspNetRoleClaims
        private const string ClaimDescripcion = "Descripcion";

        //******************** Roles con accesos FIJOS según el enunciado (sin dashboard ON/OFF) ********************
        // SuperAdmin: ninguna tabla | Proveedor: lista Proveedores y Productos | Cliente: lista Pedidos, PedidosItems y Productos
        private static readonly string[] RolesAccesosFijos = { "SuperAdmin", "Proveedor", "Cliente" };

        private static bool TieneAccesosFijos(string? nombre) =>
            RolesAccesosFijos.Contains(nombre, StringComparer.OrdinalIgnoreCase);
        //************************************************************************************************************
        //****************************************************************************

        //******************** Tablas del dashboard de accesos (switch on/off) ********************
        private static readonly string[] ModulosDashboard = { ModulosSistema.Clientes, ModulosSistema.Proveedores, ModulosSistema.Productos };
        private static readonly string[] Acciones = { AccionesPermiso.Ver, AccionesPermiso.Crear, AccionesPermiso.Actualizar, AccionesPermiso.Eliminar };
        //*****************************************************************************************

        public RolesController(RoleManager<IdentityRole> roleManager,
                               UserManager<IdentityUser> userManager,
                               ILogger<RolesController> logger)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _logger = logger;
        }

        private static bool EsRolBase(string? nombre) =>
            RolesBase.Contains(nombre, StringComparer.OrdinalIgnoreCase);

        //******************** Descripción del rol (fija o desde el claim) ********************
        private async Task<string> ObtenerDescripcion(IdentityRole rol)
        {
            // Primero la descripción que root haya guardado; si no hay, la fija del rol base
            var claims = await _roleManager.GetClaimsAsync(rol);
            var guardada = claims.FirstOrDefault(c => c.Type == ClaimDescripcion)?.Value;
            if (!string.IsNullOrWhiteSpace(guardada)) return guardada;

            if (DescripcionBase.TryGetValue(rol.Name ?? "", out var fija)) return fija;
            return "Rol creado por el SuperAdmin";
        }

        private async Task GuardarDescripcion(IdentityRole rol, string? descripcion)
        {
            var claims = await _roleManager.GetClaimsAsync(rol);
            foreach (var claim in claims.Where(c => c.Type == ClaimDescripcion))
            {
                await _roleManager.RemoveClaimAsync(rol, claim);
            }
            if (!string.IsNullOrWhiteSpace(descripcion))
            {
                await _roleManager.AddClaimAsync(rol, new Claim(ClaimDescripcion, descripcion.Trim()));
            }
        }
        //*************************************************************************************

        // R: Lista de roles registrados en AspNetRoles
        public async Task<IActionResult> Index()
        {
            var usuariosPorRol = new Dictionary<string, int>();
            var descripciones = new Dictionary<string, string>();
            try
            {
                //******************** Primero los 4 roles del sistema y luego los nuevos ********************
                var roles = (await _roleManager.Roles.ToListAsync())
                    .OrderBy(r => EsRolBase(r.Name) ? Array.IndexOf(RolesBase, r.Name) : RolesBase.Length)
                    .ThenBy(r => r.Name)
                    .ToList();
                //********************************************************************************************

                foreach (var rol in roles)
                {
                    var usuarios = await _userManager.GetUsersInRoleAsync(rol.Name!);
                    usuariosPorRol[rol.Id] = usuarios.Count;
                    descripciones[rol.Id] = await ObtenerDescripcion(rol);
                }
                ViewBag.UsuariosPorRol = usuariosPorRol;
                ViewBag.Descripciones = descripciones;

                return View(roles);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar los roles.");
                TempData["Error"] = "No se pudo cargar la lista de roles.";
                ViewBag.UsuariosPorRol = usuariosPorRol;
                ViewBag.Descripciones = descripciones;
                return View(new List<IdentityRole>());
            }
        }

        // R: Detalle del rol (usuarios que lo tienen y sus permisos)
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null) return NotFound();

            try
            {
                var usuarios = await _userManager.GetUsersInRoleAsync(role.Name!);
                ViewBag.Usuarios = usuarios.Select(u => u.UserName!).OrderBy(u => u).ToList();

                var claims = await _roleManager.GetClaimsAsync(role);
                ViewBag.Permisos = claims.Where(c => c.Type == "Permission").Select(c => c.Value).ToList();
                ViewBag.Descripcion = await ObtenerDescripcion(role);
                ViewBag.EsRolBase = EsRolBase(role.Name);

                return View(role);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar el detalle del rol {Id}.", id);
                TempData["Error"] = "No se pudo cargar el detalle del rol.";
                return RedirectToAction(nameof(Index));
            }
        }

        // C: Formulario para registrar un nuevo rol
        public IActionResult Create()
        {
            return View();
        }

        // C: Inserta un nuevo rol en la tabla AspNetRoles
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string roleName, string? descripcion)
        {
            ViewBag.Descripcion = descripcion;

            if (string.IsNullOrWhiteSpace(roleName))
            {
                ModelState.AddModelError("", "El nombre del rol es obligatorio.");
                return View();
            }

            try
            {
                roleName = roleName.Trim();
                ViewBag.RoleName = roleName;

                if (await _roleManager.RoleExistsAsync(roleName))
                {
                    ModelState.AddModelError("", $"El rol '{roleName}' ya existe.");
                    return View();
                }

                var nuevoRol = new IdentityRole(roleName);
                var resultado = await _roleManager.CreateAsync(nuevoRol);
                if (!resultado.Succeeded)
                {
                    foreach (var error in resultado.Errors)
                        ModelState.AddModelError("", error.Description);
                    return View();
                }

                await GuardarDescripcion(nuevoRol, descripcion);

                //******************** Después de crear el rol se va directo a su dashboard de accesos ********************
                TempData["Exito"] = $"Rol '{roleName}' creado correctamente. Ahora configure sus accesos.";
                return RedirectToAction(nameof(Permisos), new { id = nuevoRol.Id });
                //*********************************************************************************************************
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el rol {Rol}.", roleName);
                TempData["Error"] = "Ocurrió un error al crear el rol.";
                return RedirectToAction(nameof(Index));
            }
        }

        // U (lápiz): Formulario para editar el rol (los 4 roles del sistema solo cambian la descripción)
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null) return NotFound();

            try
            {
                ViewBag.EsRolBase = EsRolBase(role.Name);
                ViewBag.Descripcion = await ObtenerDescripcion(role);
                return View(role);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar el rol {Id}.", id);
                TempData["Error"] = "No se pudo cargar el rol.";
                return RedirectToAction(nameof(Index));
            }
        }

        // U (lápiz): Guarda el nuevo nombre y la descripción
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, string? roleName, string? descripcion)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null) return NotFound();

            ViewBag.EsRolBase = EsRolBase(role.Name);
            ViewBag.Descripcion = descripcion;

            try
            {
                //******************** Roles del sistema: solo se guarda la descripción ********************
                // (su nombre no cambia porque el código los usa: [Authorize(Roles = "SuperAdmin")], etc.)
                if (EsRolBase(role.Name))
                {
                    await GuardarDescripcion(role, descripcion);
                    TempData["Exito"] = $"Rol '{role.Name}' actualizado correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                //******************************************************************************************

                if (string.IsNullOrWhiteSpace(roleName))
                {
                    ModelState.AddModelError("", "El nombre del rol no puede quedar vacío.");
                    return View(role);
                }

                roleName = roleName.Trim();

                if (EsRolBase(roleName))
                {
                    ModelState.AddModelError("", $"No se puede usar el nombre '{roleName}'.");
                    return View(role);
                }

                var existente = await _roleManager.FindByNameAsync(roleName);
                if (existente != null && existente.Id != role.Id)
                {
                    ModelState.AddModelError("", $"Ya existe un rol llamado '{roleName}'.");
                    return View(role);
                }

                if (role.Name != roleName)
                {
                    role.Name = roleName;
                    var resultado = await _roleManager.UpdateAsync(role);
                    if (!resultado.Succeeded)
                    {
                        foreach (var error in resultado.Errors)
                            ModelState.AddModelError("", error.Description);
                        return View(role);
                    }
                }

                await GuardarDescripcion(role, descripcion);

                TempData["Exito"] = $"Rol '{role.Name}' actualizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el rol {Id}.", id);
                TempData["Error"] = "Ocurrió un error al actualizar el rol.";
                return RedirectToAction(nameof(Index));
            }
        }

        // U (llave): Dashboard del CRUD (switch ON/OFF) de CLIENTES, PROVEEDORES y PRODUCTOS
        public async Task<IActionResult> Permisos(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null) return NotFound();

            try
            {
                await CargarDashboard(role);
                ViewBag.SoloLectura = TieneAccesosFijos(role.Name);
                return View(role);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar los accesos del rol {Id}.", id);
                TempData["Error"] = "No se pudieron cargar los accesos del rol.";
                return RedirectToAction(nameof(Index));
            }
        }

        // U (llave): Guarda los switches. "permisos" trae los que quedaron en ON con el formato "Modulo.Accion"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Permisos(string id, string[]? permisos)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null) return NotFound();

            //******************** SuperAdmin, Proveedor y Cliente no cambian sus accesos ********************
            if (TieneAccesosFijos(role.Name))
            {
                TempData["Error"] = $"El rol '{role.Name}' tiene accesos fijos según el enunciado y no se pueden cambiar.";
                return RedirectToAction(nameof(Index));
            }
            //************************************************************************************************

            try
            {
                //******************** Solo se tocan CLIENTES, PROVEEDORES y PRODUCTOS ********************
                var validos = ModulosDashboard
                    .SelectMany(m => Acciones.Select(a => $"{m}.{a}"))
                    .ToHashSet();

                // Se quitan solo los permisos de estas 3 tablas (los demás, como Pedidos, se conservan)
                var claimsActuales = await _roleManager.GetClaimsAsync(role);
                foreach (var claim in claimsActuales.Where(c => c.Type == "Permission" && validos.Contains(c.Value)))
                {
                    await _roleManager.RemoveClaimAsync(role, claim);
                }

                // Se agregan los switches que quedaron en ON
                foreach (var permiso in (permisos ?? Array.Empty<string>()).Distinct().Where(p => validos.Contains(p)))
                {
                    await _roleManager.AddClaimAsync(role, new Claim("Permission", permiso));
                }
                //*****************************************************************************************

                TempData["Exito"] = $"Accesos del rol '{role.Name}' guardados correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar los accesos del rol {Id}.", id);
                TempData["Error"] = "Ocurrió un error al guardar los accesos del rol.";
                return RedirectToAction(nameof(Index));
            }
        }

        // D (papelera): Elimina el rol seleccionado (solo roles nuevos y sin usuarios)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                var role = await _roleManager.FindByIdAsync(id);
                if (role == null) return RedirectToAction(nameof(Index));

                //******************** SuperAdmin, Administrador, Proveedor y Cliente NO se eliminan ********************
                if (EsRolBase(role.Name))
                {
                    TempData["Error"] = $"El rol '{role.Name}' es del sistema y no se puede eliminar.";
                    return RedirectToAction(nameof(Index));
                }
                //*******************************************************************************************************

                // Verifica si hay usuarios con este rol antes de eliminarlo
                var usuariosConRol = await _userManager.GetUsersInRoleAsync(role.Name!);
                if (usuariosConRol.Any())
                {
                    TempData["Error"] = $"No se puede eliminar el rol '{role.Name}' porque tiene {usuariosConRol.Count} usuario(s) asignado(s).";
                    return RedirectToAction(nameof(Index));
                }

                var resultado = await _roleManager.DeleteAsync(role);
                if (resultado.Succeeded)
                    TempData["Exito"] = $"Rol '{role.Name}' eliminado correctamente.";
                else
                    TempData["Error"] = string.Join(" ", resultado.Errors.Select(e => e.Description));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar el rol {Id}.", id);
                TempData["Error"] = "Ocurrió un error al eliminar el rol.";
            }
            return RedirectToAction(nameof(Index));
        }

        //******************** Datos para dibujar el dashboard de switches ********************
        private async Task CargarDashboard(IdentityRole role)
        {
            ViewBag.Modulos = ModulosDashboard.ToList();
            ViewBag.Acciones = Acciones.ToList();

            var claims = await _roleManager.GetClaimsAsync(role);
            ViewBag.PermisosActivos = claims.Where(c => c.Type == "Permission").Select(c => c.Value).ToList();
        }
        //*************************************************************************************
    }
}
//*************************************************************************
