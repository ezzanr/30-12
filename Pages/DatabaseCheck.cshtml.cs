using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Inventory_Management.Data;
using System.Linq;

namespace Inventory_Management.Pages
{
    public class DatabaseCheckModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public DatabaseCheckModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public int AssetCount { get; set; }
        public int AssignmentCount { get; set; }
        public int EmployeeCount { get; set; }
        public bool DatabaseExists { get; set; }

        public void OnGet()
        {
            try
            {
                // Check if database exists and can be connected
                DatabaseExists = _context.Database.CanConnect();

                if (DatabaseExists)
                {
                    AssetCount = _context.Assets.Count();
                    AssignmentCount = _context.Assignments.Count();
                    EmployeeCount = _context.Employees.Count();
                }
            }
            catch
            {
                DatabaseExists = false;
            }
        }
    }
}