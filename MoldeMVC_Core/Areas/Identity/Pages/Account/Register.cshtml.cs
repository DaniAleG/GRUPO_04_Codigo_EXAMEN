// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
//******************** Para la lista desplegable de roles ******************
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
//**************************************************************************
//******************** Para crear el registro en la tabla Clientes ******************
using MoldeMVC_Core.Data;
using MoldeMVC_Core.Models;
//***********************************************************************************

namespace MoldeMVC_Core.Areas.Identity.Pages.Account
{
    //******************** Registrarse ********************
    // - Sin sesión: cualquiera se registra con el formulario o con Microsoft / GitHub (login federado)
    // - Con sesión: solo root (SuperAdmin) registra nuevos clientes o nuevos proveedores
    [AllowAnonymous]
    //*****************************************************
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserStore<IdentityUser> _userStore;
        private readonly IUserEmailStore<IdentityUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;

        //******************** RoleManager para leer los roles de AspNetRoles ******************
        private readonly RoleManager<IdentityRole> _roleManager;
        //**************************************************************************************

        //******************** Contexto de la Tienda para crear el Cliente ******************
        private readonly TiendaMvcNetCoreContext _context;
        //***********************************************************************************

        public RegisterModel(
            UserManager<IdentityUser> userManager,
            IUserStore<IdentityUser> userStore,
            SignInManager<IdentityUser> signInManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            //******************** Se inyecta el RoleManager y el contexto de la Tienda ******************
            RoleManager<IdentityRole> roleManager,
            TiendaMvcNetCoreContext context)
            //********************************************************************************************
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            //******************** Se asigna el RoleManager ******************
            _roleManager = roleManager;
            _context = context;
            //****************************************************************
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        //******************** Lista desplegable de roles (se llena desde AspNetRoles) ******************
        public SelectList ListaRoles { get; set; }
        //***********************************************************************************************

