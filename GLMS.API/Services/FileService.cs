using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services
{
    public class FileService
    {
        private readonly string _contractsFolder;

        public FileService(IWebHostEnvironment env)
        {
            string webRoot = env.WebRootPath;
            if (string.IsNullOrEmpty(webRoot))
            {
                webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            }
            
            _contractsFolder = Path.Combine(webRoot, "contracts");
            
            if (!Directory.Exists(_contractsFolder))
            {
                try {
                    Directory.CreateDirectory(_contractsFolder);
                } 
                catch { } // Suppress OneDrive virtual folder exceptions when creating
            }
        }

        public async Task<string?> UploadContractPdfAsync(IFormFile file)
        {
            if (file == null || file.Length == 0) return null;

            if (Path.GetExtension(file.FileName).ToLower() != ".pdf")
            {
                throw new InvalidOperationException("Only PDF files are allowed.");
            }

            var uniqueFileName = Guid.NewGuid().ToString() + ".pdf";
            var filePath = Path.Combine(_contractsFolder, uniqueFileName);

            // Re-assert directory safely immediately prior to IO stream access
            if (!Directory.Exists(_contractsFolder)) { Directory.CreateDirectory(_contractsFolder); }

            var tempFilePath = Path.Combine(Path.GetTempPath(), uniqueFileName);

            // 1. Stage the file payload independently to local user AppData (bypassing cloud hooks)
            using (var stream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write))
            {
                await file.CopyToAsync(stream);
            }

            // 2. Perform atomic file move into the OneDrive mapped territory
            if (File.Exists(filePath)) File.Delete(filePath);
            File.Move(tempFilePath, filePath);

            return "/contracts/" + uniqueFileName;
        }
    }
}
