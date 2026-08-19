using Global_Logistics_Management_System.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace GLMS.Tests
{
    public class FileValidationTests
    {
        [Fact]
        public async Task UploadContractPdfAsync_RejectsNonPdfFiles()
        {
            // Arrange
            var mockEnvironment = new Mock<IWebHostEnvironment>();
            mockEnvironment.Setup(m => m.WebRootPath).Returns(Path.GetTempPath());
            
            var fileService = new FileService(mockEnvironment.Object);

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns("document.docx");
            fileMock.Setup(f => f.Length).Returns(1024);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => fileService.UploadContractPdfAsync(fileMock.Object));
            Assert.Equal("Only PDF files are allowed.", ex.Message);
        }

        [Fact]
        public async Task UploadContractPdfAsync_AcceptsPdfFiles()
        {
            // Arrange
            var mockEnvironment = new Mock<IWebHostEnvironment>();
            var tempPath = Path.Combine(Path.GetTempPath(), "test_" + Guid.NewGuid());
            Directory.CreateDirectory(tempPath);
            mockEnvironment.Setup(m => m.WebRootPath).Returns(tempPath);

            var fileService = new FileService(mockEnvironment.Object);

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns("document.pdf");
            fileMock.Setup(f => f.Length).Returns(1024);
            fileMock.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), default)).Returns(Task.CompletedTask);

            // Act
            var result = await fileService.UploadContractPdfAsync(fileMock.Object);

            // Assert
            Assert.NotNull(result);
            Assert.EndsWith(".pdf", result);
            Assert.StartsWith("/contracts/", result);

            // Cleanup
            if (Directory.Exists(tempPath)) Directory.Delete(tempPath, true);
        }
    }
}
