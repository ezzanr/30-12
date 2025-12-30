using Microsoft.AspNetCore.Mvc.RazorPages;
using Inventory_Management.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;

namespace Inventory_Management.Pages
{
    public class TestConnectionModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public TestConnectionModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public string Message { get; set; }
        public bool IsConnected { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                var canConnect = await _context.Database.CanConnectAsync();
                if (canConnect)
                {
                    var assetCount = await _context.Assets.CountAsync();
                    IsConnected = true;
                    Message = $"? Connection successful! Found {assetCount} assets in database.";
                }
                else
                {
                    IsConnected = false;
                    Message = "? Cannot connect to database.";
                }
            }
            catch (Exception ex)
            {
                IsConnected = false;
                Message = $"? Error: {ex.Message}";
            }
        }
    }
}