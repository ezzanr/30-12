//using Inventory_Management.Pages;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.RazorPages;
//using Microsoft.Data.SqlClient;
//using System.Text.Json;
//using System.Threading.Channels;

//namespace Inventory_Management.Pages
//{
//    public class BackupRecoveryModel : PageModel
//    {
//        private readonly IConfiguration _configuration;
//        private readonly IBackgroundTaskQueue _backgroundTaskQueue;
//        private readonly ILogger<BackupRecoveryModel> _logger;
//        private readonly DatabaseBackupService _databaseBackupService;
//        private readonly string _connectionString;
//        private readonly string _databaseName;

//        [TempData]
//        public string? SuccessMessage { get; set; }

//        [TempData]
//        public string? ErrorMessage { get; set; }

//        public string BackupDirectory { get; set; }
//        public string MetadataDirectory { get; set; }
//        public List<BackupFileInfo> AvailableBackups { get; set; } = new();
//        public BackupSettings? BackupSettings { get; set; }
//        public bool IsBackupScheduled { get; set; }

//        public BackupRecoveryModel(
//            IConfiguration configuration,
//            IBackgroundTaskQueue backgroundTaskQueue,
//            ILogger<BackupRecoveryModel> logger,
//            DatabaseBackupService databaseBackupService)
//        {
//            _configuration = configuration;
//            _backgroundTaskQueue = backgroundTaskQueue;
//            _logger = logger;
//            _databaseBackupService = databaseBackupService;
//            _connectionString = _configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
//            _databaseName = GetDatabaseName();
//            BackupDirectory = Path.Combine(Directory.GetCurrentDirectory(), "DatabaseBackups");
//            MetadataDirectory = Path.Combine(BackupDirectory, "Metadata");
//        }

//        public void OnGet()
//        {
//            // Ensure backup directory exists
//            if (!Directory.Exists(BackupDirectory))
//            {
//                Directory.CreateDirectory(BackupDirectory);
//            }

//            // Ensure metadata directory exists
//            if (!Directory.Exists(MetadataDirectory))
//            {
//                Directory.CreateDirectory(MetadataDirectory);
//            }

//            // Ensure settings directory exists
//            string settingsDir = Path.Combine(Directory.GetCurrentDirectory(), "AppData");
//            if (!Directory.Exists(settingsDir))
//            {
//                Directory.CreateDirectory(settingsDir);
//            }

//            LoadAvailableBackups();
//            LoadBackupSettings();
//            CheckScheduledBackupStatus();
//        }

//        public async Task<IActionResult> OnPostRunBackupNowAsync(string? backupName, string? backupType, string? description)
//        {
//            try
//            {
//                // Validate inputs
//                backupType = string.IsNullOrWhiteSpace(backupType) ? "Full" : backupType;

//                if (string.IsNullOrWhiteSpace(backupName))
//                {
//                    backupName = $"Quick_Backup_{DateTime.Now:yyyyMMdd_HHmmss}";
//                }
//                else
//                {
//                    // Sanitize backup name
//                    backupName = string.Join("_", backupName.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
//                }

//                // Queue the backup task
//                await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (cancellationToken) =>
//                {
//                    await PerformQuickBackupAsync(backupName, backupType, description, cancellationToken);
//                });

//                SuccessMessage = $"Quick backup '{backupName}' has been queued and will run in the background.";
//            }
//            catch (Exception ex)
//            {
//                ErrorMessage = $"Failed to queue backup task: {ex.Message}";
//                _logger.LogError(ex, "Failed to queue quick backup task");
//            }

//            LoadAvailableBackups();
//            LoadBackupSettings();
//            return Page();
//        }

//        public async Task<IActionResult> OnPostScheduleBackupAsync(
//            bool enableAutoBackup,
//            string? backupFrequency,
//            int? dailyBackupTime,
//            int? weeklyBackupDay,
//            string? monthlyBackupDay,
//            int? retentionDays,
//            int? maxBackupCount,
//            string? autoBackupType)
//        {
//            // Ensure missing checkbox = OFF
//            if (!Request.Form.ContainsKey("enableAutoBackup"))
//            {
//                enableAutoBackup = false;
//            }

//            try
//            {
//                var settings = new BackupSettings
//                {
//                    EnableAutoBackup = enableAutoBackup,
//                    BackupFrequency = backupFrequency ?? "Daily",
//                    DailyBackupTime = dailyBackupTime ?? 2,
//                    WeeklyBackupDay = weeklyBackupDay ?? 0,
//                    MonthlyBackupDay = monthlyBackupDay ?? "1",
//                    RetentionDays = retentionDays ?? 30,
//                    MaxBackupCount = maxBackupCount ?? 10,
//                    AutoBackupType = autoBackupType ?? "Full",
//                    LastModified = DateTime.Now
//                };

