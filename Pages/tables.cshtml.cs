using Inventory_Management.Data;
using Inventory_Management.Helpers;
using Inventory_Management.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Inventory_Management.Pages
{
    public class tablesModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public tablesModel(ApplicationDbContext context)
        {
            _context = context;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public IList<Asset> Assets { get; set; } = new List<Asset>();
        public IList<Assignment> Assignments { get; set; } = new List<Assignment>();
        public Dictionary<int, string> AssetAges { get; set; } = new Dictionary<int, string>();
        public Dictionary<int, int> AssetAgeYears { get; set; } = new Dictionary<int, int>();
        public List<SelectListItem> AvailableAssets { get; set; } = new List<SelectListItem>();

        // ---------------- GET ----------------
        public async Task<IActionResult> OnGetAsync()
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return RedirectToPage("/SignIn");
            }

            try
            {
                // Load Assets with proper includes
                Assets = await _context.Assets
                    .OrderBy(a => a.AssetID)
                    .ToListAsync();

                // Calculate ages for all assets
                foreach (var asset in Assets)
                {
                    var (ageString, ageYears) = CalculateAssetAge(asset);
                    AssetAges[asset.AssetID] = ageString;
                    AssetAgeYears[asset.AssetID] = ageYears;
                }

                // Load Assignments with proper includes
                // IMPORTANT: Include both Asset and Employee to display their names
                Assignments = await _context.Assignments
                    .Include(a => a.Asset)  // Load Asset navigation property
                    .Include(a => a.Employee) // Load Employee navigation property
                    .OrderBy(a => a.AssetID)
                    .ToListAsync();

                Console.WriteLine($"DEBUG: Loaded {Assets.Count} assets");
                Console.WriteLine($"DEBUG: Loaded {Assignments.Count} assignments");

                // Check if assignments have proper navigation properties
                foreach (var assignment in Assignments)
                {
                    Console.WriteLine($"DEBUG - Assignment: AssetID={assignment.AssetID}, EmployeeID={assignment.EmployeeID}");
                    Console.WriteLine($"DEBUG - Asset: {assignment.Asset?.AssetName ?? "NULL"}");
                    Console.WriteLine($"DEBUG - Employee: {assignment.Employee?.EmployeeName ?? "NULL"}");
                }

                // Load available assets for dropdown (all assets)
                AvailableAssets = await _context.Assets
                    .OrderBy(a => a.AssetName)
                    .Select(a => new SelectListItem
                    {
                        Value = a.AssetID.ToString(),
                        Text = $"{a.AssetTag} - {a.AssetName}"
                    })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading tables: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                Assets = new List<Asset>();
                Assignments = new List<Assignment>();
                AssetAges = new Dictionary<int, string>();
                AssetAgeYears = new Dictionary<int, int>();
                AvailableAssets = new List<SelectListItem>();
            }

            return Page();
        }

        // -------------- POST: Save Asset (AJAX) --------------
        public async Task<IActionResult> OnPostSaveAssetAsync([FromBody] Asset asset)
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            if (asset == null)
                return new JsonResult(new { success = false, message = "Invalid data." });

            if (string.IsNullOrWhiteSpace(asset.AssetName))
                return new JsonResult(new { success = false, message = "Asset Name is required." });

            try
            {
                // Calculate age if purchase date is provided
                if (asset.PurchaseDate.HasValue)
                {
                    var age = CalculateAgeFromDate(asset.PurchaseDate.Value);
                    asset.Age = $"{age.years} yrs {age.months} months";
                }

                if (asset.AssetID == 0)
                {
                    // Adding new asset - check for duplicate asset tag only if provided
                    if (!string.IsNullOrWhiteSpace(asset.AssetTag))
                    {
                        var duplicate = await _context.Assets
                            .FirstOrDefaultAsync(x => x.AssetTag == asset.AssetTag);

                        if (duplicate != null)
                        {
                            return new JsonResult(new
                            {
                                success = false,
                                message = $"Asset Tag '{asset.AssetTag}' already exists."
                            });
                        }
                    }

                    _context.Assets.Add(asset);
                }
                else
                {
                    // Updating existing asset - check for duplicate asset tag (excluding current asset)
                    if (!string.IsNullOrWhiteSpace(asset.AssetTag))
                    {
                        var duplicate = await _context.Assets
                            .FirstOrDefaultAsync(x => x.AssetTag == asset.AssetTag &&
                                                      x.AssetID != asset.AssetID);

                        if (duplicate != null)
                        {
                            return new JsonResult(new
                            {
                                success = false,
                                message = $"Asset Tag '{asset.AssetTag}' already exists."
                            });
                        }
                    }

                    var existingAsset = await _context.Assets.FindAsync(asset.AssetID);
                    if (existingAsset == null)
                    {
                        return new JsonResult(new { success = false, message = "Asset not found." });
                    }

                    // Update all properties
                    existingAsset.AssetName = asset.AssetName;
                    existingAsset.AssetTag = asset.AssetTag;
                    existingAsset.Type = asset.Type;
                    existingAsset.Domain = asset.Domain;
                    existingAsset.OSType = asset.OSType;
                    existingAsset.OS = asset.OS;
                    existingAsset.Model = asset.Model;
                    existingAsset.Manufacturer = asset.Manufacturer;
                    existingAsset.FortiEDR = asset.FortiEDR;
                    existingAsset.IPAddress = asset.IPAddress;
                    existingAsset.MACAddress = asset.MACAddress;
                    existingAsset.SerialNumber = asset.SerialNumber;
                    existingAsset.Area = asset.Area;
                    existingAsset.Location = asset.Location;
                    existingAsset.PurchaseDate = asset.PurchaseDate;
                    existingAsset.WarrantyDate = asset.WarrantyDate;
                    existingAsset.Age = asset.Age;
                    existingAsset.Remarks = asset.Remarks;

                    _context.Assets.Update(existingAsset);
                }

                await _context.SaveChangesAsync();

                return new JsonResult(new
                {
                    success = true,
                    message = asset.AssetID == 0 ? "Asset added successfully." : "Asset updated successfully.",
                    id = asset.AssetID
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Save asset error: {ex.Message}");
                return new JsonResult(new { success = false, message = "Error saving asset. Please try again." });
            }
        }

        // -------------- POST: Save Assignment (AJAX) --------------
        public async Task<IActionResult> OnPostSaveAssignmentAsync([FromBody] SaveAssignmentRequest request)
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            if (request == null)
                return new JsonResult(new { success = false, message = "Invalid assignment." });

            if (request.AssetID <= 0)
                return new JsonResult(new { success = false, message = "Please select an asset." });

            if (string.IsNullOrWhiteSpace(request.EmployeeName))
                return new JsonResult(new { success = false, message = "Please enter employee name." });

            try
            {
                // Check if asset exists
                var asset = await _context.Assets.FindAsync(request.AssetID);
                if (asset == null)
                {
                    return new JsonResult(new { success = false, message = "Selected asset does not exist." });
                }

                // Find or create employee
                Employee employee;
                if (request.EmployeeID > 0)
                {
                    // Editing existing assignment
                    employee = await _context.Employees.FindAsync(request.EmployeeID);
                    if (employee == null)
                    {
                        return new JsonResult(new { success = false, message = "Employee not found." });
                    }
                    employee.EmployeeName = request.EmployeeName;
                    _context.Employees.Update(employee);
                }
                else
                {
                    // Creating new assignment - check if employee exists by name
                    employee = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeName == request.EmployeeName);

                    if (employee == null)
                    {
                        // Create new employee
                        employee = new Employee
                        {
                            EmployeeName = request.EmployeeName
                        };
                        _context.Employees.Add(employee);
                        await _context.SaveChangesAsync(); // Save to get EmployeeID
                    }
                }

                // IMPORTANT: Since we have composite key (AssetID, EmployeeID), we need to check differently
                var existingAssignment = await _context.Assignments
                    .FirstOrDefaultAsync(a => a.AssetID == request.AssetID &&
                                              a.EmployeeID == employee.EmployeeID);

                if (existingAssignment != null)
                {
                    // Update existing assignment
                    existingAssignment.Status = string.IsNullOrWhiteSpace(request.Status) ? "Active" : request.Status;
                    existingAssignment.AdminID = request.AdminID;

                    _context.Assignments.Update(existingAssignment);
                    await _context.SaveChangesAsync();
                    return new JsonResult(new { success = true, message = "Assignment updated successfully." });
                }
                else
                {
                    // Check if asset is already assigned to someone else with Active status
                    var activeAssignment = await _context.Assignments
                        .Include(a => a.Employee)
                        .FirstOrDefaultAsync(a => a.AssetID == request.AssetID &&
                                                  a.Status == "Active");

                    if (activeAssignment != null)
                    {
                        return new JsonResult(new
                        {
                            success = false,
                            message = $"Asset is already actively assigned to {activeAssignment.Employee?.EmployeeName ?? "another employee"}. Please mark the current assignment as Inactive first."
                        });
                    }

                    // Create new assignment
                    var newAssignment = new Assignment
                    {
                        AssetID = request.AssetID,
                        EmployeeID = employee.EmployeeID,
                        Status = string.IsNullOrWhiteSpace(request.Status) ? "Active" : request.Status,
                        AdminID = request.AdminID
                    };

                    _context.Assignments.Add(newAssignment);
                    await _context.SaveChangesAsync();
                    return new JsonResult(new { success = true, message = "Assignment created successfully." });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Save assignment error: {ex.Message}");
                return new JsonResult(new { success = false, message = "Error saving assignment. Please try again." });
            }
        }

        // Request class for assignments
        public class SaveAssignmentRequest
        {
            public int AssetID { get; set; }
            public int EmployeeID { get; set; }
            public string EmployeeName { get; set; }
            public string Status { get; set; }
            public int? AdminID { get; set; }
        }

        // ---------- GET: Asset Details (AJAX) ----------
        public async Task<IActionResult> OnGetAssetDetailsAsync(int id)
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            try
            {
                var asset = await _context.Assets.FindAsync(id);

                if (asset == null)
                    return new JsonResult(new { success = false, message = "Asset not found." });

                return new JsonResult(new
                {
                    success = true,
                    data = new
                    {
                        asset.AssetID,
                        asset.AssetName,
                        asset.AssetTag,
                        asset.Type,
                        asset.Domain,
                        asset.OSType,
                        asset.OS,
                        asset.Model,
                        asset.Manufacturer,
                        asset.FortiEDR,
                        asset.IPAddress,
                        asset.MACAddress,
                        asset.SerialNumber,
                        asset.Area,
                        asset.Location,
                        purchaseDate = asset.PurchaseDate?.ToString("yyyy-MM-dd"),
                        warrantyDate = asset.WarrantyDate?.ToString("yyyy-MM-dd"),
                        age = asset.Age,
                        asset.Remarks
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Get asset details error: {ex.Message}");
                return new JsonResult(new { success = false, message = "Error retrieving asset details." });
            }
        }

        // ---------- GET: Assignment Details (AJAX) ----------
        public async Task<IActionResult> OnGetAssignmentDetailsAsync(int assetId, int employeeId)
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            try
            {
                var assignment = await _context.Assignments
                    .Include(a => a.Asset)
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(a => a.AssetID == assetId && a.EmployeeID == employeeId);

                if (assignment == null)
                    return new JsonResult(new { success = false, message = "Assignment not found." });

                return new JsonResult(new
                {
                    success = true,
                    data = new
                    {
                        assignment.AssetID,
                        assignment.EmployeeID,
                        assignment.AdminID,
                        assignment.Status,
                        assetName = assignment.Asset?.AssetName,
                        assetTag = assignment.Asset?.AssetTag,
                        employeeName = assignment.Employee?.EmployeeName
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Get assignment details error: {ex.Message}");
                return new JsonResult(new { success = false, message = "Error retrieving assignment details." });
            }
        }

        // ---------- POST: Delete Asset (AJAX) ----------
        public async Task<IActionResult> OnPostDeleteAssetAsync(int id)
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            try
            {
                var asset = await _context.Assets
                    .Include(a => a.Assignments)
                    .FirstOrDefaultAsync(a => a.AssetID == id);

                if (asset == null)
                    return new JsonResult(new { success = false, message = "Asset not found." });

                // Check if asset has any assignments
                if (asset.Assignments != null && asset.Assignments.Any())
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Cannot delete asset with existing assignments. Please delete all assignments first."
                    });
                }

                _context.Assets.Remove(asset);
                await _context.SaveChangesAsync();

                return new JsonResult(new
                {
                    success = true,
                    message = $"Asset '{asset.AssetTag}' deleted successfully."
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Delete asset error: {ex.Message}");
                return new JsonResult(new { success = false, message = "Error deleting asset. Please try again." });
            }
        }

        // ---------- POST: Delete Assignment (AJAX) ----------
        public async Task<IActionResult> OnPostDeleteAssignmentAsync(int assetId, int employeeId)
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            try
            {
                var assignment = await _context.Assignments
                    .Include(a => a.Asset)
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(a => a.AssetID == assetId && a.EmployeeID == employeeId);

                if (assignment == null)
                    return new JsonResult(new { success = false, message = "Assignment not found." });

                var assetTag = assignment.Asset?.AssetTag ?? "Unknown";
                var employeeName = assignment.Employee?.EmployeeName ?? "Unknown";

                _context.Assignments.Remove(assignment);
                await _context.SaveChangesAsync();

                return new JsonResult(new
                {
                    success = true,
                    message = $"Assignment of {assetTag} to {employeeName} deleted successfully."
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Delete assignment error: {ex.Message}");
                return new JsonResult(new { success = false, message = "Error deleting assignment. Please try again." });
            }
        }

        // ---------- GET: Export Assets CSV ----------
        public async Task<IActionResult> OnGetExportAssetsCsvAsync()
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                TempData["ErrorMessage"] = "Session expired. Please sign in again.";
                return RedirectToPage();
            }

            try
            {
                var assets = await _context.Assets
                    .OrderBy(a => a.AssetID)
                    .ToListAsync();

                var csv = new StringBuilder();
                csv.AppendLine("AssetID,AssetTag,AssetName,Type,Domain,OSType,OS,Model,Manufacturer,IPAddress,Area,MACAddress,PurchaseDate,WarrantyDate,Age,SerialNumber,FortiEDR,Location,Remarks");

                foreach (var asset in assets)
                {
                    csv.AppendLine($"{asset.AssetID}," +
                        $"\"{EscapeCsv(asset.AssetTag)}\"," +
                        $"\"{EscapeCsv(asset.AssetName)}\"," +
                        $"\"{EscapeCsv(asset.Type)}\"," +
                        $"\"{EscapeCsv(asset.Domain)}\"," +
                        $"\"{EscapeCsv(asset.OSType)}\"," +
                        $"\"{EscapeCsv(asset.OS)}\"," +
                        $"\"{EscapeCsv(asset.Model)}\"," +
                        $"\"{EscapeCsv(asset.Manufacturer)}\"," +
                        $"\"{EscapeCsv(asset.IPAddress)}\"," +
                        $"\"{EscapeCsv(asset.Area)}\"," +
                        $"\"{EscapeCsv(asset.MACAddress)}\"," +
                        $"{asset.PurchaseDate?.ToString("yyyy-MM-dd") ?? ""}," +
                        $"{asset.WarrantyDate?.ToString("yyyy-MM-dd") ?? ""}," +
                        $"\"{EscapeCsv(asset.Age)}\"," +
                        $"\"{EscapeCsv(asset.SerialNumber)}\"," +
                        $"\"{EscapeCsv(asset.FortiEDR)}\"," +
                        $"\"{EscapeCsv(asset.Location)}\"," +
                        $"\"{EscapeCsv(asset.Remarks)}\"");
                }

                var bytes = Encoding.UTF8.GetBytes(csv.ToString());
                var fileName = $"Assets_Export_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                return File(bytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Export assets CSV error: {ex.Message}");
                TempData["ErrorMessage"] = "Error exporting assets to CSV.";
                return RedirectToPage();
            }
        }

        // ---------- GET: Export Assignments CSV ----------
        public async Task<IActionResult> OnGetExportAssignmentsCsvAsync()
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                TempData["ErrorMessage"] = "Session expired. Please sign in again.";
                return RedirectToPage();
            }

            try
            {
                var assignments = await _context.Assignments
                    .Include(a => a.Asset)
                    .Include(a => a.Employee)
                    .OrderBy(a => a.AssetID)
                    .ToListAsync();

                var csv = new StringBuilder();
                csv.AppendLine("AssetID,AssetTag,AssetName,EmployeeID,EmployeeName,Status");

                foreach (var assignment in assignments)
                {
                    csv.AppendLine($"{assignment.AssetID}," +
                        $"\"{EscapeCsv(assignment.Asset?.AssetTag)}\"," +
                        $"\"{EscapeCsv(assignment.Asset?.AssetName)}\"," +
                        $"{assignment.EmployeeID}," +
                        $"\"{EscapeCsv(assignment.Employee?.EmployeeName)}\"," +
                        $"\"{EscapeCsv(assignment.Status)}\"");
                }

                var bytes = Encoding.UTF8.GetBytes(csv.ToString());
                var fileName = $"Assignments_Export_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                return File(bytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Export assignments CSV error: {ex.Message}");
                TempData["ErrorMessage"] = "Error exporting assignments to CSV.";
                return RedirectToPage();
            }
        }

        // ---------- GET: Add Test Data (for debugging) ----------
        public async Task<IActionResult> OnGetAddTestDataAsync()
        {
            try
            {
                // Check if we already have data
                var hasAssets = await _context.Assets.AnyAsync();
                var hasEmployees = await _context.Employees.AnyAsync();

                if (hasAssets || hasEmployees)
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Database already has data. No test data added."
                    });
                }

                // Add test employees
                var employees = new List<Employee>
                {
                    new Employee { EmployeeName = "John Doe" },
                    new Employee { EmployeeName = "Jane Smith" },
                    new Employee { EmployeeName = "Bob Johnson" },
                    new Employee { EmployeeName = "Alice Williams" }
                };

                _context.Employees.AddRange(employees);
                await _context.SaveChangesAsync();

                // Add test assets
                var assets = new List<Asset>
                {
                    new Asset
                    {
                        AssetTag = "LT-001",
                        AssetName = "Dell Latitude Laptop",
                        Type = "Laptop",
                        Model = "Dell Latitude 5520",
                        Manufacturer = "Dell",
                        OSType = "Windows",
                        OS = "Windows 11 Pro",
                        IPAddress = "192.168.1.101",
                        MACAddress = "00:1B:44:11:3A:B7",
                        SerialNumber = "SN123456789",
                        Area = "IT Department",
                        Location = "Building A, Floor 3",
                        PurchaseDate = new DateTime(2023, 1, 15),
                        WarrantyDate = new DateTime(2026, 1, 15),
                        FortiEDR = "Completed",
                        Remarks = "Primary work laptop"
                    },
                    new Asset
                    {
                        AssetTag = "DT-001",
                        AssetName = "HP Desktop",
                        Type = "Desktop",
                        Model = "HP EliteDesk 800",
                        Manufacturer = "HP",
                        OSType = "Windows",
                        OS = "Windows 10 Pro",
                        IPAddress = "192.168.1.102",
                        MACAddress = "00:1C:42:12:4B:C8",
                        SerialNumber = "SN987654321",
                        Area = "Finance Department",
                        Location = "Building B, Floor 2",
                        PurchaseDate = new DateTime(2022, 6, 10),
                        WarrantyDate = new DateTime(2025, 6, 10),
                        FortiEDR = "Completed",
                        Remarks = "Accounting department desktop"
                    },
                    new Asset
                    {
                        AssetTag = "LT-002",
                        AssetName = "Lenovo ThinkPad",
                        Type = "Laptop",
                        Model = "ThinkPad X1 Carbon",
                        Manufacturer = "Lenovo",
                        OSType = "Windows",
                        OS = "Windows 11 Pro",
                        IPAddress = "192.168.1.103",
                        MACAddress = "00:1D:43:13:5C:D9",
                        SerialNumber = "SN456789123",
                        Area = "Sales Department",
                        Location = "Building A, Floor 1",
                        PurchaseDate = new DateTime(2024, 3, 1),
                        WarrantyDate = new DateTime(2027, 3, 1),
                        FortiEDR = "Pending",
                        Remarks = "New sales team laptop"
                    }
                };

                _context.Assets.AddRange(assets);
                await _context.SaveChangesAsync();

                // Add test assignments
                var assignments = new List<Assignment>
                {
                    new Assignment
                    {
                        AssetID = 1, // LT-001
                        EmployeeID = 1, // John Doe
                        Status = "Active"
                    },
                    new Assignment
                    {
                        AssetID = 2, // DT-001
                        EmployeeID = 2, // Jane Smith
                        Status = "Active"
                    },
                    new Assignment
                    {
                        AssetID = 3, // LT-002
                        EmployeeID = 3, // Bob Johnson
                        Status = "Inactive"
                    }
                };

                _context.Assignments.AddRange(assignments);
                await _context.SaveChangesAsync();

                return new JsonResult(new
                {
                    success = true,
                    message = "Test data added successfully: 3 assets, 4 employees, 3 assignments."
                });
            }
            catch (Exception ex)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = $"Error adding test data: {ex.Message}"
                });
            }
        }
        // ========== END OF ADDED METHOD ==========

        // ---------- GET: Download Asset Template ----------
        public IActionResult OnGetDownloadAssetTemplateAsync()
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                TempData["ErrorMessage"] = "Session expired. Please sign in again.";
                return RedirectToPage();
            }

            try
            {
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Assets");

                // Headers
                var headers = new string[]
                {
                    "AssetName", "AssetTag", "Type", "Domain", "OSType", "OS",
                    "Model", "Manufacturer", "IPAddress", "Area", "MACAddress",
                    "PurchaseDate", "WarrantyDate", "SerialNumber", "FortiEDR",
                    "Location", "Remarks"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[1, i + 1].Value = headers[i];
                    worksheet.Cells[1, i + 1].Style.Font.Bold = true;
                }

                // Example row
                worksheet.Cells[2, 1].Value = "LAPTOP-001";
                worksheet.Cells[2, 2].Value = "LT-001";
                worksheet.Cells[2, 3].Value = "Laptop";
                worksheet.Cells[2, 4].Value = "DOMAIN";
                worksheet.Cells[2, 5].Value = "Windows";
                worksheet.Cells[2, 6].Value = "Windows 11 Pro";
                worksheet.Cells[2, 7].Value = "Dell Latitude 5520";
                worksheet.Cells[2, 8].Value = "Dell";
                worksheet.Cells[2, 9].Value = "192.168.1.100";
                worksheet.Cells[2, 10].Value = "IT Department";
                worksheet.Cells[2, 11].Value = "00:1A:2B:3C:4D:5E";
                worksheet.Cells[2, 12].Value = "2023-01-15";
                worksheet.Cells[2, 13].Value = "2026-01-15";
                worksheet.Cells[2, 14].Value = "SN123456789";
                worksheet.Cells[2, 15].Value = "Completed";
                worksheet.Cells[2, 16].Value = "Office Building A";
                worksheet.Cells[2, 17].Value = "Example asset";

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                var fileName = "Asset_Import_Template.xlsx";
                return File(stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Download asset template error: {ex.Message}");
                TempData["ErrorMessage"] = "Error downloading template.";
                return RedirectToPage();
            }
        }

        // ---------- POST: Import Excel ----------
        public async Task<IActionResult> OnPostImportExcelAsync(IFormFile file)
        {
            // Check authentication
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            if (file == null || file.Length == 0)
                return new JsonResult(new { success = false, message = "No file uploaded." });

            try
            {
                using var stream = new MemoryStream();
                await file.CopyToAsync(stream);
                stream.Position = 0;

                using var package = new ExcelPackage(stream);
                var worksheet = package.Workbook.Worksheets[0];

                return await ImportAssetsFromExcel(worksheet);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Import error: {ex.Message}");
                return new JsonResult(new { success = false, message = $"Import failed: {ex.Message}" });
            }
        }

        private async Task<IActionResult> ImportAssetsFromExcel(ExcelWorksheet worksheet)
        {
            int added = 0, updated = 0, errors = 0;

            try
            {
                int rowCount = worksheet.Dimension.Rows;

                for (int row = 2; row <= rowCount; row++)
                {
                    try
                    {
                        var assetName = worksheet.Cells[row, 1].Value?.ToString();
                        if (string.IsNullOrWhiteSpace(assetName))
                        {
                            errors++;
                            continue;
                        }

                        var assetTag = worksheet.Cells[row, 2].Value?.ToString();
                        var serialNumber = worksheet.Cells[row, 14].Value?.ToString();

                        // Find existing asset by SerialNumber or AssetTag
                        Asset existingAsset = null;
                        if (!string.IsNullOrWhiteSpace(serialNumber))
                        {
                            existingAsset = await _context.Assets
                                .FirstOrDefaultAsync(a => a.SerialNumber == serialNumber);
                        }
                        else if (!string.IsNullOrWhiteSpace(assetTag))
                        {
                            existingAsset = await _context.Assets
                                .FirstOrDefaultAsync(a => a.AssetTag == assetTag);
                        }

                        if (existingAsset != null)
                        {
                            // Update existing
                            existingAsset.AssetName = assetName;
                            existingAsset.AssetTag = assetTag;
                            existingAsset.Type = worksheet.Cells[row, 3].Value?.ToString();
                            existingAsset.Domain = worksheet.Cells[row, 4].Value?.ToString();
                            existingAsset.OSType = worksheet.Cells[row, 5].Value?.ToString();
                            existingAsset.OS = worksheet.Cells[row, 6].Value?.ToString();
                            existingAsset.Model = worksheet.Cells[row, 7].Value?.ToString();
                            existingAsset.Manufacturer = worksheet.Cells[row, 8].Value?.ToString();
                            existingAsset.IPAddress = worksheet.Cells[row, 9].Value?.ToString();
                            existingAsset.Area = worksheet.Cells[row, 10].Value?.ToString();
                            existingAsset.MACAddress = worksheet.Cells[row, 11].Value?.ToString();

                            if (DateTime.TryParse(worksheet.Cells[row, 12].Value?.ToString(), out var purchaseDate))
                                existingAsset.PurchaseDate = purchaseDate;

                            if (DateTime.TryParse(worksheet.Cells[row, 13].Value?.ToString(), out var warrantyDate))
                                existingAsset.WarrantyDate = warrantyDate;

                            existingAsset.SerialNumber = serialNumber;
                            existingAsset.FortiEDR = worksheet.Cells[row, 15].Value?.ToString();
                            existingAsset.Location = worksheet.Cells[row, 16].Value?.ToString();
                            existingAsset.Remarks = worksheet.Cells[row, 17].Value?.ToString();

                            // Calculate age
                            if (existingAsset.PurchaseDate.HasValue)
                            {
                                var age = CalculateAgeFromDate(existingAsset.PurchaseDate.Value);
                                existingAsset.Age = $"{age.years} yrs {age.months} months";
                            }

                            _context.Assets.Update(existingAsset);
                            updated++;
                        }
                        else
                        {
                            // Add new asset
                            var newAsset = new Asset
                            {
                                AssetName = assetName,
                                AssetTag = assetTag,
                                Type = worksheet.Cells[row, 3].Value?.ToString(),
                                Domain = worksheet.Cells[row, 4].Value?.ToString(),
                                OSType = worksheet.Cells[row, 5].Value?.ToString(),
                                OS = worksheet.Cells[row, 6].Value?.ToString(),
                                Model = worksheet.Cells[row, 7].Value?.ToString(),
                                Manufacturer = worksheet.Cells[row, 8].Value?.ToString(),
                                IPAddress = worksheet.Cells[row, 9].Value?.ToString(),
                                Area = worksheet.Cells[row, 10].Value?.ToString(),
                                MACAddress = worksheet.Cells[row, 11].Value?.ToString(),
                                SerialNumber = serialNumber,
                                FortiEDR = worksheet.Cells[row, 15].Value?.ToString(),
                                Location = worksheet.Cells[row, 16].Value?.ToString(),
                                Remarks = worksheet.Cells[row, 17].Value?.ToString()
                            };

                            if (DateTime.TryParse(worksheet.Cells[row, 12].Value?.ToString(), out var purchaseDate))
                                newAsset.PurchaseDate = purchaseDate;

                            if (DateTime.TryParse(worksheet.Cells[row, 13].Value?.ToString(), out var warrantyDate))
                                newAsset.WarrantyDate = warrantyDate;

                            // Calculate age
                            if (newAsset.PurchaseDate.HasValue)
                            {
                                var age = CalculateAgeFromDate(newAsset.PurchaseDate.Value);
                                newAsset.Age = $"{age.years} yrs {age.months} months";
                            }

                            _context.Assets.Add(newAsset);
                            added++;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error importing row {row}: {ex.Message}");
                        errors++;
                    }
                }

                await _context.SaveChangesAsync();

                return new JsonResult(new
                {
                    success = true,
                    message = "Assets imported successfully.",
                    stats = new { total = rowCount - 1, added, updated, errors }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Import assets error: {ex.Message}");
                return new JsonResult(new { success = false, message = $"Import failed: {ex.Message}" });
            }
        }

        // ---------- Helper functions ----------
        private (string, int) CalculateAssetAge(Asset asset)
        {
            if (!asset.PurchaseDate.HasValue)
                return ("N/A", 0);

            var (years, months) = CalculateAgeFromDate(asset.PurchaseDate.Value);
            return ($"{years} yrs {months} months", years);
        }

        private (int years, int months) CalculateAgeFromDate(DateTime date)
        {
            var now = DateTime.Now;
            int years = now.Year - date.Year;
            int months = now.Month - date.Month;

            if (months < 0)
            {
                years--;
                months += 12;
            }

            return (years, months);
        }

        private string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            // Escape quotes by doubling them
            return value.Replace("\"", "\"\"");
        }
    }
}