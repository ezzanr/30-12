using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Inventory_Management.Data;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace Inventory_Management.Pages
{
    public class signinModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public signinModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        [Required(ErrorMessage = "Username is required")]
        public string Username { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [TempData]
        public string? ErrorMessage { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        public string ReturnUrl { get; set; } = string.Empty;

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl ?? Url.Content("~/dashboard");
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl ?? Url.Content("~/dashboard");

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Check if user exists in ADMIN table
            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.Username.ToLower() == Username.ToLower());

            if (admin != null)
            {
                // For now, do simple password check
                // In production, you should use hashed passwords
                if (admin.Password == Password)
                {
                    // Store user info in session
                    HttpContext.Session.SetString("UserId", admin.AdminID.ToString());
                    HttpContext.Session.SetString("Username", admin.Username);
                    HttpContext.Session.SetString("FullName", admin.FullName);
                    HttpContext.Session.SetString("IsAuthenticated", "true");

                    return LocalRedirect(ReturnUrl);
                }
            }

            // If we got here, authentication failed
            ErrorMessage = "Invalid username or password. Please try again.";
            ModelState.AddModelError(string.Empty, ErrorMessage);
            return Page();
        }

        // Reset Password Handler
        public async Task<IActionResult> OnPostResetPasswordAsync(string resetUsername, string newPassword, string confirmPassword)
        {
            // Validate inputs
            if (string.IsNullOrWhiteSpace(resetUsername))
            {
                ErrorMessage = "Username is required.";
                return Page();
            }

            if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                ErrorMessage = "Password fields cannot be empty.";
                return Page();
            }

            if (newPassword != confirmPassword)
            {
                ErrorMessage = "Passwords do not match.";
                return Page();
            }

            if (newPassword.Length < 6)
            {
                ErrorMessage = "Password must be at least 6 characters long.";
                return Page();
            }

            // Find user by username
            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.Username.ToLower() == resetUsername.ToLower());

            if (admin == null)
            {
                ErrorMessage = "Username not found.";
                return Page();
            }

            // Update password
            // In production, you should hash the password using BCrypt or similar
            admin.Password = newPassword;

            try
            {
                await _context.SaveChangesAsync();
                SuccessMessage = "Password reset successful! You can now sign in with your new password.";
            }
            catch (Exception ex)
            {
                ErrorMessage = "An error occurred while resetting the password. Please try again.";
                // Log the exception in production
                Console.WriteLine($"Password reset error: {ex.Message}");
            }

            return Page();
        }
    }
}