//                await SaveBackupSettingsAsync(settings);

//                SuccessMessage = enableAutoBackup
//                    ? $"Automatic backup scheduled successfully. Frequency: {backupFrequency}, Type: {autoBackupType}"
//                    : "Automatic backup disabled successfully.";
//            }
//            catch (Exception ex)
//            {
//                ErrorMessage = $"Failed to schedule backup: {ex.Message}";
//                _logger.LogError(ex, "Failed to schedule backup");
//            }

//            LoadAvailableBackups();
//            LoadBackupSettings();
//            CheckScheduledBackupStatus();
//            return Page();
//        }

//        public async Task<IActionResult> OnPostRestoreAsync(string? backupFileName, bool confirmRestore)
//        {
//            try
//            {
//                // Validate inputs
//                if (string.IsNullOrWhiteSpace(backupFileName))
//                {
//                    ErrorMessage = "Please select a backup file to restore.";
//                    LoadAvailableBackups();
//                    LoadBackupSettings();
//                    return Page();
//                }

//                // Check if checkbox was checked
//                if (!confirmRestore)
//                {
//                    ErrorMessage = "You must confirm that you understand the restore will replace all current data.";
//                    LoadAvailableBackups();
//                    LoadBackupSettings();
//                    return Page();
//                }

//                string backupFilePath = Path.Combine(BackupDirectory, backupFileName);

//                if (!System.IO.File.Exists(backupFilePath))
//                {
//                    ErrorMessage = "Backup file not found.";
//                    LoadAvailableBackups();
//                    LoadBackupSettings();
//                    return Page();
//                }

//                // Queue the restore task
//                await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (cancellationToken) =>
//                {
//                    await PerformRestoreAsync(backupFilePath, cancellationToken);
//                });

//                SuccessMessage = "Database restore task has been queued and will run in the background.";
//            }
//            catch (Exception ex)
//            {
//                ErrorMessage = $"Failed to queue restore task: {ex.Message}";
//                _logger.LogError(ex, "Failed to queue restore task");
//            }

//            LoadAvailableBackups();
//            LoadBackupSettings();
//            return Page();
//        }

//        public IActionResult OnPostCleanupOldBackups()
//        {
//            try
//            {
//                LoadBackupSettings();
//                CleanupOldBackups();
//                SuccessMessage = "Old backups cleanup completed successfully.";
//            }
//            catch (Exception ex)
//            {
//                ErrorMessage = $"Cleanup failed: {ex.Message}";
//                _logger.LogError(ex, "Cleanup failed");
//            }

//            LoadAvailableBackups();
//            LoadBackupSettings();
//            return Page();
//        }

//        public async Task<IActionResult> OnGetDownloadAsync(string? backupFileName)
//        {
//            try
//            {
//                if (string.IsNullOrWhiteSpace(backupFileName))
//                {
//                    ErrorMessage = "Please select a backup file to download.";
//                    LoadAvailableBackups();
//                    LoadBackupSettings();
//                    return Page();
//                }

//                string backupFilePath = Path.Combine(BackupDirectory, backupFileName);

//                if (!System.IO.File.Exists(backupFilePath))
//                {
//                    ErrorMessage = "Backup file not found.";
//                    LoadAvailableBackups();
//                    LoadBackupSettings();
//                    return Page();
//                }

//                byte[] fileBytes = await System.IO.File.ReadAllBytesAsync(backupFilePath);

//                _logger.LogInformation("Backup file downloaded: {BackupFileName}", backupFileName);

//                return File(fileBytes, "application/octet-stream", backupFileName);
//            }
//            catch (Exception ex)
//            {
//                ErrorMessage = $"Download failed: {ex.Message}";
//                _logger.LogError(ex, "Download failed");
//                LoadAvailableBackups();
//                LoadBackupSettings();
//                return Page();
//            }
//        }

//        public IActionResult OnPostDelete(string? backupFileName)
//        {
//            try
//            {
//                if (string.IsNullOrWhiteSpace(backupFileName))
//                {
//                    ErrorMessage = "Please select a backup file to delete.";
//                    LoadAvailableBackups();
//                    LoadBackupSettings();
//                    return Page();
//                }

