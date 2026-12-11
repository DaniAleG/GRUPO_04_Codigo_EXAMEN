//******************** Controlador de Usuarios (menú "Registrar" de root) ********************
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MoldeMVC_Core.Data;
using MoldeMVC_Core.Models;

namespace MoldeMVC_Core.Controllers
{
    /*
        Registrar usuarios:
        - Index       : lista de usuarios con su correo y sus roles (botón "Nuevo Usuario" -> Register)
        - EditarRoles : root cambia los roles de un usuario (no se tocan root ni admin)
        Solo existe UN SuperAdmin y UN Administrador (creados por código), por eso esos roles no se asignan aquí.
    */
    //******************** Solo root (SuperAdmin) registra usuarios y cambia sus roles ********************
    [Authorize(Roles = "SuperAdmin")]
    public class UsuariosController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly TiendaMvcNetCoreContext _context;
        private readonly ILogger<UsuariosController> _logger;

        //******************** Roles únicos que no se asignan desde esta pantalla ********************
        private static readonly string[] RolesUnicos = { "SuperAdmin", "Administrador" };
        //********************************************************************************************

        //******************** Ciudades permitidas (los proveedores solo trabajan en estas) ********************
        private static readonly string[] Ciudades = { "Quito", "Guayaquil", "Cuenca" };
        //******************************************************************************************************

        public UsuariosController(UserManager<IdentityUser> userManager,
                                  RoleManager<IdentityRole> roleManager,
                                  TiendaMvcNetCoreContext context,
                                  ILogger<UsuariosController> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _logger = logger;
        }

        private static bool EsRolUnico(string? nombre) =>
            RolesUnicos.Contains(nombre, StringComparer.OrdinalIgnoreCase);

        // R: Lista de usuarios con sus roles
        public async Task<IActionResult> Index()
        {
            var rolesPorUsuario = new Dictionary<string, IList<string>>();
            try
            {
                var usuarios = await _userManager.Users.OrderBy(u => u.UserName).ToListAsync();
                foreach (var usuario in usuarios)
                {
                    rolesPorUsuario[usuario.Id] = await _userManager.GetRolesAsync(usuario);
                }
                ViewBag.RolesPorUsuario = rolesPorUsuario;
                return View(usuarios);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar los usuarios.");
                TempData["Error"] = "No se pudo cargar la lista de usuarios.";
                ViewBag.RolesPorUsuario = rolesPorUsuario;
                return View(new List<IdentityUser>());
            }
        }

        // U: Formulario para editar los roles de un usuario
        public async Task<IActionResult> EditarRoles(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario == null) return NotFound();

