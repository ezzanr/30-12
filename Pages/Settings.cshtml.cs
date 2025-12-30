using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Inventory_Management.Data;
using Inventory_Management.Helpers;
using System.ComponentModel.DataAnnotations;

namespace Inventory_Management.Pages
{
    public class SettingsModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public SettingsModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        [Required(ErrorMessage = "First name is required")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Last name is required")]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Username is required")]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [BindProperty]
        [DataType(DataType.Password)]
        public string? CurrentPassword { get; set; }

        [BindProperty]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
        public string? NewPassword { get; set; }

        [BindProperty]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        public string? ConfirmPassword { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return RedirectToPage("/SignIn");
            }

            // Get current user ID
            var userId = SessionHelper.GetUserId(HttpContext);
            if (userId == null)
            {
                return RedirectToPage("/SignIn");
            }

            try
            {
                // Load current user data
                var admin = await _context.Admins.FindAsync(userId);
                if (admin == null)
                {
                    return RedirectToPage("/SignIn");
                }

                FirstName = admin.FirstName ?? string.Empty;
                LastName = admin.LastName ?? string.Empty;
                Username = admin.Username;

                return Page();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Settings load error: {ex.Message}");
                ErrorMessage = "Error loading settings.";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return RedirectToPage("/SignIn");
            }

            var userId = SessionHelper.GetUserId(HttpContext);
            if (userId == null)
            {
                return RedirectToPage("/SignIn");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var admin = await _context.Admins.FindAsync(userId);
                if (admin == null)
                {
                    ErrorMessage = "User not found";
                    return Page();
                }

                // Check if username is already taken by another user
                var existingUser = await _context.Admins
                    .FirstOrDefaultAsync(a => a.Username.ToLower() == Username.ToLower() &&
                                            a.AdminID != userId);

                if (existingUser != null)
                {
                    ErrorMessage = "Username is already taken";
                    return Page();
                }

                // Update user info
                admin.FirstName = FirstName;
                admin.LastName = LastName;
                admin.Username = Username;

                await _context.SaveChangesAsync();

                // Update session
                HttpContext.Session.SetString("Username", admin.Username);
                HttpContext.Session.SetString("FullName", admin.FullName);

                SuccessMessage = "Profile updated successfully!";
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Profile update error: {ex.Message}");
                ErrorMessage = "Error updating profile. Please try again.";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostChangePasswordAsync()
        {
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return RedirectToPage("/SignIn");
            }

            var userId = SessionHelper.GetUserId(HttpContext);
            if (userId == null)
            {
                return RedirectToPage("/SignIn");
            }

            // Validate password fields
            if (string.IsNullOrEmpty(CurrentPassword) ||
                string.IsNullOrEmpty(NewPassword) ||
                string.IsNullOrEmpty(ConfirmPassword))
            {
                ErrorMessage = "All password fields are required";
                return await OnGetAsync();
            }

            if (NewPassword != ConfirmPassword)
            {
                ErrorMessage = "New passwords do not match";
                return await OnGetAsync();
            }

            if (NewPassword.Length < 6)
            {
                ErrorMessage = "New password must be at least 6 characters";
                return await OnGetAsync();
            }

            try
            {
                var admin = await _context.Admins.FindAsync(userId);
                if (admin == null)
                {
                    ErrorMessage = "User not found";
                    return await OnGetAsync();
                }

                // Verify current password
                if (admin.Password != CurrentPassword)
                {
                    ErrorMessage = "Current password is incorrect";
                    return await OnGetAsync();
                }

                // Update password
                // In production, hash this password
                admin.Password = NewPassword;
                await _context.SaveChangesAsync();

                SuccessMessage = "Password changed successfully!";

                // Clear password fields
                CurrentPassword = null;
                NewPassword = null;
                ConfirmPassword = null;

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Password change error: {ex.Message}");
                ErrorMessage = "Error changing password. Please try again.";
                return await OnGetAsync();
            }
        }
    }
}