//                string backupFilePath = Path.Combine(BackupDirectory, backupFileName);

//                if (System.IO.File.Exists(backupFilePath))
//                {
//                    System.IO.File.Delete(backupFilePath);

//                    string metadataPath = GetMetadataPath(backupFileName);
//                    if (System.IO.File.Exists(metadataPath))
//                    {
//                        System.IO.File.Delete(metadataPath);
//                    }

//                    SuccessMessage = $"Backup file deleted successfully: {backupFileName}";
//                }
//                else
//                {
//                    ErrorMessage = "Backup file not found.";
//                }
//            }
//            catch (Exception ex)
//            {
//                ErrorMessage = $"Delete failed: {ex.Message}";
//                _logger.LogError(ex, "Delete failed");
//            }

//            LoadAvailableBackups();
//            LoadBackupSettings();
//            return Page();
//        }

//        public IActionResult OnGetRefreshBackups()
//        {
//            LoadAvailableBackups();
//            return Partial("_BackupsTablePartial", AvailableBackups);
//        }

//        private async Task PerformQuickBackupAsync(string backupName, string backupType, string? description, CancellationToken cancellationToken)
//        {
//            try
//            {
//                if (!Directory.Exists(BackupDirectory))
//                {
//                    Directory.CreateDirectory(BackupDirectory);
//                }

//                string backupFileName = $"{backupName}.bak";
//                string backupFilePath = Path.Combine(BackupDirectory, backupFileName);

//                await CreateBackupAsync(backupFilePath, backupType, cancellationToken);

//                // Save metadata
//                var metadata = new BackupMetadata
//                {
//                    FileName = backupFileName,
//                    BackupType = backupType,
//                    Description = !string.IsNullOrWhiteSpace(description) ? description.Trim() : string.Empty,
//                    CreatedDate = DateTime.Now,
//                    BackupSource = "Quick"
//                };
//                await SaveBackupMetadataAsync(backupFileName, metadata);

//                _logger.LogInformation("Quick backup created successfully: {BackupFileName} (Type: {BackupType})", backupFileName, backupType);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Quick backup failed");
//                throw;
//            }
//        }

//        private async Task PerformRestoreAsync(string backupFilePath, CancellationToken cancellationToken)
//        {
//            try
//            {
//                _logger.LogInformation("Starting database restore from: {BackupFilePath}", backupFilePath);

//                await RestoreDatabaseAsync(backupFilePath, cancellationToken);

//                _logger.LogInformation("Database restored successfully from: {BackupFilePath}", backupFilePath);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Database restore failed");
//                throw;
//            }
//        }

//        private async Task CreateBackupAsync(string backupFilePath, string backupType, CancellationToken cancellationToken)
//        {
//            await using var connection = new SqlConnection(_connectionString);
//            await connection.OpenAsync(cancellationToken);

//            string backupCommand;
//            if (backupType == "Differential")
//            {
//                backupCommand = $@"
//                    BACKUP DATABASE [{_databaseName}] 
//                    TO DISK = @backupPath 
//                    WITH DIFFERENTIAL, 
//                    INIT, 
//                    NAME = N'{_databaseName} Differential Backup',
//                    SKIP, NOREWIND, NOUNLOAD, STATS = 10";
//            }
//            else
//            {
//                backupCommand = $@"
//                    BACKUP DATABASE [{_databaseName}] 
//                    TO DISK = @backupPath 
//                    WITH INIT, 
//                    NAME = N'{_databaseName} Full Backup',
//                    SKIP, NOREWIND, NOUNLOAD, STATS = 10";
//            }

//            await using var command = new SqlCommand(backupCommand, connection);
//            command.Parameters.AddWithValue("@backupPath", backupFilePath);
//            command.CommandTimeout = 600;
//            await command.ExecuteNonQueryAsync(cancellationToken);
//        }

//        private async Task RestoreDatabaseAsync(string backupFilePath, CancellationToken cancellationToken)
//        {
//            var builder = new SqlConnectionStringBuilder(_connectionString)
//            {
//                InitialCatalog = "master"
//            };

//            await using var connection = new SqlConnection(builder.ConnectionString);
//            await connection.OpenAsync(cancellationToken);

//            string setSingleUserCommand = $@"
//                ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE";

//            await using var command1 = new SqlCommand(setSingleUserCommand, connection);
//            command1.CommandTimeout = 600;
//            await command1.ExecuteNonQueryAsync(cancellationToken);

