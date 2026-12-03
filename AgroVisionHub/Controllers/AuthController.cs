using System.Net.Mail;
using System.Text;
using AgroVisionHub.Identity;
using AgroVisionHub.Services.Email;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;

namespace AgroVisionHub.Controllers;

[Authorize]
[Route("[controller]/[action]")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IEmailService emailService,
    IConfiguration configuration,
    IWebHostEnvironment environment,
    ILogger<AuthController> logger) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-registration")]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            Email = email,
            UserName = email,
            TwoFactorEnabled = false
        };

        var creationResult = await userManager.CreateAsync(user, model.Password);
        if (!creationResult.Succeeded)
        {
            if (creationResult.Errors.Any(error =>
                    error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return RegistrationAcknowledgement();
            }

            AddIdentityErrors(creationResult);
            return View(model);
        }

        return RegistrationAcknowledgement();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        ViewData["StatusMessage"] = TempData["AuthStatusMessage"];
        return View(new LoginViewModel
        {
            Email = "pf@gmail.com",
            Password = "1234",
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Não foi possível entrar. Verifique o e-mail e a senha.");
            return View(model);
        }

        var result = await signInManager.CheckPasswordSignInAsync(
            user,
            model.Password,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty,
                "A conta foi bloqueada temporariamente após várias tentativas. Tente novamente mais tarde.");
            return View(model);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty,
                "Não foi possível entrar. Verifique o e-mail e a senha.");
            return View(model);
        }

        if (user.TwoFactorEnabled)
        {
            var disableTwoFactorResult = await userManager.SetTwoFactorEnabledAsync(user, false);
            if (!disableTwoFactorResult.Succeeded)
            {
                logger.LogError("Não foi possível desativar a configuração legada de 2FA da conta.");
                ModelState.AddModelError(string.Empty,
                    "Não foi possível concluir o acesso. Tente novamente.");
                return View(model);
            }
        }

        await signInManager.SignInAsync(user, isPersistent: model.RememberMe);
        if (string.Equals(user.Email, "pf@gmail.com", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("Index", "Maps");
        }
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-recovery")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is not null)
        {
            try
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);
                var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var resetUrl = BuildEmailUrl(
                    nameof(ResetPassword),
                    new { userId = user.Id, code });

                await emailService.SendAsync(
                    user.Email!,
                    "Redefina sua senha - Agro Vision Hub",
                    $"Para criar uma nova senha, acesse:\n{resetUrl}");
            }
            catch (EmailNotConfiguredException exception)
            {
                logger.LogWarning(exception, "Recuperação solicitada sem SMTP configurado.");
            }
            catch (SmtpException exception)
            {
                logger.LogError(exception, "Falha ao enviar o link de redefinição de senha.");
            }
        }

        return View("Message", new AuthMessageViewModel
        {
            Title = "Verifique seu e-mail",
            Message = "Se existir uma conta para esse endereço e o serviço de e-mail estiver configurado, enviaremos instruções para redefinir a senha."
        });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? userId, string? code)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code))
        {
            return InvalidResetLink();
        }

        if (userId.Length > 450 || code.Length > 4096)
        {
            return InvalidResetLink();
        }

        return View(new ResetPasswordViewModel { UserId = userId, Code = code });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-recovery")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return InvalidResetLink();
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Code));
        }
        catch (FormatException)
        {
            return InvalidResetLink();
        }

        var result = await userManager.ResetPasswordAsync(user, token, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        return View("Message", new AuthMessageViewModel
        {
            Title = "Senha redefinida",
            Message = "Sua senha foi alterada. Entre novamente para acessar sua conta."
        });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");

    private string BuildEmailUrl(string action, object routeValues)
    {
        var configuredBaseUrl = configuration["Application:PublicBaseUrl"];
        if (!Uri.TryCreate(configuredBaseUrl, UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttps
                && !(environment.IsDevelopment() && baseUri.IsLoopback)))
        {
            throw new EmailNotConfiguredException(
                "Configure Application:PublicBaseUrl com o endereço HTTPS público da aplicação.");
        }

        var relativeUrl = Url.Action(action, "Auth", routeValues);
        if (string.IsNullOrWhiteSpace(relativeUrl))
        {
            throw new InvalidOperationException("Não foi possível criar o link de autenticação.");
        }

        return new Uri(
            new Uri(configuredBaseUrl.TrimEnd('/') + "/", UriKind.Absolute),
            relativeUrl.TrimStart('/')).AbsoluteUri;
    }

    private IActionResult RegistrationAcknowledgement()
    {
        TempData["AuthStatusMessage"] = "Se a conta foi criada, ela já está pronta para acesso. Entre com seu e-mail e senha.";
        return RedirectToAction(nameof(Login));
    }

    private IActionResult InvalidResetLink() =>
        View("Message", new AuthMessageViewModel
        {
            Title = "Link inválido",
            Message = "O link de redefinição está incompleto, expirou ou não é válido."
        });

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