        //******************** Ciudades permitidas (los proveedores solo trabajan en estas) ******************
        private static readonly string[] Ciudades = { "Quito", "Guayaquil", "Cuenca" };
        public SelectList ListaCiudades { get; set; }
        //****************************************************************************************************

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            //******************** Campo para ingresar el nombre de usuario ******************
            [Required]
            [Display(Name = "Usuario")]
            public string UserName { get; set; }
            //******************************************************************************
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 3)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; }

            //******************** Rol seleccionado en la lista desplegable ******************
            [Required(ErrorMessage = "Seleccione un rol.")]
            [Display(Name = "Rol")]
            public string Rol { get; set; }
            //********************************************************************************

            //******************** Ciudad (obligatoria para Proveedor) ******************
            [Display(Name = "Ciudad")]
            public string Ciudad { get; set; }
            //***************************************************************************
        }


        public async Task<IActionResult> OnGetAsync(string returnUrl = null)
        {
            //******************** Con sesión, solo root puede entrar aquí ********************
            if (User.Identity?.IsAuthenticated == true && !User.IsInRole("SuperAdmin"))
            {
                return Forbid();
            }
            //*********************************************************************************

            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            //******************** Se cargan los roles para la lista desplegable ******************
            await CargarRoles();
            //*************************************************************************************
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            //******************** Con sesión, solo root puede registrar (sin sesión cualquiera se registra) ********************
            if (User.Identity?.IsAuthenticated == true && !User.IsInRole("SuperAdmin"))
            {
                return Forbid();
            }
            //******************************************************************************************************************

            returnUrl ??= Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            //******************** Validación del rol ******************
            // Solo existe UN SuperAdmin y UN Administrador (creados por código):
            // no se aceptan esos roles ni un rol que no exista en la base
            if (!string.IsNullOrEmpty(Input.Rol) &&
                (Input.Rol == "SuperAdmin" || Input.Rol == "Administrador" || !await _roleManager.RoleExistsAsync(Input.Rol)))
            {
                ModelState.AddModelError("Input.Rol", "Seleccione un rol válido.");
            }
            //**********************************************************

            //******************** Validación de la ciudad para el Proveedor ******************
            if (Input.Rol == "Proveedor" && !Ciudades.Contains(Input.Ciudad))
            {
                ModelState.AddModelError("Input.Ciudad", "El proveedor debe ser de Quito, Guayaquil o Cuenca.");
            }
            //*********************************************************************************

            if (ModelState.IsValid)
            {
                //******************** Validación con try/catch al registrar ******************
                try
                {
                    var user = CreateUser();

                    //await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
                    await _userStore.SetUserNameAsync(user, Input.UserName, CancellationToken.None);
                    await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);
                    var result = await _userManager.CreateAsync(user, Input.Password);

                    if (result.Succeeded)
                    {
                        _logger.LogInformation("User created a new account with password.");

                        //******************** Se asigna el rol escogido en la lista desplegable ******************
                        await _userManager.AddToRoleAsync(user, Input.Rol);
                        //*****************************************************************************************

                        //******************** Si es Cliente se crea su registro en la tabla Clientes ******************
                        // El admin luego completa sus datos (cédula, dirección, etc.) en CLIENTES -> Edit
                        if (Input.Rol == "Cliente")
                        {
                            var cliente = new Cliente
                            {
                                Nombre = Input.UserName.Length > 50 ? Input.UserName.Substring(0, 50) : Input.UserName,
                                Ciudad = Input.Ciudad,
                                IdIdentity = user.Id
                            };
                            _context.Clientes.Add(cliente);
                            await _context.SaveChangesAsync();
                        }
                        //**********************************************************************************************

                        //******************** Si es Proveedor se crea su registro en la tabla Proveedor ******************
                        // El admin luego puede completar o corregir sus datos en PROVEEDORES -> Edit
                        if (Input.Rol == "Proveedor")
                        {
                            var proveedor = new Proveedor
                            {
                                NombreProveedor = Input.UserName.Length > 32 ? Input.UserName.Substring(0, 32) : Input.UserName,
                                Ciudad = Input.Ciudad,
                                Estado = true,
                                Email = Input.Email
                            };
                            _context.Proveedors.Add(proveedor);
                            await _context.SaveChangesAsync();
                        }
                        //*************************************************************************************************

                        var userId = await _userManager.GetUserIdAsync(user);
                        var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                        var callbackUrl = Url.Page(
                            "/Account/ConfirmEmail",
                            pageHandler: null,
                            values: new { area = "Identity", userId = userId, code = code, returnUrl = returnUrl },
                            protocol: Request.Scheme);

                        await _emailSender.SendEmailAsync(Input.Email, "Confirm your email",
                            $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

                        //******************** NO se inicia sesión con el usuario nuevo: el admin sigue logueado ******************
                        //if (_userManager.Options.SignIn.RequireConfirmedAccount)
                        //{
                        //    return RedirectToPage("RegisterConfirmation", new { email = Input.Email, returnUrl = returnUrl });
                        //}
                        //else
                        //{
                        //    await _signInManager.SignInAsync(user, isPersistent: false);
                        //    return LocalRedirect(returnUrl);
                        //}
                        TempData["Exito"] = $"Usuario '{Input.UserName}' registrado correctamente con el rol {Input.Rol}.";

                        //******************** Si nadie está logueado se manda al Login para que ingrese ******************
                        if (User.Identity?.IsAuthenticated != true)
                        {
                            return RedirectToPage("./Login");
                        }
                        //*************************************************************************************************
                        //******************** root vuelve a la lista "Registrar usuarios" para ver al nuevo usuario ******************
                        return RedirectToAction("Index", "Usuarios", new { area = "" });
                        //*************************************************************************************************************
                        //*********************************************************************************************************
                    }
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al registrar el usuario {Usuario}.", Input.UserName);
                    ModelState.AddModelError(string.Empty, "Ocurrió un error al registrar el usuario.");
                }
                //*****************************************************************************
            }

            //******************** Si algo falló se vuelve a cargar la lista de roles ******************
            await CargarRoles(Input.Rol);
            //******************************************************************************************

            // If we got this far, something failed, redisplay form
            return Page();
        }

        //******************** Llena la lista con los roles de AspNetRoles (menos SuperAdmin y Administrador) ******************
        // Como se lee de la base cada vez, un rol nuevo creado en "Ver Roles" aparece automáticamente
        private async Task CargarRoles(string seleccionado = null)
        {
            var roles = await _roleManager.Roles
                .Where(r => r.Name != "SuperAdmin" && r.Name != "Administrador")
                .OrderBy(r => r.Name)
                .Select(r => r.Name)
                .ToListAsync();

            ListaRoles = new SelectList(roles, seleccionado);

            //******************** Lista de ciudades ******************
            ListaCiudades = new SelectList(Ciudades, Input?.Ciudad);
            //*********************************************************
        }
        //******************************************************************************************************

        private IdentityUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<IdentityUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(IdentityUser)}'. " +
                    $"Ensure that '{nameof(IdentityUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<IdentityUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<IdentityUser>)_userStore;
        }
    }
}