//            string restoreCommand = $@"
//                RESTORE DATABASE [{_databaseName}] 
//                FROM DISK = @backupPath 
//                WITH REPLACE, STATS = 10";

//            await using var command2 = new SqlCommand(restoreCommand, connection);
//            command2.Parameters.AddWithValue("@backupPath", backupFilePath);
//            command2.CommandTimeout = 600;
//            await command2.ExecuteNonQueryAsync(cancellationToken);

//            string setMultiUserCommand = $@"
//                ALTER DATABASE [{_databaseName}] SET MULTI_USER";

//            await using var command3 = new SqlCommand(setMultiUserCommand, connection);
//            command3.CommandTimeout = 600;
//            await command3.ExecuteNonQueryAsync(cancellationToken);
//        }

//        private async Task SaveBackupMetadataAsync(string backupFileName, BackupMetadata metadata)
//        {
//            try
//            {
//                string metadataPath = GetMetadataPath(backupFileName);
//                string jsonContent = JsonSerializer.Serialize(metadata, new JsonSerializerOptions
//                {
//                    WriteIndented = true
//                });
//                await System.IO.File.WriteAllTextAsync(metadataPath, jsonContent);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to save backup metadata");
//            }
//        }

//        private async Task<BackupMetadata?> LoadBackupMetadataAsync(string backupFileName)
//        {
//            try
//            {
//                string metadataPath = GetMetadataPath(backupFileName);
//                if (System.IO.File.Exists(metadataPath))
//                {
//                    string jsonContent = await System.IO.File.ReadAllTextAsync(metadataPath);
//                    return JsonSerializer.Deserialize<BackupMetadata>(jsonContent);
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to load backup metadata");
//            }

//            return null;
//        }

//        private async Task SaveBackupSettingsAsync(BackupSettings settings)
//        {
//            try
//            {
//                string settingsPath = Path.Combine(Directory.GetCurrentDirectory(), "AppData", "backup_settings.json");
//                string jsonContent = JsonSerializer.Serialize(settings, new JsonSerializerOptions
//                {
//                    WriteIndented = true
//                });
//                await System.IO.File.WriteAllTextAsync(settingsPath, jsonContent);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to save backup settings");
//                throw;
//            }
//        }

//        private void LoadBackupSettings()
//        {
//            try
//            {
//                string settingsPath = Path.Combine(Directory.GetCurrentDirectory(), "AppData", "backup_settings.json");

//                if (System.IO.File.Exists(settingsPath))
//                {
//                    string jsonContent = System.IO.File.ReadAllText(settingsPath);
//                    BackupSettings = JsonSerializer.Deserialize<BackupSettings>(jsonContent);

//                    if (BackupSettings == null)
//                    {
//                        BackupSettings = new BackupSettings();
//                    }

//                    // Set default values if missing
//                    BackupSettings.AutoBackupType ??= "Full";
//                }
//                else
//                {
//                    // Default settings
//                    BackupSettings = new BackupSettings
//                    {
//                        EnableAutoBackup = false,
//                        BackupFrequency = "Daily",
//                        DailyBackupTime = 2,
//                        WeeklyBackupDay = 0,
//                        MonthlyBackupDay = "1",
//                        RetentionDays = 30,
//                        MaxBackupCount = 10,
//                        AutoBackupType = "Full",
//                        LastModified = DateTime.Now
//                    };
//                }
//            }
//            catch
//            {
//                BackupSettings = new BackupSettings
//                {
//                    EnableAutoBackup = false,
//                    BackupFrequency = "Daily",
//                    DailyBackupTime = 2,
//                    WeeklyBackupDay = 0,
//                    MonthlyBackupDay = "1",
//                    RetentionDays = 30,
//                    MaxBackupCount = 10,
//                    AutoBackupType = "Full",
//                    LastModified = DateTime.Now
//                };
//            }
//        }

//        private void CheckScheduledBackupStatus()
//        {
//            try
//            {
//                IsBackupScheduled = BackupSettings?.EnableAutoBackup == true;
//            }
//            catch
//            {
//                IsBackupScheduled = false;
//            }
//        }

//        private void CleanupOldBackups()
//        {
//            try
//            {
//                if (BackupSettings == null)
//                    return;

//                if (!Directory.Exists(BackupDirectory))
//                    return;

//                var backupFiles = Directory.GetFiles(BackupDirectory, "*.bak")
//                    .Select(f => new FileInfo(f))
//                    .OrderByDescending(f => f.CreationTime)
//                    .ToList();