            try
            {
                var rolesActuales = await _userManager.GetRolesAsync(usuario);

                //******************** root y admin no se modifican ********************
                if (rolesActuales.Any(EsRolUnico))
                {
                    TempData["Error"] = $"Los roles de '{usuario.UserName}' no se pueden modificar.";
                    return RedirectToAction(nameof(Index));
                }
                //**********************************************************************

                // Se muestra la ciudad que ya tiene en Proveedor o en Clientes
                var ciudadActual = await _context.Proveedors.Where(p => p.Email == usuario.Email).Select(p => p.Ciudad).FirstOrDefaultAsync()
                                   ?? await _context.Clientes.Where(c => c.IdIdentity == usuario.Id).Select(c => c.Ciudad).FirstOrDefaultAsync();

                await CargarFormulario(rolesActuales, ciudadActual);
                return View(usuario);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar los roles del usuario {Id}.", id);
                TempData["Error"] = "No se pudieron cargar los roles del usuario.";
                return RedirectToAction(nameof(Index));
            }
        }

        // U: Guarda los roles marcados. "roles" trae los switches que quedaron en ON
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarRoles(string id, string[]? roles, string? ciudad)
        {
            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario == null) return NotFound();

            var seleccionados = (roles ?? Array.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            try
            {
                var rolesActuales = await _userManager.GetRolesAsync(usuario);

                if (rolesActuales.Any(EsRolUnico))
                {
                    TempData["Error"] = $"Los roles de '{usuario.UserName}' no se pueden modificar.";
                    return RedirectToAction(nameof(Index));
                }

                //******************** Validaciones ********************
                if (!seleccionados.Any())
                {
                    ModelState.AddModelError("", "Seleccione al menos un rol.");
                }

                foreach (var rol in seleccionados)
                {
                    if (EsRolUnico(rol) || !await _roleManager.RoleExistsAsync(rol))
                    {
                        ModelState.AddModelError("", $"El rol '{rol}' no es válido.");
                    }
                }

                // Igual que en el Register: el Proveedor debe ser de Quito, Guayaquil o Cuenca
                var esProveedor = seleccionados.Contains("Proveedor", StringComparer.OrdinalIgnoreCase);
                var yaEstaEnProveedor = await _context.Proveedors.AnyAsync(p => p.Email == usuario.Email);
                if (esProveedor && !yaEstaEnProveedor && !Ciudades.Contains(ciudad))
                {
                    ModelState.AddModelError("", "El proveedor debe ser de Quito, Guayaquil o Cuenca.");
                }
                //******************************************************

                if (!ModelState.IsValid)
                {
                    await CargarFormulario(seleccionados, ciudad);
                    return View(usuario);
                }

                //******************** Quitar los roles desmarcados y agregar los nuevos ********************
                var quitar = rolesActuales.Where(r => !seleccionados.Contains(r, StringComparer.OrdinalIgnoreCase)).ToList();
                var agregar = seleccionados.Where(r => !rolesActuales.Contains(r, StringComparer.OrdinalIgnoreCase)).ToList();

                if (quitar.Any())
                {
                    var resultado = await _userManager.RemoveFromRolesAsync(usuario, quitar);
                    if (!resultado.Succeeded) throw new InvalidOperationException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
                }
                if (agregar.Any())
                {
                    var resultado = await _userManager.AddToRolesAsync(usuario, agregar);
                    if (!resultado.Succeeded) throw new InvalidOperationException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
                }
                //*******************************************************************************************

                //******************** Igual que en el Register: se crea su registro si aún no existe ********************
                var nombre = usuario.UserName ?? "";
                if (seleccionados.Contains("Cliente", StringComparer.OrdinalIgnoreCase)
                    && !await _context.Clientes.AnyAsync(c => c.IdIdentity == usuario.Id))
                {
                    _context.Clientes.Add(new Cliente
                    {
                        Nombre = nombre.Length > 50 ? nombre.Substring(0, 50) : nombre,
                        Ciudad = string.IsNullOrWhiteSpace(ciudad) ? null : ciudad,
                        IdIdentity = usuario.Id
                    });
                    await _context.SaveChangesAsync();
                }

                if (esProveedor && !yaEstaEnProveedor)
                {
                    _context.Proveedors.Add(new Proveedor
                    {
                        NombreProveedor = nombre.Length > 32 ? nombre.Substring(0, 32) : nombre,
                        Ciudad = ciudad!,
                        Estado = true,
                        Email = usuario.Email ?? ""
                    });
                    await _context.SaveChangesAsync();
                }
                //*********************************************************************************************************

                TempData["Exito"] = $"Roles de '{usuario.UserName}' actualizados: {string.Join(", ", seleccionados)}.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar los roles del usuario {Id}.", id);
                TempData["Error"] = "Ocurrió un error al actualizar los roles del usuario.";
                return RedirectToAction(nameof(Index));
            }
        }

        //******************** Datos para el formulario de roles ********************
        // Se lee de AspNetRoles cada vez: un rol nuevo (ej: Bodeguero) aparece automáticamente
        private async Task CargarFormulario(IEnumerable<string> marcados, string? ciudad = null)
        {
            ViewBag.RolesDisponibles = await _roleManager.Roles
                .Where(r => r.Name != "SuperAdmin" && r.Name != "Administrador")
                .OrderBy(r => r.Name)
                .Select(r => r.Name!)
                .ToListAsync();
            ViewBag.RolesMarcados = marcados.ToList();
            ViewBag.Ciudades = new SelectList(Ciudades, ciudad);
        }
        //***************************************************************************
    }
}
//*********************************************************************************************
