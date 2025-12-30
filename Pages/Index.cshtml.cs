// Pages/Index.cshtml.cs - Redirect to appropriate page
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Inventory_Management.Helpers;

namespace Inventory_Management.Pages
{
    public class IndexModel : PageModel
    {
        public IActionResult OnGet()
        {
            // Check if user is authenticated
            if (SessionHelper.IsAuthenticated(HttpContext))
            {
                // If logged in, redirect to dashboard
                return RedirectToPage("/dashboard");
            }
            else
            {
                // If not logged in, redirect to sign in page
                return RedirectToPage("/SignIn");
            }
        }
    }
}