//                // Cleanup by retention days
//                if (BackupSettings.RetentionDays > 0)
//                {
//                    var cutoffDate = DateTime.Now.AddDays(-BackupSettings.RetentionDays);
//                    var oldBackups = backupFiles.Where(f => f.CreationTime < cutoffDate).ToList();

//                    foreach (var backup in oldBackups)
//                    {
//                        try
//                        {
//                            System.IO.File.Delete(backup.FullName);
//                            string metadataPath = GetMetadataPath(backup.Name);
//                            if (System.IO.File.Exists(metadataPath))
//                            {
//                                System.IO.File.Delete(metadataPath);
//                            }
//                            _logger.LogInformation("Deleted old backup: {BackupName}", backup.Name);
//                        }
//                        catch (Exception ex)
//                        {
//                            _logger.LogError(ex, "Failed to delete old backup: {BackupName}", backup.Name);
//                        }
//                    }
//                }

//                // Cleanup by max count
//                if (BackupSettings.MaxBackupCount > 0 && backupFiles.Count > BackupSettings.MaxBackupCount)
//                {
//                    var excessBackups = backupFiles.Skip(BackupSettings.MaxBackupCount).ToList();

//                    foreach (var backup in excessBackups)
//                    {
//                        try
//                        {
//                            System.IO.File.Delete(backup.FullName);
//                            string metadataPath = GetMetadataPath(backup.Name);
//                            if (System.IO.File.Exists(metadataPath))
//                            {
//                                System.IO.File.Delete(metadataPath);
//                            }
//                            _logger.LogInformation("Deleted excess backup: {BackupName}", backup.Name);
//                        }
//                        catch (Exception ex)
//                        {
//                            _logger.LogError(ex, "Failed to delete excess backup: {BackupName}", backup.Name);
//                        }
//                    }
//                }

//                LoadAvailableBackups();
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to cleanup old backups");
//            }
//        }

//        private string GetMetadataPath(string backupFileName)
//        {
//            string metadataFileName = Path.GetFileNameWithoutExtension(backupFileName) + ".json";
//            return Path.Combine(MetadataDirectory, metadataFileName);
//        }

//        private void LoadAvailableBackups()
//        {
//            AvailableBackups.Clear();

//            if (Directory.Exists(BackupDirectory))
//            {
//                var backupFiles = Directory.GetFiles(BackupDirectory, "*.bak");

//                foreach (var file in backupFiles)
//                {
//                    var fileInfo = new FileInfo(file);
//                    var metadata = LoadBackupMetadataAsync(fileInfo.Name).GetAwaiter().GetResult();

//                    var backupInfo = new BackupFileInfo
//                    {
//                        FileName = fileInfo.Name,
//                        FilePath = fileInfo.FullName,
//                        Size = FormatFileSize(fileInfo.Length),
//                        CreatedDate = fileInfo.CreationTime,
//                        BackupType = metadata?.BackupType ?? "Full",
//                        Description = metadata?.Description ?? string.Empty,
//                        BackupSource = metadata?.BackupSource ?? "Quick"
//                    };

//                    AvailableBackups.Add(backupInfo);
//                }

//                AvailableBackups = AvailableBackups.OrderByDescending(b => b.CreatedDate).ToList();
//            }
//        }

//        private string GetDatabaseName()
//        {
//            var builder = new SqlConnectionStringBuilder(_connectionString);
//            return builder.InitialCatalog;
//        }

//        private static string FormatFileSize(long bytes)
//        {
//            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
//            double len = bytes;
//            int order = 0;

//            while (len >= 1024 && order < sizes.Length - 1)
//            {
//                order++;
//                len /= 1024;
//            }

//            return $"{len:0.##} {sizes[order]}";
//        }
//    }

//    // Database Backup Service
//    public class DatabaseBackupService : IDisposable
//    {
//        private readonly IConfiguration _configuration;
//        private readonly ILogger<DatabaseBackupService> _logger;
//        private readonly string _connectionString;
//        private readonly string _databaseName;
//        private readonly string _backupDirectory;
//        private readonly string _metadataDirectory;
//        private bool _disposed = false;

//        public DatabaseBackupService(IConfiguration configuration, ILogger<DatabaseBackupService> logger)
//        {
//            _configuration = configuration;
//            _logger = logger;
//            _connectionString = _configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
//            _databaseName = GetDatabaseName();
//            _backupDirectory = Path.Combine(Directory.GetCurrentDirectory(), "DatabaseBackups");
//            _metadataDirectory = Path.Combine(_backupDirectory, "Metadata");
//        }

//        public async Task PerformScheduledBackupAsync(CancellationToken cancellationToken)
//        {
//            try
//            {
//                var settings = await LoadBackupSettingsAsync();
//                if (settings == null || !settings.EnableAutoBackup)
//                {
//                    _logger.LogInformation("Auto backup is disabled, skipping scheduled backup");
//                    return;
//                }

//                string backupName = $"Auto_{settings.BackupFrequency}_{DateTime.Now:yyyyMMdd_HHmmss}";
//                string backupType = settings.AutoBackupType ?? "Full";
//                string description = $"Automatic {settings.BackupFrequency} {backupType.ToLower()} backup";

//                string backupFileName = $"{backupName}.bak";
//                string backupFilePath = Path.Combine(_backupDirectory, backupFileName);

//                _logger.LogInformation("Starting scheduled backup: {BackupFileName} (Type: {BackupType})", backupFileName, backupType);

//                await using var connection = new SqlConnection(_connectionString);
//                await connection.OpenAsync(cancellationToken);

//                string backupCommand = backupType == "Differential"
//                    ? $@"
//                        BACKUP DATABASE [{_databaseName}] 
//                        TO DISK = @backupPath 
//                        WITH DIFFERENTIAL, 
//                        INIT, 
//                        NAME = N'{_databaseName} Differential Backup',
//                        SKIP, NOREWIND, NOUNLOAD, STATS = 10"
//                    : $@"
//                        BACKUP DATABASE [{_databaseName}] 
//                        TO DISK = @backupPath 
//                        WITH INIT, 
//                        NAME = N'{_databaseName} Full Backup',
//                        SKIP, NOREWIND, NOUNLOAD, STATS = 10";

//                await using var command = new SqlCommand(backupCommand, connection);
//                command.Parameters.AddWithValue("@backupPath", backupFilePath);
//                command.CommandTimeout = 600;
//                await command.ExecuteNonQueryAsync(cancellationToken);

//                var metadata = new BackupMetadata
//                {
//                    FileName = backupFileName,
//                    BackupType = backupType,
//                    Description = description,
//                    CreatedDate = DateTime.Now,
//                    BackupSource = "Automatic"
//                };
//                await SaveBackupMetadataAsync(backupFileName, metadata);

//                await CleanupOldBackupsAsync(settings);

//                _logger.LogInformation("Scheduled backup created successfully: {BackupFileName} (Type: {BackupType})", backupFileName, backupType);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Scheduled backup failed");
//                throw;
//            }
//        }

//        private async Task<BackupSettings?> LoadBackupSettingsAsync()
//        {
//            try
//            {
//                string settingsPath = Path.Combine(Directory.GetCurrentDirectory(), "AppData", "backup_settings.json");
//                if (System.IO.File.Exists(settingsPath))
//                {
//                    string jsonContent = await System.IO.File.ReadAllTextAsync(settingsPath);
//                    return JsonSerializer.Deserialize<BackupSettings>(jsonContent);
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to load backup settings");
//            }

//            return new BackupSettings { EnableAutoBackup = false, AutoBackupType = "Full" };
//        }

//        private async Task SaveBackupMetadataAsync(string backupFileName, BackupMetadata metadata)
//        {
//            try
//            {
//                string metadataPath = GetMetadataPath(backupFileName);
//                string jsonContent = JsonSerializer.Serialize(metadata, new JsonSerializerOptions
//                {
//                    WriteIndented = true
//                });
//                await System.IO.File.WriteAllTextAsync(metadataPath, jsonContent);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to save backup metadata");
//            }
//        }

//        private async Task CleanupOldBackupsAsync(BackupSettings settings)
//        {
//            try
//            {
//                if (!Directory.Exists(_backupDirectory))
//                    return;

//                var backupFiles = Directory.GetFiles(_backupDirectory, "*.bak")
//                    .Select(f => new FileInfo(f))
//                    .OrderByDescending(f => f.CreationTime)
//                    .ToList();

//                if (settings.RetentionDays > 0)
//                {
//                    var cutoffDate = DateTime.Now.AddDays(-settings.RetentionDays);
//                    var oldBackups = backupFiles.Where(f => f.CreationTime < cutoffDate).ToList();

//                    foreach (var backup in oldBackups)
//                    {
//                        try
//                        {
//                            System.IO.File.Delete(backup.FullName);
//                            string metadataPath = GetMetadataPath(backup.Name);
//                            if (System.IO.File.Exists(metadataPath))
//                            {
//                                System.IO.File.Delete(metadataPath);
//                            }
//                            _logger.LogInformation("Deleted old backup: {BackupName}", backup.Name);
//                        }
//                        catch (Exception ex)
//                        {
//                            _logger.LogError(ex, "Failed to delete old backup: {BackupName}", backup.Name);
//                        }
//                    }
//                }

//                if (settings.MaxBackupCount > 0 && backupFiles.Count > settings.MaxBackupCount)
//                {
//                    var excessBackups = backupFiles.Skip(settings.MaxBackupCount).ToList();

//                    foreach (var backup in excessBackups)
//                    {
//                        try
//                        {
//                            System.IO.File.Delete(backup.FullName);
//                            string metadataPath = GetMetadataPath(backup.Name);
//                            if (System.IO.File.Exists(metadataPath))
//                            {
//                                System.IO.File.Delete(metadataPath);
//                            }
//                            _logger.LogInformation("Deleted excess backup: {BackupName}", backup.Name);
//                        }
//                        catch (Exception ex)
//                        {
//                            _logger.LogError(ex, "Failed to delete excess backup: {BackupName}", backup.Name);
//                        }
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to cleanup old backups");
//            }
//        }

//        private string GetMetadataPath(string backupFileName)
//        {
//            string metadataFileName = Path.GetFileNameWithoutExtension(backupFileName) + ".json";
//            return Path.Combine(_metadataDirectory, metadataFileName);
//        }

//        private string GetDatabaseName()
//        {
//            var builder = new SqlConnectionStringBuilder(_connectionString);
//            return builder.InitialCatalog;
//        }

//        public void Dispose()
//        {
//            Dispose(true);
//            GC.SuppressFinalize(this);
//        }

//        protected virtual void Dispose(bool disposing)
//        {
//            if (!_disposed)
//            {
//                _disposed = true;
//            }
//        }
//    }

//    // Background Task Queue
//    public interface IBackgroundTaskQueue
//    {
//        ValueTask QueueBackgroundWorkItemAsync(Func<CancellationToken, ValueTask> workItem);
//        ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(CancellationToken cancellationToken);
//    }

//    public class BackgroundTaskQueue : IBackgroundTaskQueue
//    {
//        private readonly Channel<Func<CancellationToken, ValueTask>> _queue;

//        public BackgroundTaskQueue()
//        {
//            var options = new BoundedChannelOptions(100)
//            {
//                FullMode = BoundedChannelFullMode.Wait
//            };
//            _queue = Channel.CreateBounded<Func<CancellationToken, ValueTask>>(options);
//        }

//        public async ValueTask QueueBackgroundWorkItemAsync(Func<CancellationToken, ValueTask> workItem)
//        {
//            ArgumentNullException.ThrowIfNull(workItem);
//            await _queue.Writer.WriteAsync(workItem);
//        }

//        public async ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(CancellationToken cancellationToken)
//        {
//            var workItem = await _queue.Reader.ReadAsync(cancellationToken);
//            return workItem;
//        }
//    }

//    // Models
//    public class BackupFileInfo
//    {
//        public string FileName { get; set; } = string.Empty;
//        public string FilePath { get; set; } = string.Empty;
//        public string Size { get; set; } = string.Empty;
//        public DateTime CreatedDate { get; set; }
//        public string BackupType { get; set; } = "Full";
//        public string Description { get; set; } = string.Empty;
//        public string BackupSource { get; set; } = "Quick";
//    }

//    public class BackupMetadata
//    {
//        public string FileName { get; set; } = string.Empty;
//        public string BackupType { get; set; } = "Full";
//        public string Description { get; set; } = string.Empty;
//        public DateTime CreatedDate { get; set; }
//        public string BackupSource { get; set; } = "Quick";
//    }

//    public class BackupSettings
//    {
//        public bool EnableAutoBackup { get; set; }
//        public string BackupFrequency { get; set; } = "Daily";
//        public int DailyBackupTime { get; set; } = 2;
//        public int WeeklyBackupDay { get; set; } = 0;
//        public string MonthlyBackupDay { get; set; } = "1";
//        public int RetentionDays { get; set; } = 30;
//        public int MaxBackupCount { get; set; } = 10;
//        public string AutoBackupType { get; set; } = "Full";
//        public DateTime LastModified { get; set; } = DateTime.Now;
//    }
//}

//// Background Services
//public class QueuedHostedService : BackgroundService
//{
//    private readonly IBackgroundTaskQueue _taskQueue;
//    private readonly ILogger<QueuedHostedService> _logger;

//    public QueuedHostedService(IBackgroundTaskQueue taskQueue, ILogger<QueuedHostedService> logger)
//    {
//        _taskQueue = taskQueue;
//        _logger = logger;
//    }

//    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//    {
//        _logger.LogInformation("Queued Hosted Service is running.");

//        await BackgroundProcessing(stoppingToken);
//    }

//    private async Task BackgroundProcessing(CancellationToken stoppingToken)
//    {
//        while (!stoppingToken.IsCancellationRequested)
//        {
//            try
//            {
//                var workItem = await _taskQueue.DequeueAsync(stoppingToken);
//                await workItem(stoppingToken);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error occurred executing work item.");
//            }
//        }
//    }

//    public override async Task StopAsync(CancellationToken stoppingToken)
//    {
//        _logger.LogInformation("Queued Hosted Service is stopping.");
//        await base.StopAsync(stoppingToken);
//    }
//}

//public class ScheduledBackupService : BackgroundService
//{
//    private readonly IServiceProvider _services;
//    private readonly ILogger<ScheduledBackupService> _logger;
//    private Timer? _timer;
//    private bool _isRunning = false;
//    private const int CheckIntervalMinutes = 1;

//    public bool IsRunning => _isRunning;

//    public ScheduledBackupService(IServiceProvider services, ILogger<ScheduledBackupService> logger)
//    {
//        _services = services;
//        _logger = logger;
//    }

//    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//    {
//        _logger.LogInformation("Scheduled Backup Service is starting.");

//        // Initial delay to allow app to start
//        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

//        // Start the timer to check every minute
//        _timer = new Timer(DoWork, null, TimeSpan.Zero, TimeSpan.FromMinutes(CheckIntervalMinutes));

//        while (!stoppingToken.IsCancellationRequested)
//        {
//            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
//        }

//        _logger.LogInformation("Scheduled Backup Service is stopping.");
//    }

//    private async void DoWork(object? state)
//    {
//        if (_isRunning) return;

//        _isRunning = true;

//        try
//        {
//            using var scope = _services.CreateScope();
//            var backupSettingsPath = Path.Combine(Directory.GetCurrentDirectory(), "AppData", "backup_settings.json");

//            if (!System.IO.File.Exists(backupSettingsPath))
//            {
//                _isRunning = false;
//                return;
//            }

//            var jsonContent = await System.IO.File.ReadAllTextAsync(backupSettingsPath);
//            var settings = JsonSerializer.Deserialize<BackupSettings>(jsonContent);

//            if (settings == null || !settings.EnableAutoBackup)
//            {
//                _isRunning = false;
//                return;
//            }

//            var now = DateTime.Now;
//            bool shouldRunBackup = false;

//            switch (settings.BackupFrequency)
//            {
//                case "Daily":
//                    shouldRunBackup = now.Hour == settings.DailyBackupTime && now.Minute == 0;
//                    break;

//                case "Weekly":
//                    shouldRunBackup = now.Hour == settings.DailyBackupTime &&
//                                    now.Minute == 0 &&
//                                    (int)now.DayOfWeek == settings.WeeklyBackupDay;
//                    break;

//                case "Monthly":
//                    bool isCorrectDay = false;
//                    if (settings.MonthlyBackupDay == "Last")
//                    {
//                        var lastDayOfMonth = DateTime.DaysInMonth(now.Year, now.Month);
//                        isCorrectDay = now.Day == lastDayOfMonth;
//                    }
//                    else
//                    {
//                        isCorrectDay = now.Day.ToString() == settings.MonthlyBackupDay;
//                    }

//                    shouldRunBackup = now.Hour == settings.DailyBackupTime &&
//                                    now.Minute == 0 &&
//                                    isCorrectDay;
//                    break;
//            }

//            if (shouldRunBackup)
//            {
//                _logger.LogInformation("Triggering scheduled {BackupFrequency} backup at {Now} (Type: {AutoBackupType})",
//                    settings.BackupFrequency, now, settings.AutoBackupType);

//                var databaseBackupService = scope.ServiceProvider.GetRequiredService<DatabaseBackupService>();
//                await databaseBackupService.PerformScheduledBackupAsync(CancellationToken.None);
//            }
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Error in scheduled backup check");
//        }
//        finally
//        {
//            _isRunning = false;
//        }
//    }

//    public override Task StopAsync(CancellationToken cancellationToken)
//    {
//        _timer?.Dispose();
//        return base.StopAsync(cancellationToken);
//    }
//}